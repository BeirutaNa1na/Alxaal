// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using Newtonsoft.Json.Linq;
using Alxaal.Strats;
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P5: Sigma.
internal static partial class TopStrats
{
	// The signs from Omega-M to the middle: cross, square, circle, triangle.
	private static readonly int[] SignRows = [CrossShape, SquareShape, 0, TriangleShape];

	// The spots after the signs, clockwise from Omega-M, and who takes them. Double: both of a pair are marked.
	private static readonly Vector2[] FarSpots = [new(0f, 1f), new(-13.5f, 6.5f), new(-19f, 20f), new(-13.5f, 33.5f), new(0f, 39f), new(13.5f, 33.5f), new(19f, 20f), new(13.5f, 6.5f)];
	private static readonly Vector2[] CloseSpots = [new(0f, 8f), new(-8f, 12f), new(-11f, 20f), new(-8f, 28f), new(0f, 31f), new(8f, 28f), new(11f, 20f), new(8f, 12f)];

	// The waymarks clockwise from the north, and the towers clockwise from the northern one with the waymarks they belong to.
	private static readonly string[] Letters = ["A", "1", "B", "2", "C", "3", "D", "4"];
	private static readonly (float Bearing, string[] Names)[] FarTowers = [(0f, ["1", "2"]), (90f, ["D"]), (135f, ["C", "4"]), (225f, ["B", "3"]), (270f, ["A"])];
	private static readonly (float Bearing, string[] Names)[] CloseTowers = [(22.5f, ["2"]), (112.5f, ["D", "4"]), (157.5f, ["C"]), (202.5f, ["B"]), (247.5f, ["A", "3"]), (337.5f, ["1"])];

	// In front of Omega-M. Row: of SignRows. First: the left column, or the front row.
	private static Vector2 SigmaLine(bool na, int row, bool first, float north)
	{
		var (x, y) = na ? (first ? 3f : -3f, 1f + (row * 3f)) : (4.5f - (row * 3f), first ? 3.5f : 8.5f);
		return Facing(At(north, 20f), north + 180f, x, y);
	}

	/// <summary>Whose spot of the eight, clockwise from Omega-M.</summary>
	/// <param name="both">Both players of the pair are marked.</param>
	/// <param name="leads">Of the two pairs of a kind, the one closer to Omega-M.</param>
	private static int SigmaPlace(bool na, bool both, bool leads, bool first, bool marked) => (both, leads) switch
	{
		(true, true) => na ? first ? 0 : 4 : first ? 6 : 2,
		(true, false) => na ? first ? 6 : 2 : first ? 0 : 4,
		(false, true) => na ? marked ? 3 : 7 : marked ? 5 : 1,
		_ => na ? marked ? 5 : 1 : marked ? 3 : 7,
	};

	private static Vector2 SigmaSpread(bool far, int place, float north)
	{
		var spot = (far ? FarSpots : CloseSpots)[place];
		return Facing(At(north, 20f), north + 180f, spot.X, spot.Y);
	}

	/// <summary>The tower for the spot you had at the wave cannon, clockwise from the northern one. North: where Omega-M is.</summary>
	private static float SigmaTower(bool far, int place, float north) =>
		Array.Find(far ? FarTowers : CloseTowers, t => t.Names.Contains(Letters[((int)MathF.Round(north / 45f) + place) % 8])).Bearing;

