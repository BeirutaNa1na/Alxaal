// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P7: Dragon-king Thordan, in the middle and facing north.
internal static partial class DsrStrats
{
	private static readonly Vector2 FrontLeft = Off(-6.93f, -4f);
	private static readonly Vector2 FrontRight = Off(6.93f, -4f);
	private static readonly Vector2 Rear = Off(0f, 8f);

	private static void King(StratStep step) => step.Draw(Marker(StratTone.Boss, Center, "Dragon-king"), Arrow(StratTone.Boss, Center, Off(0f, -5f)));

	/// <summary>His sword: ice hits everything outside of his hitbox, flames everything inside.</summary>
	private static void Sword(StratStep step, bool ice)
	{
		step.Draw(ice ? Donut(StratTone.Danger, Center, 8f, 50f) : Circle(StratTone.Danger, Center, 8f));
		step.Layout("DSR P7 IN/OUT universal", (_, m) => m.Add(ice
			? Band(0xFF0000, Center, 8f, 28f) with { Thick = 6f, Fill = 0.47f }
			: Ring(0xFF0000, Center, 8f) with { Fill = 0.39f }));
	}

	private static string InOrOut(bool ice) => ice ? "Ice: inside his hitbox" : "Flames: outside his hitbox";

	/// <summary>A spot around him, for the way he looks. Turn: clockwise from his front.</summary>
	private static Vector2 Turned(float faces, float turn, float distance) => At(faces + turn, distance);

	/// <summary>Where to wait for the first exaflares: at the edge of the one behind him, on his left or right side.</summary>
	private static Vector2 ExaStart(float faces, bool right, bool ice) => Turned(faces, right ? 125f : -125f, ice ? 7f : 9.3f);

	private static string ExaStartWords(bool ice) => ice ? "Ice: inside his hitbox" : "Flames: outside his hitbox";

	private const string ExaInWords = "Into the one behind him";
	private const string ExaOutWords = "Straight back";

	private static readonly PartyPosition[][] Baits = [[M1, M2], [R1, R2], [H1, H2]];

	private static Vector2 TrinityTank(float faces, bool front, bool right) => front ? Turned(faces, 0f, 8.5f) : Turned(faces, right ? 52f : -52f, 9f);

	private static string TrinityWords(bool front) => front ? "In front of him" : "In front, to the side";

	private const string BaitWords = "Your Trinity: in the middle";
	private const string BehindWords = "Behind him, wait";

	// The towers: 0 in front of him to the left, 1 to the right, 2 behind him.
	private static float TowerTurn(int tower) => tower switch { 0 => -60f, 1 => 60f, _ => 180f };

	private static string TowerWords(int tower) => tower switch { 0 => "His front left", 1 => "His front right", _ => "Behind him" };

	/// <summary>Which tower of the first, second or third Akh Morn's Edge. NAUR's tanks each stand behind him once.</summary>
	private static int MornTower(DsrAkhMorn akhMorn, int time, PartyPosition p) => akhMorn == DsrAkhMorn.Six && time > 0
		? IsTank(p) ? (p == OT) == (time == 1) ? 2 : 1 : 0
		: IsTank(p) ? 2 : IsFirst(p) ? 0 : 1;

	/// <summary>Which tower of Morn Afah's Edge. Null: in the middle.</summary>
	private static int? AfahTower(bool na, bool second, PartyPosition p) => (na, second, p) switch
	{
		(_, true, R1) => 0,
		(_, true, R2) => 1,
		(_, true, OT) => 2,
		(_, true, _) => null,
		(true, _, MT) => 0,
		(true, _, H2) => 1,
		(true, _, H1) => 2,
		(false, _, H1) => 0,
		(false, _, H2) => 1,
		(false, _, MT) => 2,
		_ => null,
	};

	private static string GigaWords(int blast) => blast == 0 ? "Across from the first one" : "Around him, not through";

