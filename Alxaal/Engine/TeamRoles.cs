using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.GameHelpers;
using ECommons.PartyFunctions;

namespace Alxaal.Strats;

/// <summary>Someone in the party. Key: name and world.</summary>
internal readonly record struct TeamMember(string Key, Job Job, bool You)
{
	public string Name => Key.Split('@')[0];
}

/// <summary>
/// Who has which position in the party, for strats that go by a priority list. A list only counts with all eight on it, and is kept
/// for the next time with the same people.
/// </summary>
internal static class TeamRoles
{
	public const int Size = 8;

	private const long Every = 1000;
	private const int Kept = 10;

	private static long _next;
	private static string?[]? _slots;

	// Called in the party chat and not on a list yet.
	private static readonly Dictionary<string, PartyPosition> Called = new(StringComparer.OrdinalIgnoreCase);

	public static List<TeamMember> Members { get; private set; } = [];

	/// <summary>Whether all eight positions are known.</summary>
	public static bool Set => _slots != null;

	/// <summary>Whether the marks of this fight go by them and they aren't known. AsuMech's party has the same roles every time.</summary>
	public static bool Missing => !Set && Members.Count == Size && Fights.Here() is { ByTeam: true } && !FightClock.InPractice;

	/// <summary>Reads the party, once a second.</summary>
	public static void Update()
	{
		var now = Environment.TickCount64;
		if (now < _next)
		{
			return;
		}

		_next = now + Every;
		Members = ReadMembers();
		_slots = Members.Count == Size && Plugin.Config.Parties.Find(Fits) is { } party ? (string?[])party.Players.Clone() : null;
		if (Called.Count > 0 && !FightClock.InCombat)
		{
			FollowCalls();
		}
	}

	/// <summary>Someone called a position in the party chat. During a pull it waits until after it.</summary>
	public static void Call(string key, PartyPosition position)
	{
		Called[key] = position;
		_next = 0;
	}

	private static void FollowCalls()
	{
		foreach (var (key, _) in Called.ToArray())
		{
			if (!Members.Exists(m => m.Key.Equals(key, StringComparison.OrdinalIgnoreCase)))
			{
				_ = Called.Remove(key);
			}
		}

		if (_slots is { } slots)
		{
			var changed = (string?[])slots.Clone();
			foreach (var (key, position) in Called)
			{
				var from = Array.FindIndex(changed, k => key.Equals(k, StringComparison.OrdinalIgnoreCase));
				(changed[from], changed[(int)position]) = (changed[(int)position], changed[from]);
			}

			Called.Clear();
			Store(changed);
			return;
		}

		// Everyone called a different one: that is the list. Until then the window starts from the calls.
		if (Members.Count == Size && Called.Count == Size && Called.Values.Distinct().Count() == Size)
		{
			var list = Suggest();
			Called.Clear();
			Store(list);
			Svc.Chat.Print("Alxaal: the party's positions are set from the party chat.");
		}
		else if (Members.Find(static m => m.You) is { Key: { } me, Job: var job } && Called.TryGetValue(me, out var mine)
			&& Array.IndexOf(PartyPositions.Options(job), mine) >= 0 && PartyPositions.Get(job) != mine)
		{
			Plugin.Config.Positions[job] = mine;
			Plugin.Config.Save();
		}
	}

	/// <summary>Your position: as on the list, else the one picked for the job. Null: the job has none.</summary>
	public static PartyPosition? Mine() => !Player.Available ? null
		: _slots is { } slots && OwnSlot(slots) is { } mine ? mine
		: PartyPositions.Get(Player.Job);

	/// <summary>Someone's position by name and world. Null while the list isn't complete.</summary>
	public static PartyPosition? Of(string key) => _slots is { } slots && Array.IndexOf(slots, key) is >= 0 and var i ? (PartyPosition)i : null;

	/// <summary>The job on a position, as its row in the game's list. Null while the list isn't complete.</summary>
	public static uint? JobAt(PartyPosition position) => _slots is { } slots && Members.Find(m => m.Key == slots[(int)position]) is { Key: not null } member ? (uint)member.Job : null;

	/// <summary>Your own position was picked somewhere else: you swap with whoever has it on the list.</summary>
	public static void Moved(PartyPosition position)
	{
		if (_slots is not { } slots || OwnSlot(slots) is not { } mine || mine == position)
		{
			return;
		}

		var changed = (string?[])slots.Clone();
		(changed[(int)mine], changed[(int)position]) = (changed[(int)position], changed[(int)mine]);
		Store(changed);
	}

