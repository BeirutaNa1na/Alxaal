// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.Text;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using ECommons.Hooks.ActionEffectTypes;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Alxaal.Strats;
using Alxaal.Engine;
using EventObject = FFXIVClientStructs.FFXIV.Client.Game.Object.EventObject;

namespace Alxaal.Strats;

// Fills a StratWorld from the game, for Alxaal's marks in a fight.
internal static unsafe class StratReader
{
	// Milliseconds between looks at everything in the arena.
	private const long Every = 50;

	// The status that changes how a boss looks; its stacks say how.
	private const uint Look = 2056;

	// Which way an hourglass turns its laser.
	private const uint Turns = 2970;

	// A primal of The Weapon's Refrain that has awakened.
	private const uint Woken = 1529;

	// What AsuMech says its enemies have, also where the game doesn't show it.
	private static readonly Dictionary<uint, IReadOnlyList<(ushort Id, ushort Stacks, float Left)>> _practiceStatuses = [];

	private static readonly long[] _signs = new long[17];
	private static long _next;
	private static long _waiting;

	// Whether a fight with marks is being read. Marks and hits are only kept then.
	private static bool _on;

	public static StratWorld World { get; } = new();

	// Whether the world is up to date: marks are on, in a fight that has them.
	public static bool On => _on;

	public static void Stop()
	{
		if (_on)
		{
			_on = false;
			// The next run counts from its own start: without this, only the first one after loading had its opening marks (AsuMech, 2026-12-29).
			_waiting = 0;
			World.Forget();
			_practiceStatuses.Clear();
			AsuMechLink.ForgetGame();
		}
	}

	// Whether this look is a new one; between them the world stays as it was.
	public static bool Read(string phase, PartyPosition position, StratPicks picks)
	{
		_on = true;
		var now = Environment.TickCount64;
		if (now < _next)
			return false;

		_next = now + Every;

		// An AsuMech run whose place in the fight isn't known yet: its marks and hits still count once it is.
		if (phase.Length > 0)
			_waiting = 0;
		else if (_waiting == 0)
			_waiting = now;

		World.Tick(phase, phase.Length > 0 ? FightClock.Time : (now - _waiting) / 1000f);
		World.Practice = FightClock.InPractice;
		World.Position = SeatOf(position, Player.Object?.ClassJob.RowId ?? 0, picks);
		World.Party.Clear();
		World.Casts.Clear();
		World.Objects.Clear();
		World.Tethers.Clear();
		World.Ties.Clear();
		World.Links.Clear();
		World.Pairs.Clear();
		for (var i = 0; i < _signs.Length; i++)
			_signs[i] = FightClock.Sign(i);

		if (World.Practice)
			AsuMechLink.ReadStatuses(_practiceStatuses);

		var me = Player.Object;
		foreach (var thing in Svc.Objects)
		{
			switch (thing)
			{
				case IPlayerCharacter player:
					AddPlayer(player, player.GameObjectId == me?.GameObjectId, picks);
					break;
				case IBattleNpc npc when npc.BattleNpcKind != BattleNpcSubKind.Pet:
					try
					{
						AddEnemy(npc, me);
					}
					catch (NullReferenceException)
					{
						// One that AsuMech is just making has no statuses or casts yet. The others still count.
					}

					break;
				case { ObjectKind: ObjectKind.EventObj }:
					World.Objects.Add(new StratObject(thing.BaseId, Flat(thing.Position), Bearing(thing.Rotation), ((EventObject*)thing.Address)->SharedTimelineState, false));
					break;
			}
		}

		if (World.Practice)
			SeatBots();

		World.Remember();
		return true;
	}

	// AsuMech's party has the same jobs every time, each at its own position. A role list doesn't count for them: it can have them at others.
	private static readonly uint[] BotJobs = [21, 19, 24, 28, 22, 20, 23, 25];

	// It numbers the ones it makes from here.
	private static bool IsBot(IPlayerCharacter player) => World.Practice && (player.EntityId & 0xFFFFFF00) == 0x10FFFE00;

