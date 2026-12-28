// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P4.
internal static partial class FruStrats
{
	#region Darklit's Spirit Taker and tank baits

	/// <summary>Where you are in Darklit Dragonsong: in a tower or at a cone, which half, and which of the two there.</summary>
	/// <param name="Out">Of the two cones on a side, the one that goes far out for Spirit Taker.</param>
	private readonly record struct DarklitPlace(bool Tower, bool North, bool West, bool Out);

	/// <summary>
	/// Who goes where, from the chains: EU has healers and tanks left and DPS right, NA supports north and DPS south. Two linked players never
	/// share a tower, and the two waters end up in different halves: the one without a chain changes places with whoever is across.
	/// </summary>
	/// <param name="practice">AsuMech's EU party sorts two free DPS of a kind the other way round.</param>
	private static Dictionary<PartyPosition, DarklitPlace> DarklitPlaces(bool na, bool practice, Predicate<PartyPosition> chained,
		Func<PartyPosition, PartyPosition, bool> linked, Predicate<PartyPosition> water)
	{
		List<PartyPosition> supports = [H1, H2, MT, OT];
		List<PartyPosition> damage = [R1, R2, M1, M2];
		var one = supports.FindAll(chained);
		var two = damage.FindAll(chained);
		var restOne = supports.FindAll(p => !chained(p));
		var restTwo = (na && !chained(R1) && !chained(R2) ? [R2, R1, M1, M2] : !na && practice ? [R2, R1, M2, M1] : damage).FindAll(p => !chained(p));
		var places = new Dictionary<PartyPosition, DarklitPlace>();
		if (one.Count != 2 || two.Count != 2)
		{
			return places;
		}

		var sameRole = linked(one[0], one[1]);
		var box = sameRole && linked(one[0], two[0]);

		// The healer's partner in the north: the one without a link to them.
		var partner = box ? two[1] : sameRole ? two[0] : one[1];
		if (na && !sameRole)
		{
			partner = one[1];
		}

		places[one[0]] = new(true, true, true, false);
		places[partner] = new(true, true, false, false);

		// In the south EU has the tank or the second healer on the left, NA on the right.
		List<PartyPosition> row = na ? [R1, R2, M1, M2, MT, OT, H1, H2] : [H1, H2, MT, OT, M1, M2, R1, R2];
		var south = row.FindAll(p => chained(p) && p != one[0] && p != partner);
		places[south[0]] = new(true, false, true, false);
		places[south[1]] = new(true, false, false, false);

		var cones = new Dictionary<PartyPosition, (bool North, bool West)>
		{
			[restOne[0]] = (true, true),
			[restOne[1]] = na ? (true, false) : (false, true),
			[restTwo[0]] = na ? (false, true) : (true, false),
			[restTwo[1]] = (false, false),
		};
		var tower = Array.Find(Everyone, p => places.ContainsKey(p) && water(p));
		var free = Array.Find(Everyone, p => cones.ContainsKey(p) && water(p));
		if (places.ContainsKey(tower) && water(tower) && cones.TryGetValue(free, out var mine) && water(free) && mine.North == places[tower].North)
		{
			var across = Array.Find(Everyone, p => cones.TryGetValue(p, out var other) && other.West == mine.West && other.North != mine.North);
			(cones[free], cones[across]) = (cones[across], mine);
		}

		foreach (var (p, (north, west)) in cones)
		{
			var other = Array.Find(Everyone, o => o != p && cones.TryGetValue(o, out var at) && at.West == west);
			places[p] = new(false, north, west, GoesOut(na, p, other, north));
		}

		return places;
	}

	private static Vector2 DarklitSpot(DarklitPlace mine) => mine.Tower
		? new Vector2(mine.West ? 98f : 102f, mine.North ? 92f : 108f)
		: new Vector2(mine.West ? 96f : 104f, mine.North ? 98f : 102f);

	private static string DarklitWords(DarklitPlace mine) => mine.Tower ? "Take the tower" : "Bait the cone";

	/// <summary>Both water stacks on the half that isn't hit, everyone in their own half.</summary>
	/// <param name="side">1 in the east, -1 in the west.</param>
	private static Vector2 WaterSpot(bool north, float side) => new(100f + (side * 5f), north ? 95f : 108f);

	/// <summary>Where AsuMech's party spreads for Spirit Taker: the towers' four at the corners, the others in a row through the middle.</summary>
	private static Vector2 PracticePathSpot(bool na, PartyPosition p, Dictionary<PartyPosition, DarklitPlace> places)
	{
		var mine = places[p];
		if (mine.Tower)
		{
			return new(mine.West ? 92.7f : 107.3f, mine.North ? 91.9f : 108.1f);
		}

		if (na)
		{
			return new(mine.West ? IsSupport(p) ? 83.9f : 91.9f : IsSupport(p) ? 108.1f : 100f, 100f);
		}

		var first = Array.Find([M1, M2, R1, R2], o => places.TryGetValue(o, out var at) && !at.Tower);
		return new(IsHealer(p) ? 83.9f : IsTank(p) ? 91.9f : p == first ? 100f : 108.1f, 100f);
	}

