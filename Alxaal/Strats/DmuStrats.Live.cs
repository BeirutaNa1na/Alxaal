// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's own marks in the fight, for the steps of the scenes with the same mechanic and key. The times are the timeline's phase clock, the spots the scenes' own; what the game picks is read from its
// real casts, tethers, marks and debuffs.
internal static partial class DmuStrats
{
	private const uint KefkaP1 = 0x4C30;
	private const uint ChaosP3 = 0x4C34;
	private const uint ExdeathP3 = 0x4C35;
	private const uint KefkaP5 = 0x4C37;
	private const uint FireCrystal = 2015290;
	private const uint WaterCrystal = 2015291;
	private const uint WindCrystal = 2015292;

	// Parts of the statue that light up: the west and the east hand, the head to look away from and the one to look at.
	private const uint WestHand = 2015164;
	private const uint EastHand = 2015165;
	private const uint AwayHead = 2015166;
	private const uint LookHead = 2015167;

	// An arrow of Tele-trouncing after it dropped.
	private const uint ArrowOnFloor = 2015267;
	private const uint GravityPuddle = 2015266;

	// How far to stay from the middle of a gravity puddle, and how far a rock may land from it. They count from 5 and 10.
	private const float PuddleReach = 5.7f;
	private const float RockReach = 10.8f;

	// How far to be from an arrow on the floor before standing still again.
	private const float ArrowReach = 3f;

	// Where the statue's tethers start.
	private static readonly Vector2 KnockbackTether = new(100f, 56f);
	private static readonly Vector2 SpreadTether = new(126f, 41.5f);
	private static readonly Vector2 PuddleTether = new(102.5f, 27f);
	private const uint GravenImage = 0x4C31;

	// Given by Wave Cannon, and by the first Holy of Maddening Orchestra.
	private const uint JustHit = 2941;

	// The marks over Kefka and the players while he casts Mystery Magic.
	private const string FireLie = "m0462trg_c01";
	private const string FireTrue = "m0462trg_c02";
	private const string ShownSpread = "m0462trg_a0";
	private const string ShownStack = "m0462trg_b0";

	// Several places, to remember them as one.
	private readonly record struct Spots(List<Vector2> All);

	// --- Reading the fight

	private static readonly uint[] RealIce = [47768, 47774];
	private static readonly uint[] RealLightning = [47775, 47777];

	// Whether the ice that really comes hits northeast and southwest, or the other two quarters. Null: no ice yet.
	private static bool? IceNorthEast(StratWorld w) => w.Cast(RealIce) is { } ice ? MathF.Abs(MathF.IEEERemainder(ice.Bearing - 45f, 180f)) < 30f : null;

	// Whether the fire is stacks: as shown over the players, or the other when Kefka lies about it.
	private static bool? FireStacks(StratWorld w)
	{
		const float Recent = 8f;
		var (stack, spread) = (w.Marked(ShownStack, Recent), w.Marked(ShownSpread, Recent));
		var (lie, truth) = (w.Marked(FireLie, Recent), w.Marked(FireTrue, Recent));
		return stack == spread || lie == truth ? null : stack != lie;
	}

	// The closest spot without the ice and lightning that really come. Null: they aren't cast yet. also: What else the spot has to be safe from.
	private static Vector2? MagicDodge(StratWorld w, Vector2 from, Predicate<Vector2>? also = null)
	{
		// Both are cast at once, but not in the same frame.
		var casts = w.Casts.FindAll(static c => (RealIce.Contains(c.Action) || RealLightning.Contains(c.Action)) && c.Left < 4.5f);
		return casts.Count == 0 ? null : StratMap.Nearest(from, at => casts.TrueForAll(c => MissesMagic(c, at, 1f)) && also?.Invoke(at) != false);
	}

	private static bool MissesMagic(StratCast cast, Vector2 at, float margin)
	{
		var way = At(cast.Bearing, 1f) - Center;
		var off = at - cast.At;
		var (along, across) = (Vector2.Dot(off, way), MathF.Abs((off.X * way.Y) - (off.Y * way.X)));
		return RealIce.Contains(cast.Action)

			// A quarter to the front: as far to the side as ahead is its edge.
			? across - along > margin * 1.42f
			: across > 5f + margin;
	}

	private static float Diagonal(float bearing) => (MathF.Floor(bearing / 90f) * 90f) + 45f;

	// The way to a crystal of P3's elements, kept for later: it can be gone after its element.
	private static float? CrystalWay(StratWorld w, uint crystal) => w.Keep($"crystal {crystal}", w =>
		w.Object(crystal)?.At is { } at && Vector2.Distance(at, Center) > 4f ? Diagonal(Bearing(Center, at)) : (float?)null);

	// The way to P3's wind crystal, where Exdeath stands for Vacuum Wave.
	private static float? WindWay(StratWorld w)
	{
		var at = w.Object(WindCrystal)?.At ?? w.Cast(47891)?.At;
		return at is { } crystal && Vector2.Distance(crystal, Center) > 4f ? Diagonal(Bearing(Center, crystal)) : null;
	}

	// The steps Alxaal marks in the fight, in the order they're asked: the first one with a spot is shown.
	public static List<StratLive> Live(DmuStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;

		// Drawn next to Splatoon's spots too: its circles near a spot, or its setting for one, hid marks that were needed (P1's middle and arrows, 2026-12-31).
		List<StratLive> all = [.. LiveP1(na), .. LiveP2(picks), .. LiveP3(na, picks), .. LiveP4(), .. LiveP5(na)];
		return all.ConvertAll(static live => live.Shown());
	}

	// --- P1

