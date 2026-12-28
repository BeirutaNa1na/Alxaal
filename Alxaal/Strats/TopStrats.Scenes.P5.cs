// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P5: Delta.
internal static partial class TopStrats
{
	private const uint NearWorld = 3442;
	private const uint DistantWorld = 3443;

	/// <summary>Where a line from one point through another leaves the floor.</summary>
	private static Vector2 Edge(Vector2 from, Vector2 through, float radius = 20.5f)
	{
		var d = Vector2.Normalize(through - from);
		var f = from - Center;
		var b = Vector2.Dot(f, d);
		var c = f.LengthSquared() - (radius * radius);
		var root = (b * b) - c;
		return root <= 0f ? through : from + (d * (MathF.Sqrt(root) - b));
	}

	/// <summary>The two "world" debuffs: a wide hit on their holders, a small one on the two players each of them jumps to.</summary>
	private static void Worlds(StratStep step, PartyPosition near, PartyPosition far, params PartyPosition[] jumps)
	{
		step.AddOn(StratTone.Danger, near, 8f);
		step.AddOn(StratTone.Danger, far, 8f);
		foreach (var p in jumps)
		{
			step.AddOn(StratTone.Spread, p, 4f);
		}
	}

	#region Delta's spots

	// With the eye in the north, so Beetle Omega in the west and Final Omega in the east. Seats: inner and outer blue, inner and outer
	// green, the first of each pair in the north.
	private static Vector2[] DeltaLines(bool na) => na
		? [Off(-6f, -3f), Off(-6f, 3f), Off(-10f, -7f), Off(-10f, 7f), Off(4f, -6f), Off(4f, 6f), Off(9.5f, -10f), Off(9.5f, 10f)]
		: [Off(-7.5f, -3.7f), Off(-7.5f, 3.7f), Off(-12.2f, -2.2f), Off(-12.2f, 2.2f), Off(6.7f, -3.7f), Off(6.7f, 3.7f), Off(11.5f, -9f), Off(11.5f, 9f)];

	// After the fists: the inner pairs step out to the outer ones.
	private static Vector2 DeltaReady(bool na, int seat) => seat switch
	{
		0 => na ? Off(-10f, -3f) : Off(-12.2f, -5.5f),
		1 => na ? Off(-10f, 3f) : Off(-12.2f, 5.5f),
		4 => DeltaLines(na)[6],
		5 => DeltaLines(na)[7],
		_ => DeltaLines(na)[seat],
	};

	// The pair whose blue tether breaks at once: NAUR's outer one, LPDU's inner one. It joins the other two.
	private static int DeltaEarly(bool na) => na ? 2 : 0;

	private static Vector2 DeltaLanded(bool na, int seat) => DeltaReady(na, seat < 4 && (seat & 2) == DeltaEarly(na) ? seat ^ 2 : seat);

	// The arms from the northwest clockwise by pairs. Outer blue take those next to Beetle Omega, inner green the ones in line with the
	// eye, outer green those next to Final Omega.
	private static readonly Vector2[] DeltaArms = [Off(-17.32f, -10f), Off(-17.32f, 10f), Off(0f, -20f), Off(0f, 20f), Off(17.32f, -10f), Off(17.32f, 10f)];

	private static int? DeltaArm(int seat) => seat < 2 ? null : seat - 2;

	// Whoever baits an arm stands on the side its arrow comes from.
	private static Vector2 DeltaBait(int arm, bool clockwise) => Turn(At(Bearing(Center, DeltaArms[arm]), 19.4f), clockwise ? -8.6f : 8.6f);

	private static Vector2 DeltaMiddle(int seat) => Off(0f, seat == 0 ? -6f : 6f);

	// Three blues share the stack on the safe side (1: the south); the one hit goes out, toward Beetle Omega.
	private static Vector2 DeltaMonitors(bool na, int seat, bool hit, bool monitor, float safe) => seat switch
	{
		4 => Off(-10f, -12f),
		5 => Off(-10f, 12f),
		6 => Off(10f, -12f),
		7 => Off(10f, 12f),
		_ => Off(hit ? 10f : 0f, (monitor ? 3f : 1f) * safe),
	};