	/// <summary>Out of the towers: everyone stays on their side.</summary>
	private static Vector2 PathSpot(bool north, bool west) => new(west ? 94.5f : 105.5f, north ? 93.5f : 109.3f);

	/// <summary>Those who baited a cone, in the row through the middle.</summary>
	private static Vector2 ConeSpot(bool na, bool west, bool far) => na
		? far ? west ? new(86.5f, 99.5f) : new(109.5f, 99.8f) : west ? new(94f, 101.5f) : new(101.5f, 101f)
		: far ? west ? new(87.3f, 98.7f) : new(112f, 99f) : west ? new(96.5f, 101f) : new(103.3f, 101f);

	/// <summary>Who of the two on a side goes far out: EU healers and ranged players, NA the supports. Both or neither: the northern one.</summary>
	private static bool GoesOut(bool na, PartyPosition p, PartyPosition other, bool north)
	{
		bool Far(PartyPosition o) => na ? IsSupport(o) : !IsTank(o) && !IsMelee(o);
		return Far(p) != Far(other) ? Far(p) : north;
	}

	/// <summary>Not into the middle before the first jump: the chains between the halves last until then, and break when they get short.</summary>
	/// <param name="side">1 when the baits are in the east, -1 in the west.</param>
	private static Vector2 SomberSpot(bool baits, bool second, float side, bool north) => baits
		? new(100f + (side * (second ? 13.5f : 17f)), second ? 102.5f : 101.5f)
		: second ? new(100f + (side * 1.5f), north ? 97.5f : 104f) : WaterSpot(north, side);

	private static string SomberWords(bool baits, bool second) => !baits ? second ? "Into the middle" : "Stay here" : second ? "Stay close to her" : "Tankbuster: far out";

	#endregion