	private static List<StratLive> LiveP1(bool na)
	{
		const string Phase = "P1";
		const string Busters = "P1 Tankbusters";
		const string One = "P1 Graven Image 1";
		const string Two = "P1 Graven Image 2";
		const string Arrow = "P1 Tele-trouncing";
		const string Three = "P1 Graven Image 3";

		// Splatoon's script for the lanes of the first Graven Image. In an AsuMech run that begins later it takes the third for it.
		const string FirstLanes = SplaSim + "P1_Wave_Cannon_Tower_Priority";

		static StratCue? Buster(StratWorld w, Func<PartyPosition, bool, Vector2> spot)
		{
			var holds = Holds(w);
			return BusterWords(holds) is { } words ? new(spot(w.Position, holds), words) : null;
		}

		static bool Holds(StratWorld w) => StratRoles.IsTank(w.Position) && w.Holds(KefkaP1);

		// Behind Kefka for everyone else: no mark, only for walking there by itself.
		static Vector2? Behind(StratWorld w) => Holds(w) ? null : BusterSpot(w.Position, false);

		// Who had it as the step began: a second after it goes off two others get the next one.
		static bool Trap(StratWorld w, string name) => w.Keep(name, static w => (bool?)w.Has(TrapStatus)) == true;

		static StratCue? Trapped(StratWorld w, string name, Func<PartyPosition, bool, Vector2> spot)
		{
			var trap = Trap(w, name);
			return new(spot(w.Position, trap), TrapWords(trap)) { Throw = trap ? null : Thrower(w, name, spot(w.Position, true)) };
		}

		// Away from where the closest one with the trap really stands; usual: where they should, until someone has it. Nothing once it has gone off, as the next ones get theirs a second later.
		static Func<Vector2, Vector2>? Thrower(StratWorld w, string name, Vector2 usual)
		{
			var (seen, gone) = ($"{name} seen", $"{name} gone");
			Vector2? holder = null;
			foreach (var p in w.Party)
			{
				if (p is { You: false, Dead: false } && p.Statuses.ContainsKey(TrapStatus)
					&& (holder is not { } other || Vector2.Distance(p.At, w.You.At) < Vector2.Distance(other, w.You.At)))
					holder = p.At;
			}

			if (holder == null && w.Recall<bool>(seen))
				w.Remember(gone, true);
			else if (holder != null)
				w.Remember(seen, true);

			return w.Recall<bool>(gone) ? null : PushFrom(holder ?? usual, TrapPush);
		}

		// The others of your role group, or of the other one.
		static List<Vector2> Others(StratWorld w, bool yours) =>
			w.Party.FindAll(p => !p.You && !p.Dead && p.Position is { } at && (IsSupport(at) == IsSupport(w.Position)) == yours).ConvertAll(static p => p.At);

		// AsuMech sends the statue's tethers before the statue is there, so the game drops them. Its party still goes by them: those with one go north at once.
		static bool? PracticeKnocked(StratWorld w)
		{
			var (yours, theirs) = (Others(w, true), Others(w, false));
			if (yours.Count < 2 || theirs.Count < 2)
				return null;

			static float MeanY(List<Vector2> spots)
			{
				var sum = 0f;
				foreach (var at in spots)
					sum += at.Y;

				return sum / spots.Count;
			}

			var (you, they) = (MeanY(yours), MeanY(theirs));
			return you < 95f && they > you + 4f ? true : they < 95f && you > they + 4f ? false : null;
		}

		// The same for the second statue: those with its rocks spread, the others stay in the middle.
		static bool? PracticeSpreads(StratWorld w)
		{
			// Too few to tell: neither spread nor in the middle.
			static float Widest(List<Vector2> spots)
			{
				var widest = spots.Count < 2 ? 3.5f : 0f;
				foreach (var at in spots)
					widest = MathF.Max(widest, MathF.Abs(at.X - Center.X));

				return widest;
			}

			var (yours, theirs) = (Widest(Others(w, true)), Widest(Others(w, false)));
			return yours > 4f && theirs < 3f ? true : theirs > 4f && yours < 3f ? false : null;
		}

		static bool? Knocked(StratWorld w) => w.Keep<bool>("one tether",
			static w => w.TetheredTo(KnockbackTether) ? true
				: w.Practice ? PracticeKnocked(w) : w.Clock > 31f ? false : null);

		// Where the party waits with nothing to do, so in about 150 recorded pulls. Not for who holds Kefka.
		static StratCue? OwnSide(StratWorld w) => Holds(w) ? null : new(new(IsSupport(w.Position) ? 95f : 105f, 101f), "Wait on your side");

		static StratCue? BehindKefka(StratWorld w) => Behind(w) is { } at ? new(at, "Wait behind Kefka") { Free = true } : null;

		static StratLive Idle(float from, float to, Func<StratWorld, StratCue?> cue) => new(Busters, "Wait", Phase, from, to, cue);

		// The first cue on the way: north until the ice shows which side is safe.
		StratCue? Knockback(StratWorld w)
		{
			var knocked = Knocked(w) == true;
			if (w.Keep("one ice", IceNorthEast) is not { } northEast)
				return knocked ? new(new(IsSupport(w.Position) ? 96f : 104f, 87f), "Knockback: wait north") { Throw = PushFrom(Statue, StatuePush) } : OwnSide(w);

			var stacks = w.Keep("one fire", FireStacks);
			var land = FireSpot(w.Position, stacks ?? true, northEast, na && w.Practice);
			return knocked ? new(PushStart(land), "Knockback from here") { Throw = PushFrom(Statue, StatuePush) } : new(land, stacks switch { true => "Stack", false => "Spread", _ => "Safe side" });
		}

		StratCue? Fire(StratWorld w) => w.Keep("one ice", IceNorthEast) is { } northEast && w.Keep("one fire", FireStacks) is { } stacks
			? new(FireSpot(w.Position, stacks, northEast, na && w.Practice), stacks ? "Stack" : "Spread")
			: null;

		// The tethers are dropped in practice, but what they come from is there: one for each player, the supports' first, at the statue of their tether. The second ones come at 97.4, after the first
		// in the list, which stay.
		static bool? PracticeRocks(StratWorld w, bool second)
		{
			if (w.Clock < (second ? 98.5f : 81.5f))
				return null;

			var statues = w.Objects.FindAll(static o => o.Id == GravenImage
				&& (Vector2.Distance(o.At, SpreadTether) < 1f || Vector2.Distance(o.At, PuddleTether) < 1f));
			if (w.Keep<int>("two statues", w => w.Clock < 97f && statues.Count > 0 ? statues.Count : null) is not { } before)
				return null;

			var first = second ? before : 0;
			return first < statues.Count ? Vector2.Distance(statues[first].At, SpreadTether) < 1f == IsSupport(w.Position) : null;
		}

		// Late: the party is on its way to the rocks' spots, which tells it in practice.
		static bool? Spreads(StratWorld w, bool second, bool late) => w.Keep<bool>(second ? "two spread again" : "two spread",
			w => w.TetheredTo(SpreadTether) ? true : w.Tethers.Count > 0 ? false
				: w.Practice ? PracticeRocks(w, second) ?? (late ? PracticeSpreads(w) : null) : null);

		Vector2 GravitasAt(StratWorld w, bool second)
		{
			var at = GravitasSpot(na, second, second ? null : w.Keep("two ice", IceNorthEast));

			// AsuMech's tank keeps Kefka 4.5 yalms from a puddle dropped at 90, and its rocks set that off.
			return w.Practice && !na && !second ? at with { Y = 88f } : at;
		}

		StratCue? Gravitas(StratWorld w, bool second)
		{
			_ = Spreads(w, second, false);
			var cue = new StratCue(GravitasAt(w, second), second ? "Stack south" : "Stack north");
			return second ? OffPuddles(w, cue, true, PuddleReach) : cue;
		}

		// Until 117.9 a puddle blows up the raid when anyone is in it 2.65s after it dropped, or when a rock lands within 10 yalms (48 wipes, 57 kills; AsuMech has neither rule). So: out at once, around
		// them, and the spot itself clear of where they really lie. A new one only shows after 0.8s: until then it is where the party stacked.
		StratCue OffPuddles(StratWorld w, StratCue cue, bool second, float away)
		{
			var puddles = w.Objects.FindAll(static o => o.Id == GravityPuddle).ConvertAll(static o => o.At);
			if (w.Clock < 89f && puddles.Count == 0)
				puddles.Add(GravitasAt(w, false));

			if (second && w.Clock is > 105.4f and < 107.5f && !puddles.Exists(static p => p.Y > 100f))
				puddles.Add(GravitasAt(w, true));

			var at = cue.At;
			for (var i = 0; i < 4; i++)
			{
				foreach (var puddle in puddles)
				{
					var off = at - puddle;
					if (off.Length() < away && off.Length() > 0.1f)
						at = puddle + (Vector2.Normalize(off) * away);
				}
			}

			return cue with { At = at, Pools = puddles.ConvertAll(static p => (p, PuddleReach)) };
		}

		StratCue? Vitrophyre(StratWorld w, bool second)
		{
			if (Spreads(w, second, true) is not { } spreads)
			{
				if (w.Practice)
					return null;

				spreads = false;
			}

			return OffPuddles(w, new(VitrophyreSpot(w.Position, second, spreads), spreads ? "Spread" : "Wait in the middle"), second, spreads ? RockReach : PuddleReach);
		}

		// Which half the statue's hands hit; the trap after it goes on the other half too.
		static bool? EastHit(StratWorld w, bool second) =>
			w.Keep<bool>(second ? "two hand again" : "two hand", static w => w.IsLit(EastHand) ? true : w.IsLit(WestHand) ? false : null);

		StratCue? Cleave(StratWorld w, bool second) => EastHit(w, second) is { } east
			? OffPuddles(w, new(second ? SecondCleaveSpot(na, w.Position, east) : CleaveSpot(east, StratRoles.IsTank(w.Position) && w.Holds(KefkaP1)), "Safe half"), second, PuddleReach)
			: null;

		// The lightning takes every other one of four lanes: which way they go, and which two of them.
		static (bool Northwest, bool Other)? WakeLanes(StratWorld w)
		{
			if (w.Cast(RealLightning) is not { } bolt)
				return null;

			var northwest = MathF.Abs(MathF.IEEERemainder(bolt.Bearing - 135f, 180f)) < 30f;
			var off = bolt.At - Center;
			var lane = northwest ? off.X - off.Y : -off.X - off.Y;
			return (northwest, MathF.Abs(lane - 7f) > 4f && MathF.Abs(lane + 21.2f) > 4f);
		}

		// Which role group the arrows carry; the other one sleeps.
		static bool? SupportsConfused(StratWorld w) => w.Keep("three confused", static w =>
			w.Party.Find(static p => p.Statuses.ContainsKey(ConfusedStatus)) is { } one ? one.Tank || one.Healer : (bool?)null);

		static StratCue? Box(StratWorld w)
		{
			_ = SupportsConfused(w);

			// No mark any more once the statue has hit.
			return w.Clock < 174.2f ? new(BoxSpot(w.Position), "Your place") { Avoid = Dropped(w) } : null;
		}

		StratCue? Wake(StratWorld w)
		{
			if (w.Keep("three lanes", WakeLanes) is not { } lanes || w.Keep("three fire", FireStacks) is not { } stacks)
				return null;

			var at = w.Practice && stacks ? PracticeWakeStack(na, w.Position, lanes.Northwest, lanes.Other)
				: !stacks && (w.Practice || !na)
					? w.Keep("three spread", w => (Vector2?)WakeSpread(na, w.Position, lanes.Northwest, lanes.Other, SupportsConfused(w))) ?? Center
				: WakeSpot(w.Position, stacks, lanes.Northwest, lanes.Other);
			var away = w.Keep<bool>("three eye", static w => w.IsLit(AwayHead) ? true : w.IsLit(LookHead) ? false : null);
			var words = stacks ? "Stack" : "Spread";
			return away switch
			{
				true => new(at, $"{words}, look away") { Look = (Bearing(at, PurpleHead) + 180f) % 360f, Within = StratCue.AwayWithin },
				false => new(at, $"{words}, look at the statue") { Look = Bearing(at, YellowHead), Within = StratCue.AtWithin },
				_ => new(at, words),
			};
		}

		// Your two arrows, in the order they drop.
		static (int First, int Second)? Arrows(StratWorld w)
		{
			List<(int Arrow, float Left)> yours = [];
			for (var i = 0; i < 4; i++)
			{
				foreach (var id in (uint[])[SideArrows[i], CornerArrows[i]])
				{
					if (w.You.Statuses.TryGetValue(id, out var left))
					{
						yours.Add((i, left));
						if (w.You.Twice.Contains(id))
							return (i, i);
					}
				}
			}

			return yours.Count != 2 ? null
				: yours[0].Left < yours[1].Left ? (yours[0].Arrow, yours[1].Arrow) : (yours[1].Arrow, yours[0].Arrow);
		}

		static StratCue? DropArrow(StratWorld w, bool second)
		{
			if (w.Keep("arrows", Arrows) is not { } pair)
				return null;

			var left = 0;
			foreach (var id in (uint[])[.. SideArrows, .. CornerArrows])
				left += !w.You.Statuses.ContainsKey(id) ? 0 : w.You.Twice.Contains(id) ? 2 : 1;

			return left != (second ? 1 : 2) ? null : new(ArrowSpot(pair, second), ArrowWords(pair, second)) { Avoid = Dropped(w), Pools = second ? OwnArrows(w, false) : null };
		}

		// Where your own arrows dropped: no stop for a cast on them, also before the game shows them there.
		static List<(Vector2 At, float Radius)>? OwnArrows(StratWorld w, bool both) => w.Keep("arrows", Arrows) is not { } pair ? null
			: both ? [(ArrowSpot(pair, false), ArrowReach), (ArrowSpot(pair, true), ArrowReach)] : [(ArrowSpot(pair, false), ArrowReach)];

		// The arrows on the floor: only the confused ones may touch them.
		static List<Vector2> Dropped(StratWorld w) => w.Objects.FindAll(static o => o.Id == ArrowOnFloor).ConvertAll(static o => o.At);

		// Where each of those Wave Cannon hits stood: a tower comes up there.
		static Vector2? CannonAt(StratWorld w, PartyPosition p) => w.Keep($"cannon {p}", w =>
			w.Clock > 42f && w.Party.Find(one => one.Position == p) is { } one && one.Statuses.ContainsKey(JustHit) ? one.At : (Vector2?)null);

		static bool CannonHit(StratWorld w) => w.Keep<bool>("cannon", static w => w.Clock > 42f && w.Has(JustHit) ? true : w.Clock > 43.6f ? false : null) == true;

		// All four, kept for the moment between the end of their casts and the hit.
		static List<Vector2>? Towers(StratWorld w) => w.Keep("towers", static w =>
		{
			var at = w.Casts.FindAll(static c => c.Action == 47786).ConvertAll(static c => c.At);
			return at.Count >= 4 || (at.Count > 0 && w.Clock > 43.4f) ? new Spots(at) : (Spots?)null;
		})?.All;

		static StratCue? Cannon(StratWorld w)
		{
			_ = CannonHit(w);
			foreach (var p in CannonOrder)
				_ = CannonAt(w, p);

			return new(CannonLane(w.Position), "Wave Cannon: your lane") { Always = true };
		}

		// As Splatoon's script shares them out: within the supports and within the DPS, both from west to east.
		static Vector2? YourTower(StratWorld w, List<Vector2> towers)
		{
			var group = Array.FindAll(CannonOrder, p => IsSupport(p) == IsSupport(w.Position));
			if (Array.Exists(group, p => !w.Party.Exists(one => one.Position == p)))
				return null;

			var hit = Array.FindAll(group, p => CannonAt(w, p) != null);
			var place = Array.IndexOf(Array.FindAll(group, p => !hit.Contains(p)), w.Position);
			if (place < 0 || place >= hit.Length || CannonAt(w, hit[place]) is not { } at)
				return null;

			var tower = towers[0];
			foreach (var other in towers)
			{
				if (Vector2.Distance(other, at) < Vector2.Distance(tower, at))
					tower = other;
			}

			return Vector2.Distance(tower, at) < TowerRadius ? tower : null;
		}

		static StratCue? Tower(StratWorld w)
		{
			if (Towers(w) is not { } towers)
				return null;

			if (CannonHit(w))
				return new(w.Keep("cannon wait", w => (Vector2?)CannonWait(w.Position, w.You.At, towers)) ?? w.You.At, "Cannon hit you: no tower");

			if (w.Keep("your tower", w => YourTower(w, towers)) is not { } own)
				return null;

			var spot = TowerSpot(own, towers);
			var moved = spot != own;
			return new(spot, moved ? "Your tower, not in both" : "Your tower") { Always = moved };
		}

		// Hit by the cannon: every tower. Else where two of them overlap.
		static List<Vector2[]> TowerDanger(StratWorld w)
		{
			if (Towers(w) is not { } towers)
				return [];

			if (CannonHit(w))
				return towers.ConvertAll(static t => Disc(t, TowerRadius));

			List<Vector2[]> both = [];
			for (var i = 0; i < towers.Count; i++)
			{
				for (var j = i + 1; j < towers.Count; j++)
				{
					if (Overlap(towers[i], towers[j], TowerRadius) is { } area)
						both.Add(area);
				}
			}

			return both;
		}

		return
		[
			new(Busters, "Ruin", Phase, 8f, 19.4f, static w => Buster(w, BusterSpot)) { Walk = Behind },
			Idle(19.4f, 28.6f, OwnSide),

			// The statue pushes at 34.9.
			new(One, "Knockback", Phase, 28.6f, 35.1f, Knockback) { By = 34.7f },

			// The ice hits at 37.2 and the fire counts at 38.05. A mark shows up to half a second before the hit it waits for: nobody reacts faster than that.
			new(One, "Fire", Phase, 35.1f, 37.8f, Fire) { By = 37.1f },
			new(One, "Cannon", Phase, 37.8f, 43f, Cannon),
			// They go off at 46.0 at the latest.
			new(One, "Towers", Phase, 43f, 46.1f, Tower) { Danger = TowerDanger },

			// The trap throws you at 50.2, the magic hits at 53.2. The safe spot right at Kefka is always in reach, if it shows before the throw.
			new(One, "Trap", Phase, 46.1f, 49.8f, static w => Trapped(w, "one trap", FirstTrapSpot)),
			new(One, "Dodge", Phase, 49.8f, 53.4f, static w => Kept(w, "one dodge", Center)),
			Idle(53.4f, 62f, BehindKefka),
			new(Busters, "Hyperdrive", Phase, 62f, 66.4f, static w => Buster(w, BusterSpot)) { Walk = Behind },

			Idle(66.4f, 75.7f, BehindKefka),

			// The puddles drop at 87.4 and 105.9, the spreads hit at 91.4 and 109.9, the half room at 101.3 and 114.4. Puddles nobody soaked blow up from 121.5.
			new(Two, "Gravitas", Phase, 75.7f, 86.9f, w => Gravitas(w, false)) { By = 87.2f },
			new(Two, "Vitrophyre", Phase, 86.9f, 91.7f, w => Vitrophyre(w, false)) { By = 91.4f },
			new(Two, "Cleave", Phase, 94f, 101.5f, w => Cleave(w, false)) { By = 101.1f },
			new(Two, "Ruin", Phase, 91.7f, 101f, w => Buster(w, static (_, holds) => SecondRuinSpot(holds)) is { } cue ? OffPuddles(w, cue, false, PuddleReach) : null) { Walk = static w => Holds(w) ? null : SecondRuinSpot(false) },
			new(Two, "Gravitas", Phase, 101.5f, 105.4f, w => Gravitas(w, true)) { By = 105.7f },
			new(Two, "Vitrophyre", Phase, 105.4f, 110f, w => Vitrophyre(w, true)) { By = 109.9f },
			new(Two, "Cleave", Phase, 110f, 116.2f, w => Cleave(w, true)) { By = 114.2f },
			new(Two, "Trap", Phase, 116.2f, 119f, w => Trapped(w, "two trap", (p, trap) => SecondTrapSpot(na, p, EastHit(w, true) == true, trap)) is { } cue ? OffPuddles(w, cue, true, PuddleReach) : null) { By = 117.9f },
			new(Two, "Soak", Phase, 119f, 124.6f, w => new(SoakSpot(na, w.Position, Trap(w, "two trap")), "Soak the puddles")) { By = 121.4f },
			Idle(124.6f, 131.5f, BehindKefka),
			new(Busters, "Hyperdrive", Phase, 131.5f, 136.2f, static w => Buster(w, BusterSpot)) { Walk = Behind },

			// The debuffs come at 152.3, the arrows drop at 159.4 and 162.4.

			new(Arrow, "First arrow", Phase, 151.5f, 162f, static w => DropArrow(w, false)) { WrongInPractice = FirstLanes },
			new(Arrow, "Second arrow", Phase, 155f, 164f, static w => DropArrow(w, true)) { WrongInPractice = FirstLanes, By = 162.1f },
			Idle(136.2f, 153.5f, BehindKefka),

			// From the moment the second arrow is off to the trap, which goes off at 167.8.
			new(Arrow, "Trap", Phase, 162.5f, 168f, static w => Trapped(w, "arrow trap", ArrowTrapSpot) is { } cue ? cue with { Avoid = Dropped(w), Pools = OwnArrows(w, true) } : null) { WrongInPractice = FirstLanes, By = 167.5f },

			new(Three, "Box", Phase, 168f, 181.2f, Box) { WrongInPractice = FirstLanes },
			// Healing spot: healers reach all 8 from here, then go to their place (user, 2026-12-31; 60 kills).
			HealFirst(Three, Phase, 181.2f, 182.6f, Wake) with { By = 182.4f },
			new(Three, "End", Phase, 181.2f, 188.3f, Wake) { By = 186f, WrongInPractice = FirstLanes, Script = Scripts + "P1_Graven3_FinalSpread", Far = 5f },
		];
	}

