// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's marks in P3 after Cyclones: the limit cut, Kefka's slaps, the black holes and the stomps.
internal static partial class DmuStrats
{
	private const uint BlackHole = 19512;
	private const uint GrabbyTether = 84;
	private const uint Edict = 47873;
	private const uint LookUpon = 47852;
	private const uint LookUponLast = 47853;
	private const uint StackSlap = 47846;
	private const uint RoleSlap = 47847;

	// A turn of taking tethers. Set: the holes that are there together.
	private readonly record struct HoleTurn(float From, float To, int Set, int Holes);

	// Each ends a moment before the holes shoot, as the next marks need some time to be seen.
	private static readonly HoleTurn[] HoleTurns =
	[
		new(196.7f, 203.9f, 1, 1), new(203.9f, 211.2f, 2, 2),
		new(227.2f, 234.5f, 3, 3), new(234.5f, 239.6f, 3, 3), new(239.6f, 244.8f, 3, 3),
		new(261.9f, 268.8f, 4, 3), new(268.8f, 273.9f, 4, 3), new(273.9f, 279.2f, 4, 3),
		new(295.2f, 302.2f, 5, 2), new(302.2f, 309.8f, 6, 1),
	];

	private static List<StratLive> LiveP3Late(bool na, DmuStratPicks picks)
	{
		const string Phase = "P3";
		const string Decisive = "P3 Decisive Battle";
		const string Slaps = "P3 Slap Happy";
		const string Holes = "P3 Black hole";
		const string Stomp = "P3 Stomp-a-Mole";
		var (dpsTakes, supportTakes) = HoleTakes(picks.BlackHole);

		StratCue? Lock(StratWorld w)
		{
			var exdeath = KnockedToExdeath(w, picks);
			if (w.Object(ExdeathP3) is not { } ex || w.Object(ChaosP3) is not { } chaos)
				return null;

			var (own, other) = exdeath ? (ex.At, chaos.At) : (chaos.At, ex.At);
			var off = own - other;
			var way = off.Length() > 0.5f ? Vector2.Normalize(off) : new Vector2(exdeath ? 1f : -1f, 0f);
			return new(own + (way * 2f), exdeath ? "Closest to Exdeath" : "Closest to Chaos");
		}

		StratCue? TakeHole(StratWorld w, int turn)
		{
			if (HoleNumber(w) is not { } number || HolesOf(w, HoleTurns[turn]) is not { } holes)
				return null;

			var takes = IsSupport(w.Position) ? supportTakes : dpsTakes;
			var mine = Yours(turn);
			var nearest = (Vector2?)null;
			foreach (var hole in mine)
			{
				if (IsElsewhere(w, hole) && (nearest is not { } last || Vector2.Distance(w.You.At, hole) < Vector2.Distance(w.You.At, last)))
					nearest = hole;
			}

			if (nearest is { } take)
				return new(TakeSpot(w, take), "Take this tether") { Avoid = OnFloor(w) };

			if (mine.Count > 0)
				return new(mine.Count > 1 ? (mine[0] + mine[1]) / 2f : HoleSpot(mine[0]), mine.Count > 1 ? "Hold both here" : "Hold it here") { Avoid = OnFloor(w) };

			// It hits whoever still has it, so it stays out here until the next one is there.
			return turn > 0 && HoleTurns[turn - 1].Set == HoleTurns[turn].Set && Yours(turn - 1).Find(hole => HasTether(w, hole, w.You)) is var old && old != default
				? new(HoleSpot(old), "Wait until it is taken")
				: null;

			List<Vector2> Yours(int turn)
			{
				var yours = new List<Vector2>();
				for (var i = 0; i < holes.Count; i++)
				{
					if (takes[turn][i] == number)
						yours.Add(holes[i]);
				}

				return yours;
			}
		}

		// Kefka throws himself along the middle while the last hole shoots: its player next to that line, everyone else across.
		StratCue? LastHole(StratWorld w)
		{
			const int Turn = 9;
			if (w.Keep("last look", static w => w.Cast(LookUponLast)?.Bearing) is not { } line || HolesOf(w, HoleTurns[Turn]) is not { } holes)
				return null;

			var hole = Bearing(Center, holes[0]);
			float OffLine(float way) => MathF.Abs(MathF.Sin((way - line) * MathF.PI / 180f));
			var outside = OffLine(hole - 45f) > OffLine(hole + 45f) + 0.01f ? hole - 45f : hole + 45f;
			if ((IsSupport(w.Position) ? supportTakes : dpsTakes)[Turn][0] != HoleNumber(w))
				return new(At(outside + 180f, 14f), "Out of the line") { Avoid = OnFloor(w) };

			return IsElsewhere(w, holes[0])
				? new(TakeSpot(w, holes[0]), "Take this tether") { Avoid = OnFloor(w) }
				: new(At(outside, 18f), "Take it out here") { Avoid = OnFloor(w) };
		}

		StratCue? Stomps(StratWorld w)
		{
			if (StompWay(w) is not { } way)
				return null;

			var left = StompsLeft(picks.Stomps, w.Position);
			var support = IsSupport(w.Position);
			if (w.Clock < 318.8f)
				return new(StompBait(support, way), "Bait Blizzard here");

			if (w.Clock < 321.4f)
				return new(StompCorner(support, left, way), "Your corner");

			if (w.MarkedOnes("com_share3t", 317.5f) is not [var first, ..])
				return null;

			// The tower on the left is hit first. The stack and its last hit come together there.
			var stacksFirst = support == (first.Tank || first.Healer);
			var stacks = stacksFirst ? w.Clock < 323.9f : w.Clock >= (left ? 323.9f : 325.2f);
			return stacks ? new(Center, "Stack in the middle") : new(StompTower(left, way), "Your tower");
		}

		var steps = new List<StratLive>
		{
			new("P3 Ultima Blaster", "Number", Phase, 138.2f, 150.2f, static w => CutSpot(w) is { } at ? new(at.At, $"Number {at.Number}: your spot") : null),
			new(Decisive, "Lock again", Phase, 159.4f, 163.9f, Lock),
			new(Slaps, "Slap", Phase, 188.3f, 196.7f, static w => Slap(w, 1)) { Danger = HolesToCome, By = 194f },
			new(Slaps, "Edict", Phase, 217.3f, 221.9f, BehindEdict),
			new(Slaps, "Slap", Phase, 221.9f, 227.2f, static w => Slap(w, 2)) { Danger = HolesToCome, By = 224.4f },
			new(Slaps, "Edict", Phase, 244.8f, 251.9f, BesideLook),
			new(Slaps, "Implosion", Phase, 285.3f, 291f, static w => SecondImplosion(w, false)),
			new(Slaps, "Implosion", Phase, 291f, 292.8f, static w => SecondImplosion(w, true)),
			new(Slaps, "Slap", Phase, 292.8f, 295.2f, static w => Slap(w, 3) is { } slap ? slap with { Lead = 0.3f } : null) { Danger = HolesToCome },
			new(Holes, "Last look", Phase, 302.2f, 309.8f, LastHole),

			// One part for each place, as the time to walk there is measured for each (StratRoom).
			new(Stomp, "Stomps", Phase, 309.8f, 318.8f, Stomps),
			new(Stomp, "Stomps", Phase, 318.8f, 321.4f, Stomps),
			new(Stomp, "Stomps", Phase, 321.4f, 323.9f, Stomps),
			new(Stomp, "Stomps", Phase, 323.9f, 325.2f, Stomps),
			new(Stomp, "Stomps", Phase, 325.2f, 330f, Stomps),
		};
		for (var i = 0; i < HoleTurns.Length; i++)
		{
			var turn = i;
			steps.Add(new(Holes, "Tether", Phase, HoleTurns[i].From, HoleTurns[i].To, w => TakeHole(w, turn)));
		}

		return steps;

		static StratCue? Slap(StratWorld w, int time) =>
			w.Keep($"slap {time}", static w => w.Cast(StackSlap, RoleSlap)) is { } slap
				? new(w.Keep($"slap spot {time}", w => (Vector2?)BesideHole(w, SlapSpot(slap.Action == StackSlap, w.Position, Eighth(slap.Bearing)))) ?? Center, slap.Action == StackSlap ? "Stack with everyone" : "Stack with your role")
				: null;

		static StratCue? BesideLook(StratWorld w)
		{
			if (w.Keep("second edict", static w => w.Cast(Edict)) is not { } edict)
				return null;

			// Kefka's line comes a moment later: one way to go for both, as in the kills. Who held a tether far out goes at once.
			const float TooFar = 7f;
			const float LineKnown = 247.2f;
			var behind = Behind(edict, Center);
			if (w.Keep("look", static w => w.Cast(LookUpon)?.Bearing) is not { } line)
			{
				var goes = w.Keep("edict from far", w => (bool?)(Vector2.Distance(w.You.At, behind) > TooFar)) == true;
				return goes || w.Clock > LineKnown ? new(behind, "Behind Chaos") { Avoid = OnFloor(w) } : null;
			}

			var ahead = At(edict.Bearing, 1f) - Center;
			var across = At(line + 90f, 1f) - Center;
			return new(w.Keep("beside the look", _ => (Vector2?)StratMap.Nearest(behind, at =>
				Vector2.Dot(at - edict.At, ahead) <= -2.5f && MathF.Abs(Vector2.Dot(at - Center, across)) >= 9.5f)) ?? behind, "Behind Chaos, out of the line") { Avoid = OnFloor(w) };
		}

		// Out of the first two quarters and close to a spot out of the other two, which is close to the one for the slaps.
		static StratCue? SecondImplosion(StratWorld w, bool second)
		{
			if (w.Keep("late implosion", static w => w.Cast(47869, 47870)) is not { } chaos || Slap(w, 3) is not { } slap || w.Keep("slap 3", static _ => (StratCast?)null) is not { } hand)
				return null;

			var facing = Eighth(hand.Bearing);
			var side = hand.Action == StackSlap ? 10f : -10f;
			bool OutOfSlaps(Vector2 at)
			{
				foreach (var along in (ReadOnlySpan<float>)[-10f, 0f, 10f])
				{
					if (Vector2.Distance(at, Facing(Center, facing, side, along)) < 13.8f)
						return false;
				}

				return Vector2.Distance(at, Center) > 6.5f;
			}

			bool Safe(Vector2 at, bool front)
			{
				var off = MathF.Abs(MathF.IEEERemainder(Bearing(chaos.At, at) - chaos.Bearing - (front ? 0f : 90f), 180f));
				return off > 53f && Vector2.Distance(at, chaos.At) > 2.5f;
			}

			var frontFirst = chaos.Action == 47869;
			var last = w.Keep("late implosion 2", _ => (Vector2?)StratMap.Nearest(slap.At, at => Safe(at, !frontFirst) && OutOfSlaps(at))) ?? slap.At;
			var first = w.Keep("late implosion 1", _ => (Vector2?)StratMap.Nearest(last, at => Safe(at, frontFirst))) ?? last;
			// All known from the casts seconds before: no reaction time for the second spot and the slaps right after it.
			return second ? new(last, "Now over here") { Lead = 0.3f } : new(first, "Safe spot");
		}

		static Vector2 Behind(StratCast edict, Vector2 to)
		{
			const float Clear = 3f;
			var ahead = At(edict.Bearing, 1f) - Center;
			return to - (ahead * MathF.Max(0f, Vector2.Dot(to - edict.At, ahead) + Clear));
		}

		// As close to the spot for the slaps as he lets you. They come a moment later, so nothing is shown before.
		static StratCue? BehindEdict(StratWorld w)
		{
			const float SlapKnown = 219.8f;
			if (w.Keep("first edict", static w => w.Cast(Edict)) is not { } edict)
				return null;

			var slap = Slap(w, 2)?.At;
			return slap is null && w.Clock < SlapKnown ? null : new(Behind(edict, slap ?? Center), "Behind Chaos");
		}
	}