	private static StratScene DarklitScene(bool na, Random random)
	{
		// The chains always go to a tank, a healer and two DPS.
		var a = random.Shuffled([random.Shuffled([MT, OT])[0], random.Shuffled([H1, H2])[0]]);
		var b = random.Shuffled(Damage);
		PartyPosition[] loop = random.Next(3) switch
		{
			0 => [a[0], a[1], b[0], b[1]],
			1 => [a[0], a[1], b[1], b[0]],
			_ => [a[0], b[0], a[1], b[1]],
		};
		bool Linked(PartyPosition x, PartyPosition y) => (Array.IndexOf(loop, x) - Array.IndexOf(loop, y)) % 2 != 0;

		// One water with a tether and one without.
		var waterTether = loop[random.Next(4)];
		var waterFree = random.Shuffled(Array.FindAll(Everyone, p => !loop.Contains(p)))[0];
		var places = DarklitPlaces(na, false, p => loop.Contains(p), Linked, p => p == waterTether || p == waterFree);
		bool IsNorth(PartyPosition p) => places[p].North;

		const string Script = Scripts + "P4_Darklit";
		StratStep Step(string title, int water, Func<PartyPosition, Vector2> spot)
		{
			var step = new StratStep(title);
			foreach (var p in Everyone)
			{
				step.Spots[p] = spot(p);
				step.Has[p] = (loop.Contains(p) ? "Tether" : "Bait a cone") + (p == waterTether || p == waterFree ? ", water" : string.Empty);
				if (water > 0 && (p == waterTether || p == waterFree))
				{
					step.Give(p, 2461, water);
				}
			}

			return step.WaterSeconds();
		}

		var towers = Step("Towers", 9, p => DarklitSpot(places[p])).Guide("Towers", p => DarklitWords(places[p]));
		towers.Shapes.Add(Circle(StratTone.Tower, new Vector2(100f, 92f), 4f));
		towers.Shapes.Add(Circle(StratTone.Tower, new Vector2(100f, 108f), 4f));
		for (var i = 0; i < 4; i++)
		{
			towers.Shapes.Add(Line(StratTone.Tether, towers.Spots[loop[i]], towers.Spots[loop[(i + 1) % 4]]));
		}

		foreach (var p in Array.FindAll(Everyone, p => !places[p].Tower))
		{
			towers.Shapes.Add(StratMap.Cone(StratTone.Cone, Center, towers.Spots[p], 60f, 20f));
		}

		towers.Script(Script, (me, m) =>
		{
			// The others' places are red.
			foreach (var at in (Vector2[])[new(100f, 92f), new(103f, 99f), new(103f, 101f), new(100f, 108f), new(97f, 101f), new(97f, 99f)])
			{
				var size = at.X == 100f ? 4f : 0.5f;
				var mine = places[me].Tower ? at.X == 100f && at.Y < 100f == places[me].North : at.X != 100f && at.X < 100f == places[me].West && at.Y < 100f == places[me].North;
				m.Add(mine ? Goal(at, size) : Ring(0xFF0000, at, size) with { Fill = Filled, Thick = 6f });
			}
		});
		// The two cones on the same side: one goes far out, one stays next to the middle.
		var spread = Step("Spirit Taker", 5, p => places[p] is { Tower: true } mine ? PathSpot(mine.North, mine.West) : ConeSpot(na, places[p].West, places[p].Out)).Guide("Spirit Taker", "Spread");
		foreach (var p in Everyone)
		{
			spread.AddOn(StratTone.Spread, p, 5f);
		}

		spread.Script(Script, static (_, m) => m.Add(Words(Center, "<< SPLIT >>", size: 4f)));

		// One half is hit; both stacks go to the other one.
		var x = random.Next(2) == 0 ? 105f : 95f;
		var stacks = Step("Stacks", 2, p => WaterSpot(IsNorth(p), x > 100f ? 1f : -1f)).Guide("Stacks", "Stack");
		stacks.Shapes.Add(Circle(StratTone.Stack, WaterSpot(true, x > 100f ? 1f : -1f), 6f));
		stacks.Shapes.Add(Circle(StratTone.Stack, WaterSpot(false, x > 100f ? 1f : -1f), 6f));
		stacks.Shapes.Add(Line(StratTone.Danger, new Vector2(x > 100f ? 90f : 110f, 80f), new Vector2(x > 100f ? 90f : 110f, 120f), 10f));

		stacks.Script(Script, (me, m) =>
		{
			m.Add(Words(Center, "<< STACK >>", size: 4f));
			m.Add(Goal(stacks.Spots[me], 1f));
		});
		stacks.Layout("P4 HallowedWings Left Right AOE", (_, m) => m.Add(Strip(0xFF0000, Center, new Vector2(x > 100f ? 80.28f : 119.72f, 100f), 25f)));

		// Gaia jumps at the farthest player and then at the closest one: the same tank both times, with an invulnerability.
		var gaia = new Vector2(100f, 105f);
		var side = x > 100f ? 1f : -1f;
		var far = Step("First tank bait", 0, p => SomberSpot(p == MT, false, side, IsNorth(p))).Guide("Somber 1", static p => SomberWords(p == MT, false));
		var close = Step("Second tank bait", 0, p => SomberSpot(p == MT, true, side, IsNorth(p))).Guide("Somber 2", static p => SomberWords(p == MT, true));
		far.AddOn(StratTone.Danger, MT, 8f);
		close.AddOn(StratTone.Danger, MT, 8f);
		if (na)
		{
			far.Script(Script, (me, m) =>
			{
				if (me == MT)
				{
					m.Add(Goal(new Vector2(x > 100f ? 118f : 82f, 100f), 1f));
				}
			});
		}

		var steps = new List<StratStep> { towers, spread, stacks, far.Draw(Marker(StratTone.Boss, gaia, "Gaia")), close.Draw(Marker(StratTone.Boss, new(100f + (side * 10f), 103f), "Gaia")) };
		return new StratScene("P4 Darklit Dragonsong", steps)
			.Case("You", p => loop.Contains(p) ? "Tether" : "No tether: cone")
			.Case("Water", p => p == waterTether || p == waterFree ? "On you" : "Not on you")
			.Case("Hallowed Wings", x > 100f ? "West half hit" : "East half hit");
	}

	#region Crystallize Time's moves

	private enum CrystalDebuff : byte
	{
		RedIce,
		RedWind,
		Eruption,
		BlueIce,
		Water,
		Holy,
	}

	/// <summary>
	/// What you have, which side you're on (1 east, -1 west; only for the reds), and whether the last hourglasses are in the northwest and
	/// southeast.
	/// </summary>
	private readonly record struct CrystalPlace(CrystalDebuff Has, int Side, bool Mirrored)
	{
		public bool Red => Has is CrystalDebuff.RedIce or CrystalDebuff.RedWind;

		/// <summary>The reds with the last hourglass on the other side of the north: their own goes off before it.</summary>
		public bool Early => Side < 0 != Mirrored;
	}

	// From here on the winds go to their heads, which the ices have hit by then.
	private const float WindsTurn = 110.9f;

	// When things go off on the phase's clock, the same within 0.1s in 60 kills (the waves a little less than half a second earlier, so there
	// is time to react): the hourglasses, then a strip of 10 yalms at a time from
	// each of the two walls.
	private const float SecondGlasses = 112.5f;
	private const float FirstGlasses = 107.4f;
	private const float WindsBlow = 110.4f;
	private const float HolyHits = 114.3f;
	private const float FirstWaveHalf = 118.5f;
	private const float SecondWaveKnown = 120.3f;
	private const float FirstWaveMiddle = 120.3f;
	private const float FirstWaveEnds = 122.4f;
	private const float LastGlasses = 117.5f;
	private const float FarPuddles = 121.5f;
	private const float SecondWaveHits = 122.7f;
	private const float SecondWaveHalf = 124.8f;

