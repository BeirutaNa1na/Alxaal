// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P5: The Ultima Weapon.
internal static partial class UwuStrats
{
	private static bool OffLine(Vector2 at, Vector2 from, float bearing, float half)
	{
		var way = At(bearing, 1f) - Center;
		var to = at - from;
		return Vector2.Dot(to, way) < -1f || MathF.Abs((way.X * to.Y) - (way.Y * to.X)) > half;
	}

	private static bool OffLines(Vector2 at, Vector2 titan, float facing, float[] lines) =>
		!Array.Exists(lines, line => !OffLine(at, titan, facing + line, 3.3f));

	private static StratScene PredationScene(Random random)
	{
		while (true)
		{
			if (TryPredation(random) is { } scene)
				return scene;
		}
	}

	private static StratScene? TryPredation(Random random)
	{
		var garudaWay = (random.Next(4) * 90f) + 45f;
		var ultimaWay = (random.Next(4) * 90f) + 45f;
		var ifritWay = (random.Next(4) * 90f) + 45f;
		var titanWay = random.Next(4) * 90f;
		if (ultimaWay == ifritWay)
			return null;

		var garuda = At(garudaWay, 4.24f);
		var ultima = At(ultimaWay, 17f);
		var ifrit = At(ifritWay, 19.4f);
		var titan = At(titanWay, 17f);

		// Two walls are out of Garuda's reach, and Titan never stands at both.
		float[] walls = [.. Array.FindAll((float[])[0f, 90f, 180f, 270f], w => w != titanWay && Vector2.Distance(At(w, 18f), garuda) > 20f)];
		if (walls.Length == 0)
			return null;

		var wall = walls[random.Next(walls.Length)];
		Vector2 Along(float side) => Turn(Off(side, -18f), wall);
		bool First(Vector2 at) => OffLine(at, Center, ifritWay, 9.3f) && OffLine(at, Center, ifritWay + 180f, 9.3f) && OffLines(at, titan, titanWay + 180f, FirstLines);
		bool Second(Vector2 at) => Vector2.Distance(at, ultima) > 14.5f && OffLine(at, Center, wall, 5.4f) && OffLines(at, titan, titanWay + 180f, SecondLines);
		float? Side(Func<Vector2, bool> safe, float wish)
		{
			for (var far = 3.8f; far <= 6.4f; far += 0.2f)
			{
				foreach (var side in (float[])[wish * far, -wish * far])
				{
					if (safe(Along(side)))
						return side;
				}
			}

			return null;
		}

		// Away from Ultima for the second hits, so the first ones are dodged on the other side where that works.
		var away = Vector2.Distance(Along(6f), ultima) > Vector2.Distance(Along(-6f), ultima) ? 1f : -1f;
		if (Side(Second, away) is not { } second || Side(First, -MathF.Sign(second)) is not { } first)
			return null;

		var pick = new StratStep("A wall away from Garuda and without Titan", p => Tight(Along(0f), p));
		var one = new StratStep("First hits: a step along the wall, out of Titan's lines", p => Tight(Along(first), p));
		var two = new StratStep(MathF.Sign(second) == MathF.Sign(first) ? "Second hits: further along the wall, away from Ultima" : "Second hits: over to the other side, away from Ultima", p => Tight(Along(second), p));
		one.Draw(Through(ifritWay, 9f), Circle(StratTone.Danger, garuda, 20f));
		two.Draw(Through(ifritWay + 45f, 5f), Through(ifritWay - 45f, 5f), Circle(StratTone.Danger, ultima, 14f));
		Landslide(one, titan, titanWay + 180f, FirstLines);
		Landslide(two, titan, titanWay + 180f, SecondLines);
		LandslideMarks(one, titan, titanWay + 180f);
		LandslideMarks(two, titan, titanWay + 180f, true);
		CycloneMarks(one, ifritWay);
		foreach (var step in (StratStep[])[pick, one, two])
		{
			step.Draw(Marker(StratTone.Boss, garuda, "Garuda"), Marker(StratTone.Boss, ifrit, "Ifrit"), Marker(StratTone.Boss, titan, "Titan"), Marker(StratTone.Boss, ultima, "Ultima"));
			step.Layout("UWU Predation", (_, m) =>
			{
				foreach (var side in (float[])[3f, -3f])
					m.Add(Strip(0xFF0000, Facing(garuda, garudaWay + 180f, 0f, 3f), Facing(garuda, garudaWay + 180f, side, 6f)) with { Thick = 5f });

				foreach (var (x, z) in ((float, float)[])[(-6.5f, -17.8f), (6.5f, -17.8f), (17.8f, -6.5f), (17.8f, 6.5f), (6.5f, 17.8f), (-6.5f, 17.8f), (-17.8f, 6.5f), (-17.8f, -6.5f)])
					m.Add(Ring(0x0064FF, Off(x, z), 0.25f) with { Thick = 5f, Fill = Filled });
			});
		}

		pick.Guide("Pick", "This wall is out of Garuda's reach");
		one.Guide("One", "Out of the dash and the first lines");
		two.Guide("Two", "Out of the second hits");
		return new StratScene("P5 Ultimate Predation", [pick, one, two])
			.Case("Garuda", Point(garudaWay))
			.Case("Titan", Point(titanWay))
			.Case("Ultima", Point(ultimaWay));
	}

