// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P3: Nidhogg.
internal static partial class DsrStrats
{
	private const uint DiveCircle = 2755;
	private const uint DiveUp = 2756;
	private const uint DiveDown = 2757;

	#region Where to be in Dive from Grace

	// Places in the line: 0 east, 1 south, 2 west. The second in line only have two: 0 northeast, 2 northwest.
	private static readonly Vector2[] OddSpots = [At(90f, 6.7f), At(180f, 6.7f), At(270f, 6.7f)];
	private static readonly Vector2[] EvenSpots = [At(45f, 10f), At(315f, 10f)];

	private static Vector2 DiveSpot(int line, int place) => line == 1 ? EvenSpots[place / 2] : OddSpots[place];

	/// <summary>Your place with an arrow in your line: arrows take the sides, circles the south. Null: any that is free.</summary>
	private static int? ArrowPlace(uint dive, bool arrows, bool west) => dive switch
	{
		DiveUp => west ? 0 : 2,
		DiveDown => west ? 2 : 0,
		_ => arrows ? 1 : null,
	};

	/// <summary>Whose turn it is to take the towers a line left: the thirds, then the firsts from the sides, then the seconds and the first from the south.</summary>
	private static int TakesTower(int line, int number, int place) => line switch
	{
		0 => number == 2 ? place : -1,
		1 => number == 0 && place != 1 ? place : -1,
		_ => number == 1 || (number == 0 && place == 1) ? place : -1,
	};

	private static Vector2 DiveNorth(PartyPosition p, float far = 8f) => At(0f, far) + new Vector2((((int)p % 4) - 1.5f) * 0.5f, p < M1 ? -0.3f : 0.3f);

	private static Vector2 Beyond(Vector2 tower, float more) => At(Bearing(Center, tower), Vector2.Distance(Center, tower) + more);

	/// <summary>Around Nidhogg's swings: toward a tower or north.</summary>
	private static Vector2 DiveWheel(PartyPosition p, Vector2? tower, bool inside) => tower is { } at ? At(Bearing(Center, at), inside ? 3.5f : 10f) : DiveNorth(p, inside ? 3.5f : 10f);

	private static string WheelWords(bool tower, bool inside, bool soak) => (inside ? "In" : "Out") + (tower ? soak ? ", take the tower" : ", toward your tower" : ", north");

	private static string FaceWords(uint dive, bool west) => dive == DiveCircle ? "Place your tower here" : west ? "Face west" : "Face east";

	#endregion