	/// <summary>The place in the order of rewinds, facing the wall the waves come from: light party 1 left, 2 right, tanks in front.</summary>
	private static Vector2 ReturnSpot(PartyPosition p, float corner) => Turn((IsTank(p), IsGroup1(p)) switch
	{
		(true, true) => new Vector2(88f, 92f),
		(true, false) => new Vector2(92f, 88f),
		(false, true) => new Vector2(91f, 93.5f),
		_ => new Vector2(93.2f, 91.15f),
	}, corner - 315f);

	/// <summary>
	/// Where to be in Crystallize Time from the debuffs to the return, as in 60 kills: always out of the next hourglass or wave with time
	/// to walk. Null: Splatoon's spot is fine.
	/// </summary>
	/// <param name="puddle">Where the head left the puddle you cleanse in, once it's there.</param>
	/// <param name="first">1 when the first wave comes from the east, -1 from the west, 0 when it isn't known yet.</param>
	/// <param name="second">1 when the second one comes from the south, -1 from the north, 0 when it isn't known yet.</param>
	/// <param name="busy">Whether you still have the claw (reds: hit a head) or the fang (blues: get a cleanse).</param>
	private static StratCue? CrystalMove(CrystalPlace mine, PartyPosition p, float clock, Vector2 you, Vector2? puddle, int first, int second, bool busy)
	{
		static StratCue To(float x, float z, string text) => new(new Vector2(100f + x, 100f + z), text);

		// First and second: towards the walls the waves come from.
		StratCue Wave(float a, float b, string text) => To(a * first, b * second, text);

		var ice = mine.Has == CrystalDebuff.RedIce;
		var wind = mine.Has == CrystalDebuff.RedWind;
		if (ice && busy && !(mine.Early && clock is >= WindsBlow and < HolyHits))
		{
			return To(12.3f * mine.Side, 0f, "Wait: the head comes to you");
		}

		if (wind && busy)
		{
			return clock < FirstGlasses ? To(11.7f * mine.Side, 15.4f, "Out of the hourglass")
				: clock < WindsTurn ? To(9.7f * mine.Side, 16.8f, "Wait here")
				: !mine.Early && clock < SecondGlasses ? To(5.6f * mine.Side, 17.4f, "Out of the hourglass")
				: To((mine.Early ? 7.5f : 6.8f) * mine.Side, mine.Early ? 10.3f : 10.8f, "Hit the head here");
		}

		if (ice && mine.Early && clock < SecondGlasses)
		{
			return To(18.8f * mine.Side, 2.4f, "Out of the hourglass");
		}

		if (ice && !mine.Early && clock < HolyHits)
		{
			return To(12.3f * mine.Side, -12.7f, "Stack");
		}

		if (!mine.Red && clock < HolyHits)
		{
			// The corner that is hit last. Eruption waits there alone, and the wind in the corner across throws the others over to it.
			var late = mine.Mirrored ? -1 : 1;
			return clock >= WindsBlow ? To(12.3f * late, -12.7f, "Stack")
				: mine.Has == CrystalDebuff.Eruption ? To(11.8f * late, -15.3f, "Alone here")
				: clock < FirstGlasses ? To(-11.8f * late, 14.9f, "Out of the hourglass")
				: To(-8.7f * late, 15.1f, "The wind throws you to the corner") with { Throw = new Vector2(100f + (12.3f * late), 87.3f) };
		}

		var half = wind ? 17f : -17f;
		if (first == 0)
		{
			return To(ice ? 5f * mine.Side : 0f, half, wind ? "South" : "North");
		}

		var cleanses = !mine.Red && busy;
		var pool = (puddle ?? CrystalPuddle(mine.Has)) - Center;
		var pa = pool.X * first;

		// The two puddles at the far wall go first: the wave gets there last.
		if (cleanses && pa < -10f && clock < FarPuddles)
		{
			return clock < LastGlasses ? To(-4.5f * first, half, "North, wait for the hourglass") : new(Center + pool, "Cleanse now");
		}

		if (clock < FirstWaveHalf)
		{
			return To(-1.2f * first, half, wind ? "South, wait for the wave" : "North, wait for the wave");
		}

		if (!busy && clock < FirstWaveEnds && (you.X - 100f) * first < -9f)
		{
			return To(-7.5f * first, Math.Clamp(you.Y - 100f, -10f, 10f), "Out of the last wave");
		}

		if (clock < SecondWaveKnown || second == 0)
		{
			return cleanses ? To(MathF.Max(3f, pa) * first, pool.Y > 5f ? -4f : -6f, "Cross behind the wave")
				: To(2.5f * first, MathF.CopySign(12f, half), "Cross behind the wave");
		}

		var (a, b) = ((you.X - 100f) * first, (you.Y - 100f) * second);
		var pb = pool.Y * second;

		// The furthest puddles from the return: there is just enough time for both.
		const string Hurry = "Cleanse, then run to your return";
		var hurries = !mine.Red && pb < -5f && pa < 0f;
		if (cleanses)
		{
			if (pb > 5f)
			{
				// It lies right where two strips meet: from behind it's clear of the second one.
				return clock < SecondWaveHits ? Wave(pa < 0f && clock < FirstWaveMiddle ? 1.2f : pa, 8f, "Wait for the wave") : Wave(pa, MathF.Max(10.5f, pb + 0.4f), "Cleanse from behind");
			}

			if (pa < -10f)
			{
				// Too late for the wave: the side of it that is clear of the next strip.
				return clock < FirstWaveEnds ? Wave(-9.5f, pb < 0f ? pb : 0.6f, "Wait for the wave") : Wave(pa + 0.4f, pb < 0f ? pb : pb - 0.7f, "Cleanse, then hurry");
			}

			return hurries ? Wave(pa + 0.5f, pb + 0.6f, Hurry) with { Flows = true } : pa > 10f ? Wave(pa, pb, "Cleanse") : Wave(pa + (pa < 0f ? 0.5f : 0f), pb + 0.5f, "Cleanse");
		}

		// From further away the walk takes long enough to start a little before it.
		if (clock >= SecondWaveHalf - (b < -5f ? 1f : 0f))
		{
			return new(ReturnSpot(p, Bearing(Center, Center + new Vector2(first, second))), hurries && clock < SecondWaveHalf + 1f ? Hurry : "Place your return") { Flows = hurries };
		}

		// Behind the second wave already, or still in front of it: only the strip between is hit next.
		return a < 0f && b is > -1f and <= 9f ? Wave(a, -1.8f, "Out of the next wave")
			: clock > SecondWaveHits && b > 9f ? Wave(3.5f, 11f, "Wait for the wave")
			: Wave(3.5f, -1.2f, "Wait for the wave");
	}