	private static void SeatBots()
	{
		for (var i = 0; i < World.Party.Count; i++)
		{
			var player = World.Party[i];
			if (!player.You && player.Position == null && Array.IndexOf(BotJobs, player.Job) is >= 0 and var usual
				&& World.Who(StratMap.Everyone[usual]) == null)
				World.Party[i] = player with { Position = StratMap.Everyone[usual] };
		}

		// Everyone else gets the next free one of the role.
		for (var i = 0; i < World.Party.Count; i++)
		{
			var player = World.Party[i];
			if (player.You || player.Position != null)
				continue;

			var free = Array.FindIndex(StratMap.Everyone, p => StratWorld.IsRole(p, player) && World.Who(p) == null);
			if (free >= 0)
				World.Party[i] = player with { Position = StratMap.Everyone[free] };
		}
	}

	private static void AddEnemy(IBattleNpc npc, IPlayerCharacter? me)
	{
		World.Objects.Add(new StratObject(npc.BaseId, Flat(npc.Position), Bearing(npc.Rotation), LookOf(npc), npc.TargetObjectId == me?.GameObjectId)
		{
			Key = npc.EntityId,
			Form = ((Character*)npc.Address)->Timeline.ModelState,
			Radius = npc.HitboxRadius,
			Hidden = !IsShown(npc),
			Hp = npc.MaxHp > 0 ? (float)npc.CurrentHp / npc.MaxHp : 1f,
		});
		if (npc.IsCasting)
		{
			// The way the hit goes: the enemy itself is often still turning when its cast begins.
			var info = ((Character*)npc.Address)->GetCastInfo();
			World.Casts.Add(new StratCast(npc.CastActionId, npc.BaseId, Flat(npc.Position), Bearing(((Character*)npc.Address)->CastRotation), npc.TotalCastTime - npc.CurrentCastTime)
			{
				On = info == null ? default : Flat(info->TargetLocation),
			});
		}

		AddTethers(npc, npc.Position, me);
	}

	// AsuMech's bots always have the same spots, so practice goes by the list alone.
	private static PartyPosition SeatOf(PartyPosition listed, uint job, StratPicks picks) =>
		World.Practice ? listed : picks.Seat(listed, job, TeamRoles.JobAt(StratRoles.Partner(listed)));

	private static bool IsShown(IBattleNpc npc)
	{
		var model = ((Character*)npc.Address)->GameObject.DrawObject;
		return model != null && model->IsVisible;
	}

	// How an enemy looks: the number of the status that changes it. 0: as usual.
	public static uint LookOf(IBattleNpc npc)
	{
		foreach (var status in npc.StatusList)
		{
			if (LookBy(status.StatusId, status.Param) is { } look)
				return look;
		}

		if (World.Practice && _practiceStatuses.TryGetValue(npc.EntityId, out var known))
		{
			foreach (var (id, stacks, _) in known)
			{
				if (LookBy(id, stacks) is { } look)
					return look;
			}
		}

		return 0;
	}

	private static uint? LookBy(uint status, uint param) => status switch
	{
		Look or Turns => param,
		Woken => 1,
		_ => null,
	};

	private static void AddPlayer(IPlayerCharacter player, bool you, StratPicks picks)
	{
		var statuses = new Dictionary<uint, float>();
		var stacks = new Dictionary<uint, int>();
		var twice = new HashSet<uint>();
		foreach (var status in player.StatusList)
		{
			if (status.StatusId != 0)
			{
				if (statuses.ContainsKey(status.StatusId))
					twice.Add(status.StatusId);

				// One that was just given reads negative for a moment.
				statuses[status.StatusId] = MathF.Abs(status.RemainingTime);
				stacks[status.StatusId] = status.Param;
			}
		}

		var role = player.ClassJob.ValueNullable?.Role ?? 0;
		var one = new StratPlayer(you, role == 1, role == 4, player.IsDead, Flat(player.Position), statuses)
		{
			Id = player.GameObjectId,
			Melee = role == 2,
			Job = player.ClassJob.RowId,
			Sign = Array.IndexOf(_signs, (long)player.EntityId),
			Position = IsBot(player) || TeamRoles.Of(TeamRoles.KeyOf(player)) is not { } listed ? null : SeatOf(listed, player.ClassJob.RowId, picks),
			Stacks = stacks,
			Twice = twice,
		};
		World.Party.Add(one);
		if (you)
			World.You = one;

		AddTethers(player, null, Player.Object);
	}