	// Where a party heal reaches everyone before the party spreads: the place nearest to your next spot that does, on the line to the middle. None when that spot reaches them itself.
	private const float HealReach = 18.5f; // of 20y: people move

	private static StratLive HealFirst(string name, string phase, float from, float to, Func<StratWorld, StratCue?> next) => new(name, "Heal", phase, from, to, w =>
	{
		if (!StratRoles.IsHealer(w.Position) || next(w) is not { } goal || Reaches(w, goal.At))
			return null;

		var steps = MathF.Ceiling(Vector2.Distance(goal.At, Center));
		for (var i = 1; i <= steps; i++)
		{
			var at = Vector2.Lerp(goal.At, Center, i / steps);
			if (Reaches(w, at))
				return new(at, "Heal, then go to your spot") { Avoid = goal.Avoid, Pools = goal.Pools };
		}

		return null;
	});

	private static bool Reaches(StratWorld w, Vector2 at) => w.Party.TrueForAll(p => p.You || p.Dead || Vector2.Distance(p.At, at) <= HealReach);

	// The safe spot for ice and lightning, chosen once.
	private static StratCue? Kept(StratWorld w, string name, Vector2 from) =>
		w.Keep(name, w => MagicDodge(w, from)) is { } at ? new(at, "Safe spot") : null;