	// The waits between the mechanics from the second Decisive Battle on, asked after everything else.
	private static List<StratLive> LiveP3Waits()
	{
		const string Phase = "P3";
		const string Holes = "P3 Black hole";
		// by: just before Thunder III hits a tank, in kills.
		static StratLive Wait(float from, float to, float? by = null) => new(Holes, "Middle", Phase, from, to, static w =>
			ThunderIn(w) && w.Object(ExdeathP3) is { } exdeath && Vector2.Distance(exdeath.At, Center) < 9f ? LeavesExdeath(w) : MiddleWait(w))
		{
			Walk = static w => ThunderIn(w) ? AwayFromExdeath(w) : null,
			Danger = HolesToCome,
			By = by,
		};

		return
		[
			new("P3 Decisive Battle", "Thunder", Phase, 150.2f, 159.4f, LeavesExdeath) { Walk = AwayFromExdeath, By = 155.3f },
			Wait(163.9f, 167.9f), Wait(167.9f, 176.4f, 172.6f), Wait(176.4f, 188.3f), Wait(196.7f, 211.2f), Wait(211.2f, 217.3f, 214.2f), Wait(227.2f, 234.5f), Wait(234.5f, 244.8f),
			Wait(251.9f, 259.3f, 255.4f), Wait(259.3f, 268.8f), Wait(268.8f, 285.3f), Wait(295.2f, 304.4f),
		];
	}