	private static string DeltaWords(int seat) => $"{((seat & 2) == 0 ? "Inner" : "Outer")} {(seat < 4 ? "blue" : "green")}";

	private static string DeltaMonitorWords(int seat, bool hit, bool monitor) =>
		seat > 3 ? "Bait a monitor" : hit ? "Out of the stack" : monitor ? "Stack, monitor out" : "Stack";

	// Open: the side Beetle Omega leaves, 1 for the south. Inner greens catch the near world, outer greens the distant one; whoever is
	// on that side already stays there.
	private static Vector2 DeltaWorlds(int seat, bool near, bool far, float open) => near ? Off(0f, 6f * open)
		: far ? Off(0f, 19f * open)
		: seat < 4 ? Off(9.5f, 17f * open)
		: seat < 6 ? Off(-9.5f, (seat == (open > 0f ? 4 : 5) ? 3.5f : 9.5f) * open)
		: seat == (open > 0f ? 7 : 6) ? Off(16f, 10f * open)
		: Off(-19f, open);

	private static string DeltaWorldWords(int seat, bool near, bool far) => near ? "Near world"
		: far ? "Distant world"
		: seat < 4 ? "Out of the way"
		: seat < 6 ? "Bait near world"
		: "Bait distant world";

	private static Vector2 DeltaEnd(int seat, float open) => seat < 6 ? Off(0f, 7f * open) : Off(seat == (open > 0f ? 7 : 6) ? 4f : -4f, 2.6f * open);

	#endregion

