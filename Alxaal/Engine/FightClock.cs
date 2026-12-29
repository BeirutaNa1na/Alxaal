using System.Globalization;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace Alxaal.Engine;

/// <summary>
/// Where the fight is: its phase and the seconds in it. Starts on the pull and follows the bosses' casts, abilities and appearances.
/// In AsuMech, where a run starts anywhere, it finds its place from what the bosses do. The same rules as XIVA's timeline.
/// </summary>
internal static class FightClock
{
	internal const string AbilityWatch = "Ability";

	// A row is only looked for this many rows past the last one that counted; a phase's first row always is.
	private const int Lookahead = 4;

	private const double LeftKeepSeconds = 2;
	private const double AbilityKeepSeconds = 2;

	// The rest of a volley, or the next hits of the same ability, don't count for the following rows.
	private const double AbilityRefireSeconds = 3;

	// Around a scripted death of the party: combat drops a little before it, and comes back a while after the raise.
	private const float FakeDeathLead = 2f;
	private const float FakeDeathTail = 15f;

	private const double PracticeCheckSeconds = 2;

	// How far a boss that leaves or comes back may move the clock in AsuMech, which hides the bosses at other times than the fight does.
	private const float PracticeLeaveSeconds = 3;

	private sealed record SyncRow(string Phase, string Name, string Watch, uint Oid, HashSet<uint> Actions, float Time);

	private readonly record struct EnemyAbility(uint Oid, uint Action, DateTime At);

	private static readonly List<SyncRow> Sync = [];
	private static readonly List<(string Phase, float Start, float End)> FakeDeaths = [];
	private static uint _loadedFor;

	private static DateTime _phaseStart;
	private static DateTime? _combatStart;
	private static int _lastSync = -1;
	private static DateTime _lastSyncAt;
	private static (ulong Id, uint Action) _castLock;
	private static (uint Action, DateTime At) _abilityFired;
	private static readonly List<EnemyAbility> Abilities = [];
	private static readonly HashSet<uint> SeenOids = [];
	private static readonly HashSet<ulong> Targetable = [];
	private static readonly Dictionary<ulong, DateTime> LeftAt = [];
	private static readonly Dictionary<uint, DateTime> CameBack = [];

	private static readonly PracticeClock Practice = new();
	private static bool _asuMech;
	private static DateTime _nextPracticeCheck;

	// The casts running at the last look, so that each one counts once.
	private static HashSet<(ulong Id, uint Action)> _casts = [];

	/// <summary>Null outside a fight, and in AsuMech until its place is known.</summary>
	public static string? Phase { get; private set; }

	/// <summary>Seconds in the phase.</summary>
	public static float Time => (float)(DateTime.Now - _phaseStart).TotalSeconds;

	public static bool InCombat => Svc.Condition[ConditionFlag.InCombat];

	/// <summary>An AsuMech run is on. The game's own duties also set the second flag, which AsuMech leaves alone.</summary>
	public static bool InPractice
	{
		get
		{
			if (!Svc.Condition[ConditionFlag.BoundByDuty] || Svc.Condition[ConditionFlag.BoundByDuty56])
			{
				return false;
			}

			var now = DateTime.Now;
			if (now >= _nextPracticeCheck)
			{
				_nextPracticeCheck = now.AddSeconds(PracticeCheckSeconds);
				_asuMech = false;
				foreach (var plugin in Svc.PluginInterface.InstalledPlugins)
				{
					_asuMech |= plugin.IsLoaded && plugin.InternalName == "AsuMech";
				}
			}

			return _asuMech;
		}
	}

	/// <summary>Who has the party's marker with this number in the game's order. 0: nobody.</summary>
	public static unsafe long Sign(int index)
	{
		var markers = MarkingController.Instance();
		return markers == null || index >= markers->Markers.Length ? 0 : markers->Markers[index].ObjectId;
	}

	#region Loading

	private static void Load()
	{
		var territory = Svc.ClientState.TerritoryType;
		if (territory == _loadedFor)
		{
			return;
		}

		_loadedFor = territory;
		Reset();
		Sync.Clear();
		FakeDeaths.Clear();
		using var file = typeof(FightClock).Assembly.GetManifestResourceStream($"{territory}.csv");
		if (file == null)
		{
			return;
		}

		using var reader = new StreamReader(file);
		Read(reader);
		Practice.Load(PracticeRows.From(Sync.ConvertAll(static r => new PracticeRows.Sync(r.Phase, r.Time, r.Watch, r.Oid, r.Actions))));
		Svc.Log.Information($"Fight clock for {territory}: {Sync.Count} rows");
	}