	// While Exdeath hits a tank near the middle nobody waits there; that needs no mark.
	private static StratCue MiddleWait(StratWorld w)
	{
		_ = HoleNumber(w);
		return new(BesideThunder(w) ?? Center, "Wait in the middle") { Avoid = OnFloor(w) };
	}

	// AsuMech's tanks sometimes take Thunder III (5y around them) right next to the middle.
	private static Vector2? BesideThunder(StratWorld w)
	{
		const float Clear = 6f;
		if (!w.Practice || !ThunderIn(w) || IsTank(w.Position) || w.Object(ExdeathP3) is not { } exdeath)
			return null;

		Vector2? hit = null;
		foreach (var p in w.Party)
		{
			if (p is { Tank: true, Dead: false } && (hit is not { } other || Vector2.Distance(p.At, exdeath.At) < Vector2.Distance(other, exdeath.At)))
				hit = p.At;
		}

		return hit is { } tank && Vector2.Distance(tank, Center) < Clear ? StratMap.Nearest(Center, at => Vector2.Distance(at, tank) >= Clear) : null;
	}

	private static bool ThunderIn(StratWorld w) => w.Clock is (>= 150.6f and < 159.2f) or (>= 167.9f and < 176.4f) or (>= 211.2f and < 217.3f) or (>= 251.9f and < 259.3f);