	// --- P2

	// Over the heads during Forsaken.
	private const string StackSign = "m0462trg_c07c";
	private const string SpreadSign = "m0462trg_c08c";
	private const string ConeSign = "m0462trg_c09c";

	// The four who take the towers, and what they have.
	private readonly record struct TowerDebuffs(Dictionary<PartyPosition, string> All);

	private readonly record struct TowerGroup(PartyPosition[] All);

	private readonly record struct Trines(List<Trine> All);

	// When the towers go off, from the first to the eighth.
	private static readonly float[] TowerHits = [51f, 61f, 72.1f, 82.1f, 93.1f, 103.1f, 114.2f, 124.2f];

	// Kefka and his clones turn to their baits 5.5s after the second towers of a pair (66.6, 87.6, 108.6 and 129.7 in 5 recordings). In place shortly before.
	private const float CloneBait = 5.2f;

	// The ways of a set's two towers, in eighths from north, the left one first. Null: not there yet.
	private static (int Left, int Right)? TowerWays(StratWorld w, int set)
	{
		var towers = w.Appeared(1, 8, 38f);
		if (towers.Count < set * 2)
			return null;

		var (one, other) = ((int)towers[(set * 2) - 2] - 1, (int)towers[(set * 2) - 1] - 1);
		return (other + 2) % 8 == one ? (one, other) : (other, one);
	}

	// Who takes a set's towers: 1 to 3 and 8 the two who get the stacks first and their partners, 4 to 7 the others.
	private static PartyPosition[]? TowerTakers(StratWorld w, int set)
	{
		var first = w.Keep<TowerGroup>("tower group", static w =>
		{
			var stacks = w.Clock < TowerHits[0] && w.KnowsAll ? w.MarkedOnes(StackSign, 36f) : [];
			return stacks.Count != 2 ? null : new TowerGroup(Array.FindAll(Everyone, p => stacks.Exists(s => w.PositionOf(s) == p || w.PositionOf(s) == Partner(p))));
		});
		return first is not { All: { Length: 4 } group } ? null : set is >= 4 and <= 7 ? Array.FindAll(Everyone, p => !group.Contains(p)) : group;
	}

	// The marks for a set come right after the last towers of the same four.
	private static Dictionary<PartyPosition, string>? DebuffsFor(StratWorld w, int set) => w.Keep<TowerDebuffs>($"tower debuffs {set}", w =>
	{
		const float Late = 3f;
		if (TowerTakers(w, set) is not { } takers)
			return null;

		var last = set switch { 1 or 4 => 0f, 8 => TowerHits[2], _ => TowerHits[set - 2] };
		var debuffs = new Dictionary<PartyPosition, string>();
		foreach (var p in takers)
		{
			// Someone who died gets none.
			var sign = w.Who(p) is { } player ? w.LastMark(player, last, StackSign, SpreadSign, ConeSign) : null;
			if (sign == null && w.Clock < last + Late)
				return null;

			debuffs[p] = sign switch { StackSign => Stack, SpreadSign => Spread, ConeSign => Cone, _ => string.Empty };
		}

		return new TowerDebuffs(debuffs);
	})?.All;

	// A melee's spread in the tower, in reach of Kefka (9.25y from the middle; kills stand at 9.2 to 9.5). The cone goes to whoever is closest to the one who has it: shortly before the hit you only stay
	// in while the one who baits it really is closer than you, and else take the usual spot further out.
	private static Vector2 CloseSpread(StratWorld w, int set, Vector2 usual, int tower, StratPlayer? cone)
	{
		const float Decide = 2.5f;
		var way = (tower * 45f) + 180f;
		var close = Turn(new(Turn(usual, -way).X > Center.X ? 103.4f : 96.6f, 108.6f), way);
		if (w.Clock < TowerHits[set - 1] - Decide)
			return close;

		var name = $"close spread {set}";
		var spare = w.Recall<bool?>(name) == false ? 0.5f : 0.2f;
		var baiter = float.MaxValue;
		var free = true;
		foreach (var p in w.Party)
		{
			if (p.You || p.Dead)
				continue;

			free &= Vector2.Distance(p.At, close) > 5f + spare;
			if (cone != null && p.Id != cone.Id)
				baiter = MathF.Min(baiter, Vector2.Distance(p.At, cone.At));
		}

		var stays = free && (cone == null || Vector2.Distance(close, cone.At) > baiter + spare);
		w.Remember(name, stays);
		return stays ? close : usual;
	}