	private static StratScene DiveScene(DsrHogg hogg, Random random)
	{
		// Three first, two second and three third in line. One or two of those groups have arrows: one up, one down, the rest circles.
		var order = random.Shuffled(Everyone);
		PartyPosition[][] lines = [order[..3], order[3..5], order[5..]];
		var arrows = random.Shuffled(0, 1, 2)[..(random.Flip() ? 1 : 2)];
		int Number(PartyPosition p) => Array.FindIndex(lines, line => line.Contains(p));
		foreach (var line in lines)
		{
			Array.Sort(line);
		}

		// Everyone with an arrow looks the same way: west with the up arrow in the east, or the other way around.
		var west = hogg == DsrHogg.West;
		uint Dive(PartyPosition p)
		{
			var line = Number(p);
			var first = line switch { 0 => 0, 1 => 3, _ => 5 };
			return !arrows.Contains(line) ? DiveCircle : p == order[first] ? DiveUp : p == order[first + 1] ? DiveDown : DiveCircle;
		}

		// Without arrows it's whoever stands there.
		var places = new Dictionary<PartyPosition, int>();
		for (var line = 0; line < 3; line++)
		{
			foreach (var p in lines[line])
			{
				places[p] = ArrowPlace(Dive(p), arrows.Contains(line), west) ?? (Array.IndexOf(lines[line], p) * (line == 1 ? 2 : 1));
			}
		}

		// Where a dive leaves its tower: 14 yalms in front of or behind whoever has the arrow.
		Vector2 Lands(PartyPosition p)
		{
			var from = DiveSpot(Number(p), places[p]);
			return Dive(p) == DiveCircle ? from : from + new Vector2(places[p] == 0 ? -14f : 14f, 0f);
		}

		// The tower in the east (0), south (1) or west (2), whoever left it there.
		Vector2 Tower(int line, int place) => Lands(Array.Find(lines[line], p => (places[p] == 1 ? 1 : Lands(p).X > 100f ? 0 : 2) == place));
		bool[] lashFirst = [random.Flip(), random.Flip()];

		int Takes(int line, PartyPosition p) => TakesTower(line, Number(p), places[p]);
		Vector2? Mine(int line, PartyPosition p) => Takes(line, p) is var place and >= 0 ? Tower(line, place) : null;

		static string InOrOut(bool inside) => inside ? "In" : "Out";
		StratStep Wheel(string key, string title, int line, bool inside, bool soak) =>
			new StratStep(title, p => DiveWheel(p, Mine(line, p), inside)).Guide(key, p => WheelWords(Mine(line, p) != null, inside, soak));

		var claim = new StratStep("Go to a spot by your number", p => DiveSpot(Number(p), places[p])).Guide("Claim", p => $"{Places[Number(p)]} in line");
		var drop1 = new StratStep("1st place their towers, others stack north", p => Number(p) == 0 ? DiveSpot(0, places[p]) : DiveNorth(p))
			.Guide("1st dives", p => Number(p) == 0 ? FaceWords(Dive(p), west) : "Stack");
		var wheel1 = Wheel("1st swing", $"{InOrOut(lashFirst[0])} first, 3rd toward the towers", 0, lashFirst[0], false);
		var soak1 = Wheel("1st towers", $"{InOrOut(!lashFirst[0])}: 3rd take the towers", 0, !lashFirst[0], true);
		var bait1 = new StratStep("3rd bait outwards, 2nd place northeast and northwest", p => Mine(0, p) is { } at ? Beyond(at, 4f) : Number(p) == 1 ? DiveSpot(1, places[p]) : DiveNorth(p))
			.Guide("2nd dives", p => Mine(0, p) != null ? "Bait outwards" : Number(p) == 1 ? FaceWords(Dive(p), west) : "Wait north");
		var soak2 = new StratStep("1st take those two, 3rd step in, others wait north", p => Mine(1, p) is { } at ? Beyond(at, 2f) : Mine(0, p) is { } old ? At(Bearing(Center, old), 4f) : DiveNorth(p))
			.Guide("2nd towers", p => Mine(1, p) != null ? "Take this tower" : Mine(0, p) != null ? "In, off the line" : "Wait north");
		var bait2 = new StratStep("1st bait outwards, 3rd to their spots", p => Mine(1, p) is { } at ? Beyond(at, 4f) : Number(p) == 2 ? DiveSpot(2, places[p]) : DiveNorth(p))
			.Guide("2nd baits", p => Mine(1, p) != null ? "Bait outwards" : Number(p) == 2 ? FaceWords(Dive(p), west) : "Wait north");
		var drop3 = new StratStep("3rd place their towers, others stack north", p => Number(p) == 2 ? DiveSpot(2, places[p]) : DiveNorth(p))
			.Guide("3rd dives", p => Number(p) == 2 ? FaceWords(Dive(p), west) : "Stack");
		var wheel2 = Wheel("2nd swing", $"{InOrOut(lashFirst[1])} first, 2nd and the south 1st toward the towers", 2, lashFirst[1], false);
		var soak3 = Wheel("3rd towers", $"{InOrOut(!lashFirst[1])}: they take the towers", 2, !lashFirst[1], true);
		var bait3 = new StratStep("They bait outwards", p => Mine(2, p) is { } at ? Beyond(at, 4f) : DiveNorth(p)).Guide("3rd baits", p => Mine(2, p) != null ? "Bait outwards" : "Wait north");
		List<StratStep> steps = [claim, drop1, wheel1, soak1, bait1, soak2, bait2, drop3, wheel2, soak3, bait3];

		// The step in which each line dives.
		StratStep[] drops = [drop1, bait1, drop3];
		foreach (var step in steps)
		{
			step.Draw(Marker(StratTone.Boss, Center, "Nidhogg"));
			foreach (var p in Everyone)
			{
				step.Give(p, InLine[Number(p)]);
				var left = steps.IndexOf(drops[Number(p)]) - steps.IndexOf(step);
				if (left >= 0)
				{
					step.Give(p, Dive(p), left == 0 ? 2 : 4 + (left * 4));
				}

				if (left == 0)
				{
					step.AddOn(StratTone.Spread, p, 5f);
					if (Dive(p) != DiveCircle)
					{
						step.Looks[p] = west ? 270f : 90f;
						step.Draw(Arrow(StratTone.Shown, step.Spots[p], Lands(p)));
					}
				}
			}
		}

		foreach (var step in (StratStep[])[drop1, drop3])
		{
			step.Draw(Circle(StratTone.Stack, At(0f, 8f), 6f));
		}

		foreach (var (step, line) in ((StratStep, int)[])[(wheel1, 0), (soak1, 0), (soak2, 1), (wheel2, 2), (soak3, 2)])
		{
			foreach (var p in lines[line])
			{
				step.Draw(Circle(StratTone.Tower, Lands(p), 5f));
			}
		}

		foreach (var (step, line) in ((StratStep, int)[])[(bait1, 0), (bait2, 1), (bait3, 2)])
		{
			foreach (var p in lines[line])
			{
				step.Draw(Line(StratTone.Danger, Lands(p), At(Bearing(Center, Lands(p)), 30f), 4f), Marker(StratTone.Object, Lands(p), "Nidhogg"));
			}
		}

		foreach (var (step, inside) in ((StratStep, bool)[])[(wheel1, lashFirst[0]), (soak1, !lashFirst[0]), (wheel2, lashFirst[1]), (soak3, !lashFirst[1])])
		{
			step.Draw(inside ? Donut(StratTone.Danger, Center, 8f, 30f) : Circle(StratTone.Danger, Center, 8f));
			if (inside)
			{
				step.Layout("DSR P3 Lash Marker", (_, m) => m.Add(Band(0xFF0000, Center, 8f, 28f) with { Thick = 4f, Fill = 0.5f }));
			}
			else
			{
				step.Layout("DSR P3 Gnash Marker", (_, m) => m.Add(Ring(0xFF0000, Center, 8f) with { Thick = 4f, Fill = 0.49f }));
			}
		}

		const string script = Scripts + "P3_Dive_from_Grace_Neo";
		static StratMark Spot(Vector2 at) => Band(0x04FF00, at, 1f, 1.2f).Led() with { Thick = 4f, Fill = 0.49f };
		static Vector2 ScriptOdd(int place) => At(90f + (place * 90f), 8f);
		static Vector2 ScriptEven(int place) => Off(place == 0 ? 8f : -8f, -10f);
		void Face(PartyPosition me, List<StratMark> m)
		{
			if (Dive(me) != DiveCircle)
			{
				m.Add(Around(0x00FFFF, me, Vector2.Zero, new Vector2(west ? -5f : 5f, 0f)) with { Thick = 8f, HeadTo = true });
				m.Add(Note(me, "Face Line!", 0x00F3FF));
			}
		}

		void Baits(PartyPosition me, List<StratMark> m, int line) =>
			m.Add(Ring(0xFF0000, Tower(line, Takes(line, me)), 0f, "Bait Outside").Led() with { Thick = 10f, Ink = 0xFF0000 });
		claim.Script(script, (me, m) =>
		{
			foreach (var p in lines[Number(me)])
			{
				if (p != me)
				{
					m.Add(Ring(0xEF00FF, p, 0f).Led() with { Thick = 4f });
				}
			}
		});
		// Its spots are 8 yalms out, on the edge of both swings.
		foreach (var step in (StratStep[])[wheel1, soak1, wheel2, soak3])
		{
			_ = step.Aside(script);
		}

		foreach (var (step, stage) in ((StratStep, int)[])[(drop1, 0), (wheel1, 1), (soak1, 1), (bait1, 2), (soak2, 3), (bait2, 4), (drop3, 4), (wheel2, 5), (soak3, 5), (bait3, 6)])
		{
			step.Script(script, (me, m) =>
			{
				var number = Number(me);
				var place = places[me];
				switch (number)
				{
					case 0 when stage == 0:
						m.Add(Spot(ScriptOdd(place)));
						Face(me, m);
						break;
					case 1 when stage is 1 or 2:
						m.Add(Spot(ScriptEven(place)));
						Face(me, m);
						break;
					case 2 when stage == 1:
						m.Add(Spot(ScriptOdd(place)));
						break;
					case 2 when stage == 2:
						Baits(me, m, 0);
						break;
					case 2 when stage is 3 or 4:
						m.Add(Spot(ScriptOdd(place)));
						Face(me, m);
						break;
					case 0 when stage == 3 && place != 1:
						m.Add(Spot(ScriptEven(place)));
						break;
					case 0 when stage == 4 && place != 1:
						Baits(me, m, 1);
						break;
					case 0 when stage >= 5 && place != 1:
					case 2 when stage >= 5:
						break;
					case 0 or 1 when stage == 5:
						m.Add(Spot(ScriptOdd(place)));
						break;
					case 0 or 1 when stage == 6:
						Baits(me, m, 2);
						break;
					default:
						m.Add(Spot(At(0f, 8f)));
						break;
				}
			});
		}

		return new StratScene("P3 Dive from Grace", steps)
			.Case("Your number", p => $"{Places[Number(p)]} in line")
			.Case("Your dive", p => Dive(p) switch { DiveUp => "Up arrow", DiveDown => "Down arrow", _ => "Circle" })
			.Case("First swing", lashFirst[0] ? "In, then out" : "Out, then in")
			.Case("Second swing", lashFirst[1] ? "In, then out" : "Out, then in");
	}

