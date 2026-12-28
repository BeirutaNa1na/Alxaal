// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P2: King Thordan.
internal static partial class DsrStrats
{
	private const uint Prey = 562;

	private static Vector2 MercyBait(PartyPosition p) => Center + Of(p, 0f, -5f, 0.6f, 5f, -0.6f, 5f, 0.6f, 5.6f, -0.6f, 5.6f, 0f, 5.3f, -0.6f, 6.2f, 0.6f, 6.2f);

	/// <summary>Out of the cones that go to where everyone stood: the closest way with room to both sides, clockwise when both are as far.</summary>
	private static float Clear(float you, List<float> cones)
	{
		var (best, room) = (you, 0f);
		for (var turn = 0f; turn < 180f; turn += 5f)
		{
			foreach (var way in (ReadOnlySpan<float>)[you + turn, you - turn])
			{
				var close = 360f;
				foreach (var cone in cones)
				{
					close = MathF.Min(close, MathF.Abs(Apart(way, cone)));
				}

				if (close >= 28f)
				{
					return way;
				}

				if (close > room)
				{
					(best, room) = (way, close);
				}
			}
		}

		return best;
	}

	/// <summary>Where to go when the cones are aimed at these spots.</summary>
	private static Vector2 MercyMove(Vector2 you, List<float> cones) => At(Clear(Bearing(Center, you), cones), Math.Clamp(Vector2.Distance(you, Center), 4f, 7f));

	private static StratScene MercyScene(Random random)
	{
		var bait = new StratStep("Party behind, tank in front: a cone goes to everyone", MercyBait).Guide("Bait", static p => p == MT ? "Keep him north" : "Stack behind him");
		var cones = new List<Vector2>(bait.Spots.Values).ConvertAll(static at => Bearing(Center, at));
		var move = new StratStep("Off to the side, out of the cones", p => MercyMove(bait.Spots[p], cones)).Guide("Move", "Out of the cones");
		foreach (var step in (StratStep[])[bait, move])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Thordan"));
		}

		foreach (var p in Everyone)
		{
			bait.Draw(Cone(StratTone.Shown, Center, bait.Spots[p], 30f, 30f));
			move.Draw(Cone(StratTone.Danger, Center, bait.Spots[p], 30f, 30f));
		}