	private static StratScene DeltaScene(bool na, Random random)
	{
		// As with the eye in the north: Beetle Omega in the west, Final Omega in the east.
		var turn = random.Next(4) * 90f;
		Vector2 V(float x, float z) => Turn(Off(x, z), turn);
		var beetle = V(-20f, 0f);
		var final = V(20f, 0f);
		var eye = V(0f, -21f);

		// Pairs: inner and outer blue, inner and outer green; the first of each in the north.
		var seats = random.Shuffled(Everyone);
		var start = (PartyPosition[])seats.Clone();
		var yellow = new bool[8];
		foreach (var half in (int[])[0, 4])
		{
			bool[] fists = random.Shuffled(true, true, false, false);
			fists.CopyTo(yellow, half);
		}

		// The inner pairs change places when a fist is the same color as the outer partner's.
		var swapBlue = yellow[0] == yellow[2];
		var swapGreen = yellow[4] == yellow[6];
		bool Fist(PartyPosition p) => yellow[Array.IndexOf(start, p)];
		if (swapBlue)
		{
			(seats[0], seats[1]) = (seats[1], seats[0]);
		}

		if (swapGreen)
		{
			(seats[4], seats[5]) = (seats[5], seats[4]);
		}

		int Seat(PartyPosition p) => Array.IndexOf(seats, p);
		bool Blue(PartyPosition p) => Seat(p) < 4;
		bool Inner(PartyPosition p) => Seat(p) is 0 or 1 or 4 or 5;
		PartyPosition Fellow(PartyPosition p) => seats[Seat(p) ^ 2];

		var early = DeltaEarly(na);
		var lineup = Array.ConvertAll(DeltaLines(na), v => Turn(v, turn));
		var arms = Array.ConvertAll(DeltaArms, v => Turn(v, turn));
		var clockwise = Array.ConvertAll(arms, _ => random.Flip());
		Vector2 Bait(int arm) => Turn(DeltaBait(arm, clockwise[arm]), turn);

		var monitorPlayer = seats[random.Next(4)];
		var screenRight = random.Flip();
		var hit = seats[random.Next(2)];
		var blues = random.Shuffled(seats[..4]);
		var (near, far) = (blues[0], blues[1]);

		// 1: Final Omega's screens point north, so the south is safe. The same for Beetle Omega's cleave.
		var safe = random.Flip() ? 1f : -1f;
		var open = random.Flip() ? 1f : -1f;

		StratStep Step(string title, Func<PartyPosition, Vector2> spot, bool active, int seconds)
		{
			var step = new StratStep(title, spot);
			step.Hold(p => $"{(Inner(p) ? "Inner" : "Outer")} {(Blue(p) ? "blue" : "green")}{(p == near ? ", near world" : p == far ? ", distant world" : string.Empty)}");
			foreach (var p in Everyone)
			{
				step.Give(p, Blue(p) ? active ? 1673u : 3504u : active ? 1672u : 3440u, active ? 0 : seconds);
			}

			return step.Give(near, NearWorld, seconds + 22).Give(far, DistantWorld, seconds + 22)
				.Draw(Marker(StratTone.Boss, beetle, "Beetle"), Marker(StratTone.Boss, final, "Final"));
		}

		void Tethers(StratStep step, params int[] pairs)
		{
			foreach (var pair in pairs)
			{
				step.Tether(step.Spots[seats[pair]], seats[pair + 1]);
			}
		}

		var script = Scripts + "Dynamis_Delta";
		var go = Step("Blue tethers to Beetle Omega, green ones to Final Omega", p => lineup[Array.IndexOf(start, p)], false, 16)
			.Guide("Lines", p => DeltaWords(Array.IndexOf(start, p)));
		Tethers(go, 0, 2, 4, 6);
		go.Script(script, (me, m) =>
		{
			m.Add(Ring(Blue(me) ? 0x0000FFu : 0x00C400u, Blue(me) ? beetle : final, 0f).Led() with { Thick = 3f });
			m.Add(Blue(me) ? Call(me, "Blue - to beetle!", 0x0099FF) : Call(me, "Green - to final (stretch)", 0x00CC22));
		});

		var check = Step(swapBlue || swapGreen
			? $"Fists: inner {(swapBlue && swapGreen ? "pairs swap" : swapBlue ? "blue swaps" : "green swaps")}"
			: "Fists: colors differ, no swap", p => Turn(DeltaReady(na, Seat(p)), turn), false, 5)
			.Guide("Fists", p => Seat(p) != Array.IndexOf(start, p) ? "Swap with your partner" : "Stay on this side");
		Tethers(check, 0, 2, 4, 6);
		var land = Step($"{(na ? "Outer" : "Inner")} blue tether breaks: into the other two, laser", p => Turn(DeltaLanded(na, Seat(p)), turn), true, 3)
			.Guide("Laser", p => Seat(p) < 4 && (Seat(p) & 2) == early ? "Break the tether, stack" : "Stack, out of the laser");
		Tethers(land, 2 - early, 4, 6);
		foreach (var p in Everyone)
		{
			var tone = Fist(p) ? StratTone.Lightning : StratTone.Ice;
			var home = lineup[Array.IndexOf(start, p)];
			check.Draw(Marker(tone, Center + (Vector2.Normalize(home - Center) * MathF.Min((home - Center).Length() + 3f, 18f)), Fist(p) ? "Yellow" : "Blue"));
			land.AddOn(tone, p, 3f);
		}

		check.Script(script, (me, m) =>
		{
			var swap = Inner(me) && (Blue(me) ? swapBlue : swapGreen);
			if (swap)
			{
				m.Add(Call(me, "Swap to other side!", 0xE268A8) with { When = StratWhen.Before });
			}

			var when = swap ? StratWhen.After : StratWhen.Always;
			m.Add(Call(me, Blue(me) ? "Prepare to break tether then stack!" : "Stack together", 0x000000) with { When = when });
			m.Add(Ring(0xFF0000, Fellow(me), 0f).Led() with { Thick = 4f, When = when });
		});
		land.Script(script, (me, m) =>
		{
			m.Add(Ring(0xFF0000, Fellow(me), 0f).Led() with { Thick = 4f });
			m.Add(!Blue(me) ? Call(me, "Stack together", 0x000000)
				: (Seat(me) & 2) == early ? Call(me, "STACK WITH YOUR PARTNER FAST", 0xA335EE)
				: Call(me, "Await for debuff before breaking!", 0xFF0000));
		});
		land.Draw(Line(StratTone.Danger, eye, V(0f, 20.5f), 8f), Marker(StratTone.Boss, eye, "Eye"));
		check.Draw(Marker(StratTone.Boss, eye, "Eye"));
		land.Layout("P5 D1 Optical unit finder - line", (_, m) =>
		{
			m.Add(Strip(0x00FFFF, V(0f, -10f), V(0f, 20f), 8f, 0.31f) with { Thick = 5f, Text = "EYE", Ink = 0x000000, Size = 7f, Dim = 0f });
			m.Add(Strip(0xFF0000, V(0f, -45f), V(0f, -10f), 8f, 0.31f) with { Thick = 5f, Text = "EYE", Ink = 0x000000, Size = 7f, Dim = 0f });
		});

		int? Arm(PartyPosition p) => DeltaArm(Seat(p));
		var bait = Step("Bait your arm, inner blue in the middle", p => Arm(p) is { } arm ? Bait(arm) : Turn(DeltaMiddle(Seat(p)), turn), true, 1)
			.Guide("Arms", p => Arm(p) != null ? "Bait the arm" : "Middle, bait the shield");
		Tethers(bait, 4, 6);
		for (var i = 0; i < arms.Length; i++)
		{
			bait.Draw(Line(StratTone.Danger, arms[i], Edge(arms[i], Bait(i)), 4f));
			bait.Draw(Marker(StratTone.Object, arms[i], clockwise[i] ? "Right" : "Left"));
		}

		bait.Draw(Marker(StratTone.Boss, Center, "M"));
		bait.AddOn(StratTone.Spread, hit, 5f);
		bait.Has[hit] = "Beyond Defense";
		bait.Script(script, (me, m) =>
		{
			if (Arm(me) is not { } arm)
			{
				m.Add(Call(me, "Middle, bait Beyond Defense", 0xFF0000));
				return;
			}

			m.Add(Call(me, "Bait designated arm", 0xFFB500));
			m.Add(Ring(0xFFFF00, arms[arm], 0f, "BAIT").Led() with { Thick = 5f, Size = 2f, Dim = 1f });
		});
		bait.Layout("P5 D1 Arms Turning Bait Spots", (_, m) =>
		{
			for (var i = 0; i < arms.Length; i++)
			{
				var at = arms[i] + (At(Bearing(arms[i], Center) + (clockwise[i] ? 80f : -80f), 3f) - Center);
				m.Add(Ring(0xFF0000, at, 0.5f) with { Thick = 5f, Fill = Filled });
				m.Add(Strip(0xFF0000, arms[i], at) with { Thick = 3f });
			}
		});

		var monitors = Step("Monitors: greens in the corners, blues stack on the safe side", p => Turn(DeltaMonitors(na, Seat(p), p == hit, p == monitorPlayer, safe), turn), true, 0)
			.Guide("Monitors", p => DeltaMonitorWords(Seat(p), p == hit, p == monitorPlayer));
		Tethers(monitors, 4, 6);
		monitors.Give(monitorPlayer, screenRight ? 3452u : 3453u).Give(hit, 2534);
		monitors.Has[monitorPlayer] += ", monitor";
		var shot = Bearing(Center, V(0f, safe));
		monitors.Looks[monitorPlayer] = (shot + (screenRight ? 270f : 90f)) % 360f;
		monitors.Draw(Line(StratTone.Cone, V(20f, -10f * safe), V(-20f, -10f * safe), 10f));
		monitors.Draw(Arrow(StratTone.Cone, monitors.Spots[monitorPlayer], monitors.Spots[monitorPlayer] + (At(shot, 8f) - Center)));
		monitors.Draw(Circle(StratTone.Stack, V(0f, safe), 6f));
		foreach (var p in seats[4..])
		{
			monitors.AddOn(StratTone.Spread, p, 7f);
		}

		monitors.Script(script, (me, m) =>
		{
			m.Add(!Blue(me) ? Call(me, "Spread for monitors baits", 0x00CC22)
				: me == hit ? Call(me, "AVOID STACK AND MONITORS", 0xB33333)
				: Call(me, "Stack in middle", 0x00CC22));
			if (me == hit)
			{
				m.Add(Ring(0x0000FF, beetle, 0f).Led() with { Thick = 3f });
			}
		});
		monitors.Layout("P5 D1 Oversampled Wave Cannon", (me, m) =>
		{
			m.Add(Strip(0xFFFF00, V(20f, -10f * safe), V(-20f, -10f * safe), 10f, 0.59f) with { Thick = 3f });
			m.Add(Strip(0xFF0000, V(5f, 12f * safe), V(-10f, 12f * safe), 5f));
			if (me == monitorPlayer)
			{
				m.Add(Wedge(0xFF00FF, me, shot, 180f, 4.5f) with { Thick = 5f });
			}
		});
		monitors.Layout("P5 D1 - Oversampled Wave Cannon explosion", (me, m) =>
		{
			if (!Blue(me))
			{
				m.Add(Ring(0xE1FF00, me, 7f) with { Fill = 0.27f });
			}
		});

		var worlds = Step("Beetle cleaves: near and distant world", p => Turn(DeltaWorlds(Seat(p), p == near, p == far, open), turn), true, 0)
			.Guide("Worlds", p => DeltaWorldWords(Seat(p), p == near, p == far));
		Tethers(worlds, 6);
		worlds.Draw(Fan(StratTone.Danger, beetle, Bearing(beetle, final) + (open > 0f ? -90f : 90f), 210f, 60f));
		Worlds(worlds, near, far, seats[4..]);
		worlds.Script(script, (me, m) =>
		{
			if (me == near || me == far)
			{
				m.Add(me == near ? Call(me, "NEAR WORLD", 0x00CC22) : Call(me, "FAR WORLD", 0x0070FF));
			}
			else if (Blue(me))
			{
				m.Add(Call(me, "Bait near world", 0x000000));
			}
			else if (Inner(me))
			{
				m.Add(Call(me, "Break - go CLOSE!", 0xFF0000) with { When = StratWhen.Before });
				m.Add(Call(me, "Go to chill spot", 0x000000) with { When = StratWhen.After });
			}
			else
			{
				m.Add(Call(me, "Far - maintain tether, bait far world", 0x00CC22));
			}
		});
		worlds.Layout("P5 D1 Hello near/far world distance check", (_, m) =>
		{
			m.Add(Ring(0x0000FF, near, 8f, "NEAR WORLD") with { Fill = 0.31f, Thick = 5f, Ink = 0x35FF00, Dim = 1f });
			m.Add(Ring(0x0000FF, far, 8f, "FAR WORLD") with { Fill = 0.31f, Thick = 5f, Ink = 0x00FFF3, Dim = 1f });
		});

		var end = Step("Debuffs gone: the outer green tether breaks", p => Turn(DeltaEnd(Seat(p), open), turn), true, 0)
			.Guide("Last tether", p => Seat(p) > 5 ? "Break the tether: close" : "Middle");
		Tethers(end, 6);
		end.Script(script, (me, m) =>
		{
			if (Seat(me) is 6 or 7)
			{
				m.Add(Call(me, "Break - go CLOSE!", 0xFF0000));
			}
		});
		end.Statuses.Clear();
		end.Give(seats[6], 1672).Give(seats[7], 1672);
		return new StratScene("P5 Dynamis Delta", [go, check, land, bait, monitors, worlds, end])
			.Case("Your tether", p => $"{(Inner(p) ? "Inner" : "Outer")} {(Blue(p) ? "blue" : "green")}")
			.Case("World", p => p == near ? "Near" : p == far ? "Distant" : "None")
			.Case("You", p => p == hit && p == monitorPlayer ? "Beyond Defense and monitor" : p == hit ? "Beyond Defense" : p == monitorPlayer ? "Monitor" : "Neither")
			.Case("Your fist", p => !Inner(p) || !(Blue(p) ? swapBlue : swapGreen) ? "No swap" : "You swap")
			.Case("Beetle Omega", Cardinals[(int)MathF.Round(Bearing(Center, beetle) / 90f) % 4]);
	}
}