	// Whoever isn't hit stays this far from Exdeath. Null: far enough.
	private static Vector2? AwayFromExdeath(StratWorld w)
	{
		const float Clear = 10.5f;
		return w.Object(ExdeathP3) is { } exdeath && Vector2.Distance(exdeath.At, w.You.At) < Clear - 0.5f
			? StratMap.Nearest(w.You.At, at => Vector2.Distance(at, exdeath.At) >= Clear)
			: null;
	}

	// Only where Alxaal walks you: every walk is marked there.
	private static StratCue? LeavesExdeath(StratWorld w) =>
		w.Practice && ThunderIn(w) && !IsTank(w.Position) && AwayFromExdeath(w) is { } at ? new(at, "Away from Exdeath") : null;

	// Who takes Exdeath's Thunder III. AsuMech's main tank takes both, and they share the last ones.
	private static bool TakesThunder(StratWorld w) => !w.Practice ? w.Holds(ExdeathP3)
		: w.Position == (w.Clock is >= 256.3f and < 260f ? PartyPosition.OT : PartyPosition.MT);

	// Your number and where its clone's charge hurts least: across from where that one comes from, half a step on.
	private static (Vector2 At, int Number)? CutSpot(StratWorld w)
	{
		// The clones show themselves one way around the arena and charge the other way, both from the same place on.
		var from = w.HitsFrom(47843, 120f).FindAll(static at => Vector2.Distance(at, Center) > 5f).ConvertAll(static at => Eighth(Bearing(Center, at)));
		var second = from.Count > 0 ? from.FindIndex(way => way != from[0]) : -1;
		if (second < 0 || w.LastMark(w.You, 130f, "num01", "num02", "num03", "num04", "num05", "num06", "num07", "num08") is not { } mark)
			return null;

		var number = mark[^1] - '0';
		return (CutSpot(from[0], Apart(from[second], from[0]) > 0f ? -45f : 45f, number), number);
	}