	// First, second and third in line.
	private static readonly uint[] InLine = [3004, 3005, 3006];

	#region Where to be at the four towers

	// From the northeast clockwise: who stays at the tower and who goes where one is missing.
	private static readonly (PartyPosition Stays, PartyPosition Flexes)[] TowerPairs = [(R1, MT), (H2, M2), (R2, OT), (H1, M1)];

	private static int TowerHome(PartyPosition p) => Array.FindIndex(TowerPairs, pair => pair.Stays == p || pair.Flexes == p);

	/// <summary>Who takes which of the four towers, by how many each one asks for: clockwise first, then counterclockwise, then across.</summary>
	private static Dictionary<PartyPosition, int> TakeTowers(int[] need)
	{
		var left = (int[])need.Clone();
		var tower = new Dictionary<PartyPosition, int>();
		for (var i = 0; i < 4; i++)
		{
			tower[TowerPairs[i].Stays] = i;
			left[i]--;
		}

		for (var i = 0; i < 4; i++)
		{
			if (left[i] > 0)
			{
				tower[TowerPairs[i].Flexes] = i;
				left[i]--;
			}
		}

		for (var i = 0; i < 4; i++)
		{
			if (!tower.ContainsKey(TowerPairs[i].Flexes))
			{
				var to = (i + Array.Find([1, 3, 2, 0], turn => left[(i + turn) % 4] > 0)) % 4;
				tower[TowerPairs[i].Flexes] = to;
				left[to]--;
			}
		}

		return tower;
	}