	private static StratScene EruptionScene(Random random)
	{
		// Titan lands southeast or southwest and aims at where the party stands in front of Ultima.
		var side = random.Flip() ? 1f : -1f;
		var titan = Off(13.7f * side, 13.7f);
		var ultima = Off(0f, -3.5f);
		var inner = Off(0f, -9.5f);
		var facing = Bearing(titan, Off(0f, -8.9f));
		var bait = new StratStep("R1 and R2 bait from the south up along the walls, the others stay in front of Ultima",
			p => p == R1 ? Off(-13f, -8.5f) : p == R2 ? Off(13f, -8.5f) : Tight(Off(0f, -8f), p));
		foreach (var (x, z) in ((float, float)[])[(4f, 15f), (10.5f, 8.5f), (15f, -1f), (13f, -8.5f)])
		{
			var last = z == -8.5f;
			bait.Draw(Circle(StratTone.Danger, Off(-x, z), 8f) with { When = last ? StratWhen.After : StratWhen.Before, On = R1 });
			bait.Draw(Circle(StratTone.Danger, Off(x, z), 8f) with { When = last ? StratWhen.After : StratWhen.Before, On = R2 });
		}

		var between = new StratStep("All together: between the plumes at the wall and the bombs in the middle", p => Tight(inner, p));
		for (var way = 0f; way < 360f; way += 90f)
			between.Draw(Circle(StratTone.Danger, At(way, 18f), 8f), Circle(StratTone.Danger, At(way + 45f, 15.6f), 8f));

		foreach (var (x, z) in ((float, float)[])[(-3f, -5f), (3f, -5f), (6f, 0f), (3f, 5f), (-3f, 5f), (-6f, 0f)])
			between.Draw(Circle(StratTone.Fire, Off(x, z), 5f));

		var wall = new StratStep("Out to the wall as the plumes go off: Titan's Landslide misses there", p => Tight(Off(0f, -18f), p));
		Landslide(wall, titan, facing, FirstLines);
		LandslideMarks(wall, titan, facing);
		var step = new StratStep("Ultima's Landslide: a few steps to the side Titan is on", p => Tight(Off(3.9f * side, -17.5f), p));
		Landslide(step, ultima, 0f, UltimaLines);
		var back = new StratStep("Back to the middle for Titan's second hit", p => Tight(Off(0f, -18f), p));
		Landslide(back, titan, facing, SecondLines);
		LandslideMarks(back, titan, facing, true);
		foreach (var s in (StratStep[])[bait, between, wall, step, back])
			s.Draw(Marker(StratTone.Boss, ultima, "Ultima"));

		foreach (var s in (StratStep[])[wall, step, back])
			s.Draw(Marker(StratTone.Boss, titan, "Titan"));

		bait.Guide("Bait", p => p is R1 or R2 ? "Bait the next Eruption" : null);
		between.Guide("Between", "Between the plumes and the bombs");
		wall.Guide("Wall", "Out to the wall");
		step.Guide("Step", "A few steps to Titan's side");
		back.Guide("Back", "Back to the middle for the second hit");
		return new StratScene("P5 Eruptions", [bait, between, wall, step, back]).Case("Titan", side > 0f ? "Southeast" : "Southwest");
	}