	private static StratScene SigmaScene(bool na, Random random)
	{
		var far = random.Flip();
		var direction = random.Next(8);
		var north = direction * 45f;
		var omega = At(north, 20f);
		Vector2[] arms = [Turn(Off(7.07f, 7.07f), north), Turn(Off(-7.07f, 7.07f), north)];

		// Two of the pairs have only one player marked.
		var players = random.Shuffled(Everyone);
		int Shape(PartyPosition p) => Array.IndexOf(players, p) / 2;
		PartyPosition Partner(PartyPosition p) => players[Array.IndexOf(players, p) ^ 1];
		bool First(PartyPosition p) => (Array.IndexOf(players, p) & 1) == 0;
		int Row(PartyPosition p) => Array.IndexOf(SignRows, Shape(p));
		int[] halves = random.Shuffled(0, 1, 2, 3)[..2];
		var free = Array.ConvertAll(halves, row => players[(SignRows[row] * 2) + random.Next(2)]);
		bool Marked(PartyPosition p) => !free.Contains(p);
		bool Double(PartyPosition p) => !halves.Contains(Row(p));

		// Of the two pairs of a kind, the one closer to Omega-M goes first.
		bool Leads(PartyPosition p)
		{
			for (var row = 0; row < Row(p); row++)
			{
				if (halves.Contains(row) != Double(p))
				{
					return false;
				}
			}

			return true;
		}

		int Place(PartyPosition p) => SigmaPlace(na, Double(p), Leads(p), First(p), Marked(p));
		Vector2 Spot(int place) => SigmaSpread(far, place, north);
		Vector2 Lined(int row, bool first) => SigmaLine(na, row, first, north);

		// The waymark you're at when the cannon hits is your tower's name.
		string Letter(PartyPosition p) => Letters[(direction + Place(p)) % 8];
		var flipped = random.Flip();
		var towerNorth = flipped ? north + 180f : north;
		var towers = far ? FarTowers : CloseTowers;
		float Tower(PartyPosition p) => towerNorth + SigmaTower(far, Place(p), north);

		var glitch = far ? RemoteGlitch : MidGlitch;
		StratStep Step(string title, Func<PartyPosition, Vector2> spot, int seconds)
		{
			var step = new StratStep(title, spot);
			step.Hold(p => Shapes[Shape(p)]);
			foreach (var p in Everyone)
			{
				step.Give(p, glitch, seconds);
			}

			return step;
		}

		void Partners(StratStep step)
		{
			for (var i = 0; i < Shapes.Length; i++)
			{
				var shape = i;
				step.Layout($"P5 D2 - Playstation Partner {Signs[i]}", (me, m) =>
				{
					if (Shape(me) == shape)
					{
						m.Add(Words(Partner(me), Signs[shape], SignInks[shape], 3f).Led() with { Thick = 4f, Dim = 0f });
					}
				});
			}
		}

		var lines = Step(na ? "Columns in front of Omega-M: ✕ □ ○ △" : "Rows in front of Omega-M: ✕ □ ○ △", p => Lined(Row(p), First(p)), 20).Guide("Lines", "Your sign's place");
		foreach (var arm in arms)
		{
			lines.Tether(arm, lines.Farthest(arm));
		}

		Partners(lines);
		lines.Script(Scripts + "Dynamis_Sigma", (_, m) =>
		{
			m.Add(Ring(0xFFFF00, omega, 0f).Led() with { Thick = 5f });
			for (var row = 0; row < SignRows.Length; row++)
			{
				var shape = SignRows[row];
				foreach (var first in (bool[])[true, false])
				{
					m.Add(Ring(SpotInks[shape], Lined(row, first), 1f, Signs[shape]) with { Ink = SpotInks[shape], Size = 2f, Thick = 5f, Dim = 0f, Fill = Filled });
				}
			}
		});

		var spread = Step($"{(far ? "Far: to the wall" : "Mid: halfway to the wall")}, players without a mark next to Omega-M", p => Spot(Place(p)), 12).Guide("Spread", p => Marked(p) ? "Marked: spread here" : "No mark: this spot");
		Partners(spread);
		foreach (var p in Everyone)
		{
			if (Marked(p))
			{
				spread.Draw(Fan(StratTone.Cone, Center, Bearing(Center, spread.Spots[p]), 45f, 20f));
				spread.Has[p] += ", marked";
			}
			else
			{
				spread.Has[p] += ", no mark";
			}
		}

		foreach (var arm in arms)
		{
			var bait = spread.Farthest(arm);
			spread.Draw(Line(StratTone.Danger, arm, Edge(arm, spread.Spots[bait]), 3f));
			spread.Tether(arm, bait);
		}

		spread.Script(Scripts + "Dynamis_Sigma", (me, m) => m.Add(Ring(0xFFFF00, Spot(Place(me)), 1f).Led() with { Thick = 4f, Fill = Filled }));
		foreach (var step in (StratStep[])[lines, spread])
		{
			step.Draw(Marker(StratTone.Boss, omega, "M"), Marker(StratTone.Object, arms[0], "Arm"), Marker(StratTone.Object, arms[1], "Arm"));
		}

		spread.Draw(Marker(StratTone.Boss, Center, "Final"));

		// 13 yalms from the middle, and on into the tower.
		var push = Step($"Towers {(flipped ? "opposite Omega-M" : "on Omega-M's side")}: knockback toward your waymark's tower", p => At(Tower(p), 1.8f), 4).Guide("Knockback", "Knockback to your tower").Throw(p => At(Tower(p), 14.8f));
		var land = Step("In the towers", p => At(Tower(p), 16.5f), 1).Guide("Towers", "Your tower");
		foreach (var step in (StratStep[])[push, land])
		{
			step.Hold(p => $"Was at {Letter(p)}");
			foreach (var (bearing, _) in towers)
			{
				step.Draw(Circle(StratTone.Tower, At(towerNorth + bearing, 17f), 3f));
			}

			step.Script(Scripts + "Dynamis_Sigma", (me, m) =>
			{
				foreach (var (bearing, names) in towers)
				{
					m.Add(Band(0xFFFF00, At(towerNorth + bearing, 17f), 2.5f, 3f, string.Join("\n", names)) with { Ink = 0xFFFF00, Size = 2f, Dim = 0.96f, Fill = Filled });
				}

				m.Add(Ring(0xFFFF00, Center, 0f).Led() with { Thick = 4f });
				m.Add(Strip(0xFF0000, Center, At(Tower(me), 17f)) with { Thick = 7f });
				if (step == push)
				{
					m.Add(Chat($"You are marker {Letter(me)}!"));
					m.Add(Chat(flipped ? "Inverted pattern" : "Default pattern"));
				}
			});
		}

		foreach (var p in Everyone)
		{
			push.Draw(Arrow(StratTone.Shown, push.Spots[p], At(Tower(p), 14.8f)) with { On = null });
		}

		push.Draw(Marker(StratTone.Boss, Center, "F"));
		return new StratScene("P5 Dynamis Sigma", [lines, spread, push, land])
			.Case("Glitch", far ? "Far" : "Mid")
			.Case("Your sign", p => Shapes[Shape(p)])
			.Case("Your side", p => na ? First(p) ? "Left" : "Right" : First(p) ? "Front" : "Back")
			.Case("Your pair", p => $"{(Double(p) ? "Both marked" : "One marked")}, {(Leads(p) ? "first" : "second")}")
			.Case("You", p => Marked(p) ? "Marked" : "No mark")
			.Case("Omega-M", Around[direction])
			.Case("Towers", flipped ? "Opposite Omega-M" : "On Omega-M's side");
	}

	#region Hello, World

	private enum SigmaRole : byte
	{
		LeftArm,
		RightArm,
		Far1,
		Far2,
		Near1,
		Near2,
		NearHolder,
		FarHolder,
	}

	// Where they end up: clockwise from Omega-F when the laser turns counterclockwise, a mirror image when it turns clockwise, and
	// yalms from the middle.
	private static (float Bearing, float Radius) SigmaSpot(SigmaRole role, bool clockwise)
	{
		var (bearing, radius) = role switch
		{
			SigmaRole.LeftArm => (316.5f, 19.5f),
			SigmaRole.RightArm => (43.5f, 19.5f),
			SigmaRole.Far1 => (0f, 19.5f),
			SigmaRole.Far2 => (180f, 19.5f),
			SigmaRole.Near1 => (90f, 19.5f),
			SigmaRole.Near2 => (105f, 19.5f),
			SigmaRole.NearHolder => (90f, 10f),
			_ => (180f, 10f),
		};
		return (clockwise && role > SigmaRole.RightArm ? (360f - bearing) % 360f : bearing, radius);
	}

	// Party markers as the game counts them: Attack 1 to 4 from 0, the binds after Attack 5.
	private const int Bind1Sign = 5;
	private const int Bind2Sign = 6;

	private static readonly string[] SigmaNames = ["Bind 1", "Bind 2", "Marked 1", "Marked 4", "Marked 2", "Marked 3", "Near world", "Distant world"];

	// Its own spots are of another strat.
	private static ScriptValuesWant SigmaWorld()
	{
		var values = new JObject
		{
			["BaitArm1Marker"] = Bind1Sign,
			["BaitArm2Marker"] = Bind2Sign,
			["BaitFar1Marker"] = 0,
			["BaitNear1Marker"] = 1,
			["BaitNear2Marker"] = 2,
			["BaitFar2Marker"] = 3,
			["ResolveBaitNearWithoutMarker"] = false,
		};
		foreach (var (role, name) in ((SigmaRole, string)[])[(SigmaRole.LeftArm, "BaitArm1"), (SigmaRole.RightArm, "BaitArm2"), (SigmaRole.Far1, "BaitFar1"),
			(SigmaRole.Far2, "BaitFar2"), (SigmaRole.Near1, "BaitNear1"), (SigmaRole.Near2, "BaitNear2"), (SigmaRole.NearHolder, "HelloNear"), (SigmaRole.FarHolder, "HelloFar")])
		{
			values[$"DegSpread{name}"] = (double)SigmaSpot(role, true).Bearing;
			values[$"DegSpread{name}Ccw"] = (double)SigmaSpot(role, false).Bearing;
			values[$"Radius{name}"] = (double)SigmaSpot(role, false).Radius;

			// 0: next to Omega-F for the laser.
			values[$"SpreadGroup{name}"] = role <= SigmaRole.Far1 ? 0 : 1;
		}

		return Want("P5 Sigma: Hello, World", "P5_Dynamis_Sigma_Hello_World", "P5_Dynamis_Sigma_Hello_World.cs", "Binds take the arms, 1 and 4 distant world, 2 and 3 near world",
			values, "Goes by the party's auto markers. The two binds agree on left and right themselves.");
	}

	private static Vector2 SigmaEnd(SigmaRole role, bool clockwise, float north)
	{
		var (bearing, radius) = SigmaSpot(role, clockwise);
		return At(north + bearing, radius);
	}

	// While the laser turns: out of its first line, and in front of or behind Omega-F when she kicks. North: where she is.
	private static Vector2 SigmaWait(SigmaRole role, bool clockwise, bool legs, float north)
	{
		var side = (clockwise ? -1f : 1f) * (role <= SigmaRole.Far1 ? 1f : -1f);
		var spot = legs ? Off(2f * side, -18f) : Off(6.5f * side, -17f);
		return Turn(role <= SigmaRole.Far1 ? spot : new Vector2(spot.X, 200f - spot.Y), north);
	}

	private static string SigmaWords(SigmaRole role) => role switch
	{
		SigmaRole.LeftArm or SigmaRole.RightArm => "Bait the arm",
		SigmaRole.Far1 or SigmaRole.Far2 => "Bait distant world",
		SigmaRole.Near1 or SigmaRole.Near2 => "Bait near world",
		SigmaRole.NearHolder => "Near world",
		_ => "Distant world",
	};

	private static StratScene SigmaWorldScene(Random random)
	{
		var direction = random.Next(8);
		var north = direction * 45f;
		var clockwise = random.Flip();
		var side = clockwise ? -1f : 1f;
		var staff = random.Flip();
		var players = random.Shuffled(Everyone);
		PartyPosition Who(SigmaRole role) => players[(int)role];
		SigmaRole Role(PartyPosition p) => (SigmaRole)Array.IndexOf(players, p);
		bool Near(PartyPosition p) => Role(p) <= SigmaRole.Far1;
		Vector2 V(float x, float z) => Turn(Off(x, z), north);
		Vector2 End(PartyPosition p) => SigmaEnd(Role(p), clockwise, north);

		var omega = V(0f, -10f);
		Vector2[] arms = [V(14.14f, 14.14f), V(-14.14f, 14.14f)];
		var wait = new StratStep("Binds and 1 next to Omega-F, everyone else opposite, out of the laser", p => SigmaWait(Role(p), clockwise, false, north))
			.Guide("Wait", "Out of the laser");
		var dodge = new StratStep(staff ? "Staff: stay there, the laser turns away" : "Legs: in front of and behind her, after the laser",
			p => SigmaWait(Role(p), clockwise, !staff, north)).Guide("Omega-F", staff ? "Stay" : "In line with Omega-F");
		var end = new StratStep("After the last laser: near and distant world, arms", End).Guide("Worlds", p => SigmaWords(Role(p)));

		// The first laser is in line with Omega-F; each one after it is 9 degrees further.
		void Laser(StratStep step, float turned)
		{
			step.Draw(Line(StratTone.Danger, At(north - (side * turned), 20.5f), At(north + 180f - (side * turned), 20.5f), 6f));
			step.Draw(Arrow(StratTone.Shown, At(north - (side * turned), 15f), At(north - (side * (turned + 35f)), 15f)));
		}

		Laser(wait, 0f);
		Laser(dodge, 36f);
		if (staff)
		{
			dodge.Draw(Line(StratTone.Danger, V(0f, -20.5f), V(0f, 20.5f), 5f), Line(StratTone.Danger, V(-18f, -10f), V(18f, -10f), 5f));
		}
		else
		{
			dodge.Draw(Line(StratTone.Danger, V(16f, -20.5f), V(16f, 20.5f), 12f), Line(StratTone.Danger, V(-16f, -20.5f), V(-16f, 20.5f), 12f));
		}

		foreach (var step in (StratStep[])[wait, dodge, end])
		{
			step.Hold(p => SigmaNames[(int)Role(p)]);
			step.Give(Who(SigmaRole.NearHolder), NearWorld, step == wait ? 18 : step == dodge ? 9 : 1).Give(Who(SigmaRole.FarHolder), DistantWorld, step == wait ? 18 : step == dodge ? 9 : 1);
			step.Draw(Marker(StratTone.Boss, omega, "F"), Marker(StratTone.Object, Center, "Rear"), Marker(StratTone.Object, arms[0], "Arm"), Marker(StratTone.Object, arms[1], "Arm"));
			foreach (var arm in arms)
			{
				var bait = step.Farthest(arm);
				step.Tether(arm, bait);
				if (step == end)
				{
					step.Draw(Line(StratTone.Danger, arm, Edge(arm, step.Spots[bait]), 3f));
				}
			}
		}

		Worlds(end, Who(SigmaRole.NearHolder), Who(SigmaRole.FarHolder), Who(SigmaRole.Near1), Who(SigmaRole.Near2), Who(SigmaRole.Far1), Who(SigmaRole.Far2));

		wait.Layout("P5 D2 - F finder", (_, m) => m.Add(Ring(0x00FF00, omega, 3f, "OMEGA-F (NORTH)").Led() with { Ink = 0x00FF00, Size = 2f, Dim = 1f, Fill = Filled }));
		void Clone(StratStep step, string name, uint color, float fill) => step.Layout(name, (_, m) =>
		{
			if (staff)
			{
				m.Add(Strip(color, V(0f, -50f), V(0f, 30f), 5.2f, fill));
				m.Add(Strip(color, V(-40f, -10f), V(40f, -10f), 5.2f, fill));
				return;
			}

			foreach (var x in (float[])[16f, -16f])
			{
				m.Add(Strip(color, V(x, -50f), V(x, 30f), 12f, fill));
			}
		});
		Clone(wait, "P5 D2 - F clone attack", 0xFFFF00, 0.16f);
		Clone(dodge, "P5 D2 - F clone attack 2", 0xFF0000, 0.31f);
		wait.Layout("P5 D2 rear power unit attack", (_, m) =>
		{
			m.Add(Strip(0xFFFF00, V(0f, -20f), V(0f, 20f), 6f, 0.31f));
			m.Add(Strip(0xFFFF00, V(-15f * side, -20f), V(-15f * side, 0f), 9f, 0.31f));
			m.Add(Strip(0xFFFF00, V(15f * side, 0f), V(15f * side, 20f), 9f, 0.31f));
		});
		end.Layout("P5 D2 Arm unit", (_, m) =>
		{
			foreach (var arm in arms)
			{
				var bait = end.Farthest(arm);
				m.Add(Strip(0x0000FF, arm, At(Bearing(arm, end.Spots[bait]), 40f) + (arm - Center), 3.2f, 0.2f));
			}
		});
		foreach (var step in (StratStep[])[wait, dodge, end])
		{
			WorldCheck(step, "P5 D2 Hello near/far world distance check", Who(SigmaRole.NearHolder), Who(SigmaRole.FarHolder), step == end);
			if (step != wait)
			{
				step.Layout("P5 D2 Final spots - Sausage", (_, m) =>
				{
					m.Add(WorldSpot(V(0f, 10f), "FAR SOURCE", 0x00AB9A, 0x00766D));
					foreach (var z in (float[])[18.82f, -18.82f])
					{
						m.Add(FarBaiter(V(0f, z), " FAR BAITER"));
					}

					foreach (var x in (float[])[-1f, 1f])
					{
						m.Add(WorldSpot(V(9.78f * x, 0f), "NEAR SOURCE", 0x0D8B00, 0x007600));
						m.Add(WorldSpot(V(19.1f * x, 0f), "near baiter", 0xB6B900, 0xADB400, 0));
						m.Add(WorldSpot(V(18.2f * x, 5.84f), "near baiter", 0xB6B900, 0xADB400, 0));
					}
				});
			}

			// Until Omega-F has cut: the safe side of the first laser, or her own line.
			step.Script(Scripts + "P5_Dynamis_Sigma_Hello_World", (me, m) => m.Add(Goal(step == end ? End(me)
				: At(north + (Near(me) ? 0f : 180f) + (step == wait || staff ? 22.5f * side : 0f), 19f), 0.5f)));
		}

		return new StratScene("P5 Sigma: Hello, World", [wait, dodge, end])
			.Case("You", p => SigmaNames[(int)Role(p)])
			.Case("Laser turns", clockwise ? "Clockwise" : "Counterclockwise")
			.Case("Omega-F", staff ? "Staff" : "Legs")
			.Case("Omega-F stands", Around[direction]);
	}

	/// <summary>The "distance check" layouts: the names of the two debuffs, and their circles in the last seconds.</summary>
	private static void WorldCheck(StratStep step, string layout, PartyPosition near, PartyPosition far, bool soon) => step.Layout(layout, (_, m) =>
	{
		m.Add(Ring(0x0000FF, near, soon ? 8f : 0f, "NEAR WORLD") with { Fill = soon ? 0.31f : 0f, Thick = 5f, Ink = 0x35FF00, Dim = 1f });
		m.Add(Ring(0x0000FF, far, soon ? 8f : 0f, "FAR WORLD") with { Fill = soon ? 0.31f : 0f, Thick = 5f, Ink = 0x00FFF3, Dim = 1f });
	});

	private static StratMark WorldSpot(Vector2 at, string text, uint color, uint paper, uint ink = 0xFFFFFF) =>
		Ring(color, at, 1f, text) with { Ink = ink, Paper = paper, Dim = 1f, Thick = 5f, Fill = Filled };

	private static StratMark FarBaiter(Vector2 at, string text) => Ring(0x17FF00, at, 1f, text) with { Ink = 0x00FF00, Dim = 0.61f, Thick = 3f, Fill = Filled };

	#endregion
}