	private static Vector2 TowerCorner(int place, float far) => At(45f + (place * 90f), far);

	private static Vector2 TowerApart(PartyPosition p) => new((IsSupport(p) ? -0.7f : 0.7f) * (IsFirst(p) ? 1f : -1f), (int)p % 2 == 0 ? -0.6f : 0.6f);

	/// <summary>Next to your tower; the main tank turns him northeast, so whoever waits there stays out of his cone.</summary>
	private static Vector2 LanceSpot(PartyPosition p) => p == MT ? TowerCorner(0, 6.5f) : p == R1 ? TowerCorner(0, 15f) : TowerCorner(TowerHome(p), 8f) + TowerApart(p);

	private static Vector2 SplitSide(PartyPosition p, int tower, float far = 10.5f) => At(tower < 2 ? 90f : 270f, far) + (TowerApart(p) * 1.2f);

	#endregion

	private static StratScene FourTowersScene(bool na, Random random)
	{
		int[][] sets = [[1, 1, 3, 3], [1, 2, 2, 3], [1, 1, 2, 4], [2, 2, 2, 2]];
		var need = random.Shuffled(sets[random.Next(4)]);
		var tower = TakeTowers(need);
		var lance = new StratStep("Main tank northeast, out of the cone once he casts, pairs next to their towers", LanceSpot).Guide("Start", static p => p == MT ? "Turn him northeast" : "Next to your tower");
		lance.Draw(Fan(StratTone.Danger, Center, 45f, 90f, 13f), Marker(StratTone.Boss, Center, "Nidhogg"));
		lance.Layout("DSR P3 Drachenlance Cone", static (_, m) => m.Add(Wedge(0x00FFFF, Center, 45f, 90f, 13f) with { Thick = 3f }));
		var soak = new StratStep("As many in each tower as it asks for", p => TowerCorner(tower[p], 11.31f) + TowerApart(p)).Guide("Towers", "Your tower");
		var bait = new StratStep("Straight outwards for the lines, tanks straight to the tethers", p => TowerCorner(tower[p], 15f) + TowerApart(p)).Guide("Bait", "Bait outwards");

		// One tether from Nidhogg, one from a dragon in a tower with one player.
		var quiet = Array.IndexOf(need, need.Contains(1) ? 1 : 2);
		var targets = random.Shuffled(H1, H2, M1, M2, R1, R2)[..2];
		Vector2 Side(PartyPosition p) => SplitSide(p, tower[p]);
		Vector2 Toward(Vector2 from, Vector2 to) => from + (Vector2.Normalize(to - from) * 3.5f);
		var split = new StratStep("East and west together, tanks take the tethers " + (na ? "north and south" : "close to the dragons"),
			p => !IsTank(p) ? Side(p) : na ? At(p == MT ? 0f : 180f, 8f) : p == MT ? Toward(Center, Side(targets[0])) : Toward(TowerCorner(quiet, 9f), Side(targets[1])))
			.Guide("Split", p => IsTank(p) ? "Take a tether" : tower[p] < 2 ? "East" : "West");
		foreach (var step in (StratStep[])[soak, bait, split])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Nidhogg"));
		}