	/// <summary>Takes these positions over. With a party that isn't full only your own is kept.</summary>
	public static void Apply(string?[] slots)
	{
		if (Members.Count == Size && IsComplete(slots))
		{
			Store((string?[])slots.Clone());
		}

		if (OwnSlot(slots) is { } mine && Array.IndexOf(PartyPositions.Options(Player.Job), mine) >= 0)
		{
			Plugin.Config.Positions[Player.Job] = mine;
			Plugin.Config.Save();
		}
	}

	/// <summary>What the list shows at first: what is known of it, and the rest by job.</summary>
	/// <param name="fresh">By job alone.</param>
	public static string?[] Suggest(bool fresh = false)
	{
		var slots = !fresh && _slots is { } known ? (string?[])known.Clone() : new string?[Size];
		if (!fresh && _slots == null)
		{
			foreach (var member in Members)
			{
				if (Called.TryGetValue(member.Key, out var position))
				{
					slots[(int)position] ??= member.Key;
				}
			}
		}

		Fill(slots);
		return slots;
	}

	/// <summary>Takes out who left and puts everyone who isn't on the list where their job fits.</summary>
	public static void Fill(string?[] slots)
	{
		for (var i = 0; i < Size; i++)
		{
			if (slots[i] is { } key && !Members.Exists(m => m.Key == key))
			{
				slots[i] = null;
			}
		}

		// You first, then everyone at their job's usual position, then at another one of the job, of the same half, or anywhere.
		var left = Members.FindAll(m => Array.IndexOf(slots, m.Key) < 0);
		if (left.FindIndex(static m => m.You) is >= 0 and var you && PartyPositions.Get(left[you].Job) is { } own && slots[(int)own] == null)
		{
			slots[(int)own] = left[you].Key;
			left.RemoveAt(you);
		}

		for (var round = 0; round < 4; round++)
		{
			foreach (var member in left.ToArray())
			{
				var options = PartyPositions.Options(member.Job);
				PartyPosition[] fits = round switch
				{
					0 => PartyPositions.Default(member.Job) is { } usual ? [usual] : [],
					1 => options,
					2 => options.Length > 0 && options[0] >= PartyPosition.M1 ? [PartyPosition.R2, PartyPosition.R1, PartyPosition.M2, PartyPosition.M1] : [],
					_ => StratMap.Everyone,
				};
				if (Array.FindIndex(fits, p => slots[(int)p] == null) is >= 0 and var i)
				{
					slots[(int)fits[i]] = member.Key;
					_ = left.Remove(member);
				}
			}
		}
	}

	private static bool IsComplete(string?[] slots) => slots.Length == Size && Members.TrueForAll(m => Array.IndexOf(slots, m.Key) >= 0);

	// The same people, and nobody came back on a job with other positions.
	private static bool Fits(SavedTeam team) => IsComplete(team.Players) && team.Jobs.Length == Size
		&& Members.TrueForAll(m => PartyPositions.Options(m.Job) == PartyPositions.Options(team.Jobs[Array.IndexOf(team.Players, m.Key)]));

	private static PartyPosition? OwnSlot(string?[] slots) =>
		Members.Find(static m => m.You) is { Key: { } key } && Array.IndexOf(slots, key) is >= 0 and var i ? (PartyPosition)i : null;

	private static void Store(string?[] slots)
	{
		_slots = slots;
		var teams = Plugin.Config.Parties;
		_ = teams.RemoveAll(static t => IsComplete(t.Players));
		var players = Array.ConvertAll(slots, static s => s ?? string.Empty);
		teams.Insert(0, new SavedTeam { Players = players, Jobs = Array.ConvertAll(players, static p => Members.Find(m => m.Key == p).Job) });
		if (teams.Count > Kept)
		{
			teams.RemoveRange(Kept, teams.Count - Kept);
		}

		Plugin.Config.Save();
		_next = 0;
	}

	private static List<TeamMember> ReadMembers()
	{
		var members = new List<TeamMember>();
		if (!Player.Available || Player.Object is not { } self)
		{
			return members;
		}

		var me = KeyOf(self);
		foreach (var member in UniversalParty.Members)
		{
			if (!members.Exists(m => m.Key == member.NameWithWorld))
			{
				members.Add(new TeamMember(member.NameWithWorld, member.ClassJob, member.NameWithWorld == me));
			}
		}

		if (!members.Exists(static m => m.You))
		{
			members.Insert(0, new TeamMember(me, Player.Job, true));
		}

		return members;
	}

	public static string KeyOf(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player) =>
		$"{player.Name.TextValue}@{player.HomeWorld.ValueNullable?.Name.ExtractText()}";
}