	private static StratScene ExaflareScene(Random random)
	{
		var ice = random.Flip();
		Vector2[] starts = [FrontLeft, FrontRight, Rear];
		var ways = new float[3];

		// Each goes ahead and to both sides of where it looks, never over all three starts.
		do
		{
			for (var i = 0; i < 3; i++)
			{
				ways[i] = random.Next(8) * 45f;
			}
		}
		while (Array.TrueForAll([0, 1, 2], i => Reaches(starts[i], i)));

		bool Reaches(Vector2 start, int but)
		{
			for (var i = 0; i < 3; i++)
			{
				for (var hit = 1; hit < 6; hit++)
				{
					if (i != but && Array.Exists(Hits(i, hit), at => Vector2.Distance(at, start) < 6f))
					{
						return true;
					}
				}
			}

			return false;
		}

		Vector2[] Hits(int start, int hit) => hit == 0 ? [starts[start]]
			: Array.ConvertAll([-90f, 0f, 90f], turn => starts[start] + ((At(ways[start] + turn, 7f) - Center) * hit));
		var first = new StratStep($"{(ice ? "Ice: start just inside his hitbox" : "Flames: start just outside his hitbox")}, at the edge of the exaflare behind him", p => Near(ExaStart(0f, false, ice), p)).Guide("Start", ExaStartWords(ice));
		var second = new StratStep("As soon as it hits, into the middle of the one behind him", p => Near(Off(0f, 8f), p)).Guide("In", ExaInWords);
		var third = new StratStep("As soon as the next ones hit, straight south between the two blue diamonds", p => Near(Off(0f, 13.5f), p)).Guide("Back", ExaOutWords);
		StratStep[] steps = [first, second, third];
		for (var hit = 0; hit < 3; hit++)
		{
			King(steps[hit]);
			for (var i = 0; i < 3; i++)
			{
				foreach (var at in Hits(i, hit))
				{
					steps[hit].Draw(Circle(StratTone.Danger, at, 6f));
				}

				if (hit == 0)
				{
					foreach (var turn in (float[])[-90f, 0f, 90f])
					{
						first.Draw(Arrow(StratTone.Shown, starts[i], starts[i] + ((At(ways[i] + turn, 1f) - Center) * 4f)));
					}
				}
			}
		}

		Sword(first, ice);
		static StratMark Sign(StratMark mark, string text) => mark with { Text = text, Thick = 5f, Fill = Filled, Ink = 0xFF0000, Paper = 0x29CCCC, Dim = 1f };
		first.Layout("DSR P7 Exaflare's Edge (start)", (_, m) =>
		{
			m.Add(Sign(Ring(0x29CCCC, At(240f, 8f), 1.9f), "START"));
			m.Add(Sign(Ring(0x29CCCC, At(120f, 8f), 1.9f), "START"));
			m.Add(Strip(0x29CCCC, Off(0f, 8f), Off(-5.8f, 5.45f)) with { Thick = 5f });
			m.Add(Strip(0x29CCCC, Off(0f, 8f), Off(5.5f, 5.27f)) with { Thick = 5f });
		});
		foreach (var step in steps)
		{
			step.Layout("DSR P7 Exaflare's Edge (part 2)", (_, m) =>
			{
				m.Add(Sign(Ring(0x29CCCC, Off(0f, 14f), 1.3f), "GOAL"));
				m.Add(Strip(0x29CCCC, Off(0f, 14.1f), Off(0f, 8f)) with { Thick = 10f });
				m.Add(Ring(0xABFF00, Off(0f, 8f), 0.5f) with { Thick = 5f, Fill = Filled });
			});
		}

		foreach (var (step, name, hit) in ((StratStep, string, int)[])[(second, "DSR P7 Second exaflare telegraph", 1), (third, "DSR P7 Third exaflare telegraph", 2)])
		{
			step.Layout(name, (_, m) =>
			{
				for (var i = 0; i < 3; i++)
				{
					foreach (var at in Hits(i, hit))
					{
						m.Add(Ring(0xFF0000, at, 6f) with { Fill = 0.31f });
					}
				}
			});
		}

		return new StratScene("P7 Exaflare's Edge", [.. steps]).Case("Sword", ice ? "Ice" : "Flames");
	}

	private static StratScene TrinityScene(Random random)
	{
		var after = random.Next(3);
		var baits = Baits[after];

		// They trade him after every pair.
		var front = after == 1 ? OT : MT;
		var steps = new List<StratStep>();
		foreach (var bait in baits)
		{
			var step = new StratStep(bait == baits[0] ? $"{bait} takes the first one in the middle, tanks apart" : $"Then {bait} goes in. After it the tanks trade him",
				p => p == bait ? Center : IsTank(p) ? TrinityTank(0f, p == front, true) : Near(Off(0f, 10.5f), p))
				.Guide(bait == baits[0] ? "First" : "Second", p => p == bait ? BaitWords : IsTank(p) ? TrinityWords(p == front) : BehindWords);
			King(step);
			foreach (var p in (PartyPosition[])[MT, OT, bait])
			{
				step.AddOn(StratTone.Spread, p, 3f);
			}

			steps.Add(step);
		}

		return new StratScene("P7 Trinity", steps).Case("After", after switch { 0 => "Exaflare's Edge", 1 => "Akh Morn's Edge", _ => "Gigaflare's Edge" });
	}