	// --- Black holes

	// Your place in the order: 1 to 3, or 4 and 5 for the first and second Accretion.
	private static int? HoleNumber(StratWorld w) => w.Keep("hole number", static w =>
	{
		// Accretion is gone after a few seconds, so this is asked from the start.
		if (w.Clock < 180.6f)
			return null;

		var number = w.Has(3004) ? 1 : w.Has(3005) ? 2 : w.Has(3006) ? 3 : 0;
		return number == 0 ? (int?)null : w.Has(1604) ? number + 3 : number;
	});

	// The holes with tethers of a turn, clockwise from behind Kefka. Null: not all there yet.
	private static List<Vector2>? HolesOf(StratWorld w, HoleTurn turn) => w.Keep<Spots>($"holes {turn.Set}", w =>
	{
		// The second of two sets that are there at once has the holes that weren't in the first.
		var before = turn.Set is 2 or 6 ? w.Keep($"holes {turn.Set - 1}", static _ => (Spots?)null)?.All : null;
		var holes = new List<Vector2>();
		foreach (var link in w.Links)
		{
			if (link.Id == GrabbyTether && Vector2.Distance(link.From, Center) is > 14.5f and < 19.5f
				&& !holes.Exists(h => Vector2.Distance(h, link.From) < 2f) && before?.Exists(h => Vector2.Distance(h, link.From) < 2f) != true)
				holes.Add(link.From);
		}

		if (holes.Count != turn.Holes || KefkaWay(w) is not { } kefka)
			return null;

		float Order(Vector2 hole) => (((Bearing(Center, hole) - kefka - 180f + 5f) % 360f) + 720f) % 360f;
		holes.Sort((a, b) => Order(a).CompareTo(Order(b)));
		return new Spots(holes);
	})?.All;

	// The way the giant Kefka faces: the largest one, as others share his name.
	private static float? KefkaWay(StratWorld w)
	{
		var kefka = (StratObject?)null;
		foreach (var thing in w.Objects)
		{
			if (thing.Id == KefkaP1 && (kefka is not { } last || thing.Radius > last.Radius))
				kefka = thing;
		}

		return kefka?.Bearing;
	}

	private static bool HasTether(StratWorld w, Vector2 hole, StratPlayer player) => w.Links.Exists(l => l.Id == GrabbyTether && l.To == player.Id && Vector2.Distance(l.From, hole) < 2f);

	// Whether someone else has a hole's tether. It is gone from everyone once the hole is done.
	private static bool IsElsewhere(StratWorld w, Vector2 hole) =>
		!HasTether(w, hole, w.You) && w.Links.Exists(l => l.Id == GrabbyTether && Vector2.Distance(l.From, hole) < 2f);