	/// <summary>Eruption west, blizzard southwest, water southeast, holy east.</summary>
	private static Vector2 CrystalPuddle(CrystalDebuff has) => has switch
	{
		CrystalDebuff.Eruption => new(87.5f, 98f),
		CrystalDebuff.BlueIce => new(92.5f, 110f),
		CrystalDebuff.Water => new(107.5f, 110f),
		_ => new(112.5f, 98f),
	};

	#endregion

	private static StratScene CrystallizeScene(Random random)
	{
		PartyPosition[] order = [H2, H1, OT, MT, M1, M2, R1, R2];
		var dealt = random.Shuffled(Everyone);
		var ice = Array.FindAll(order, p => p == dealt[0] || p == dealt[1]);
		var wind = Array.FindAll(order, p => p == dealt[2] || p == dealt[3]);
		var (eruption, blueIce, water, holy) = (dealt[4], dealt[5], dealt[6], dealt[7]);
		var has = new Dictionary<PartyPosition, string>
		{
			[ice[0]] = "Red, ice (west)",
			[ice[1]] = "Red, ice (east)",
			[wind[0]] = "Red, wind (west)",
			[wind[1]] = "Red, wind (east)",
			[eruption] = "Blue, eruption",
			[blueIce] = "Blue, ice",
			[water] = "Blue, water",
			[holy] = "Blue, holy",
		};

		bool IsIce(PartyPosition p) => ice.Contains(p);
		bool IsWind(PartyPosition p) => wind.Contains(p);
		bool IsBlue(PartyPosition p) => !IsIce(p) && !IsWind(p);
		bool IsWest(PartyPosition p) => p == ice[0] || p == wind[0];

		// The hourglasses: first north and south, last the pair in the northeast and southwest, or the other one when mirrored.
		var mirrored = random.Flip();
		Vector2 Flip(Vector2 v) => mirrored ? new Vector2(200f - v.X, v.Y) : v;
		static Vector2 Side(Vector2 east, bool west) => west ? new Vector2(200f - east.X, east.Y) : east;
		Vector2[] firstGlasses = [At(0f, 11f), At(180f, 11f)];
		Vector2[] nextGlasses = [Flip(At(300f, 11f)), Flip(At(120f, 11f))];
		Vector2[] lastGlasses = [Flip(At(60f, 11f)), Flip(At(240f, 11f))];

		// The reds with the last hourglass on their own side of the north go first, and the other ice stays in the north.
		bool Early(PartyPosition p) => IsWest(p) != mirrored;
		// The time since the debuffs came, with their lengths from logs.
		StratStep Step(string title, int past, Func<PartyPosition, Vector2> spot)
		{
			var step = new StratStep(title, spot);
			foreach (var p in Everyone)
			{
				void Left(uint status, int seconds)
				{
					if (seconds > past)
					{
						step.Give(p, status, seconds - past);
					}
				}

				Left(IsBlue(p) ? 3264u : 3263u, IsIce(p) ? 14 : IsWind(p) ? 19 : p == eruption ? 27 : 40);
				if (p == water)
				{
					Left(2461, 12);
				}
				else if (p == holy)
				{
					Left(2454, 17);
				}
				else
				{
					Left(IsWind(p) ? 2463u : p == eruption ? 2460u : 2462u, 14);
				}

				Left(4208, 33);
			}

			return step.Hold(p => has[p]).WaterSeconds();
		}

		const string Script = Scripts + "P4_Crystallize_Time";
		const string Traffic = "P4 - Crystallize traffic explosions ";
		static StratMark Alert(PartyPosition me, string text, StratWhen when = StratWhen.Always) => Words(me, text) with { When = when };

		void Glasses(StratStep step, Vector2[] at)
		{
			foreach (var glass in at)
			{
				step.Draw(Circle(StratTone.Danger, glass, 12f));
			}
		}

		// The layouts show them earlier than they go off.
		void Lights(StratStep step, Vector2[] at, string layout, StratWhen when = StratWhen.Always) => step.Layout(Traffic + layout,
			(_, m) => m.AddRange(Array.ConvertAll(at, glass => Ring(0xFF0000, glass, 12f) with { Fill = Filled, When = when })));

		// With their hitboxes: half as big once they were hit.
		void Heads(StratStep step, bool west, bool east, float x, float z, float radius)
		{
			foreach (var isWest in (bool[])[true, false])
			{
				if (isWest ? west : east)
				{
					var at = Side(new Vector2(x, z), isWest);
					step.Draw(Marker(StratTone.Fire, at, "Head"), Circle(StratTone.Fire, at, radius));
				}
			}
		}

		// Which reds still have their debuff, over their heads.
		void RedHints(StratStep step, StratWhen when) => step.Layout("P4 Red debuffs hint", (_, m) =>
		{
			foreach (var p in wind)
			{
				m.Add(Words(p, "Wind (SOUTHwest/east)", 0x0AFF00) with { Paper = 0xBF0000, Dim = 0.62f, When = when });
			}

			foreach (var p in ice)
			{
				m.Add(Words(p, "Ice (west/east)", 0x00FFF9) with { Paper = 0xB60000, Dim = 0.62f, When = when });
			}
		});

		// The heads leave a puddle where they're hit.
		Vector2[] puddles = [new(87.5f, 98f), new(92f, 110f), new(107.5f, 110f), new(112.5f, 98f)];
		PartyPosition[] cleansers = [eruption, blueIce, water, holy];
		void Puddles(StratStep step, Func<int, StratWhen?> when)
		{
			for (var i = 0; i < 4; i++)
			{
				if (when(i) is { } from)
				{
					var at = puddles[i];
					step.Draw(Circle(StratTone.Tower, at, 1f) with { When = from });
					step.Layout("P4 - cleanse puddle highlight", (_, m) => m.Add(Ring(0x0015FF, at, 1f) with { Fill = 0.5f, Thick = 4f, When = from }));
				}
			}
		}

		// Only for the eruption: how far its explosion goes from the two ices.
		void Explosions(PartyPosition me, List<StratMark> m, StratWhen when)
		{
			if (me == eruption)
			{
				m.Add(Ring(0xE800FF, puddles[0], 13f) with { Fill = 0.5f, When = when });
				m.Add(Ring(0xE800FF, puddles[3], 13f) with { Fill = 0.5f, When = when });
			}
		}

		var first = Step("The first hourglasses", 9, p => IsIce(p) ? Side(new(113f, 100f), IsWest(p))
			: IsWind(p) ? Side(new(112f, 115f), IsWest(p)) : Flip(p == eruption ? new(112f, 85f) : new(88f, 115f)));
		Glasses(first, firstGlasses);
		Lights(first, firstGlasses, "(Early tether)");
		Heads(first, true, true, 113f, 92f, 2f);
		RedHints(first, StratWhen.Always);
		first.Script(Script, (me, m) =>
		{
			m.Add(Goal(first.Spots[me], IsWind(me) ? 0.4f : 0.5f));
			Explosions(me, m, StratWhen.After);
		});

		var hit = Step("Ices take their heads, then the knockback", 13, p => IsIce(p) ? Side(new(112.3f, 100f), IsWest(p))
			: IsWind(p) ? Side(new(109.7f, 116.8f), IsWest(p)) : Flip(p == eruption ? new(112f, 85f) : new(91f, 115f)));
		Heads(hit, true, true, 112.5f, 98f, 2f);
		Lights(hit, nextGlasses, "(no tether)", StratWhen.After);
		RedHints(hit, StratWhen.Always);
		hit.AddOn(StratTone.Spread, eruption, 6f);
		foreach (var p in wind)
		{
			hit.Draw(Circle(StratTone.Tether, hit.Spots[p], 2f, "Wind") with { On = p });
		}

		hit.Script(Script, (me, m) =>
		{
			if (!IsBlue(me))
			{
				return;
			}

			m.Add(Goal(hit.Spots[me], 0.5f));
			Explosions(me, m, StratWhen.Always);
			if (me != eruption)
			{
				// Where the wind next to you sends you.
				m.Add(Strip(0x17FF00, hit.Spots[Array.Find(wind, Early)], Flip(new(112f, 85f))) with { Thick = 4f, When = StratWhen.After });
			}
		});
		hit.Guide("Heads", p => IsBlue(p) ? null : IsIce(p) ? "Wait: the head comes to you" : "Wait here").Hidden(Script);

		// Alxaal's own spots from here on, as in the fight: Splatoon's are late, and later on in the way of the waves.
		var corner = 45f + (random.Next(4) * 90f);
		var (firstWave, secondWave) = (corner < 180f ? 1 : -1, corner is 45f or 315f ? -1 : 1);
		CrystalPlace Place(PartyPosition p) => new(IsIce(p) ? CrystalDebuff.RedIce : IsWind(p) ? CrystalDebuff.RedWind
			: p == eruption ? CrystalDebuff.Eruption : p == blueIce ? CrystalDebuff.BlueIce : p == water ? CrystalDebuff.Water : CrystalDebuff.Holy,
			IsBlue(p) ? 0 : IsWest(p) ? -1 : 1, mirrored);
		StratCue? Move(PartyPosition p, float clock) => CrystalMove(Place(p), p, clock, Center + new Vector2(3f * firstWave, -2f * secondWave), null,
			clock > 113.8f ? firstWave : 0, clock > SecondWaveKnown ? secondWave : 0, IsBlue(p) || clock < (IsIce(p) ? 110.6f : 115f));
		StratStep Timed(string title, string key, int past, float clock) =>
			Step(title, past, p => Move(p, clock)?.At ?? Flip(new(112f, 86f))).Guide(key, p => Move(p, clock)?.Text).Hidden(Script);

		var middle = Timed("The hourglasses without a tether", "Dodge", 16, 112.3f);
		Glasses(middle, nextGlasses);
		Lights(middle, nextGlasses, "(no tether)");
		Heads(middle, true, true, 110.5f, 107f, 1f);
		Puddles(middle, static i => i is 0 or 3 ? StratWhen.Always : null);
		middle.Script(Script, (me, m) =>
		{
			if (IsBlue(me))
			{
				m.Add(Goal(middle.Spots[me], 1f));
			}
		});

		var pop = Timed("Winds take their heads", "Gather", 18, 114.4f);
		Heads(pop, true, true, 107.5f, 110f, 1f);
		Puddles(pop, static i => i is 0 or 3 ? StratWhen.Always : StratWhen.After);
		var late = Timed("The last hourglasses", "Gather", 20, 116.4f);
		Glasses(late, lastGlasses);
		Puddles(late, static _ => StratWhen.Always);
		Lights(pop, lastGlasses, "(Late tether)");
		Lights(late, lastGlasses, "(Late tether)");

		// The waves go 10 yalms at a time, first from the east or west wall, then from the north or south one.
		var firstWall = corner < 180f ? 90f : 270f;
		var secondWall = corner is 45f or 315f ? 0f : 180f;
		static void Wave(StratStep step, float wall, float from, StratWhen when) => step.Layout("P4 - Tidal Light",
			(_, m) => m.Add(Strip(0xFF0000, At(wall, 20f - from), At(wall, 10f - from), 20f) with { When = when }));

		var cross = Timed("Cross behind the first wave", "Cross", 23, 119.5f);
		cross.Draw(Arrow(StratTone.Ice, At(firstWall, 20f), At(firstWall, 8f)));
		Puddles(cross, static _ => StratWhen.Always);
		Wave(cross, firstWall, 20f, StratWhen.Always);

		var cleanse = Timed("Cleanses, between the waves", "Cleanse", 28, 124f);
		cleanse.Draw(Arrow(StratTone.Ice, At(secondWall, 20f), At(secondWall, 8f)));
		Puddles(cleanse, static _ => StratWhen.Always);
		Wave(cleanse, secondWall, 10f, StratWhen.Always);

		var rewind = new StratStep("Return", p => ReturnSpot(p, corner)).Guide("Return", "Place your return").Hidden(Script);
		foreach (var p in Everyone)
		{
			rewind.Give(p, 4208, 3);
		}

		rewind.Hold(p => has[p]).Draw(Arrow(StratTone.Ice, At(secondWall, 20f), At(secondWall, 8f)));
		Wave(rewind, secondWall, 20f, StratWhen.Before);
		Wave(rewind, secondWall, 30f, StratWhen.After);

		var split = new StratStep("Spirit Taker", p => LastTakerSpot(p, corner)).Guide("Last Spirit Taker", "Spread");
		foreach (var p in Everyone)
		{
			split.Give(p, 2452);
			split.AddOn(StratTone.Spread, p, 3f);
		}

		split.Script(Script, static (me, m) => m.Add(Alert(me, "Split")));
		return new StratScene("P4 Crystallize Time", [first, hit, middle, pop, late, cross, cleanse, rewind, split])
			.Case("Your debuffs", p => has[p])
			.Case("Last hourglasses", mirrored ? "NW and SE" : "NE and SW")
			.Case("Waves meet in the", Compass[(int)(corner / 45f)]);
	}

