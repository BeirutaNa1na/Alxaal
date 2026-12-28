// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P1.
internal static partial class TopStrats
{
	private const string BasicLayout = "P1 Basic Mulipreset / 基本繪制";
	private const string LineLayout = "◆サークルプログラム";

	private static readonly string[] Cardinals = ["N", "E", "S", "W"];

	// Turn: how many sets until your number has the towers; the tethers come two sets before. The others wait behind a tower.
	private static Vector2 LoopSpot(int turn, Vector2 tower, float free) => turn switch
	{
		0 => tower,
		2 => At(free, 16f),

		// They take the next tethers, so they are closer to them.
		3 => At(Quarter(Bearing(Center, tower)), 7.6f),
		_ => At(Quarter(Bearing(Center, tower)), 17f),
	};

	private static string LoopWords(int turn) => turn switch { 0 => "Your tower", 2 => "Take the tether", 3 => "Wait in front of the tower, the next tether is yours", _ => "Wait behind the tower" };

	private static StratScene LoopScene(bool na, Random random)
	{
		var order = LoopOrder(na);
		var numbers = random.Shuffled(Everyone);
		int Number(PartyPosition p) => Array.IndexOf(numbers, p) / 2;

		// Of two with the same number, the first from the north clockwise and the one from the west.
		bool First(PartyPosition p) => Array.IndexOf(order, p) < Array.IndexOf(order, numbers[Array.IndexOf(numbers, p) ^ 1]);
		PartyPosition Holder(int number, bool first) => First(numbers[number * 2]) == first ? numbers[number * 2] : numbers[(number * 2) + 1];

		// The first tethers go to anyone.
		var before = Array.FindAll(random.Shuffled(Everyone), p => Number(p) != 2)[..2];
		var steps = new List<StratStep>();
		var pattern = new List<string>();
		for (var set = 0; set < 4; set++)
		{
			int[] towers = random.Shuffled(0, 1, 2, 3)[..2];
			Array.Sort(towers);
			var free = Array.FindAll([0, 1, 2, 3], c => !towers.Contains(c));
			var takes = (set + 2) % 4;
			pattern.Add($"{Cardinals[towers[0]]} {Cardinals[towers[1]]}");

			int Turn(PartyPosition p) => (Number(p) - set + 4) % 4;
			Vector2 Spot(PartyPosition p) => LoopSpot(Turn(p), At(towers[First(p) ? 0 : 1] * 90f, 12f), free[First(p) ? 0 : 1] * 90f);

			var step = new StratStep($"{Places[set]} towers, {Places[takes]} tethers", Spot).Guide(Places[set], p => LoopWords(Turn(p)));
			step.Hold(p => $"{Places[Number(p)]} in line");
			foreach (var p in Everyone)
			{
				step.Give(p, InLine[Number(p)]);
			}

			foreach (var c in towers)
			{
				step.Draw(Circle(StratTone.Tower, At(c * 90f, 12f), 3f));
			}

			foreach (var first in (bool[])[true, false])
			{
				step.Tether(Center, Holder(takes, first), when: StratWhen.After);
				step.AddOn(StratTone.Danger, Holder(takes, first), 15f);
			}

			var had = before;
			foreach (var p in had)
			{
				step.Tether(Center, p, when: StratWhen.Before);
			}

			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
			step.Script(Scripts + "Program_Loop_Priority", (me, m) =>
			{
				foreach (var p in had)
				{
					m.Add(Strip(Blink, Center, Center) with { Toward = p, Thick = p == me ? 12f : 5f, When = StratWhen.Before });
				}

				foreach (var first in (bool[])[true, false])
				{
					var p = Holder(takes, first);
					m.Add(Strip(0x1EFF00, Center, Center) with { Toward = p, Thick = p == me ? 12f : 5f, When = StratWhen.After });
					m.Add(Ring(0x0000FF, p, 15f) with { Fill = 0.3f, When = StratWhen.After });
				}

				if (Number(me) == takes)
				{
					m.Add(Call(me, "!!! PICK UP TETHER !!!", Blink, ink: 0) with { When = StratWhen.Before });
					m.Add(Call(me, "Tether", 0x1EFF00, ink: 0) with { When = StratWhen.After });
				}

				if (Number(me) == takes)
				{
					foreach (var c in free)
					{
						var spot = Ring(0x000000, At(c * 90f, 16f), 4f) with { Thick = 5f, When = StratWhen.After };
						m.Add(c == free[First(me) ? 0 : 1] ? spot.Led() : spot);
					}
				}

				if (Number(me) == set)
				{
					m.Add(Ring(Bait, At(towers[First(me) ? 0 : 1] * 90f, 12f), 3f, "Take tower").Led() with { Thick = 7f });
				}
			});
			step.Layout(BasicLayout, (me, m) =>
			{
				foreach (var c in towers)
				{
					m.Add(Band(0xFCFF00, At(c * 90f, 12f), 2.5f, 3f).Led() with { Thick = 3f });
				}

				if (Number(me) == set)
				{
					m.Add(Note(me, ">>> !!! TOWER !!! <<<", 0xFFF700));
				}
			});
			step.Layout(LineLayout, (_, m) => LineNumbers(m, Number));
			before = [Holder(takes, true), Holder(takes, false)];
			steps.Add(step);
		}

		return new StratScene("P1 Program Loop", steps)
			.Case("Your number", p => Places[Number(p)])
			.Case("With the same number", p => First(p) ? "You go first (north clockwise)" : "You go second (from the west)")
			.Case("First towers", pattern[0]);
	}