	private static StratScene AnnihilationScene(UwuOrbs split, Random random)
	{
		var west = random.Flip();
		var healer = random.Flip() ? H1 : H2;
		var crush = random.Shuffled(M1, M2, R1, R2)[0];
		var ultima = Off(0f, -10f);
		var titanWay = west ? 135f : 225f;
		var ifritWay = west ? 225f : 135f;
		var titan = At(titanWay, 19.4f);
		var ifrit = At(ifritWay, 19.4f);
		var orb = Off(2f, -4f);
		var melee = split == UwuOrbs.ThreeThreeOneOne;
		var both = split == UwuOrbs.TwoEach;
		var left = Off(-6f, -4.5f);
		var right = Off(2.5f, -3.7f);
		Vector2 OnOrb(PartyPosition p) => p == MT ? Off(1.6f, -3.2f) : p == OT ? Off(2.8f, -4.4f) : Off(1.4f, -4.7f);
		bool Early(PartyPosition p) => IsTank(p) || (melee && p == M1);

		// One tank alone for the last two: in most kills it is the main tank.
		bool Late(PartyPosition p) => p == MT || (both && p == OT);
		Vector2 North(PartyPosition p) => Tight(Off(-0.8f, -17.5f), p);

		var one = new StratStep("Stacked tight on Ultima's southwest side, then right out of the first weight", p => Tight(right, p));
		one.Draw(Circle(StratTone.Danger, left, 6f));
		var two = new StratStep("Back left out of the second weight: share Flaming Crush", p => Tight(left, p));
		two.Draw(Circle(StratTone.Danger, right, 6f), Donut(StratTone.Danger, Center, 12f, 25f) with { When = StratWhen.Before });
		two.AddOn(StratTone.Stack, crush, 4f);
		var three = new StratStep($"{(melee ? "Both tanks and a melee take" : "Both tanks take")} the first orb, R1 the tether south, healers west, others north",
			p => Early(p) ? OnOrb(p) : p == R1 ? Off(-1f, 6.5f) : IsHealer(p) ? Near(Off(-11f, 3f), p) : Tight(Off(-6.5f, -12.5f), p));
		three.Draw(Circle(StratTone.Danger, left, 6f));
		three.Tether(Off(0f, 19.5f), R1);
		three.Give(R1, ThermalLow);
		var four = new StratStep("The same ones take the second orb. Searing Wind healer far south, the others to the north wall",
			p => Early(p) ? OnOrb(p) : p == healer ? Off(0f, 17.5f) : p == R1 ? Off(-10.5f, -8f) : North(p));
		var five = new StratStep("All north: Titan's Landslide and Ifrit's dash miss there", p => p == healer ? Off(0f, 17.7f) : p == MT ? Off(-1.8f, -16f) : p == OT ? Off(1f, -16.7f) : North(p));
		Landslide(five, titan, titanWay + 180f, FirstLines);
		LandslideMarks(five, titan, titanWay + 180f);
		five.Draw(Through(ifritWay, 9f));
		CycloneMarks(five, ifritWay);
		var six = new StratStep($"Into where it just hit: party northwest, {(both ? "tanks" : "one tank")} northeast, the healer toward Ifrit",
			p => p == healer ? Off(west ? -7.5f : 7.5f, 15f) : Late(p) ? Off(7.5f, p == OT ? -12.2f : -11f) : Tight(Off(-9.5f, -12.5f), p));
		Landslide(six, titan, titanWay + 180f, SecondLines);
		LandslideMarks(six, titan, titanWay + 180f, true);
		six.Draw(Through(0f, 5f), Through(90f, 5f));
		var seven = new StratStep($"{(both ? "Both tanks take" : "One tank takes")} orbs three and four, the healer the second tether. Party in, off the storm",
			p => p == healer ? Off(0f, 11.2f) : Late(p) ? OnOrb(p) : Tight(Off(-6.5f, -7.5f), p));
		seven.Draw(Donut(StratTone.Danger, Center, 12f, 25f));
		seven.Tether(Off(0f, 19.5f), healer);
		foreach (var step in (StratStep[])[three, four, seven])
			step.Draw(Circle(StratTone.Danger, orb, 6f) with { On = OT }, Circle(StratTone.Stack, orb, 1.5f));

		foreach (var step in (StratStep[])[four, five, six, seven])
		{
			step.Give(healer, SearingWind).Give(healer, ThermalLow);
			step.AddOn(StratTone.Spread, healer, 14f);
			SearingMarks(step, healer);
		}

		StratStep[] steps = [one, two, three, four, five, six, seven];
		foreach (var step in steps)
		{
			step.Draw(Marker(StratTone.Boss, ultima, "Ultima"));
			if (step != seven)
				step.Draw(Marker(StratTone.Boss, titan, "Titan"), Marker(StratTone.Boss, ifrit, "Ifrit"));
		}

		one.Guide("Weight", "Out of the first weight");
		two.Guide("Crush", "Back out of the second: share Flaming Crush, stay inside");
		three.Guide("Orb", p => Early(p) ? "Into the orb once the others are out" : p == R1 ? "Take the tether, away from the others" : IsHealer(p) ? "Healers west: one of you gets Searing Wind" : "Out of the third weight");
		four.Guide("Second", p => Early(p) ? "Into the second orb" : p == healer ? "Searing Wind: stay far away" : p == R1 ? "Out of the orb's reach" : "Ifrit and the first lines miss here");
		five.Guide("North", p => p == healer ? "Searing Wind: stay far away" : IsTank(p) ? "To the north wall" : "Ifrit and the first lines miss here");
		six.Guide("Lines", p => p == healer ? "Between the lines, on Ifrit's side" : "Where the first lines just hit");
		seven.Guide("Last", p => p == healer ? "Take the tether, away from the others" : Late(p) ? "Into the last two orbs" : "Out of the orbs' reach, off the storm");
		return new StratScene("P5 Ultimate Annihilation", [.. steps])
			.Case("Ifrit", Point(ifritWay))
			.Case("Searing Wind", healer.ToString())
			.Case("Your orbs", p => Early(p) && Late(p) ? "All four" : Early(p) ? "First two" : Late(p) ? "Last two" : "None");
	}