	private static StratScene MornScene(DsrAkhMorn akhMorn, Random random)
	{
		var ice = random.Flip();
		var third = random.Flip();

		// Closer in with ice, still in the tower.
		Vector2 In(int time, PartyPosition p) => Near(At(TowerTurn(MornTower(akhMorn, time, p)), ice ? 7f : 9.3f), p);
		var three = new StratStep(akhMorn == DsrAkhMorn.Six ? "The first time: light parties in front, tanks behind him" : "Every time: light parties in front, tanks behind him",
			p => In(0, p)).Guide("Towers", p => TowerWords(MornTower(akhMorn, 0, p)));
		List<StratStep> steps = [three];
		if (akhMorn == DsrAkhMorn.Six)
		{
			steps.Add(new StratStep(third ? "The third time the tanks change: the main tank with an invulnerability behind him" : "The second time: six front left, the off tank with an invulnerability behind him",
				p => In(third ? 2 : 1, p)).Guide("Next towers", p => TowerWords(MornTower(akhMorn, third ? 2 : 1, p))));
		}

		foreach (var step in steps)
		{
			King(step);
			step.Draw(Circle(StratTone.Tower, FrontLeft, 4f), Circle(StratTone.Tower, FrontRight, 4f), Circle(StratTone.Tower, Rear, 4f));
			Sword(step, ice);
			step.Layout("DSR P7 Highlight DPS towers", (_, m) =>
			{
				m.Add(Ring(0xFFF700, FrontLeft, 1.8f, "Left") with { Thick = 8f, Fill = Filled });
				m.Add(Ring(0xFF8E00, FrontRight, 1.8f, "Right") with { Thick = 8f, Fill = Filled });
				m.Add(Ring(0x001BFF, Rear, 1.8f, "Tank") with { Thick = 8f, Fill = Filled });
			});
		}

		var scene = new StratScene("P7 Akh Morn's Edge", steps).Case("Sword", InOrOut(ice));
		return akhMorn == DsrAkhMorn.Six ? scene.Case("Time", third ? "First, third" : "First, second") : scene;
	}

	private static readonly string[] Blasts = ["First", "Second", "Third"];

	private static StratScene GigaflareScene(Random random)
	{
		var ice = random.Flip();
		var order = random.Shuffled(0f, 120f, 240f);
		var steps = new List<StratStep>();
		for (var i = 0; i < 3; i++)
		{
			var way = order[i];
			var step = new StratStep(i switch { 0 => $"Opposite of the first one. {InOrOut(ice)}", 1 => "Around him, opposite of the second one", _ => "On in the same direction, opposite of the third one" },
				p => Tight(At(way + 180f, i == 0 && ice ? 7f : 10f), p)).Guide(Blasts[i], GigaWords(i));
			King(step);
			step.Draw(Circle(StratTone.Danger, At(way, 14f), 20f));
			for (var next = i + 1; next < 3; next++)
			{
				step.Draw(Circle(StratTone.Shown, At(order[next], 14f), 2f, (next + 1).ToString()));
			}

			if (i == 0)
			{
				Sword(step, ice);
			}

			steps.Add(step);
		}

		return new StratScene("P7 Gigaflare's Edge", steps)
			.Case("Sword", ice ? "Ice" : "Flames")
			.Case("Order", string.Join(", ", Array.ConvertAll(order, static way => way switch { 0f => "north", 120f => "southeast", _ => "southwest" })));
	}

	private static StratScene AfahEdgeScene(bool na)
	{
		Vector2 Spot(bool second, PartyPosition p) => (AfahTower(na, second, p) ?? (second ? AfahTower(na, false, p) : null)) is { } tower ? At(TowerTurn(tower), 8f) : Near(Off(0f, 1f), p);
		var first = new StratStep("Healers and the main tank take the first towers and die", p => Spot(false, p))
			.Guide("First", p => AfahTower(na, false, p) is { } tower ? TowerWords(tower) : "Out of the towers");
		var second = new StratStep("Ranged and the off tank take the second ones", p => Spot(true, p))
			.Guide("Second", p => p is MT or H1 or H2 ? null : AfahTower(na, true, p) is { } tower ? TowerWords(tower) : "Out of the towers").Rest(p => p is MT or H1 or H2);
		foreach (var step in (StratStep[])[first, second])
		{
			King(step);
			step.Draw(Circle(StratTone.Tower, FrontLeft, 4f), Circle(StratTone.Tower, FrontRight, 4f), Circle(StratTone.Tower, Rear, 4f));
		}

		second.Hold(p => p is MT or H1 or H2 ? "Dead" : null);
		return new StratScene("P7 Morn Afah's Edge", [first, second]);
	}
}