	// The side of the arena the north group starts on: what isn't covered by the first two flames, nearest the north. NAUR looks
	// at waymark 1 and turns clockwise when that is covered.
	private static float NorthSide(bool na, float flames)
	{
		foreach (var turn in na ? (float[])[45f, 75f, 105f, 135f, 165f] : [0f, 30f, -30f, 60f, -60f, 90f])
		{
			foreach (var side in (float[])[flames + 90f, flames + 270f])
			{
				var off = MathF.Abs((((side - turn) % 360f) + 540f) % 360f - 180f);
				if (off < (na ? 59f : 15f))
				{
					return side % 360f;
				}
			}
		}

		return flames + 90f;
	}

	// Groups of one of each number. NAUR's first list is its N / E group; with two of a number in one group, the one closest to
	// the middle of the lineup goes over.
	private static PartyPosition[] PantoOrder(bool na) => na ? [H2, R1, M2, OT, MT, M1, R2, H1] : PantokratorOrder;

	// Side: the middle of the group's side at the first flames. Since: seconds since then. The flames turn 30 degrees every 2
	// seconds; the group waits until they come close and then walks ahead of them without a stop, as each player drops a puddle
	// every 2 seconds. As in kills, and with room for a late start.
	private static Vector2 PantoSpot(float side, float spin, float since) => At(side + (spin * Math.Clamp((15f * since) - 38.8f, 0f, 355f)), 10.5f);

	// Seconds from a set of missiles: when the way out starts, and when it is back with the group.
	private const float MissileIn = -4.6f;
	private const float MissileBack = 5.6f;

	// The way of a missile, close to what the logs show: past the middle and out ahead of the group, to the wall after the hit, and back
	// in once the group has caught up. The puddles dropped on the way (at -2.5, -0.5, 1.5 and 3.5) go off 3 seconds later, as the group comes past, so
	// they have to be well over 5 yalms from its circle. Seconds from the hit, degrees ahead of the flames, and how far out.
	private static readonly (float Time, float Ahead, float Out)[] MissileWay =
	[
		(-4.6f, 51f, 10.5f), (-3.6f, 65f, 6f), (-2.7f, 110f, 3.5f), (-1.7f, 132f, 6f), (-0.5f, 135f, 11f), (0f, 131f, 13f),
		(1.2f, 111f, 17.5f), (2.5f, 84f, 17.5f), (4.3f, 45f, 15f), (5.6f, 51f, 10.5f),
	];