	private static StratScene SuppressionScene(Random random)
	{
		var others = random.Shuffled(H1, H2, M1, M2, R1, R2);
		var (gaol, two, three, songOne, songTwo, pillar) = (others[0], others[1], others[2], others[3], others[4], others[5]);
		var crush = random.Shuffled(M1, M2, R1, R2)[0];
		PartyPosition[] eruptions = [gaol, two, three];
		PartyPosition[] wall = [H1, M1, H2, R2, M2, R1];
		var garuda = Off(-13.7f, -13.7f);
		var ultima = Off(13.7f, -13.7f);
		var titan = Off(-13.7f, 13.7f);
		var ifrit = Off(13.7f, 13.7f);
		var jail = Off(8f, 8f);
		Vector2 Tank(PartyPosition p) => p == MT ? Off(-5.2f, 8.1f) : Off(-6.4f, 7.2f);
		string? Part(PartyPosition p) => p == gaol ? "Eruption, gaol" : eruptions.Contains(p) ? "Eruption" : p == songOne || p == songTwo ? "Mistral Song" : p == pillar ? "Light Pillar" : null;

		var spread = new StratStep("Spread along the wall in front of Garuda, tanks in front of Titan", p => IsTank(p) ? Tank(p) : At(270f + (Array.IndexOf(wall, p) * 18f), 18.5f));
		foreach (var p in eruptions)
			spread.AddOn(StratTone.Danger, p, 2f);

		var split = new StratStep("Together through the middle. Mistral Song and Light Pillar go behind the tanks, Eruptions to marker 1",
			p => IsTank(p) ? Tank(p) : p == songOne ? Off(-7.4f, 10.2f) : p == songTwo ? Off(-8.8f, 9f) : p == pillar ? Off(-9f, 11f) : Tight(jail, p));
		split.Draw(Circle(StratTone.Danger, Off(1.5f, 1.5f), 8f), Fan(StratTone.Danger, garuda, 135f, 150f, 21.7f));
		split.Draw(Line(StratTone.Cone, Off(6f, 6f), split.Spots[MT], 2f), Line(StratTone.Cone, Off(-6f, -6f), split.Spots[OT], 2f));
		var jailed = new StratStep("Gaol at marker 1: everyone breaks it. Light Pillar runs a circle over the west, inside the feathers",
			p => p == gaol ? jail : p == pillar ? Off(-4f, -7f) : Near(Off(6f, 4.6f), p));
		jailed.Draw(Circle(StratTone.Object, jail, 1.5f));
		foreach (var p in (PartyPosition[])[MT, OT])
			jailed.Draw(Circle(StratTone.Danger, Tank(p), 8f));

		jailed.Draw(Circle(StratTone.Danger, Off(-12f, -2f), 3f), Circle(StratTone.Danger, Off(-8.5f, -5f), 3f));
		var east = Off(6.7f, 0f);
		var lasers = new StratStep("Party in the east for the lasers, Light Pillar comes back through the north", p => Tight(p == pillar ? Off(6.2f, 0f) : east, p));
		foreach (var way in (float[])[225f, 180f, 270f])
			lasers.Draw(Line(StratTone.Danger, ultima, ultima + (At(way, 46f) - Center), 4f));

		foreach (var (x, z) in ((float, float)[])[(-4f, -7f), (1f, -8f), (4.5f, -6.5f)])
			lasers.Draw(Circle(StratTone.Danger, Off(x, z), 3f));

		var facing = Bearing(titan, east);
		Vector2 North(PartyPosition p) => p == MT ? Off(-5f, -7.5f) : Tight(Off(7f, 5f), p);
		var land = new StratStep("Main tank takes the tether toward Garuda, party steps toward Ifrit out of Landslide", North);
		Landslide(land, titan, facing, FirstLines);
		LandslideMarks(land, titan, facing);
		land.Tether(garuda, MT);
		var last = new StratStep("Back in for the second hit: share Flaming Crush", p => p == MT ? North(p) : Tight(east, p));
		Landslide(last, titan, facing, SecondLines);
		LandslideMarks(last, titan, facing, true);
		last.Tether(garuda, MT);
		last.AddOn(StratTone.Stack, crush, 4f);
		StratStep[] steps = [spread, split, jailed, lasers, land, last];
		foreach (var step in steps)
		{
			step.Draw(Marker(StratTone.Boss, ultima, "Ultima"));
			if (step != jailed && step != lasers)
				step.Draw(Marker(StratTone.Boss, garuda, "Garuda"), Marker(StratTone.Boss, titan, "Titan"), Marker(StratTone.Boss, ifrit, "Ifrit"));

			if (step == spread || step == split || step == jailed)
			{
				step.Hold(Part);
				step.Layout("UWU Suppression Border", (_, m) => m.Add(Ring(0xFF0000, Center, 15f) with { Thick = 10f, Fill = Filled }));
			}
		}

		spread.Guide("Spread", p => IsTank(p) ? "In front of the sister: take the song" : "Spread along the wall");
		split.Guide("Split", p => IsTank(p) ? "In front of the sister: take the song" : p == songOne || p == songTwo ? "Behind the tanks: they take the song" : p == pillar ? "Light Pillar on you: behind the tanks" : "Eruptions and gaol to the southeast");
		jailed.Guide("Gaol", p => p == gaol ? "Your gaol: stay here" : p == pillar ? "Lead the pillars around the west" : "Next to the gaol: break it");
		lasers.Guide("Lasers", "East, out of the lasers");
		land.Guide("Land", p => p == MT ? "Take Garuda's tether" : "Out of the first lines");
		last.Guide("Crush", p => p == MT ? "Take Garuda's tether" : "Back in: share Flaming Crush");
		return new StratScene("P5 Ultimate Suppression", [.. steps]).Case("Your part", p => Part(p) ?? "Tank");
	}