	/// <summary>
	/// Spirit Taker after Crystallize Time, before everyone is sent back: apart, between the corner you placed your return in and the
	/// middle.
	/// </summary>
	private static Vector2 LastTakerSpot(PartyPosition p, float corner)
	{
		var spot = Of(p, 17, -4.2f, 17, 4.2f, 9.5f, -4.5f, 9.5f, 4.5f, -2, -6.5f, -2, 6.5f, 2, -14, 2, 14);
		var way = At(corner, 1f) - Center;
		return Center + (way * spot.X) + (new Vector2(-way.Y, way.X) * spot.Y);
	}

	/// <summary>Where AsuMech's EU party spreads then: the tanks at the wall, the healers stay, the DPS towards the middle.</summary>
	private static Vector2 PracticeLastTaker(PartyPosition p, float corner)
	{
		var healers = corner is > 0f and < 90f ? new Vector4(-7f, 9.9f, -11.5f, 5f) : new Vector4(-5f, 11.5f, -9.9f, 7f);
		var spot = Of(p, -9.8f, 16.2f, -16.2f, 9.7f, healers.X, healers.Y, healers.Z, healers.W, 3.5f, 2.2f, -6.9f, -0.5f, -1.6f, 5.4f, -1.2f, -3.5f);
		return Turn(Center + spot, corner - 225f);
	}