	/// <summary>Where the holder of a missile is, that many seconds after the first flames.</summary>
	private static Vector2 MissileSpot(float side, float spin, int set, float since)
	{
		var time = Math.Clamp(since - (6f * (set + 1)), MissileIn, MissileBack);
		var next = Math.Max(Array.FindIndex(MissileWay, w => w.Time >= time), 1);
		var (from, to) = (MissileWay[next - 1], MissileWay[next]);
		var part = (time - from.Time) / (to.Time - from.Time);
		var ahead = from.Ahead + ((to.Ahead - from.Ahead) * part);
		return At(side + (spin * ((15f * MathF.Min(since, 26.2f)) - 90f + ahead)), from.Out + ((to.Out - from.Out) * part));
	}

	private const string PantoWords = "Stack, walk ahead of the flames";
	private const string MissileWords = "Missile: out";

	private static StratScene PantokratorScene(bool na, Random random)
	{
		var numbers = random.Shuffled(Everyone);
		int Number(PartyPosition p) => Array.IndexOf(numbers, p) / 2;

		var order = PantoOrder(na);
		bool North(PartyPosition p) => Array.IndexOf(order, p) < Array.IndexOf(order, numbers[Array.IndexOf(numbers, p) ^ 1]);

		var flames = random.Next(6) * 30f;
		var spin = random.Flip() ? 1f : -1f;
		var north = NorthSide(na, flames);
		float Side(PartyPosition p) => North(p) ? north : north + 180f;

		var steps = new List<StratStep>();
		for (var set = 0; set <= 4; set++)
		{
			// Three turns of 30 degrees between two sets of missiles.
			var turned = spin * 90f * set;
			var now = set - 1;
			Vector2 Spot(PartyPosition p) => set == 0 ? PantoSpot(Side(p), spin, 0f) : Number(p) == now ? MissileSpot(Side(p), spin, now, 6f * set) : PantoSpot(Side(p), spin, 6f * set);
			var step = new StratStep(set == 0 ? "First flames: groups" : $"{Places[now]} missiles out, the others stack", Spot);
			step = set == 0 ? step.Guide("Groups", "Your group's side") : step.Guide(Places[now], p => Number(p) == now ? MissileWords : PantoWords);
			step.Hold(p => $"{Places[Number(p)]} in line");
			foreach (var p in Everyone)
			{
				step.Give(p, InLine[Number(p)]);
				if (Number(p) >= now)
				{
					step.Give(p, Missiles[Number(p)], 12 + (6 * (Number(p) - Math.Max(now, 0))) - (set == 0 ? 0 : 11));
				}
			}

			foreach (var half in (float[])[0f, 180f])
			{
				step.Draw(Fan(StratTone.Danger, Center, flames + turned + half, 60f, 20f));
			}

			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
			if (set == 0)
			{
				steps.Add(step.Layout(LineLayout, (_, m) => LineNumbers(m, Number)));
				continue;
			}

			// One of the three in each group has the beam on them.
			var beams = Array.ConvertAll((bool[])[true, false], n => Array.Find(numbers, p => North(p) == n && Number(p) == (now + 2) % 4));
			foreach (var p in beams)
			{
				step.Draw(Line(StratTone.Stack, Center, At(Bearing(Center, step.Spots[p]), 20f), 4f));
			}

			foreach (var p in numbers[(now * 2)..((now * 2) + 2)])
			{
				step.AddOn(StratTone.Spread, p, 5f);
			}

			step.Script(Scripts + "Pantokrator", (me, m) =>
			{
				foreach (var p in beams)
				{
					m.Add(Strip(p == me ? 0xFF0000u : 0x00FFFFu, Center, At(Bearing(Center, step.Spots[p]), 30f), 4f, 0.31f));
				}

				foreach (var p in numbers[(now * 2)..((now * 2) + 2)])
				{
					m.Add(Ring(p == me ? 0xFF0000u : 0x00FFFFu, p, 5f) with { Fill = 0.31f });
				}
			});
			step.Layout(BasicLayout, (me, m) =>
			{
				if (beams.Contains(me))
				{
					m.Add(Ring(0x0096FF, me, 4.5f, " >>> STACK <<< ") with { Thick = 4.6f, Ink = 0x0096FF, Size = 2f, Dim = 0.78f });
				}

				if (Number(me) == now)
				{
					m.Add(Ring(0xFFFC00, me, 5f, " <<< OUT >>> ") with { Thick = 4.9f, Ink = 0xF0FF00, Size = 2f, Dim = 0.78f });
				}
			});
			step.Layout(LineLayout, (_, m) => LineNumbers(m, Number));
			steps.Add(step);
		}

		return new StratScene("P1 Pantokrator", steps)
			.Case("Your number", p => Places[Number(p)])
			.Case("Your group", p => North(p) ? na ? "North / east" : "North" : na ? "South / west" : "South")
			.Case("Flames turn", spin > 0f ? "Clockwise" : "Counterclockwise")
			.Case("First flames", $"{Point(flames)} and {Point(flames + 180f)}");
	}