	// The tethers of an enemy or a player. The game keeps them at either end, and an enemy only has room for a few: what a player has to an enemy counts the same as from there. Place: where they
	// count from, or null for a player's, which count from the other end.
	private static void AddTethers(ICharacter from, Vector3? place, IPlayerCharacter? me)
	{
		foreach (ref var tether in ((Character*)from.Address)->Vfx.Tethers)
		{
			if (tether.Id == 0 || me == null)
				continue;

			if (place is { } at)
				Tie(tether.Id, Flat(at), tether.TargetId);
			else if (Svc.Objects.SearchById(tether.TargetId) is not { } other)
				continue;
			else if (other is IBattleNpc)
				Tie(tether.Id, Flat(other.Position), from.GameObjectId);
			else
			{
				// Only one of the two players has it.
				World.Pairs.Add((tether.Id, from.GameObjectId, other.GameObjectId));
				if (from.GameObjectId == me.GameObjectId)
					World.Tethers.Add(Flat(other.Position));
				else if (other.GameObjectId == me.GameObjectId)
					World.Tethers.Add(Flat(from.Position));
			}
		}

		// The same tether can be there from both ends.
		void Tie(uint id, Vector2 at, ulong to)
		{
			if (World.Links.Exists(l => l.Id == id && l.To == to && Vector2.Distance(l.From, at) < 0.1f))
				return;

			World.Ties.Add(new StratTie(id, to));
			World.Links.Add((id, at, to));
			if (to == me?.GameObjectId)
				World.Tethers.Add(at);
		}
	}

	// The lines the marks go by, as the game writes them in the client's language.
	private static readonly Dictionary<string, uint> _lines = [];

	public static void Enable() => Svc.Chat.ChatMessage += OnChat;

	public static void Disable() => Svc.Chat.ChatMessage -= OnChat;

	// What a boss says goes to the chat, in AsuMech too.
	private static void OnChat(IHandleableChatMessage message)
	{
		if (!_on || message.LogKind is not (XivChatType.NPCDialogueAnnouncements or XivChatType.NPCDialogue))
			return;

		if (_lines.Count == 0)
		{
			for (var row = UcobStrats.FirstQuote; row <= UcobStrats.LastQuote; row++)
			{
				if (Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.NpcYell>().TryGetRow(row, out var line) && Plain(line.Text.ExtractText()) is { Length: > 0 } text)
					_lines[text] = row;
			}
		}

		if (_lines.TryGetValue(Plain(message.Message.TextValue), out var said))
			World.AddSaid(said);
	}

	// Without the line breaks, which differ between the chat and the list.
	private static string Plain(string text) => string.Concat(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

	// The arena changed: a mirror came up, a part lit up.
	public static void OnMapEffect(uint place, ushort from, ushort to)
	{
		if (_on)
			World.AddEffect(place, ((uint)to << 16) | from);
	}

	public static void OnVfx(IBattleChara on, string path)
	{
		if (_on)
			World.AddMark(path, on.GameObjectId, Flat(on.Position));
	}

	public static void OnActionEffect(ActionEffectSet set)
	{
		if (!_on || set.Action is not { } action || set.Source is not IBattleNpc)
			return;

		World.AddHit(action.RowId, Array.ConvertAll(set.TargetEffects, static t => (ulong)t.TargetID));
		if (set.TargetEffects.Length == 0 && set.Target is { } target)
			World.AddThrown(action.RowId, target.GameObjectId);

		World.AddHitFrom(action.RowId, Flat(set.Source.Position));
	}

	// Every map has the middle at 100, 100. So does the game, except in The Unending Coil of Bahamut, where it is 0, 0.
	private static Vector2 Shift => Svc.ClientState.TerritoryType == UcobStrats.Territory ? StratMap.Center : Vector2.Zero;

	// A place in the game on the maps of the previews and marks.
	public static Vector2 Flat(Vector3 at) => new Vector2(at.X, at.Z) + Shift;

	// A place on those maps in the game, at this height.
	public static Vector3 InGame(Vector2 at, float height = 0f)
	{
		var spot = at - Shift;
		return new(spot.X, height, spot.Y);
	}

	// The game turns the other way and starts from the south.
	public static float Bearing(float rotation) => (((180f - (rotation * 180f / MathF.PI)) % 360f) + 360f) % 360f;
}