	private static StratCue? Tower(StratWorld w, DmuStratPicks picks, int set)
	{
		var (na, odd, me) = (picks.Region == StratRegion.NA, set % 2 == 1, w.Position);
		if (TowerWays(w, set) is not { } ways || TowerTakers(w, set) is not { } takers)
			return null;

		if (!takers.Contains(me))
		{
			var side = IsSupport(me);
			return new(TowerSpot(na, odd, me, null, side, side ? ways.Left : ways.Right), TowerWords(odd, me, null, side));
		}

		// With south adjust it goes by where the four stood in their last towers.
		var lastLeft = new Dictionary<PartyPosition, bool>();
		var lastSpot = new Dictionary<PartyPosition, Vector2>();
		for (var i = set is >= 4 and <= 7 ? 4 : 1; i <= set; i = i == 3 ? 8 : i + 1)
		{
			if (DebuffsFor(w, i) is not { } debuffs || TowerWays(w, i) is not { } then)
			{
				if (i == set)
					return null;

				continue;
			}

			var lefts = new Dictionary<PartyPosition, bool>();
			foreach (var (p, debuff) in debuffs)
				lefts[p] = TowerLeft(picks, p, debuff, i, debuffs, lastLeft, lastSpot);

			foreach (var (p, left) in lefts)
			{
				lastLeft[p] = left;
				lastSpot[p] = TowerSpot(na, i % 2 == 1, p, debuffs[p], left, left ? then.Left : then.Right);
			}
		}

		var all = DebuffsFor(w, set)!;
		var spot = lastSpot[me];
		if (w.You.Melee && all[me] == Spread)
			spot = CloseSpread(w, set, spot, lastLeft[me] ? ways.Left : ways.Right, Array.Find(takers, p => all[p] == Cone && lastLeft[p] == lastLeft[me]) is var p && all.GetValueOrDefault(p) == Cone ? w.Who(p) : null);

		return all[me] is { Length: > 0 } mine ? new(spot, TowerWords(odd, me, mine, lastLeft[me])) : null;
	}

	// Kefka's cast says which end it is; his clones do the same one.
	private static StratCue? EndBait(StratWorld w, int set) => TowerWays(w, set) is { } ways && w.Keep<bool>($"end {set}", w =>
			w.Began(PastsEnd, TowerHits[set - 2] - 9f) ? true : w.Began(FuturesEnd, TowerHits[set - 2] - 9f) ? false : null) is { } past
		? new(EndBait(ways.Left, ways.Right, past), EndBaitWords(past))
		: null;

	private const uint FuturesEnd = 47826;
	private const uint PastsEnd = 47827;
	private const uint WestWing = 47821;
	private const uint EastWing = 47822;
	private const uint TrineEast = 2015154;
	private const uint TrineWest = 2015155;

	// The triangles in the order they came, which is the order they go off in.
	private static List<Trine> TrinesSoFar(StratWorld w)
	{
		var all = w.Keep<Trines>("trines", static _ => new Trines([]))!.Value.All;
		foreach (var thing in w.Objects)
		{
			if (thing.Id is TrineEast or TrineWest && !all.Exists(t => Vector2.Distance(t.At, thing.At) < 1f))
				all.Add(new(thing.At, thing.Id == TrineEast));
		}

		return all;
	}

	// AsuMech's healers never swap, and each boss only locks the closest four.
	private static bool KnockedToExdeath(StratWorld w, DmuStratPicks picks) => !StratRoles.IsTank(w.Position) || (!w.Holds(ExdeathP3) && !w.Holds(ChaosP3)) ? AtExdeath(picks, w.Position, w.Practice) : w.Holds(ExdeathP3);

	private static StratCue? Aero(StratWorld w, DmuStratPicks picks)
	{
		var exdeath = KnockedToExdeath(w, picks);
		return new(AeroSpot(exdeath), exdeath ? "Knocked to Exdeath" : "Knocked to Chaos") { Throw = PushFrom(Center, AeroPush) };
	}

	private static List<StratLive> LiveP2(DmuStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		const string Phase = "P2";
		const string Towers = "P2 towers";
		const string Wings = "P2 Trines and wings";
		const string Embraces = "P2 Ultimate Embrace";
		static StratCue? Embrace(StratWorld w, bool second) => EmbraceWords(w.Position) is { } words ? new(EmbraceAt(w, second), words) : null;

		// AsuMech's party doesn't move for the second one: its tanks share it where the first one stood for the wings.
		static Vector2 EmbraceAt(StratWorld w, bool second) => second && w.Practice && TrinesSoFar(w) is { Count: >= 3 } trines
			? TrineSpot(IsTank(w.Position) ? MT : w.Position, trines)
			: EmbraceSpot(w.Position, second);

		// NA baits in between the towers that appeared last, and so does AsuMech's EU party.
		bool Between(StratWorld w) => na || w.Practice;
		Vector2? Bait(StratWorld w) => !Between(w) ? LastBait : w.Keep("last bait", static w =>
		{
			var towers = w.Appeared(1, 8, 108f);
			return towers.Count < 2 ? (Vector2?)null : LastBaitBetween(At((towers[^2] - 1) * 45f, 8f), At((towers[^1] - 1) * 45f, 8f));
		});

		// The clones' cast says which end it was.
		StratCue? Last(StratWorld w) => Bait(w) is { } bait && w.Cast(47836, 47837) is { } ending
			? new(LastDodge(bait, ending.Action == 47837), LastDodgeWords(ending.Action == 47837))
			: null;

		static StratCue? Wing(StratWorld w)
		{
			_ = TrinesSoFar(w);
			return w.Keep<bool>("wing", static w => w.Began(EastWing, 150f) ? true : w.Began(WestWing, 150f) ? false : null) is { } east ? new(WingsSpot(east), "Safe half") : null;
		}

		static StratCue? Middle(StratWorld w)
		{
			_ = TrinesSoFar(w);
			return new(Center, "Wait in the middle");
		}

		static StratCue? Run(StratWorld w) => TrinesSoFar(w) is { Count: >= 3 } trines ? new(TrineSpot(w.Position, trines), TrineWords(w.Position)) : null;

		static StratCue? Small(StratCue? cue) => cue is { } mark ? mark with { Size = TowerMark } : null;

		// Splatoon's script tells the debuffs by statuses of which AsuMech only gives the stack's, so its spots are wrong there.
		StratLive Take(int set, float from, float to) => new(Towers, $"Tower {set}", Phase, from, to, w => Small(Tower(w, picks, set))) { WrongInPractice = FixedPartner, By = set is 3 or 5 or 7 ? TowerHits[set - 1] - 0.3f : null };
		static StratLive End(int set, float from, float to) => new(Towers, $"Bait {set}", Phase, from, to, w => Small(EndBait(w, set))) { WrongInPractice = FixedPartner, By = TowerHits[set - 2] + CloneBait };
		return
		[
			new(Embraces, "Embrace", Phase, 15f, 22.9f, static w => Embrace(w, false)) { Walk = static w => EmbraceAt(w, false) },
			new(Towers, "Wait", Phase, 22.9f, 40.9f, static w => new(ForsakenWait(w.Position), "Wait on your side")),
			Take(1, 40.9f, 51.9f),
			Take(2, 51.9f, 61.9f),
			End(3, 61.9f, 67.1f),
			Take(3, 67.1f, 72.9f),
			Take(4, 72.9f, 82.9f),
			End(5, 82.9f, 88.2f),
			Take(5, 88.2f, 93.9f),
			Take(6, 93.9f, 104f),
			End(7, 104f, 109.2f),
			Take(7, 109.2f, 115f),
			Take(8, 115f, 125.1f),
			new(Towers, "Last bait", Phase, 125.1f, 129.7f, w => Bait(w) is { } bait ? new(bait, Between(w) ? "Bait between the towers" : "Bait north") : null) { WrongInPractice = FixedPartner, By = TowerHits[7] + CloneBait },
			new(Towers, "Last dodge", Phase, 129.7f, 135.2f, Last) { WrongInPractice = FixedPartner },
			new(Towers, "Wait", Phase, 135.2f, 158.3f, static w => IsTank(w.Position) ? null : new(new(100f, 105f), "Wait behind Kefka")),
			new(Wings, "Wings", Phase, 158.3f, 162.6f, Wing),
			new(Wings, "Middle", Phase, 162.6f, 167.9f, Middle),
			new(Wings, "Run", Phase, 167.9f, 173.6f, Run) { By = 171.5f },
			new(Embraces, "Embrace again", Phase, 173.6f, 180.4f, static w => Embrace(w, true)) { Walk = static w => EmbraceAt(w, true) },

			// P3's first hit: AsuMech has it at the end of its P2 run, so the phase doesn't change before it.
			new(Embraces, "Aero", Phase, 180.4f, 189.8f, w => Aero(w, picks)) { If = static w => w.Practice },
		];
	}

