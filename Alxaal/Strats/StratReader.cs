// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using ECommons.Hooks.ActionEffectTypes;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Alxaal.Engine;
using EventObject = FFXIVClientStructs.FFXIV.Client.Game.Object.EventObject;

namespace Alxaal.Strats;

/// <summary>Fills a <see cref="StratWorld"/> from the game, for Alxaal's marks in a fight.</summary>
internal static unsafe class StratReader
{
	// Milliseconds between looks at everything in the arena.
	private const long Every = 50;

	// The status that changes how a boss looks; its stacks say how.
	private const uint Look = 2056;

	// Which way an hourglass turns its laser.
	private const uint Turns = 2970;

	private static readonly long[] _signs = new long[17];
	private static long _next;
	private static long _waiting;

	/// <summary>Whether a fight with marks is being read. Marks and hits are only kept then.</summary>
	private static bool _on;

	public static StratWorld World { get; } = new();

	/// <summary>Whether the world is up to date: marks are on, in a fight that has them.</summary>
	public static bool On => _on;

	public static void Stop()
	{
		if (_on)
		{
			_on = false;
			World.Forget();
		}
	}

	/// <summary>Whether this look is a new one; between them the world stays as it was.</summary>
	public static bool Read(string phase, PartyPosition position)
	{
		_on = true;
		var now = Environment.TickCount64;
		if (now < _next)
		{
			return false;
		}

		_next = now + Every;

		// An AsuMech run whose place in the fight isn't known yet: its marks and hits still count once it is.
		if (phase.Length > 0)
		{
			_waiting = 0;
		}
		else if (_waiting == 0)
		{
			_waiting = now;
		}

		World.Tick(phase, phase.Length > 0 ? FightClock.Time : (now - _waiting) / 1000f);
		World.Position = position;
		World.Practice = FightClock.InPractice;
		World.Party.Clear();
		World.Casts.Clear();
		World.Objects.Clear();
		World.Tethers.Clear();
		World.Ties.Clear();
		World.Links.Clear();
		World.Pairs.Clear();
		for (var i = 0; i < _signs.Length; i++)
		{
			_signs[i] = FightClock.Sign(i);
		}

		var me = Player.Object;
		foreach (var thing in Svc.Objects)
		{
			switch (thing)
			{
				case IPlayerCharacter player:
					AddPlayer(player, player.GameObjectId == me?.GameObjectId);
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
		{
			SeatBots();
		}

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
			{
				World.Party[i] = player with { Position = StratMap.Everyone[usual] };
			}
		}

		// Everyone else gets the next free one of the role.
		for (var i = 0; i < World.Party.Count; i++)
		{
			var player = World.Party[i];
			if (player.You || player.Position != null)
			{
				continue;
			}

			var free = Array.FindIndex(StratMap.Everyone, p => StratWorld.IsRole(p, player) && World.Who(p) == null);
			if (free >= 0)
			{
				World.Party[i] = player with { Position = StratMap.Everyone[free] };
			}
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
			World.Casts.Add(new StratCast(npc.CastActionId, npc.BaseId, Flat(npc.Position), Bearing(((Character*)npc.Address)->CastRotation), npc.TotalCastTime - npc.CurrentCastTime));
		}

		AddTethers(npc, npc.Position, me);
	}

	private static bool IsShown(IBattleNpc npc)
	{
		var model = ((Character*)npc.Address)->GameObject.DrawObject;
		return model != null && model->IsVisible;
	}

	/// <summary>How an enemy looks: the number of the status that changes it. 0: as usual.</summary>
	public static uint LookOf(IBattleNpc npc)
	{
		foreach (var status in npc.StatusList)
		{
			if (status.StatusId is Look or Turns)
			{
				return status.Param;
			}
		}

		return 0;
	}

	private static void AddPlayer(IPlayerCharacter player, bool you)
	{
		var statuses = new Dictionary<uint, float>();
		var stacks = new Dictionary<uint, int>();
		var twice = new HashSet<uint>();
		foreach (var status in player.StatusList)
		{
			if (status.StatusId != 0)
			{
				if (statuses.ContainsKey(status.StatusId))
				{
					twice.Add(status.StatusId);
				}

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
			Position = IsBot(player) ? null : TeamRoles.Of(TeamRoles.KeyOf(player)),
			Stacks = stacks,
			Twice = twice,
		};
		World.Party.Add(one);
		if (you)
		{
			World.You = one;
		}

		AddTethers(player, null, Player.Object);
	}

	// The tethers of an enemy or a player. The game keeps them at either end, and an enemy only has room for a few: what a player has to an
	// enemy counts the same as from there. Place: where they count from, or null for a player's, which count from the other end.
	private static void AddTethers(ICharacter from, Vector3? place, IPlayerCharacter? me)
	{
		foreach (ref var tether in ((Character*)from.Address)->Vfx.Tethers)
		{
			if (tether.Id == 0 || me == null)
			{
				continue;
			}

			if (place is { } at)
			{
				Tie(tether.Id, Flat(at), tether.TargetId);
			}
			else if (Svc.Objects.SearchById(tether.TargetId) is not { } other)
			{
				continue;
			}
			else if (other is IBattleNpc)
			{
				Tie(tether.Id, Flat(other.Position), from.GameObjectId);
			}
			else
			{
				// Only one of the two players has it.
				World.Pairs.Add((tether.Id, from.GameObjectId, other.GameObjectId));
				if (from.GameObjectId == me.GameObjectId)
				{
					World.Tethers.Add(Flat(other.Position));
				}
				else if (other.GameObjectId == me.GameObjectId)
				{
					World.Tethers.Add(Flat(from.Position));
				}
			}
		}

		// The same tether can be there from both ends.
		void Tie(uint id, Vector2 at, ulong to)
		{
			if (World.Links.Exists(l => l.Id == id && l.To == to && Vector2.Distance(l.From, at) < 0.1f))
			{
				return;
			}

			World.Ties.Add(new StratTie(id, to));
			World.Links.Add((id, at, to));
			if (to == me?.GameObjectId)
			{
				World.Tethers.Add(at);
			}
		}
	}

	/// <summary>The arena changed: a mirror came up, a part lit up.</summary>
	public static void OnMapEffect(uint place, ushort from, ushort to)
	{
		if (_on)
		{
			World.AddEffect(place, ((uint)to << 16) | from);
		}
	}

	public static void OnVfx(IBattleChara on, string path)
	{
		if (_on)
		{
			World.AddMark(path, on.GameObjectId, Flat(on.Position));
		}
	}

	public static void OnActionEffect(ActionEffectSet set)
	{
		if (!_on || set.Action is not { } action || set.Source is not IBattleNpc)
		{
			return;
		}

		World.AddHit(action.RowId, Array.ConvertAll(set.TargetEffects, static t => (ulong)t.TargetID));
		World.AddHitFrom(action.RowId, Flat(set.Source.Position));
	}

	private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

	// The game turns the other way and starts from the south.
	public static float Bearing(float rotation) => (((180f - (rotation * 180f / MathF.PI)) % 360f) + 360f) % 360f;
}