		bait.Layout("DSRv2 P2 Ascalon's Mercy Concealed", (_, m) =>
		{
			foreach (var p in Everyone)
			{
				m.Add(Wedge(0xFF0000, Center, Bearing(Center, bait.Spots[p]), 40f, 30f, 0.3f));
			}
		});
		move.Layout("DSRv2 P2 Ascalon's Mercy Concealed 2 ", (_, m) =>
		{
			foreach (var p in Everyone)
			{
				m.Add(Wedge(0xFF0000, Center, Bearing(Center, bait.Spots[p]), 32f, 30f, 0.3f));
			}
		});
		return new StratScene("P2 Ascalon's Mercy Concealed", [bait, move]);
	}

	/// <summary>The end of the free line your light party goes to: 1 at a number, 2 at a letter.</summary>
	private static float StrengthSide(PartyPosition p, float free) => IsFirst(p) ? free + 180f : free;

	// NAUR has the tanks inside, LPDU the healers. The melee stand clockwise at the wall, the ranged the other way.
	private static Vector2 StrengthSpread(bool na, PartyPosition p, float free, Vector2 guerrique)
	{
		var side = StrengthSide(p, free);
		if (!(na ? IsTank(p) : IsHealer(p)))
		{
			return At(side + (p is M1 or M2 ? 17f : p is R1 or R2 ? -17f : 0f), 20f);
		}

		var far = 12.8f;
		while (Vector2.Distance(At(side, far), guerrique) < 6.5f)
		{
			far += 0.5f;
		}

		return At(side, far);
	}

	private static Vector2 StrengthBait(PartyPosition p, float free) => At(StrengthSide(p, free), 3f + (0.4f * ((int)p / 2)));

	/// <summary>Guerrique's rings are 6 yalms wide each: until the second one went off, stay just outside of it, unless you start inside.</summary>
	private static Vector2 StrengthWait(bool na, PartyPosition p, float free, Vector2 guerrique)
	{
		var (spread, bait) = (StrengthSpread(na, p, free, guerrique), StrengthBait(p, free));
		if (Vector2.Distance(spread, guerrique) < 12f)
		{
			return bait;
		}

		var (spot, step) = (spread, Vector2.Normalize(bait - spread) * 0.5f);
		while (Vector2.Distance(spot + step, guerrique) > 13f && Vector2.Distance(spot, bait) > 1f)
		{
			spot += step;
		}

		return spot;
	}

	private static StratScene StrengthScene(bool na, Random random)
	{
		// Of the four lines through the middle one stays free. Light party 1 goes to its end at a number, 2 to the one at a letter.
		var free = random.Next(4) * 45f;
		var guerrique = random.Next(4) * 90f;
		var center = At(guerrique, 7f);
		var spread = new StratStep("Spread on the line without a dragoon", p => StrengthSpread(na, p, free, center)).Guide("Spread", "Spread here");
		var bait = new StratStep("In past the rings, stack close to the middle", p => StrengthBait(p, free)).Guide("Bait", "In, stack");
		var cones = new List<Vector2>(bait.Spots.Values).ConvertAll(static at => Bearing(Center, at));
		var turn = new StratStep("Cones where you stood: turn clockwise", p => MercyMove(bait.Spots[p], cones)).Guide("Turn", "Out of the cones");
		foreach (var way in (float[])[0f, 45f, 90f, 135f])
		{
			if (way != free)
			{
				var from = way + (random.Flip() ? 180f : 0f);
				spread.Draw(Line(StratTone.Danger, At(from, 23f), At(from + 180f, 23f), 8f));
				spread.Layout("DSRv2 P2 Strength Divebombs", (_, m) => m.Add(Strip(0xFF0000, At(from, 23f), At(from + 180f, 23f), 8f, 0.5f)));
			}
		}

		foreach (var p in Everyone)
		{
			spread.AddOn(StratTone.Lightning, p, 5f);
			bait.Draw(Cone(StratTone.Shown, Center, bait.Spots[p], 30f, 30f));
			turn.Draw(Cone(StratTone.Danger, Center, bait.Spots[p], 30f, 30f));
		}

		spread.Draw(Circle(StratTone.Danger, center, 6f));
		bait.Draw(Donut(StratTone.Danger, center, 12f, 18f), Marker(StratTone.Boss, Center, "Thordan"));
		turn.Draw(Donut(StratTone.Danger, center, 18f, 24f), Marker(StratTone.Boss, Center, "Thordan"));
		foreach (var step in (StratStep[])[spread, bait, turn])
		{
			step.Draw(Marker(StratTone.Boss, center, "Guerrique"));
		}

		spread.Layout("DSRv2 P2/P5 Heavy impact rings", (_, m) => m.Add(Ring(0xFF0000, center, 6f) with { Fill = Filled }));
		bait.Layout("DSRv2 P2/P5 Heavy impact rings", (_, m) => m.Add(Band(0xFF0000, center, 12f, 18f) with { Fill = 0.5f }));
		turn.Layout("DSRv2 P2/P5 Heavy impact rings", (_, m) => m.Add(Band(0xFF0000, center, 18f, 24f) with { Fill = 0.5f }));
		return new StratScene("P2 Strength of the Ward 1", [spread, bait, turn])
			.Case("Free line", $"{Point(free)} to {Point(free + 180f).ToLowerInvariant()}")
			.Case("Guerrique", Point(guerrique));
	}

	// The main tank starts at the left paladin and crosses to Thordan's right, the off tank the other way round.
	private static Vector2 LeapTank(PartyPosition p, float land, bool crossed)
	{
		var side = p == MT ? 1f : -1f;
		return crossed ? At(land + (17.2f * side), 20.4f) : At(land - (95f * side), 6.3f);
	}

	/// <summary>Where the three blue marks go, left, across and right, which nobody's guide assigns; or the others, close together in front of him.</summary>
	private static Vector2[] LeapSpots(float land, bool leaps) => leaps
		? [At(land + 264f, 20f), At(land + 180f, 20f), At(land + 96f, 20f)]
		: [At(land - 1.5f, 19.5f), At(land, 19.5f), At(land + 1.5f, 19.5f)];

	private static Vector2 LeapSpot(float land, bool leaps, int place) => LeapSpots(land, leaps)[place];

	private static Vector2[] LeapTowers(float land, bool leaps) => leaps
		? [At(land + 270f, 12f), At(land + 180f, 12f), At(land + 90f, 12f)]
		: [At(land - 45f, 12f), At(land, 12f), At(land + 45f, 12f)];

	private static string LeapWords(bool tank, bool leaps, int step) => tank ? step == 0 ? "Wait for your tether" : "Take it here, away from others"
		: step == 2 ? "Your tower" : leaps ? "Your blue mark, alone" : "Stack here";

	private static StratScene LeapScene(Random random)
	{
		var land = random.Next(8) * 45f;
		var thordan = At(land, 23f);
		var order = random.Shuffled(H1, H2, M1, M2, R1, R2);
		PartyPosition[] leaps = order[..3];
		PartyPosition[] stack = order[3..];
		var first = order[3..5];
		Array.Sort(leaps);
		Array.Sort(stack);
		bool Leaps(PartyPosition p) => leaps.Contains(p);
		int Place(PartyPosition p) => Math.Max(Array.IndexOf(leaps, p), Array.IndexOf(stack, p));
		var start = new StratStep("Blue marks left, across and right, tanks at the paladins, others in front of Thordan", p => IsTank(p) ? LeapTank(p, land, false) : LeapSpot(land, Leaps(p), Place(p)))
			.Guide("Start", p => LeapWords(IsTank(p), Leaps(p), 0));
		var cross = new StratStep("Tanks take the tethers and cross to Thordan's sides", p => IsTank(p) ? LeapTank(p, land, true) : LeapSpot(land, Leaps(p), Place(p)))
			.Guide("Cross", p => LeapWords(IsTank(p), Leaps(p), 1));
		var towers = new StratStep("Towers: marks go straight in, others take the three in front", p => IsTank(p) ? LeapTank(p, land, true) : LeapTowers(land, Leaps(p))[Place(p)])
			.Guide("Towers", p => LeapWords(IsTank(p), Leaps(p), 2));
		foreach (var step in (StratStep[])[start, cross, towers])
		{
			step.Draw(Marker(StratTone.Boss, thordan, "Thordan"));
		}

		foreach (var step in (StratStep[])[start, cross])
		{
			step.Hold(p => leaps.Contains(p) ? "Skyward Leap" : null);
			step.Draw(Marker(StratTone.Boss, At(land + 120f, 10f), "Paladin"), Marker(StratTone.Boss, At(land + 240f, 10f), "Paladin"));
			step.Layout("DSR P2 Strength Positions", (_, m) =>
			{
				foreach (var (x, y) in ((float, float)[])[(6.3f, 3.25f), (-6.3f, 3.25f), (0f, 2.5f), (0f, 43f), (20f, 26f), (-20f, 26f)])
				{
					m.Add(Ring(0x0000FF, Facing(thordan, land + 180f, x, y), 0.3f) with { Thick = 4f, Fill = Filled });
				}
			});
		}

		start.Layout("DSR P2 Thordan Jump Tether", (_, m) => m.Add(Ring(0x000EFF, thordan, 0f).Led() with { Thick = 19.9f, When = StratWhen.Before }));
		start.Tether(At(land + 120f, 10f), first[0]);
		start.Tether(At(land + 240f, 10f), first[1]);
		foreach (var p in (PartyPosition[])[MT, OT])
		{
			var knight = At(land + (p == MT ? 240f : 120f), 10f);
			cross.Draw(Line(StratTone.Danger, knight, cross.Spots[p], 4f) with { On = p });
			cross.Tether(knight, p);
		}

		foreach (var p in leaps)
		{
			cross.AddOn(StratTone.Spread, p, 24f);
		}

		cross.AddOn(StratTone.Stack, stack[random.Next(3)], 8f);
		foreach (var way in (float[])[0f, 90f, 180f, 270f])
		{
			cross.Draw(Circle(StratTone.Danger, At(land + way, 9f), 9f), Circle(StratTone.Danger, At(land + way + 45f, 18f), 9f));
		}

		foreach (var way in (float[])[270f, 180f, 90f, 315f, 0f, 45f])
		{
			towers.Draw(Circle(StratTone.Tower, At(land + way, 12f), 3f));
		}

		return new StratScene("P2 Strength of the Ward 2", [start, cross, towers])
			.Case("Thordan lands", Point(land))
			.Case("Your blue mark", p => IsTank(p) ? "None, you take a tether" : leaps.Contains(p) ? "Yes" : "No");
	}

	/// <summary>
	/// Light party 1 goes away from the Dark Knight, 2 behind him. One sword has to be away and two swords behind: whoever stands wrong
	/// swaps with their partner. NAUR's guide sends the whole light party of the one sword away, but NA kills play it like this too.
	/// </summary>
	private static bool PlungeAway(PartyPosition p, PartyPosition one, PartyPosition two) =>
		p == one || (p != two && (Partner(p) == two || (Partner(p) != one && IsFirst(p))));

	private static Vector2 PlungeSpot(PartyPosition p, float knight, bool away, float sign, bool dodge) =>
		At((away ? knight + 180f : knight) + (sign * (dodge ? 32f : 11.5f)) + ((((int)p / 2) - 1.5f) * 1.5f), 20f);

	private static string PlungeWords(bool away, bool dodge) => dodge ? "Follow the paladins, look away" : $"{(away ? "Away from the Dark Knight" : "Behind the Dark Knight")}, look away";

	private static StratScene PlungeScene(Random random)
	{
		var knight = 45f + (random.Next(4) * 90f);
		var clockwise = random.Flip();
		var sign = clockwise ? 1f : -1f;
		var thordan = random.Next(8) * 45f;
		var eye = thordan + (45f * (1 + random.Next(7)));
		var swords = random.Shuffled(Everyone)[..2];

		bool Away(PartyPosition p) => PlungeAway(p, swords[0], swords[1]);
		var drk = At(knight, 15f);
		var start = new StratStep("One group behind the Dark Knight, one opposite, on the paladins' side: look away from both", p => PlungeSpot(p, knight, Away(p), sign, false))
			.Guide("Start", p => PlungeWords(Away(p), false));
		var dodge = new StratStep("Follow the paladins' turn, away from the spheres", p => PlungeSpot(p, knight, Away(p), sign, true)).Guide("Dodge", p => PlungeWords(Away(p), true));

		// Each paladin charges three times; the other one takes the same way from the opposite side.
		Vector2[] path = [Off(5f * sign, 0f), Off(0f, 21f), Off(-19.4f * sign, -8f), Off(14.8f * sign, -14.8f)];
		foreach (var step in (StratStep[])[start, dodge])
		{
			step.Hold(p => p == swords[0] ? "One sword" : p == swords[1] ? "Two swords" : null);
			step.Draw(Marker(StratTone.Boss, drk, "Zephirin"), Marker(StratTone.Boss, At(thordan, 23.5f), "Thordan"));
			step.AddOn(StratTone.Stack, swords[0], 6f);
			step.AddOn(StratTone.Stack, swords[1], 6f);
			for (var i = 0; i < 3; i++)
			{
				step.Draw(Arrow(StratTone.Shown, path[i], path[i + 1]), Arrow(StratTone.Shown, Turn(path[i], 180f), Turn(path[i + 1], 180f)));
			}

			step.Layout("DSR P2 Sanctity DRK Tether", (_, m) => m.Add(Ring(0x0000FF, drk, 0f).Led() with { Thick = 5f }));
			step.Layout("DSR P2 Sanctity DRK Starting Spots", (_, m) =>
			{
				foreach (var (x, y) in ((float, float)[])[(4f, -5f), (-4f, -5f), (4f, 35f), (-4f, 35f)])
				{
					m.Add(Ring(0x000DFF, Facing(drk, knight + 180f, x, y), 0.5f) with { Thick = 5f, Fill = Filled });
				}
			});
			step.Layout("◆絶竜詩【P2】Sanctity brightsphere safespots 聖杖/MK-SE2", (_, m) =>
			{
				// Two on each side of the four corners and the four sides.
				foreach (var spot in (float[])[9.4f, 34.8f, 54.1f, 80.5f, 99.4f, 125.1f, 144.3f, 170.4f, 189.4f, 215.3f, 234.2f, 260.6f, 279.5f, 305.4f, 324.3f, 350.4f])
				{
					m.Add(Ring(0xABFF00, At(spot, 20.1f), 0.2f) with { Thick = 4f, Fill = Filled });
				}
			});
			var second = step == dodge;
			step.Script(Scripts + "P2_Sanctity_Of_The_Ward_First", (me, m) =>
			{
				var (x, y) = (Away(me), second) switch
				{
					(false, false) => clockwise ? (-3.24f, -5f) : (3.52f, -5f),
					(false, true) => clockwise ? (-11.82f, -1.54f) : (11.74f, -1.44f),
					(true, false) => clockwise ? (3.24f, 35f) : (-3.44f, 35f),
					_ => clockwise ? (11.84f, 31.5f) : (-11.68f, 31.4f),
				};
				m.Add(Ring(Attention, Facing(drk, knight + 180f, x, y), 0.5f).Led() with { Thick = 5f });
				m.Add(Words(Center, clockwise ? "←←←" : "→→→", 0xFFFFFF, 5f));
			});
		}

		start.Layout("DSR P2 Sanctity PLD Arrows", (_, m) =>
		{
			for (var paladin = 0; paladin < 2; paladin++)
			{
				var at = Turn(path[0], paladin * 180f);
				var way = Bearing(at, Turn(path[1], paladin * 180f));
				m.Add(Strip(0x0000FF, at, Facing(at, way, 0f, 4f)) with { Thick = 10f });
				m.Add(Strip(0x0000FF, Facing(at, way, 0.5f, 1.5f), Facing(at, way, 0f, 4f)) with { Thick = 10f });
				m.Add(Strip(0x0000FF, Facing(at, way, -0.5f, 1.5f), Facing(at, way, 0f, 4f)) with { Thick = 10f });
			}
		});
		foreach (var step in (StratStep[])[start, dodge])
		{
			step.LookAway(At(thordan, 23.5f), At(eye, 23.5f));
		}

		return new StratScene("P2 Sanctity of the Ward 1", [start, dodge])
			.Case("Your swords", p => p == swords[0] ? "One" : p == swords[1] ? "Two" : "None")
			.Case("Paladins turn", clockwise ? "Clockwise" : "Counterclockwise")
			.Case("Dark Knight", Point(knight));
	}

	private static Vector2 MeteorHome(float way, PartyPosition p) => At(way + (IsSupport(p) ? -4f : 4f), 11f);

	/// <summary>
	/// Sanctity of the Ward 2: who goes where with these two meteors and these first towers. Walls: per cardinal the towers at the wall,
	/// as degrees to its side; middle: the ones further in.
	/// </summary>
	private sealed class MeteorPlan
	{
		private readonly PartyPosition[] _hit;

		public MeteorPlan(PartyPosition[] hit, Dictionary<float, float[]> walls, float[] middle)
		{
			_hit = hit;

			// Meteors go north and south, clockwise, and past one that is there already. The same role there takes the spot they left.
			foreach (var p in Everyone)
			{
				Side[p] = HomeCardinal(p);
			}

			foreach (var p in hit)
			{
				var from = Side[p];
				if (from is 0f or 180f)
				{
					continue;
				}

				var to = (from + 90f) % 360f;
				if (Array.Exists(hit, other => other != p && HomeCardinal(other) == to))
				{
					to = (to + 180f) % 360f;
				}

				var moved = Array.Find(Everyone, other => Wall(other) && Side[other] == to);
				Side[moved] = from;
				Side[p] = to;
			}

			// The meteors' role: the tower on the cardinal first; the two meteors straight across from each other when they can.
			if (walls.Count < 4)
			{
				return;
			}

			var across = Array.FindIndex(walls[0f], n => Array.Exists(walls[180f], s => s == n));
			float Mine(float quarter) => across >= 0 && quarter is 0f or 180f ? walls[0f][across] : walls[quarter][0];
			var going = new List<PartyPosition>();
			foreach (var quarter in walls.Keys)
			{
				var other = Array.Find(Everyone, p => !Wall(p) && Side[p] == quarter);
				First[Array.Find(Everyone, p => Wall(p) && Side[p] == quarter)] = (quarter + Mine(quarter), false);
				var second = Array.FindIndex(walls[quarter], way => way != Mine(quarter));
				if (second >= 0)
				{
					First[other] = (quarter + walls[quarter][second], false);
				}
				else
				{
					going.Add(other);
				}
			}

			// The ones going in each take the closest clockwise from their side.
			var free = new List<float>(middle);
			while (going.Count > 0 && free.Count > 0)
			{
				var best = (Who: going[0], Way: free[0], Far: 999f);
				foreach (var p in going)
				{
					foreach (var way in free)
					{
						var far = (way - Side[p] + 360f) % 360f;
						if (far < best.Far)
						{
							best = (p, way, far);
						}
					}
				}

				First[best.Who] = (best.Way, true);
				going.Remove(best.Who);
				free.Remove(best.Way);
			}
		}

		/// <summary>The cardinal each one is at, once the meteors swapped.</summary>
		public Dictionary<PartyPosition, float> Side { get; } = [];

		public Dictionary<PartyPosition, (float Way, bool In)> First { get; } = [];

		public bool Runs(PartyPosition p) => _hit.Contains(p);

		/// <summary>The role that got the meteors takes the towers at the wall.</summary>
		public bool Wall(PartyPosition p) => IsSupport(p) == IsSupport(_hit[0]);

		public float SecondWay(PartyPosition p) => Runs(p) ? Side[p] + 180f : Wall(p) ? Side[p] : Side[p] + 45f;

		/// <summary>The second tower. AsuMech's fire on the diagonals still burns up to 19 yalms out when they hit; real groups stand in the middle.</summary>
		public Vector2 SecondTower(PartyPosition p, bool practice) => At(SecondWay(p), practice && !Runs(p) && !Wall(p) ? 19.5f : 18f);

		public Vector2 Soak(PartyPosition p) => At(First[p].Way, First[p].In ? 4.5f : 18f);

		/// <summary>After the first towers. Part: how far along the run is, 0 to 1.</summary>
		public Vector2 Run(PartyPosition p, float part)
		{
			if (!Runs(p))
			{
				// From a tower at the wall: first to the cardinal, until the ice on the way has faded.
				return !Wall(p) && !First[p].In && part < 0.25f ? At(Side[p], 18f) : At(SecondWay(p), Wall(p) ? 18.5f : First[p].In ? 2.3f : 19.5f);
			}

			var start = Side[p] + Apart(First[p].Way, Side[p]);
			return At(start + ((Side[p] + 180f - start) * part), 19.5f);
		}

		public string SwapWords(PartyPosition p) => Runs(p) ? "Your meteor's spot" : Side[p] == HomeCardinal(p) ? "Stay" : "Swap here";

		private bool Thrown(PartyPosition p) => !Runs(p) && !Wall(p) && First[p].In;

		/// <summary>Where the knockback takes those who start in the middle.</summary>
		public Vector2? Throw(PartyPosition p, bool practice) => Thrown(p) ? SecondTower(p, practice) : null;

		public string RunWords(PartyPosition p) => Runs(p) ? "Run along the wall" : Thrown(p) ? "Knockback from here" : "Next tower";
	}

	private static StratScene MeteorScene(Random random)
	{
		var supports = random.Flip();
		PartyPosition[] group = supports ? [MT, OT, H1, H2] : [M1, M2, R1, R2];
		var hit = random.Shuffled(group)[..2];

		// Two towers per quarter: both at the wall, or one there and one further in.
		var quarters = random.Shuffled(0f, 90f, 180f, 270f);
		var inside = random.Next(5) < 3 ? 2 : 3;
		var walls = new Dictionary<float, float[]>();
		for (var i = 0; i < 4; i++)
		{
			walls[quarters[i]] = random.Shuffled(-30f, 0f, 30f)[..(i < inside ? 1 : 2)];
			Array.Sort(walls[quarters[i]], static (a, b) => TowerOrder(a).CompareTo(TowerOrder(b)));
		}

		var middle = random.Shuffled(45f, 135f, 225f, 315f)[..inside];

		var plan = new MeteorPlan(hit, walls, middle);
		var (side, first) = (plan.Side, plan.First);
		bool Runs(PartyPosition p) => hit.Contains(p);
		bool Wall(PartyPosition p) => plan.Wall(p);
		float Second(PartyPosition p) => plan.SecondWay(p);
		var home = new StratStep("Pairs on the cardinals: two meteors on one role", p => MeteorHome(HomeCardinal(p), p)).Guide("Pairs", "Your pair's spot");
		var swap = new StratStep("Meteors north and south, the one there takes their spot", p => MeteorHome(side[p], p)).Guide("Meteors", plan.SwapWords);
		var soak = new StratStep("First towers: the meteors' role at the wall", plan.Soak).Guide("Towers", "Your tower");
		var run = new StratStep("Meteors run clockwise along the wall, others to their next tower",
			p => plan.Run(p, 0.75f)).Guide("Run", plan.RunWords, 14f).Throw(p => plan.Throw(p, false));
		var end = new StratStep("Knockback into the second towers", p => At(Second(p), 18f)).Guide("Second towers", "Your tower", 14f);
		var steps = new List<StratStep> { home, swap, soak, run, end };
		foreach (var step in steps)
		{
			step.Hold(p => Runs(p) ? "Meteor" : null);
			foreach (var p in hit)
			{
				if (step != end)
				{
					step.Give(p, Prey, step == home ? 25 : step == swap ? 20 : step == soak ? 12 : 5);
				}
			}
		}

		foreach (var quarter in quarters)
		{
			swap.Draw(Circle(StratTone.Ice, At(quarter, 10f), 7f));
			foreach (var way in walls[quarter])
			{
				soak.Draw(Circle(StratTone.Tower, At(quarter + way, 18f), 3f));
			}
		}

		foreach (var way in middle)
		{
			soak.Draw(Circle(StratTone.Tower, At(way, 6f), 3f));
		}

		for (var way = 0f; way < 360f; way += 45f)
		{
			run.Draw(Circle(StratTone.Tower, At(way, 18f), 3f) with { When = StratWhen.After });
			end.Draw(Circle(StratTone.Tower, At(way, 18f), 3f));
		}

		run.Draw(Marker(StratTone.Boss, Center, "Grinnaux"));
		foreach (var p in Everyone)
		{
			if (Runs(p))
			{
				for (var drop = 0; drop < 7; drop++)
				{
					run.Draw(Circle(StratTone.Object, plan.Run(p, 0.75f * drop / 6f), 1.5f));
				}
			}
			else if (first[p].In)
			{
				run.Draw(Arrow(StratTone.Shown, At(Second(p), 2.3f), At(Second(p), 18f)));
			}
		}

		// What the script calls your towers: the one on the cardinal or any at that wall, for the others the rest or the middle ones.
		List<Vector2> Towers(PartyPosition p)
		{
			var way = side[p];
			var on = walls[way].Contains(0f);
			if (Wall(p))
			{
				return on ? [At(way, 18f)] : new List<Vector2>(Array.ConvertAll(walls[way], w => At(way + w, 18f)));
			}

			return walls[way].Length > 1
				? new List<Vector2>(Array.ConvertAll(Array.FindAll(walls[way], w => w != 0f), w => At(way + w, 18f)))
				: new List<Vector2>(Array.ConvertAll(middle, w => At(w, 6f)));
		}

		// It guesses from where you stand, so Alxaal's spot is always there too.
		const string script = Scripts + "P2_Sanctity_Of_The_Ward_Second";
		foreach (var step in (StratStep[])[swap, soak, run, end])
		{
			_ = step.Aside(script);
		}

		swap.Script(script, (me, m) =>
		{
			if (HomeCardinal(me) is 0f or 180f && Wall(me) && !Runs(me) && side[me] != HomeCardinal(me))
			{
				m.Add(Ring(0x00FF15, At(side[me], 9.5f), 3f, "ADJUST").Led() with { Thick = 8f, Dim = 1f, When = StratWhen.Before });
			}
		});
		soak.Script(script, (me, m) =>
		{
			foreach (var tower in Towers(me))
			{
				m.Add(Ring(Bait, tower, 0.35f).Led() with { Thick = 5f, Fill = Filled });
			}
		});
		foreach (var step in (StratStep[])[soak, run])
		{
			step.Script(script, (me, m) =>
			{
				if (!Runs(me))
				{
					return;
				}

				var from = first[me].Way;
				var length = (first[hit[0] == me ? hit[1] : hit[0]].Way - from + 720f) % 360f;
				for (var part = 0; part < 7; part++)
				{
					m.Add(Strip(0x00FF3A, At(from + (length * part / 7f), 20f), At(from + (length * (part + 1) / 7f), 20f)) with { Thick = 3f, HeadTo = true });
				}
			});
		}

		foreach (var step in (StratStep[])[run, end])
		{
			step.Script(script, (me, m) =>
			{
				if (!Wall(me))
				{
					m.Add(Ring(Bait, At(side[me] + 45f, 4.24f), 0.35f).Led() with { Thick = 5f, Fill = Filled });
					m.Add(Ring(Bait, At(side[me] + 45f, 19.8f), 0.35f).Led() with { Thick = 5f, Fill = Filled });
				}
				else if (!Runs(me) || step == end)
				{
					m.Add(Ring(Bait, At(Second(me), 19f), 0.35f).Led() with { Thick = 5f, Fill = Filled });
				}
			});
		}

		return new StratScene("P2 Sanctity of the Ward 2", steps)
			.Case("Meteors on", supports ? "Tanks and healers" : "DPS")
			.Case("Your meteor", p => Runs(p) ? "Yes" : "No")
			.Case("You start", p => side[p] == HomeCardinal(p) ? $"{Side(side[p])}, as always" : $"{Side(side[p])}, after the swap");
	}

	private static StratScene SwingScene(Random random)
	{
		var thordan = Off(0f, -9f);
		var steps = new List<StratStep>();
		var words = new List<string>();
		for (var i = 0; i < 2; i++)
		{
			var faces = 180f + (random.Next(5) * 20f) - 40f;
			var right = random.Flip();
			var turn = right ? 60f : -60f;
			words.Add(right ? "Right" : "Left");
			Vector2 From(float way, float far) => thordan + (At(way, far) - Center);
			var behind = new StratStep(i == 0 ? "Stack behind Thordan, watch his weapon" : "Behind him again", p => Near(From(faces + 180f, 2.5f), p)).Guide(i == 0 ? "Behind" : "Behind again", "Behind him");
			var into = new StratStep("Into the side he hit first", p => Near(From(faces + turn, 4f), p)).Guide(i == 0 ? "Side" : "Side again", "Where he hit first");
			behind.Draw(Fan(StratTone.Danger, thordan, faces + turn, 120f, 40f), Fan(StratTone.Shown, thordan, faces - turn, 120f, 40f));
			into.Draw(Fan(StratTone.Danger, thordan, faces - turn, 120f, 40f), Fan(StratTone.Danger, thordan, faces + 180f, 120f, 40f));
			foreach (var step in (StratStep[])[behind, into])
			{
				step.Draw(Marker(StratTone.Boss, thordan, "Thordan"), Arrow(StratTone.Boss, thordan, From(faces, 5f)));
				step.Layout("◆絶竜詩【P2】ULTIMATE-END-PIZZA", (_, m) =>
				{
					m.Add(Ring(0xFF0000, thordan, 8f) with { Fill = Filled });
					m.Add(Strip(0xFF0000, thordan, From(faces, 5f)) with { Thick = 1f });
					m.Add(Strip(0x9800FF, thordan, From(faces + 120f, 5f)));
					m.Add(Strip(0x9800FF, thordan, From(faces + 240f, 5f)));
					if (step == behind)
					{
						m.Add(Ring(right ? 0xFF0000u : 0x0040FFu, Facing(thordan, faces, right ? 2f : -2f, 0f), 0.35f, right ? "→" : "←") with { Fill = Filled, Ink = 0x000000, Dim = 0f });
					}
				});
			}

			steps.Add(behind);
			steps.Add(into);
		}

		return new StratScene("P2 Broad Swing", steps).Case("First", words[0]).Case("Second", words[1]);
	}
}