	// --- P3

	private static List<StratLive> LiveP3(bool na, DmuStratPicks picks)
	{
		const string Phase = "P3";
		const string Decisive = "P3 Decisive Battle";
		const string Bowels = "P3 Bowels of Agony";
		const string Stomp = "P3 Stomp-a-Mole";

		// Exdeath's tank takes it on his outer side.
		static StratLive Buster(float from, float to) => new(Decisive, "Buster", Phase, from, to, w =>
			StratRoles.IsTank(w.Position) && TakesThunder(w) && w.Object(ExdeathP3) is { } exdeath
				? new(w.Keep($"buster {from}", _ => (Vector2?)BusterSide(exdeath.At)) ?? exdeath.At, "Tankbuster out here")
				: null);

		static StratCue? Thunder(StratWorld w, bool second)
		{
			if (!StratRoles.IsTank(w.Position) || w.Keep("wind", WindWay) is not { } wind)
				return null;

			var mine = w.Keep("thunder first", static w => (bool?)w.Holds(ExdeathP3)) != second;
			return new(ThunderSpot(mine, wind), mine ? second ? "Second tankbuster" : "First tankbuster" : second ? "Out" : "Swap in after the first");
		}

		// The crystals of the element that runs out next, by the debuffs that are left. NA's two ranged each have a side there, and not every group the same one: with the other already on yours, the
		// other side is yours.
		Vector2? Element(StratWorld w, bool fire, bool first)
		{
			if (CrystalWay(w, FireCrystal) is not { } fireWay || CrystalWay(w, WaterCrystal) is not { } waterWay || w.Keep("wind", WindWay) is not { } wind)
				return null;

			Vector2 Of(PartyPosition p) => BowelsSpot(na, fire, first, p, fireWay, waterWay, wind);
			var mine = Of(w.Position);
			if (!na && first && StratRoles.IsHealer(w.Position))
			{
				// AsuMech's healers don't go by east and west: H1 is always counterclockwise from the crystal.
				if (w.Practice)
					return At(waterWay + (w.Position == H1 ? -22.5f : 22.5f), 18f);

				var others = Of(w.Position == H1 ? H2 : H1);
				return w.Party.Exists(p => p is { You: false, Dead: false, Healer: true } && Vector2.Distance(p.At, mine) < 4f)
					&& Vector2.Distance(w.You.At, mine) > 4f ? others : mine;
			}

			if (!na || !IsRanged(w.Position))
				return mine;

			var other = Of(w.Position == R1 ? R2 : R1);
			return IsTaken(w, mine, 4f) && Vector2.Distance(w.You.At, mine) > 4f ? other : mine;
		}

		// Whether another ranged stands there.
		static bool IsTaken(StratWorld w, Vector2 at, float within) =>
			w.Party.Exists(p => !p.You && !p.Dead && !p.Tank && !p.Healer && !p.Melee && Vector2.Distance(p.At, at) < within);

		// Which tank has which boss is up to them, so it goes by who they fight.
		bool ToExdeath(StratWorld w) => KnockedToExdeath(w, picks);

		// The physical ranged baits it in all EU kills, either one in NA: whoever is on their way there.
		StratCue? Umbra(StratWorld w, float wind)
		{
			const float Near = 8f;
			var far = UmbraSpot(w.Position, wind, true);
			var baits = IsRanged(w.Position) && (Vector2.Distance(w.You.At, far) < Near || (w.Position == R1 && !IsTaken(w, far, Near)));
			return new(UmbraSpot(w.Position, wind, baits), baits ? "Bait Umbra Smash" : "Stay at Exdeath");
		}

		static bool? NextIsFire(StratWorld w)
		{
			var (fire, water) = (Soonest(w, EntropyP3), Soonest(w, FluidP3));
			return fire == water ? null : fire < water;
		}

		static float Soonest(StratWorld w, uint status)
		{
			var soonest = float.MaxValue;
			foreach (var p in w.Party)
				soonest = p.Statuses.TryGetValue(status, out var left) ? MathF.Min(soonest, left) : soonest;

			return soonest;
		}

		StratCue? AtElement(StratWorld w, bool first) => w.Keep(first ? "first element" : "second element", NextIsFire) is { } fire && Element(w, fire, first) is { } at
			? new(at, fire ? "Fire: your spot" : "Water: your spot")
			: null;

		// Front and back first, or his sides, and then the other two quarters.
		// Both spots are known from the cast, so nobody has to react to the second one.
		StratCue? Implosion(StratWorld w, bool second)
		{
			var cast = w.Keep("implosion", static w => w.Cast(47869, 47870));
			if (cast is not { } chaos || w.Keep("second element", NextIsFire) is not { } fire || Element(w, fire, false) is not { } from)
				return null;

			// The second one near your crystal and the first one next to it: picked on its own, the first left up to 12y to run in 2s.
			Vector2 Out(Vector2 near, bool late) => ImplosionSpot(near, chaos.At, chaos.Bearing, (chaos.Action == 47869) != late);
			var last = w.Keep("implosion last", _ => (Vector2?)Out(from, true)) ?? from;
			return second ? new(last, "Now over here") { Lead = 0.3f } : new(w.Keep("implosion first", _ => (Vector2?)Out(last, false)) ?? from, "Safe spot");
		}

		// Everyone but the tanks goes on to the next crystal while Exdeath hits them in the middle.
		StratCue? NextElement(StratWorld w)
		{
			if (StratRoles.IsTank(w.Position) || w.Keep("first element", NextIsFire) is not { } first)
				return null;

			var fire = w.Keep("second element", _ => (bool?)!first) ?? !first;
			return Element(w, fire, false) is { } at
				? new(StratMap.Nearest(at, static at => Vector2.Distance(at, Center) > 9f), fire ? "Next is fire: your spot" : "Next is water: your spot")
				: null;
		}

		StratCue? WithBoss(StratWorld w) => StratRoles.IsTank(w.Position) ? null
			: ToExdeath(w) ? new(new(105.5f, 101.5f), "Stay at Exdeath") : new(new(95f, 100.5f), "Stay at Chaos");

		static StratCue? AtWind(StratWorld w, Func<float, Vector2> spot, string text) => w.Keep("wind", WindWay) is { } wind ? new(spot(wind), text) : null;

		// From where Exdeath really is. Without the right way to face, the wind throws you twice as far, out of the arena.
		StratCue? Wave(StratWorld w)
		{
			if (w.Keep("wind", WindWay) is not { } wind)
				return null;

			var from = w.Keep("wave", static w => w.Cast(47891)?.At) ?? At(wind, WaveDistance);
			var at = w.Keep("wave spot", w => w.Cast(47891) is null ? null : (Vector2?)WaveFrom(from, WaveSpot(na, w.Position, wind), wind)) ?? WaveSpot(na, w.Position, wind);
			var away = w.Has(1602);
			if (!away && !w.Has(1603))
				return new(at, "Knockback from here") { Throw = PushFrom(from, 10f) };

			return new(at, away ? "Knockback from here, look away from Exdeath" : "Knockback from here, look at Exdeath")
			{
				Look = (Bearing(at, from) + (away ? 180f : 0f)) % 360f,
				Throw = PushFrom(from, 10f),
			};
		}

		// He isn't always where he should be: then as close to your spot as you still get thrown back into the arena, and out of Umbra Smash, which lands across a moment before.
		static Vector2 WaveFrom(Vector2 exdeath, Vector2 usual, float wind)
		{
			const float Pushed = 10f;
			var umbra = At(wind + 180f, 17f);
			bool Fits(Vector2 at) => Vector2.Distance(at, exdeath) is >= 2f and <= 7f && Vector2.Distance(at, umbra) >= 21f
				&& Vector2.Distance(at + (Vector2.Normalize(at - exdeath) * Pushed), Center) < 13f;
			var ideal = exdeath + (usual - At(wind, WaveDistance));
			if (Fits(ideal))
				return ideal;

			var found = StratMap.Nearest(ideal, Fits);
			return Fits(found) ? found : usual;
		}

		StratCue? Bang(StratWorld w)
		{
			// Kefka keeps facing the way he did for the stomps: any of eight. The last ones still need everyone on them until 330.
			var facing = w.Keep("stomp facing", static w => w.Cast(47855)?.Bearing);
			if (facing is not { } way || w.Clock <= 330.3f)
				return null;

			// Blizzard III freezes whoever stands still at 333.0, before Big Bang goes off where the stacks were (334.2). Along the edge of it, not in and out.
			var at = BangSpot(w.Position, StompsLeft(picks.Stomps, w.Position), MathF.Round(way / 45f) * 45f);
			var side = Vector2.Normalize(at - Center) * 1.4f;
			return new(at, "Out of the middle, keep moving") { Pace = new(-side.Y, side.X) };
		}

		return
		[
			new(Decisive, "Aero", Phase, 0.2f, 6f, w => Aero(w, picks)),
			new(Decisive, "Lock", Phase, 41f, 49.4f, w => new(LockSpot(w.Position, ToExdeath(w)), ToExdeath(w) ? "Closest to Exdeath" : "Closest to Chaos")),
			new(Decisive, "Boss", Phase, 49.4f, 69.5f, WithBoss),
			new(Bowels, "Element", Phase, 69.5f, 88.4f, w => AtElement(w, true)),
			new(Bowels, "Thunder", Phase, 88.4f, 97.4f, static w => Thunder(w, false)),
			new(Bowels, "Thunder", Phase, 97.4f, 100.7f, static w => Thunder(w, true)),
			new(Bowels, "Element", Phase, 89.8f, 105f, NextElement),
			new(Bowels, "Implosion", Phase, 105f, 110.8f, w => Implosion(w, false)),
			new(Bowels, "Implosion", Phase, 110.8f, 112.9f, w => Implosion(w, true)),
			new(Bowels, "Element", Phase, 112.9f, 116f, w => AtElement(w, false)),
			new(Bowels, "Umbra", Phase, 116.4f, 125.4f, w => w.Keep("wind", WindWay) is { } wind ? Umbra(w, wind) : null),
			new(Bowels, "Vacuum", Phase, 125.4f, 133.6f, Wave),
			new(Bowels, "Cyclones", Phase, 133.6f, 138.2f, w => AtWind(w, wind => CycloneSpot(na || w.Practice, w.Position, wind), CycloneWords(na || w.Practice))),
			Buster(150.6f, 159.2f),
			Buster(167.9f, 176.4f),
			Buster(209.5f, 217.2f),
			Buster(250.8f, 259.3f),
			new(Stomp, "Big Bang", Phase, 317.5f, 333.9f, Bang),
			.. LiveP3Late(na, picks),
			.. LiveP3Waits(),
		];
	}