	/// <summary>
	/// Akh Rhai lands on everyone and keeps hitting there. EU: together left of Shiva, MT with her on the right, then into the middle.
	/// NA: in the middle, then out in pairs.
	/// </summary>
	/// <param name="shiva">The way to her, clockwise from north.</param>
	private static Vector2 RhaiSpot(bool na, PartyPosition p, bool moves, float shiva) => na
		? moves ? Center + Of(p, 4.3f, -7f, 7f, -4.3f, -7f, -4.3f, -4.3f, -7f, 4.3f, 7f, 7f, 4.3f, -7f, 4.3f, -4.3f, 7f) : Center
		: moves ? Center : At(shiva + (p == MT ? 45f : -45f), 9.8f);

	private static string RhaiWords(bool na, bool moves) => !moves ? "Stack: bait the puddles" : na ? "Out of the middle" : "Into the middle";

	private static StratScene RhaiScene(bool na, Random random)
	{
		var shiva = random.Flip() ? 0f : 180f;
		StratStep Step(bool moves)
		{
			var step = new StratStep(moves ? "Akh Rhai: keep out" : "Akh Rhai: bait", p => RhaiSpot(na, p, moves, shiva)).Guide(moves ? "Move" : "Bait", RhaiWords(na, moves));
			step.Draw(Marker(StratTone.Boss, moves ? Center : At(shiva, 10f), "Shiva"), Circle(StratTone.Danger, RhaiSpot(na, H1, false, shiva), 4f));
			if (!na)
			{
				step.Draw(Circle(StratTone.Danger, RhaiSpot(na, MT, false, shiva), 4f));
			}

			return step;
		}

		return new StratScene("P4 Akh Rhai", [Step(false), Step(true)]).Case("Shiva is in the", shiva == 0f ? "North" : "South");
	}