		for (var i = 0; i < 4; i++)
		{
			soak.Draw(Circle(StratTone.Tower, TowerCorner(i, 11.31f), 5f, need[i].ToString()));
			foreach (var step in (StratStep[])[bait, split])
			{
				step.Draw(Line(step == bait ? StratTone.Shown : StratTone.Danger, TowerCorner(i, 11.31f), TowerCorner(i, 30f), 4f), Marker(StratTone.Object, TowerCorner(i, 11.31f), "Nidhogg"));
			}

			var from = TowerCorner(i, 11.31f);
			split.Layout("DSR P3 Geirskogul Lines", (_, m) => m.Add(Strip(0xFF0000, from, At(Bearing(Center, from), 41.3f), 4f, 0.27f) with { Thick = 4f }));
		}

		split.Tether(Center, targets[0], when: StratWhen.Before);
		split.Tether(TowerCorner(quiet, 11.31f), targets[1], when: StratWhen.Before);
		split.Tether(Center, MT, when: StratWhen.After);
		split.Tether(TowerCorner(quiet, 11.31f), OT, when: StratWhen.After);
		split.AddOn(StratTone.Spread, MT, 5f);
		split.AddOn(StratTone.Spread, OT, 5f);
		return new StratScene("P3 Four towers", [lance, soak, bait, split])
			.Case("Numbers", $"Northeast {need[0]}, southeast {need[1]}, southwest {need[2]}, northwest {need[3]}")
			.Case("Your tower", p => Points[1 + (tower[p] * 2)]);
	}
}