	// --- P4

	private const uint ChaosP4 = 0x4C33;
	private const uint NeoExdeath = 0x4C36;

	// How the two look while they cast something true, or a lie.
	private const uint ChaosLies = 1119;
	private const uint ChaosTrue = 1120;
	internal const uint ExdeathLies = 1121;
	internal const uint ExdeathTrue = 1122;

	// A debuff of the Grand Crosses. End: when it runs out, on the phase's clock. Lie: null if it wasn't seen.
	private readonly record struct CrossDebuff(uint Status, float End, bool? Lie);

	private static List<StratLive> LiveP4()
	{
		const string Phase = "P4";
		const string Cross = "P4 Grand Cross";
		const string First = "P4 First debuffs";
		const string Second = "P4 Second debuffs";

		static StratLive Dodge(string mechanic, string key, float from, float to) => new(mechanic, key, Phase, from, to, w => Kept(w, $"dodge {from}", Center));

		// The crosses go off at 28.5 and 43.5, and he keeps the look for a moment longer.
		static bool? CrossLie(StratWorld w, bool second) => w.LookedAt(NeoExdeath, second ? 42.5f : 27.5f) switch
		{
			ExdeathLies => true,
			ExdeathTrue => false,
			_ => null,
		};

		static CrossDebuff? Yours(StratWorld w, params uint[] statuses)
		{
			foreach (var status in statuses)
			{
				if (w.You.Statuses.TryGetValue(status, out var left) && left > 0f)
					return new(status, w.Clock + left, w.Got(w.You, status) is { } got ? CrossLie(w, got > 36f) : null);
			}

			return null;
		}

		// Three of each side share theirs, the fourth takes a spread alone. True water and false lightning are shared.
		static StratCue? Shared(StratWorld w, bool late)
		{
			if (w.Keep("element", static w => Yours(w, WaterStatus, ForkedStatus)) is not { } element || element.End > 92f != late)
				return new(GroupSpot(w.Position), "Stack");

			return element.Lie is not { } lie ? null
				: (element.Status == WaterStatus) == lie ? new(SpreadSpot(w.Position), "Spread: alone") : new(GroupSpot(w.Position), "Stack");
		}

		// A true bomb wants you still as it runs out, a false one on the move. In and out, as that stays clear of the ice.
		static StratCue Bombed(StratWorld w, StratCue cue, bool late)
		{
			if (w.Keep("bomb", static w => Yours(w, BombStatus)) is not { Lie: { } lie } bomb || bomb.End > 92f != late || w.Clock > bomb.End + 0.3f)
				return cue;

			var now = w.Clock > bomb.End - 1f;
			return cue with
			{
				Text = now ? lie ? "Keep moving" : "Stand still" : $"{cue.Text}, then {(lie ? "keep moving" : "stand still")}",
				Pace = now && lie ? Vector2.Normalize(cue.At - Center) * 1.4f : null,
				Still = now && !lie,
			};
		}

		static StratCue? Elements(StratWorld w, bool late)
		{
			if (Shared(w, late) is not { } cue)
				return null;

			// The second time ice comes right after it: a step aside from the same spot is safe from both.
			return Bombed(w, late && w.Keep("ice", w => MagicDodge(w, cue.At)) is { } safe ? cue with { At = safe } : cue, late);
		}

		static bool HasEye(StratWorld w, StratPlayer player, bool late) =>
			player.Statuses.TryGetValue(EyeStatus, out var left) && w.Clock + left > 100f == late;

		// The first time on the safe side of the lightning's lanes, along them. Those with an eye are closest to the middle.
		static StratCue? Eyes(StratWorld w, bool late, bool look)
		{
			var yours = w.Keep<bool>($"eye {late}", w => HasEye(w, w.You, late)) == true;
			Vector2? spot = late ? EyeSpot(w.Position, yours, 0f)
				: w.Keep("lightning", w => w.Cast(RealLightning) is { } lane ? MagicDodge(w, EyeSpot(w.Position, yours, lane.Bearing)) : null);
			if (spot is not { } at)
				return null;

			var words = yours ? "Eye on you" : "Behind the eye";
			if (!look || CrossLie(w, late) is not { } lie)
				return new(at, words);

			var way = Vector2.Zero;
			foreach (var other in w.Party)
			{
				if (!other.You && !other.Dead && HasEye(w, other, late) && Vector2.Distance(other.At, at) > 0.1f)
					way += Vector2.Normalize(other.At - at);
			}

			var to = way.Length() > 0.1f ? Bearing(Center, Center + way) : Bearing(at, Center);
			return new(at, $"{words}: {(lie ? "look at the other" : "look away")}") { Look = (to + (lie ? 0f : 180f)) % 360f };
		}

		// Everyone drops theirs in the middle. Chaos's look while he gave it tells what it will be.
		static StratCue Bait(StratWorld w, bool second)
		{
			var look = w.Got(w.You, second ? FluidP4 : EntropyP4) is { } got ? w.LookedAt(ChaosP4, got > 42f ? 48f : 34f) : 0;
			return new(Center, look is not (ChaosLies or ChaosTrue) ? "Middle" : second == (look == ChaosLies) ? "Middle, then out" : "Middle, then stay in");
		}

		// Chaos's circles and rings start where everyone stood, in the middle.
		static bool? IsCircle(StratWorld w)
		{
			var circles = w.Casts.FindAll(static c => c.Action is 47906 or 47909 && Vector2.Distance(c.At, Center) < 4f).Count;
			var rings = w.Casts.FindAll(static c => c.Action is 47907 or 47908 && Vector2.Distance(c.At, Center) < 4f).Count;
			return circles + rings < 3 ? null : circles > rings;
		}

		// The second one comes down with Mana Release: one spot for both.
		static StratCue? Chaos(StratWorld w, bool second) =>
			w.Keep($"chaos {second}", IsCircle) is not { } circle ? null

				// Out of the circle right to the spot for the next water and lightning: there is no time to change sides after it.
				: !second ? circle ? (Shared(w, true) ?? new(GroupSpot(w.Position), string.Empty)) with { Text = "Out of the circle" } : new(ChaosSpot(w.Position, false), "Stay in the middle")
				: w.Keep("release", w => MagicDodge(w, Center, at => ChaosMisses(at, circle))) is { } at ? new(at, "Safe spot") : null;

		static StratCue? Flood(StratWorld w)
		{
			// The hit takes the wound and gives another one: the side is the one from before.
			if (w.Keep("flood", static w => w.Cast(50068)) is not { } white
				|| w.Keep<bool>("flood side", static w => w.Has(5541, 4887, 5542, 4888) ? w.Has(5541, 4887) != w.Has(FieldStatus) : null) is not { } toWhite)
				return null;

			// Its middle is half its length away; he comes from any of eight ways. With Allagan Field you go to the half that isn't your wound's color.
			var middle = white.At + ((At(white.Bearing, 1f) - Center) * 20f);
			var way = MathF.Round(Bearing(Center, middle) / 45f) * 45f;
			return new(FloodSpot(w.Position, way, toWhite), toWhite ? "White half" : "Black half");
		}

		return
		[
			Dodge(Cross, "Dodge", 19f, 24.4f),
			Dodge(Cross, "Dodge", 33.9f, 39.3f),
			Dodge(Cross, "Dodge", 49.1f, 54.5f),
			new("P4 Flood of Naught", "Flood", Phase, 65f, 71.6f, Flood),

			// They run out at 79.6, the lightning lands at 87.6 and the eyes look at 88.7.
			new(First, "Elements", Phase, 72f, 80f, static w => Elements(w, false)),
			new(First, "Magic", Phase, 82.4f, 86.2f, static w => Eyes(w, false, false)),
			new(First, "Eyes", Phase, 86.2f, 89f, static w => Eyes(w, false, true)),
			new(First, "Chaos", Phase, 95.4f, 100.6f, static w => Chaos(w, false)),
			new(First, "Bait", Phase, 89f, 97f, static w => Bait(w, false)),

			// They run out at 104.7, the ice lands at 105.6 and the eyes look at 112.7.
			new(Second, "Elements", Phase, 100.6f, 105.9f, static w => Elements(w, true)),
			new(Second, "Eyes", Phase, 105.9f, 110.3f, static w => Eyes(w, true, false)),
			new(Second, "Eyes", Phase, 110.3f, 113f, static w => Eyes(w, true, true)),
			new(Second, "Chaos", Phase, 118.2f, 124.2f, static w => Chaos(w, true)),
			new(Second, "Bait", Phase, 113f, 120f, static w => Bait(w, true)),
			StratLive.Idle(Second, "Wait", Phase, 124.2f, 130f, static w => KefkaWait(w.Position), "Behind Kefka"),
		];
	}