	/// <summary>One tank takes a stack alone in the south, the OT first and the MT after Crystallize Time.</summary>
	private static Vector2 MornSpot(bool alone) => new(100f, alone ? 107.5f : 100f);

	private static string MornWords(bool alone) => alone ? "Akh Morn: you alone" : "Stack";

	private static StratScene MornScene(Random _)
	{
		StratStep Morn(PartyPosition alone, bool second)
		{
			var step = new StratStep(second ? "Akh Morn after Crystallize Time" : "Akh Morn", p => MornSpot(p == alone)).Guide(second ? "Akh Morn 2" : "Akh Morn", p => MornWords(p == alone));
			return step.Draw(Marker(StratTone.Boss, new(96f, 100f), "Shiva"), Marker(StratTone.Boss, new(104f, 100f), "Gaia"), Circle(StratTone.Stack, MornSpot(false), 4f), Circle(StratTone.Stack, MornSpot(true), 4f));
		}

		var afah = new StratStep("Morn Afah", static _ => MornSpot(false)).Guide("Morn Afah", "Everyone stacks");
		afah.Draw(Marker(StratTone.Boss, new(96f, 100f), "Shiva"), Marker(StratTone.Boss, new(104f, 100f), "Gaia"), Circle(StratTone.Stack, Center, 4f));
		return new StratScene("P4 Akh Morn and Morn Afah", [Morn(OT, false), Morn(MT, true), afah]);
	}
}