	// In the tether, just in front of whoever has it.
	private static Vector2 TakeSpot(StratWorld w, Vector2 hole)
	{
		const float Ahead = 3f;
		var has = w.Party.Find(p => HasTether(w, hole, p))?.At ?? Center;
		var line = hole - has;
		return line.Length() > Ahead * 2f ? has + (Vector2.Normalize(line) * Ahead) : has;
	}

	// Where you pull the tether of a hole to, clockwise from it: it passes everyone in the middle and the holes on the floor.
	private static Vector2 HoleSpot(Vector2 hole) => At(Bearing(Center, hole) + 62f, 10f);

	private static List<Vector2> OnFloor(StratWorld w)
	{
		var holes = w.Objects.FindAll(static o => o.Id == BlackHole && !o.Hidden).ConvertAll(static o => o.At);
		return holes.Count > 0 ? holes : ToCome(w);
	}

	// How the holes on the floor lie, turned back to the first set: four in a ring and four further out. Each set is the last one turned by 45 degrees, in all recorded pulls, so the first set tells
	// the other three.
	private static (float Ring, float Out)? HolePattern(StratWorld w) => w.Keep("hole pattern", static w =>
	{
		var set = w.Clock switch { < 190f => 0, < 216f => 1, < 250f => 2, < 286f => 3, _ => 4 };
		if (set == 0)
			return null;

		// Each of the four is a quarter turn from the next, so one of them is enough.
		float First(float way) => ((way - ((set - 1) * 45f)) % 90f + 90f) % 90f;
		float? ring = null;
		float? outer = null;
		foreach (var thing in w.Objects)
		{
			if (thing.Id != BlackHole)
				continue;

			var far = Vector2.Distance(thing.At, Center);
			var way = First(Bearing(Center, thing.At));
			if (far is > 8f and < 10f)
				ring = MathF.Round(way / 45f) * 45f % 90f;
			else if (far is > 12.5f and < 14.5f)
				outer = way < 45f ? 22.5f : 67.5f;
		}

		return ring is { } a && outer is { } b ? ((float Ring, float Out)?)(a, b) : null;
	});

	// Where the next holes on the floor open, from a few seconds before they do. Empty: none soon, or not known.
	private static List<Vector2> ToCome(StratWorld w)
	{
		var set = w.Clock switch { >= 188.3f and < 199f => 1, >= 221.9f and < 229.5f => 2, >= 257f and < 263.5f => 3, >= 291f and < 297.5f => 4, _ => 0 };
		var holes = new List<Vector2>();
		if (set == 0 || HolePattern(w) is not { } pattern)
			return holes;

		for (var i = 0; i < 4; i++)
		{
			var turned = ((set - 1) * 45f) + (i * 90f);
			holes.Add(At(pattern.Ring + turned, 9f));
			holes.Add(At(pattern.Out + turned, 13.5f));
		}

		return holes;
	}

	// Those holes in red until they're there to be seen.
	private static List<Vector2[]> HolesToCome(StratWorld w) =>
		w.Objects.Exists(static o => o.Id == BlackHole && !o.Hidden) ? [] : ToCome(w).ConvertAll(static at => Disc(at, HoleRadius));

	private const float HoleRadius = 2.2f;

	// The same way out, but not where a hole opens: closer in, still out of the hit in the middle. The first ones aren't known yet.
	private static Vector2 BesideHole(StratWorld w, Vector2 at)
	{
		const float CloseIn = 6.8f;
		var holes = ToCome(w);
		return holes.Count == 0 || holes.Exists(hole => Vector2.Distance(hole, at) < HoleRadius + 1f) ? At(Bearing(Center, at), CloseIn) : at;
	}

	// The way Kefka faces in Stomp-a-Mole: he already stands there for the line before.
	private static float? StompWay(StratWorld w) => w.Keep("stomp way", static w => w.Cast(47855, LookUponLast) is { } cast ? cast.Bearing : w.Clock > 310f ? KefkaWay(w) : null) is { } way ? Eighth(way) : null;
}