	// Phase,Name,Watch,OID,Arg,Time. Arg: the actions, or when a scripted death is over.
	private static void Read(StreamReader reader)
	{
		_ = reader.ReadLine();
		while (reader.ReadLine() is { } line)
		{
			var c = line.Split(',');
			if (c.Length < 6)
			{
				continue;
			}

			var time = float.Parse(c[5], CultureInfo.InvariantCulture);
			if (c[2] == "FakeDeath")
			{
				FakeDeaths.Add((c[0], time, float.Parse(c[4], CultureInfo.InvariantCulture)));
				continue;
			}

			var actions = new HashSet<uint>();
			foreach (var id in c[4].Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
			{
				_ = actions.Add(uint.Parse(id, CultureInfo.InvariantCulture));
			}

			Sync.Add(new SyncRow(c[0], c[1], c[2], Oid(c[3].Trim()), actions, time));
		}
	}

	private static uint Oid(string text) => text.Length == 0 ? 0
		: text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToUInt32(text, 16)
		: uint.Parse(text, CultureInfo.InvariantCulture);

	#endregion

	public static void Update()
	{
		Load();
		if (Sync.Count == 0)
		{
			return;
		}

		// A practice run that starts over drops your combat for a moment; its party is back in combat right away.
		var practice = InPractice;
		if (practice ? !InCombat : !FightActive())
		{
			if (practice && Phase != null)
			{
				LeavePractice();
			}

			Reset();
			return;
		}

		_combatStart ??= DateTime.Now;
		TrackEnemies();
		if (practice)
		{
			ResumePractice();
			FollowPractice();
			if (Phase == null)
			{
				return;
			}
		}

		if (Phase == null)
		{
			Start();
		}

		ReleaseCastLock();
		Follow(practice);
	}

	// A later CombatStart row is a checkpoint (DSR wipes restart at Thordan): used when its boss is up and targetable.
	private static void Start()
	{
		var row = 0;
		for (var i = 1; i < Sync.Count; i++)
		{
			if (Sync[i].Watch == "CombatStart" && Detect(Sync[i], out _))
			{
				row = i;
			}
		}

		(_lastSync, _lastSyncAt) = (row, DateTime.Now);
		Phase = Sync[row].Phase;
		_phaseStart = _combatStart ?? DateTime.Now;
		Svc.Log.Debug($"[Clock] start {Phase}");
	}

	private static void Follow(bool practice)
	{
		for (var i = _lastSync + 1; i < Sync.Count; i++)
		{
			var row = Sync[i];
			var newPhase = row.Phase != Phase && i > 0 && row.Phase != Sync[i - 1].Phase;
			if ((i > _lastSync + Lookahead && !newPhase) || ReturnBeforeDeparture(i) || StillHere(row))
			{
				continue;
			}

			var at = DateTime.Now;
			IBattleNpc? caster = null;
			if (row.Watch == AbilityWatch)
			{
				var hit = Abilities.FindIndex(a => (row.Oid == 0 || a.Oid == row.Oid) && row.Actions.Contains(a.Action));
				if (hit < 0)
				{
					continue;
				}

				// From when it went off, not when it was noticed.
				at = Abilities[hit].At;
				_abilityFired = (Abilities[hit].Action, at);
				Abilities.Clear();
			}
			else if (!Detect(row, out caster) || (practice && row.Phase == Phase && caster == null && MathF.Abs(Time - row.Time) > PracticeLeaveSeconds))
			{
				continue;
			}

			if (caster != null)
			{
				_castLock = (caster.GameObjectId, CastingAction(caster));
			}

			var drift = row.Phase == Phase ? (float)(at - _phaseStart).TotalSeconds - row.Time : 0f;
			(_lastSync, _lastSyncAt) = (i, at);
			Phase = row.Phase;
			_phaseStart = at.AddSeconds(-row.Time);
			Svc.Log.Debug($"[Clock] '{row.Name}' -> {Phase} {row.Time:F1}s (drift {drift:+0.0;-0.0}s)");
			break;
		}
	}

	private static void Reset()
	{
		if (Phase != null)
		{
			Svc.Log.Debug("[Clock] fight over");
		}

		Phase = null;
		_combatStart = null;
		_lastSync = -1;
		_castLock = default;
		_abilityFired = default;
		Abilities.Clear();
		SeenOids.Clear();
		Targetable.Clear();
		LeftAt.Clear();
		CameBack.Clear();
		Practice.Clear();
		_casts.Clear();
	}

	#region AsuMech

	// Sets the clock from the casts that began since the last look.
	private static void FollowPractice()
	{
		var now = new HashSet<(ulong Id, uint Action)>();
		foreach (var npc in Enemies(0))
		{
			if (CastingAction(npc) is not (var action and not 0))
			{
				continue;
			}

			var cast = (npc.GameObjectId, action);
			_ = now.Add(cast);
			if (!_casts.Contains(cast) && AddPractice(false, npc.BaseId, action))
			{
				// Follow leaves this cast alone, so it doesn't count for the action's next row too.
				_castLock = cast;
			}
		}

		_casts = now;
	}

	// Returns whether the clock was moved.
	private static bool AddPractice(bool ability, uint oid, uint action)
	{
		var now = DateTime.Now;
		if (Practice.Add(new PracticeClock.Seen(ability, oid, action, Seconds(now)), Phase, Seconds(_phaseStart), _lastSync) is not { } row)
		{
			return false;
		}

		Svc.Log.Debug($"[Clock] AsuMech: {(ability ? "ability" : "cast")} {action} -> {row.Phase} {row.Time:F1}s");
		(_lastSync, _lastSyncAt) = (row.Index, now);
		Phase = row.Phase;
		_phaseStart = now.AddSeconds(-row.Time);
		Abilities.Clear();
		if (ability)
		{
			_abilityFired = (action, now);
		}

		return true;
	}

	// Where the run was when combat dropped. "Run to end" goes on with the next part from there, with everyone where they stood.
	private static (string Phase, DateTime Start, int LastSync, DateTime Left, Dictionary<uint, Vector3> Spots)? _left;
	private static DateTime _backInCombat;
	private static DateTime _resumedAt;

	private const double PartGapSeconds = 2;
	private const double PartSettleSeconds = 0.1;
	private const float PartMovedYalms = 1.5f;

	// AsuMech loads the bosses again for the next part and they flicker: a boss that leaves this soon after doesn't count.
	private const double PartLoadSeconds = 1;

	private static Dictionary<uint, Vector3> PartySpots()
	{
		var spots = new Dictionary<uint, Vector3>();
		foreach (var thing in Svc.Objects)
		{
			if (thing is IPlayerCharacter player)
			{
				spots[player.EntityId] = player.Position;
			}
		}

		return spots;
	}

	private static void LeavePractice()
	{
		_left = Phase is { } phase && Sync.Exists(r => PracticeRows.GoesOn(r.Oid, phase)) ? (phase, _phaseStart, _lastSync, DateTime.Now, PartySpots()) : null;
		_backInCombat = default;
	}

	// The next part of the same run keeps the clock. A run that starts over puts its party back at their first places, so it doesn't.
	private static void ResumePractice()
	{
		if (_left is not { } left)
		{
			return;
		}

		var now = DateTime.Now;
		if (Phase != null || (now - left.Left).TotalSeconds > PartGapSeconds || left.LastSync >= Sync.Count)
		{
			_left = null;
			return;
		}

		if (_backInCombat == default)
		{
			_backInCombat = now;
		}

		if ((now - _backInCombat).TotalSeconds < PartSettleSeconds)
		{
			return;
		}

		_left = null;
		var still = 0;
		foreach (var (id, spot) in PartySpots())
		{
			if (left.Spots.TryGetValue(id, out var before) && Vector3.Distance(before, spot) < PartMovedYalms)
			{
				still++;
			}
		}

		if (still < 5)
		{
			return;
		}

		(Phase, _phaseStart) = (left.Phase, left.Start);
		(_lastSync, _lastSyncAt, _resumedAt) = (left.LastSync, now, now);
		Svc.Log.Debug($"[Clock] AsuMech: the next part goes on from {Phase} {Time:F1}s");
	}

	private static double Seconds(DateTime at) => at.Ticks / (double)TimeSpan.TicksPerSecond;

	#endregion

	#region Watching the fight

	/// <summary>An enemy ability went off, with or without a cast bar.</summary>
	public static void OnEnemyAbility(uint oid, uint action)
	{
		if (Sync.Count == 0 || action == 0)
		{
			return;
		}

		if (InPractice)
		{
			_ = AddPractice(true, oid, action);
		}

		if (Phase == null)
		{
			return;
		}

		var now = DateTime.Now;
		if (action == _abilityFired.Action && (now - _abilityFired.At).TotalSeconds < AbilityRefireSeconds)
		{
			_abilityFired.At = now;
			return;
		}

		_ = Abilities.RemoveAll(a => (now - a.At).TotalSeconds > AbilityKeepSeconds);
		Abilities.Add(new EnemyAbility(oid, action, now));
	}

	private static bool FightActive()
	{
		if (InCombat || InFakeDeath())
		{
			return true;
		}

		foreach (var p in Svc.Party)
		{
			if (p.GameObject is ICharacter c && !c.IsDead && c.StatusFlags.HasFlag(StatusFlags.InCombat))
			{
				return true;
			}
		}

		return false;
	}

	private static bool InFakeDeath()
	{
		if (Phase == null)
		{
			return false;
		}

		var next = _lastSync + 1 < Sync.Count && Sync[_lastSync + 1].Phase != Phase ? Sync[_lastSync + 1].Phase : null;
		return FakeDeaths.Exists(d => (d.Phase == Phase && Time >= d.Start - FakeDeathLead && Time <= d.End + FakeDeathTail)
			|| (d.Phase == next && d.Start <= FakeDeathLead + 3f));
	}

	// A boss's Targetable row while the row where it leaves is still ahead too: it hasn't left yet, rather than being back.
	private static bool ReturnBeforeDeparture(int i)
	{
		var row = Sync[i];
		if (row.Watch != "Targetable")
		{
			return false;
		}

		for (var j = _lastSync + 1; j < i; j++)
		{
			if (Sync[j].Watch is "Untargetable" or "Gone" && Sync[j].Oid == row.Oid && Sync[j].Phase == row.Phase)
			{
				return true;
			}
		}

		return false;
	}

	// The same for a Targetable row of another phase, of a boss that is also in this one (Omega in TOP P3 and P4): only once it became
	// targetable after the last sync.
	private static bool StillHere(SyncRow row) => row.Watch == "Targetable" && row.Oid != 0 && row.Phase != Phase
		&& Sync.Exists(r => r.Phase == Phase && r.Oid == row.Oid) && !(CameBack.TryGetValue(row.Oid, out var at) && at > _lastSyncAt);

	private static bool Detect(SyncRow row, out IBattleNpc? caster)
	{
		caster = null;
		if (row.Oid == 0 && row.Watch != "CastStart")
		{
			return false;
		}

		if (row.Watch == "Gone")
		{
			if (!SeenOids.Contains(row.Oid))
			{
				return false;
			}

			foreach (var npc in Enemies(row.Oid))
			{
				if (!npc.IsDead && (npc.IsTargetable || npc.CurrentHp >= npc.MaxHp))
				{
					return false;
				}
			}

			return true;
		}

		foreach (var npc in Enemies(row.Oid))
		{
			switch (row.Watch)
			{
				case "CastStart" when CastingAction(npc) is var cast && cast != 0 && row.Actions.Contains(cast)
					&& !(npc.GameObjectId == _castLock.Id && cast == _castLock.Action):
					caster = npc;
					return true;
				case "CombatStart" or "Targetable" when npc.IsTargetable && !npc.IsDead:
					return true;
				case "Untargetable" when !npc.IsTargetable && !npc.IsDead && LeftAt.TryGetValue(npc.GameObjectId, out var at)
					&& (DateTime.Now - at).TotalSeconds < LeftKeepSeconds && !(InPractice && (at - _resumedAt).TotalSeconds < PartLoadSeconds):
					_ = LeftAt.Remove(npc.GameObjectId);
					return true;
			}
		}

		return false;
	}

	// The cast that counted for the last row can't count for another while it's still going.
	private static void ReleaseCastLock()
	{
		if (_castLock.Id == 0)
		{
			return;
		}

		foreach (var npc in Enemies(0))
		{
			if (npc.GameObjectId == _castLock.Id && CastingAction(npc) == _castLock.Action)
			{
				return;
			}
		}

		_castLock = default;
	}

	// Some valid bosses have no cast data for a few seconds, and Dalamud throws then: not casting.
	private static uint CastingAction(IBattleNpc npc)
	{
		try
		{
			return npc.IsCasting ? npc.CastActionId : 0;
		}
		catch (NullReferenceException)
		{
			return 0;
		}
	}

	// Oid 0: all of them. One that just despawned can still be listed with nothing behind it.
	private static IEnumerable<IBattleNpc> Enemies(uint oid)
	{
		foreach (var obj in Svc.Objects)
		{
			if (obj is IBattleNpc npc && npc.IsValid() && npc.Address != nint.Zero && (oid == 0 || npc.BaseId == oid))
			{
				yield return npc;
			}
		}
	}

	private static void TrackEnemies()
	{
		foreach (var npc in Enemies(0))
		{
			if (!SeenOids.Contains(npc.BaseId))
			{
				if (!Sync.Exists(s => s.Oid != 0 && s.Oid == npc.BaseId))
				{
					continue;
				}

				_ = SeenOids.Add(npc.BaseId);
			}

			if (npc.IsTargetable)
			{
				if (Targetable.Add(npc.GameObjectId))
				{
					CameBack[npc.BaseId] = DateTime.Now;
				}

				_ = LeftAt.Remove(npc.GameObjectId);
			}
			else if (Targetable.Remove(npc.GameObjectId))
			{
				LeftAt[npc.GameObjectId] = DateTime.Now;
			}
		}
	}

	#endregion
}