	// --- P5

	private static List<StratLive> LiveP5(bool na)
	{
		const string Phase = "P5";
		const string Orchestra = "P5 Maddening Orchestra";
		const string Stray = "P5 Stray Apocalypse";
		StratCue? Spread(StratWorld w) => new(OrchestraSpot(na, w.Position), "Spread");

		// Alone: twice only one of the tanks takes it, first Kefka's own, later the other one.
		// by: just before the first hit in kills (AsuMech has none of them).
		static StratLive Fell(float from, float to, float by, bool? holderAlone = null) => new("P5 Fell Forces", "Fell", Phase, from, to, w =>
		{
			var spot = new StratCue(FellSpot(w.Position), FellWords(w.Position));
			return !StratRoles.IsTank(w.Position) || holderAlone is not { } holder ? spot
				: w.Holds(KefkaP5) == holder ? spot with { Text = "Tank hit: you alone" }
				: new(new(106f, 93f), "Out of the tank hit");
		}) { By = by };

		StratCue? Closest(StratWorld w, float from)
		{
			if (StratRoles.IsTank(w.Position))
				return new(TankShare, SecondWords(w.Position, false));

			// Those who weren't hit, from west to east as they stand. It takes a moment until everyone's debuff is there.
			var place = w.Keep($"closest {from}", w =>
			{
				var others = w.Party.FindAll(static p => !p.Tank && !p.Dead);
				var free = others.FindAll(static p => !p.Statuses.ContainsKey(JustHit));
				if (others.Count - free.Count < 3 && w.Clock < from + 0.9f)
					return (int?)null;

				free.Sort(static (a, b) => a.At.X.CompareTo(b.At.X));
				var mine = free.FindIndex(static p => p.You);
				return mine >= CloseSpots.Length ? -1 : mine;
			});
			return place is not { } at ? null
				: new(at >= 0 ? CloseSpots[at] : FarSpot(na, w.Position), SecondWords(w.Position, at >= 0));
		}

		static StratCue? Surprise(StratWorld w)
		{
			var flare = w.Has(5350);
			return StratRoles.IsTank(w.Position) && !flare && !w.Has(5351) ? null : new(SurpriseSpot(w.Position, flare), SurpriseWords(w.Position, flare));
		}

		// The oldest pair of sets that isn't past yet decides the spot; the last one stays until the end.
		static StratCue? Exaflares(StratWorld w)
		{
			var (west, east) = (Lanes(w, NorthWestLanes), Lanes(w, NorthEastLanes));
			for (var i = 0; i < Math.Min(west.Count, east.Count); i++)
			{
				if (i == 2 || w.Clock - west[i].Start <= PairLasts)
					return new(LaneSpots[west[i].Lane][east[i].Lane], "Safe spot");
			}

			return null;
		}

		static List<(int Lane, float Start)> Lanes(StratWorld w, Vector2[] lanes) => w.Started(47932)
			.ConvertAll(s => (Array.FindIndex(lanes, l => Vector2.Distance(l, s.At) < 1.5f), s.Start)).FindAll(static s => s.Item1 >= 0);

		// The next waymark once the puddle is under you, a moment after each big hit.
		static StratCue? Forsaken(StratWorld w)
		{
			ReadOnlySpan<float> hits = [191.4f, 199.6f, 207.8f, 215.9f];
			var stack = 0;
			foreach (var hit in hits)
			{
				var at = ForsakenStacks[stack].At;
				if (w.Clock < hit - 1f || (w.Clock < hit + 1.3f && !w.Casts.Exists(c => c.Action == 47928 && Vector2.Distance(c.At, at) < 7f)))
					break;

				stack++;
			}

			return new(ForsakenStacks[stack].At, ForsakenWords(stack)) { Around = stack > 0 ? HoleEdge : 0f, Size = HoleMark };
		}

		return
		[
			Fell(28f, 49.9f, 44.4f),
			new("P5 Chaotic Flood", "Waves", Phase, 49.9f, 59.5f, Flood),
			// Healing spot: healers reach all 8 from here, then go to their place (user, 2026-12-31; 60 kills).
			HealFirst(Orchestra, Phase, 59.5f, 64.5f, Spread),
			new("P5 Chaotic Flood", "Spread", Phase, 59.5f, 63.8f, Spread),
			new(Orchestra, "First", Phase, 63.8f, 70.5f, Spread) { By = 70.1f },
			new(Orchestra, "Second", Phase, 70.5f, 73.7f, w => Closest(w, 70.5f)),
			new(Orchestra, "Surprise", Phase, 73.7f, 77.3f, Surprise) { By = 76.2f },
			Fell(77.3f, 83.7f, 80.8f, true),
			new("P5 Celestriad", "Towers", Phase, 93.4f, 112f, Triad),
			new("P5 Celestriad", "Wait", Phase, 85.5f, 94.5f, static _ => new(Center, "Wait in the middle")),
			Fell(112f, 129.7f, 126.3f),
			new(Stray, "Exaflares", Phase, 130.6f, 149.7f, Exaflares),
			new(Stray, "Wait", Phase, 129.7f, 134f, static _ => new(Center, "Wait in the middle")),
			new(Stray, "Entropy", Phase, 149.7f, 153.5f, Spread),
			// Healing spot: healers reach all 8 from here, then go to their place (user, 2026-12-31; 60 kills).
			HealFirst(Orchestra, Phase, 153.5f, 158f, Spread),
			new(Orchestra, "First", Phase, 153.5f, 162.6f, Spread) { By = 162.2f },
			new(Orchestra, "Second", Phase, 162.6f, 165.8f, w => Closest(w, 162.6f)),
			new(Orchestra, "Surprise", Phase, 165.8f, 168.7f, Surprise) { By = 168.2f },
			Fell(168.7f, 175.7f, 172.9f, false),
			Fell(175.7f, 178.9f, 176f),
			new("P5 Forsaken", "Forsaken", Phase, 178.9f, 226f, Forsaken),
		];
	}
}