	private static StratScene BoomScene(UwuBoom boom)
	{
		var party = boom == UwuBoom.Right ? 1f : -1f;
		Vector2 Side(PartyPosition p, float x, float z) => Tight(Off(IsTank(p) ? -party * x : party * x, z), p);
		var stand = new StratStep($"Right beside Ultima, party {(party > 0f ? "right" : "left")}, tanks {(party > 0f ? "left" : "right")}: everyone is knocked outward", p => Side(p, 4f, 4f));
		foreach (var way in (float[])[1f, -1f])
			stand.Draw(Arrow(StratTone.Safe, Off(4f * way, 4f), Off(11f * way, 11f)));

		var south = new StratStep("Run into the south orb on your side", p => Side(p, 9.2f, 6.5f));
		var north = new StratStep("Then into the north one", p => Side(p, 9.2f, -6f));
		foreach (var way in (float[])[1f, -1f])
		{
			south.Draw(Circle(StratTone.Stack, Off(9.2f * way, 6.5f), 2f), Circle(StratTone.Object, Off(9.2f * way, -6f), 1.5f));
			north.Draw(Circle(StratTone.Stack, Off(9.2f * way, -6f), 2f));
		}

		foreach (var step in (StratStep[])[stand, south, north])
			step.Draw(Marker(StratTone.Boss, Center, "Ultima"));

		stand.Guide("Stand", "Right beside Ultima: you get knocked outward").Throw(p => Off(IsTank(p) ? -party * 11f : party * 11f, 11f));
		south.Guide("South", "Into the south orb");
		north.Guide("North", "Into the north orb");
		return new StratScene("P5 Aetheric Boom", [stand, south, north]);
	}