	// Guided Missile Kyrios Incoming, first to fourth.
	private static readonly uint[] Missiles = [3424, 3495, 3496, 3497];

	private static string Point(float bearing) => Around[(int)MathF.Round((bearing % 360f) / 45f) % 8];

	// West to east; the tanks take the cleaves in the north.
	private static PartyPosition[] BeamLine(bool na) => na ? [H1, M1, R2, R1, M2, H2] : [H1, M1, R1, R2, M2, H2];

	private static Vector2 BeamSpot(bool na, PartyPosition p) => p switch
	{
		MT => At(357f, 15.5f),
		OT => At(3f, 15.5f),
		_ => At(270f - (Array.IndexOf(BeamLine(na), p) * 36f), 10f),
	};

	private static string BeamWords(PartyPosition p) => IsTank(p) ? "Take the cleaves" : "Your beam";

	private static StratScene BeamScene(bool na, Random random)
	{
		var line = BeamLine(na);
		Vector2 Spot(PartyPosition p) => BeamSpot(na, p);
		var hit = random.Shuffled(line);
		var steps = new List<StratStep>();
		for (var set = 0; set < 2; set++)
		{
			var targets = hit[(set * 3)..((set * 3) + 3)];
			var step = new StratStep(set == 0 ? "Three beams, tank cleaves" : "The other three", Spot).Guide("Beams", BeamWords);
			step.Draw(Fan(StratTone.Danger, Center, 0f, 120f, 20f));
			foreach (var p in targets)
			{
				step.Draw(Line(StratTone.Danger, Center, At(Bearing(Center, step.Spots[p]), 20f), 3f));
			}

			step.Hold(p => targets.Contains(p) ? "Beam" : null);
			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
			step.Layout(BasicLayout, (me, m) =>
			{
				if (targets.Contains(me))
				{
					m.Add(Ring(0xFCFF00, me, 3f, " <<< SPREAD >>> ") with { Thick = 3f, Ink = 0xFFFF00, Size = 2f, Dim = 0.81f });
				}
			});
			if (!na)
			{
				step.Script(Scripts + "P1_Pantokrator_Priority", (me, m) => m.Add(Goal(IsTank(me) ? At(0f, 12f) : At(270f - (Array.IndexOf(line, me) * 36f), 12f), 0.5f)));
			}

			steps.Add(step);
		}

		return new StratScene("P1 Wave Cannon", steps).Case("Your beam", p => IsTank(p) ? "None, you take the cleaves" : Array.IndexOf(hit, p) < 3 ? "First" : "Second");
	}
}