	private static StratScene RouletteScene(Random random)
	{
		// Only these four orders ever come.
		string[] orders = ["Ifrit, Titan, Garuda", "Titan, Ifrit, Garuda", "Garuda, Ifrit, Titan", "Ifrit, Garuda, Titan"];
		var order = orders[random.Next(4)];
		var north = Off(0f, -17.5f);
		var corner = Off(-12f, -12.5f);
		var at = north;
		var steps = new List<StratStep>();
		foreach (var primal in order.Split(", "))
		{
			if (primal == "Titan")
			{
				var other = at == north ? corner : north;
				var there = new StratStep("Titan: sprint to the other spot out of the first weight", p => Tight(other, p));
				there.Draw(Circle(StratTone.Danger, at, 6f), Marker(StratTone.Boss, Center, "Titan"));
				var here = at;
				var back = new StratStep("Back out of the second, and over again out of the third", p => Tight(here, p));
				there.Guide("Titan", "Out of the first weight: sprint");
				back.Guide("Titan back", "Back out of the second");
				back.Draw(Circle(StratTone.Danger, other, 6f), Marker(StratTone.Boss, Center, "Titan"));
				steps.Add(there);
				steps.Add(back);
				at = north;
			}
			else if (primal == "Ifrit")
			{
				var here = north;
				var bait = new StratStep("Ifrit: stacked in the north for the Eruptions", p => Tight(here, p));
				bait.Draw(Marker(StratTone.Boss, Center, "Ifrit"));
				var run = new StratStep("Sprint northwest, off the Eruptions and both dashes", p => Tight(corner, p));
				run.Draw(Circle(StratTone.Danger, here, 8f), Through(0f, 9f), Through(90f, 9f), Marker(StratTone.Boss, Center, "Ifrit"));
				CycloneMarks(run, 180f, 90f);
				bait.Guide("Ifrit", "Ifrit: together for the Eruptions");
				run.Guide("Ifrit run", "Sprint off the Eruptions and both dashes");
				steps.Add(bait);
				steps.Add(run);
				at = corner;
			}
			else
			{
				var toward = Bearing(Center, at);
				var wheel = new StratStep("Garuda: just outside Wicked Wheel", p => Tight(At(toward, 10.5f), p));
				wheel.Draw(Circle(StratTone.Danger, Center, 8.7f), Marker(StratTone.Boss, Center, "Garuda"));
				var tornado = new StratStep("Then in right away, under Wicked Tornado", p => Tight(At(toward, 3.5f), p));
				tornado.Draw(Donut(StratTone.Danger, Center, 7f, 20f), Marker(StratTone.Boss, Center, "Garuda"));
				wheel.Guide("Garuda", "Garuda: next to Wicked Wheel");
				tornado.Guide("Garuda in", "In right away, under the tornado");
				steps.Add(wheel);
				steps.Add(tornado);
				at = north;
			}
		}

		return new StratScene("P5 Primal Roulette", steps).Case("Order", order);
	}
}
