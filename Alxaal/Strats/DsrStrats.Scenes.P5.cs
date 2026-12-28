// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P5: King Thordan in the other timeline.
internal static partial class DsrStrats
{
	private const uint Thunderstruck = 2833;
	private const uint Doom = 2976;

	#region Where to be in Wrath of the Heavens

	// Your part: a tether, the blue mark, the dive mark, or from 4 on nothing. The dragon that leaves twisters is the new north.
	private const int PartIgnasse = 0;
	private const int PartVellguine = 1;
	private const int PartBlue = 2;
	private const int PartBomb = 3;
	private const int PartPlain = 4;

	private static readonly float[] PlainWays = [-34.5f, -11.5f, 11.5f, 34.5f];

	/// <summary>Tethers across from their dragoon, the blue mark away from everyone.</summary>
	private static Vector2 WrathMarked(float north, int part) => part == PartIgnasse ? At(north + 210f, 19f) : part == PartVellguine ? At(north + 150f, 19f) : At(north - 60f, 20f);

	/// <summary>The row of the five others, 0 to 4.</summary>
	private static Vector2 WrathRow(float north, int place) => At(north + 66f + (place * 12f), 18.5f);

	/// <summary>Your way for the cones: tethers and the blue mark share one side, the four without anything the other one, the dive mark is behind the mage.</summary>
	private static float WrathWay(float north, float warrior, int part) => part switch
	{
		PartVellguine => north + 230f,
		PartIgnasse => north + 270f,
		PartBlue => north + 312f,
		PartBomb => warrior + 180f,
		_ => north + 90f + PlainWays[part - PartPlain],
	};

	private static Vector2 WrathCone(float north, float warrior, int part) => At(WrathWay(north, warrior, part), part == PartBomb ? 19f : 15.5f);

	/// <summary>The four large puddles go away from Grinnaux and in.</summary>
	private static Vector2 WrathLarge(float north, float warrior, int part, int drop) => drop == 0 ? WrathCone(north, warrior, part)
		: At(WrathWay(north, warrior, part) + ((MathF.Abs(Apart(warrior, north)) < 45f ? -20f : 20f) * drop), 18.5f - (2.5f * drop));

	/// <summary>The five small ones go along the wall: away from him too, unless they start at the far end.</summary>
	private static Vector2 WrathSmall(float north, float warrior, int part, int drop)
	{
		var away = MathF.Abs(Apart(warrior, north)) < 45f ? -20f : 20f;
		var along = PlainWays[part - PartPlain] == (away < 0f ? 34.5f : -34.5f) ? away : -away;
		return At(WrathWay(north, warrior, part) + (along * 1.03f * drop), 17.5f);
	}

	/// <summary>Toward the warrior, and to the right when looking at him.</summary>
	private static Vector2 TowardWarrior(float warrior, float toward, float side) => Turn(Off(side, -toward), warrior);

	private static Vector2 WrathStruck(float warrior, int place) => TowardWarrior(warrior, 13.5f, place == 0 ? -3.5f : 3.5f);

	private static Vector2 WrathHuddle(float warrior, int place)
	{
		var (toward, side) = place switch { 0 => (5f, -2.5f), 1 => (5f, 0f), 2 => (5f, 2.5f), 3 => (6f, -1.25f), 4 => (6f, 1.25f), _ => (4f, 0f) };
		return TowardWarrior(warrior, toward, side);
	}

	private static string WrathWords(int part) => part < PartBlue ? "Your tether" : part == PartBlue ? "Your blue mark, alone" : "In the row";

	private static string WrathConeWords(int part) => part == PartBomb ? "Your dive mark, behind him" : "A cone goes to everyone: alone";

	#endregion

	private static StratScene WrathScene(Random random)
	{
		// The dragon that leaves twisters is the new north, with the dragoons to both sides of it.
		var north = random.Next(4) * 90f;
		var warrior = random.Flip() ? north : north + 180f;
		var order = random.Shuffled(Everyone);
		var (ignasse, vellguine, blue, bomb) = (order[0], order[1], order[2], order[3]);
		var plain = order[4..];
		Array.Sort(plain);
		PartyPosition[] rest = [bomb, .. plain];
		Array.Sort(rest);
		var struck = random.Shuffled(Everyone)[..2];
		Array.Sort(struck);

		// Four large puddles follow someone who had a tether or the blue mark, five small ones someone who had nothing.
		var large = random.Shuffled(ignasse, vellguine, blue)[0];
		var small = plain[random.Next(4)];
		Vector2 Dragon(float turn, float far) => At(north + turn, far);
		var dragon = Dragon(0f, 23f);
		var right = Dragon(30f, 23f);
		var left = Dragon(-30f, 23f);
		var grinnaux = At(warrior, 9f);

		int Part(PartyPosition p) => p == ignasse ? PartIgnasse : p == vellguine ? PartVellguine : p == blue ? PartBlue : p == bomb ? PartBomb : PartPlain + Array.IndexOf(plain, p);
		var spread = new StratStep("Tethers across from their dragoon, blue mark away, others in a row at the wall",
			p => Array.IndexOf(rest, p) is var place and >= 0 ? WrathRow(north, place) : WrathMarked(north, Part(p))).Guide("Start", p => WrathWords(Part(p)));
		var cones = new StratStep("A cone on everyone: marked side and other side, the dive mark behind the mage", p => WrathCone(north, warrior, Part(p)))
			.Guide("Cones", p => WrathConeWords(Part(p)));
		Vector2[] largeDrops = [.. new List<int> { 0, 1, 2, 3 }.ConvertAll(i => WrathLarge(north, warrior, Part(large), i))];
		Vector2[] smallDrops = [.. new List<int> { 0, 1, 2, 3, 4 }.ConvertAll(i => WrathSmall(north, warrior, Part(small), i))];
		var bait = new StratStep("One drops four large puddles, one five small ones, none on Grinnaux; others to the middle",
			p => p == large ? largeDrops[3] : p == small ? smallDrops[4] : At(WrathWay(north, warrior, Part(p)), 1.2f))
			.Guide("Puddles", p => p == large || p == small ? "Keep dropping your puddles" : "Middle");
		PartyPosition[] calm = Array.FindAll(Everyone, p => !struck.Contains(p));
		var under = new StratStep("Under Grinnaux: lightning on his far side, apart",
			p => struck.Contains(p) ? WrathStruck(warrior, Array.IndexOf(struck, p)) : WrathHuddle(warrior, Array.IndexOf(calm, p)))
			.Guide("Under", p => struck.Contains(p) ? "Under his far side, lightning" : "Under Grinnaux");
		foreach (var step in (StratStep[])[spread, cones, bait, under])
		{
			step.Hold(p => p == ignasse || p == vellguine ? "Tether" : p == blue ? "Skyward Leap" : p == bomb && step != spread ? "Dive mark" : null);
			step.Draw(Marker(StratTone.Boss, grinnaux, "Grinnaux"), Marker(StratTone.Boss, At(warrior + 180f, 9f), "Charibert"));
			foreach (var p in struck)
			{
				step.Give(p, Thunderstruck, step == spread ? 15 : step == cones ? 8 : step == bait ? 5 : 1);
			}
		}

		// The dragoons and their lines.
		spread.Draw(Marker(StratTone.Boss, dragon, "Vedrfolnir"), Marker(StratTone.Boss, right, "Ignasse"), Marker(StratTone.Boss, left, "Vellguine"));
		spread.Draw(Line(StratTone.Danger, dragon, Dragon(180f, 37f), 5f));
		foreach (var (from, p) in ((Vector2, PartyPosition)[])[(right, ignasse), (left, vellguine)])
		{
			spread.Tether(from, p, when: StratWhen.Before);
			spread.Draw(new StratShape(StratShapeKind.Line, StratTone.Danger, from, 8f) { To = spread.Spots[p], On = p, When = StratWhen.After });
		}

		spread.AddOn(StratTone.Spread, blue, 24f);
		foreach (var p in Everyone)
		{
			cones.Draw(Circle(StratTone.Danger, spread.Spots[p], 1.5f));
			cones.Draw(Cone(StratTone.Danger, Center, cones.Spots[p], 30f, 50f));
		}

		foreach (var step in (StratStep[])[cones, bait])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Thordan"));
		}

		// The large ones go off once, the small ones stay.
		foreach (var drop in largeDrops[..3])
		{
			bait.Draw(Circle(StratTone.Danger, drop, 8f) with { When = StratWhen.Before });
		}

		foreach (var drop in smallDrops)
		{
			bait.Draw(Circle(StratTone.Danger, drop, 6f) with { When = drop == smallDrops[4] ? StratWhen.After : StratWhen.Always });
			under.Draw(Circle(StratTone.Danger, drop, 6f));
		}

		// Two dragons go through where the dive mark stood.
		foreach (var side in (float[])[90f, -90f])
		{
			var from = Dragon(side, 23f);
			under.Draw(Line(StratTone.Danger, from, from + (Vector2.Normalize(cones.Spots[bomb] - from) * 48f), 10f));
		}

		under.Draw(Donut(StratTone.Danger, grinnaux, 6f, 50f));
		foreach (var p in struck)
		{
			under.AddOn(StratTone.Lightning, p, 5f);
		}

		var toMiddle = north + 180f;
		spread.Layout("DSR P5 Wrath of the Heavens resolve", (_, m) =>
		{
			m.Add(Strip(0xFF0000, right, right + (At(north + 207f, 43f) - Center)));
			m.Add(Strip(0xFF0000, left, left + (At(north + 153f, 43f) - Center)));
			m.Add(Ring(0x1B00FF, Facing(dragon, toMiddle, 17.42f, 12.22f), 0.6f) with { Thick = 7.6f, Fill = Filled });
		});
		foreach (var step in (StratStep[])[spread, cones, bait, under])
		{
			step.Layout("DSR P5 Wrath safe spot", (_, m) => m.Add(Ring(0xFF0000, grinnaux, 2.5f) with { Thick = 5f, Fill = Filled }));
			step.Layout("DSR P5 Wrath of the Heavens Chain Lightning", (_, m) =>
			{
				foreach (var p in struck)
				{
					m.Add(Ring(0x1700FF, p, 5f) with { Fill = 0.39f });
				}
			});
		}

		cones.Layout("DSR p5 thordan cleave", (me, m) => m.Add(Wedge(0xFFFD00, Center, Bearing(Center, cones.Spots[me]), 30f, 20f, 0.67f)));
		static StratMark Spot(Vector2 at) => Ring(Attention, at, 0.6f).Led() with { Thick = 7.6f, Fill = Filled };
		static StratMark Pointer(Vector2 at) => Ring(Attention, at, 0.5f).Led() with { Thick = 5f };
		const string script = Scripts + "P5_Wrath_of_the_Heavens";
		spread.Script(script, (me, m) =>
		{
			m.Add(Spot(me == ignasse ? Facing(right, north + 210f, -2.7f, 41.7f)
				: me == vellguine ? Facing(left, north + 150f, 4.7f, 41.7f)
				: me == blue ? Facing(dragon, toMiddle, 17.42f, 12.22f)
				: Facing(dragon, toMiddle, -19.5f, 23f)));
			foreach (var (from, p) in ((Vector2, PartyPosition)[])[(right, ignasse), (left, vellguine)])
			{
				if (me != p)
				{
					m.Add(new StratMark(StratMarkKind.Line, 0xFF0000) { At = from, Toward = p, Radius = 7f, Fill = 0.29f, Thick = 7f });
				}
			}
		});
		cones.Script(script, (me, m) =>
		{
			if (me == bomb)
			{
				m.Add(Spot(Facing(grinnaux, warrior + 180f, 0f, 28f)));
			}
			else if (me == ignasse || me == vellguine || me == blue)
			{
				m.Add(Pointer(me == ignasse ? Facing(right, north + 210f, 15.86f, 32.66f)
					: me == vellguine ? Facing(right, north + 210f, 5.34f, 40.6f)
					: Facing(right, north + 210f, 18.64f, 17.7f)));
			}
		});
		return new StratScene("P5 Wrath of the Heavens", [spread, cones, bait, under])
			.Case("Your part", p => p == ignasse || p == vellguine ? "Tether" : p == blue ? "Blue mark" : p == bomb ? "Dive mark" : "None")
			.Case("Your puddles", p => p == large ? "Four large" : p == small ? "Five small" : "None")
			.Case("Your lightning", p => struck.Contains(p) ? "Yes" : "No")
			.Case("Twister dragon", Point(north))
			.Case("Grinnaux", Point(warrior));
	}

	#region Where to be in Death of the Heavens

	// Everything is seen looking at Guerrique. Places from left to right: 0 and 3 are the outer ones.
	private static float DeathSide(int place) => place < 2 ? -1f : 1f;

	private static bool DeathOuter(int place) => place is 0 or 3;

	private static Vector2 DeathRow(float warrior, int place, float toward) => TowardWarrior(warrior, toward, 1.5f * (place - 3.5f));

	/// <summary>Where the ones without doom leave their puddles.</summary>
	private static Vector2 DeathPuddle(float warrior, int place) => DeathOuter(place) ? TowardWarrior(warrior, 0f, DeathSide(place) * 20f) : At(warrior + 180f - (DeathSide(place) * 40f), 19.5f);

	private static Vector2 DeathSpread(float warrior, bool doom, int place) => !doom ? DeathPuddle(warrior, place)
		: DeathOuter(place) ? TowardWarrior(warrior, 0f, DeathSide(place) * 14f) : At(warrior + (DeathSide(place) * 40f), 19.5f);

	private static Vector2 DeathRings(float warrior, bool doom, int place, bool follow)
	{
		var (toward, side) = (doom, DeathOuter(place)) switch
		{
			(true, true) => follow ? (2f, 7f) : (4f, 10f),
			(true, false) => follow ? (4f, 4f) : (11f, 8f),
			(false, true) => follow ? (-3.5f, 12.5f) : (-3f, 19.5f),
			_ => (-16.5f, 10f),
		};
		return TowardWarrior(warrior, toward, DeathSide(place) * side);
	}

	/// <summary>The way of a doom from the middle, clockwise from the warrior: outer ones on the sides, inner ones on the far corners.</summary>
	private static float DeathAnchor(int place) => DeathOuter(place) ? DeathSide(place) * 90f : 180f - (DeathSide(place) * 45f);

	private static Vector2 DeathChain(float warrior, float way, bool outerDoom) => At(warrior + way, outerDoom ? 4f : 2.5f);

	private static Vector2 DeathMiddle(float warrior, int place) => TowardWarrior(warrior, 0f, 0.5f * (place - 1.5f));

	private static string DeathWords(bool doom, int place) => doom ? DeathOuter(place) ? "Doom, outer" : "Doom, inner" : "Drop your puddle here";

	#endregion

	private static StratScene DeathScene(bool na, Random random)
	{
		var warrior = random.Next(4) * 90f;
		var line = na ? DeathOrder : random.Shuffled(Everyone);
		var doomed = random.Shuffled(Everyone)[..4];
		var dooms = Array.FindAll(line, p => doomed.Contains(p));
		var others = Array.FindAll(line, p => !doomed.Contains(p));
		var thordan = random.Next(8) * 45f;
		var eye = thordan + (45f * (1 + random.Next(7)));

		bool IsDoomed(PartyPosition p) => doomed.Contains(p);
		int Place(PartyPosition p) => Array.IndexOf(IsDoomed(p) ? dooms : others, p);
		bool Outer(PartyPosition p) => DeathOuter(Place(p));

		// The two outer dooms stand farthest out for the circles. Of the inner ones one gets a square, the other a triangle.
		var square = random.Next(2);
		var chance = random.Shuffled(others);
		string Symbol(PartyPosition p) => IsDoomed(p)
			? Outer(p) ? "Circle" : (Place(p) == 1) == (square == 0) ? "Square" : "Triangle"
			: Array.IndexOf(chance, p) switch { 0 => "Square", 1 => "Triangle", _ => "Cross" };
		PartyPosition[] crosses = [chance[2], chance[3]];
		Array.Sort(crosses);
		float Way(PartyPosition p)
		{
			if (IsDoomed(p))
			{
				return DeathAnchor(Place(p));
			}

			var partner = Array.Find(dooms, doom => Symbol(doom) == Symbol(p));
			return Symbol(p) == "Cross" ? p == crosses[0] ? 0f : 180f : DeathAnchor(Place(partner)) + 180f;
		}

		Vector2 Puddle(PartyPosition other) => DeathPuddle(warrior, Place(other));
		Vector2 Chain(PartyPosition p) => DeathChain(warrior, Way(p), IsDoomed(p) && Outer(p));
		var row = new StratStep(na ? "In a row by role, looking at Guerrique" : "In a row, looking at Guerrique: count your place", p => DeathRow(warrior, Array.IndexOf(line, p), -2f)).Guide("Row", "Your place in the row");
		var count = new StratStep("Dooms a step toward him, others back: count your place", p => DeathRow(warrior, Array.IndexOf(line, p), IsDoomed(p) ? -0.5f : -3.5f))
			.Guide("Step", p => IsDoomed(p) ? "Doom: step toward him" : "Step back");
		var spread = new StratStep("Outer ones left and right, inner dooms to his side, inner others away from him", p => DeathSpread(warrior, IsDoomed(p), Place(p)))
			.Guide("Spread", p => DeathWords(IsDoomed(p), Place(p)));
		var rings = new StratStep("After the lightning: off your twister, in behind the rings", p => DeathRings(warrior, IsDoomed(p), Place(p), false)).Guide("Rings", "In behind the ring");
		var follow = new StratStep("Others follow behind the next rings", p => DeathRings(warrior, IsDoomed(p), Place(p), true)).Guide("Next rings", "In behind the ring");
		var anchor = new StratStep("Dooms on their spots, others in the middle: circles go to the two farthest", p => IsDoomed(p) ? Chain(p) : DeathMiddle(warrior, Place(p)))
			.Guide("Anchor", p => !IsDoomed(p) ? "Middle" : Outer(p) ? "Far out for the circle" : "Your corner");
		var chains = new StratStep("Opposite of your symbol, crosses toward him and away: look away from both", Chain)
			.Guide("Chains", p => $"{Symbol(p)}, across from the other one").Throw(p => At(warrior + Way(p), 16f));
		var knock = new StratStep("Knocked back: dooms into the puddles, everyone alone",
			p => IsDoomed(p) ? Puddle(Array.Find(others, other => Place(other) == Place(p))) : At(warrior + Way(p), 16f))
			.Guide("Knockback", p => IsDoomed(p) ? "Into the puddle" : "Alone, break the chain");
		List<StratStep> steps = [row, count, spread, rings, follow, anchor, chains, knock];
		var guerrique = At(warrior, 9f);
		foreach (var step in steps)
		{
			var at = steps.IndexOf(step);
			if (step != knock)
			{
				step.Draw(Marker(StratTone.Boss, guerrique, "Guerrique"));
			}

			foreach (var p in dooms)
			{
				if (at > 0)
				{
					step.Give(p, Doom, new[] { 0, 26, 18, 14, 12, 9, 5, 2 }[at]);
				}
			}

			if (at is > 2 and < 7)
			{
				foreach (var p in others)
				{
					step.Draw(Circle(StratTone.Safe, Puddle(p), 1f));
				}
			}
		}

		// His rings, always the next one.
		spread.Draw(Circle(StratTone.Danger, guerrique, 6f));
		rings.Draw(Donut(StratTone.Danger, guerrique, 12f, 18f));
		follow.Draw(Donut(StratTone.Danger, guerrique, 18f, 24f));
		var spear = At(warrior + 60f, 23f);
		var twister = At(warrior + 120f, 23f);
		spread.Draw(Line(StratTone.Danger, spear, At(warrior + 240f, 23f), 5f), Line(StratTone.Danger, twister, At(warrior + 300f, 23f), 5f), Line(StratTone.Danger, At(warrior, 23f), At(warrior + 180f, 23f), 10f));
		foreach (var p in Everyone)
		{
			spread.AddOn(StratTone.Lightning, p, 5f);
			rings.Draw(Circle(StratTone.Danger, spread.Spots[p], 1.5f));
			knock.AddOn(StratTone.Spread, p, 10f);
			knock.Draw(Arrow(StratTone.Shown, Chain(p), At(warrior + Way(p), 16f)) with { When = StratWhen.Before });
			if (IsDoomed(p))
			{
				knock.Draw(Circle(StratTone.Safe, knock.Spots[p], 1f));
			}

			chains.Give(p, BurningChains);
			knock.Give(p, BurningChains);
		}

		chains.Hold(Symbol);
		knock.Hold(Symbol);
		foreach (var way in (float[])[0f, 45f, 90f, 135f])
		{
			chains.Draw(Line(StratTone.Tether, At(warrior + way, 2.5f), At(warrior + way + 180f, 2.5f)));
		}

		foreach (var step in (StratStep[])[anchor, chains])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Grinnaux"));
		}

		chains.LookAway(At(thordan, 23.5f), At(eye, 23.5f));
		var south = warrior + 180f;
		foreach (var step in steps[..7])
		{
			step.Layout("DSR P5 DeathOTH North", (_, m) =>
			{
				m.Add(Ring(0xFFF700, Facing(guerrique, south, 0f, -10f), 3.53f, "North") with { Thick = 7.8f, Fill = Filled, Ink = 0x000000, Paper = 0xFFF700, Dim = 1f, Size = 3f });
				m.Add(Strip(0xFFF700, Facing(guerrique, south, 0f, -6.66f), Facing(guerrique, south, 0f, 5.8f)) with { Thick = 5f });
			});
		}

		foreach (var step in (StratStep[])[count, spread])
		{
			step.Layout("DSR P5 Death of the Heavens DIve Markers", (_, m) =>
			{
				m.Add(Strip(0xFFBFBF, spear, At(warrior + 240f, 22f), 5f, 0.39f));
				m.Add(Strip(0xFFBFBF, Facing(guerrique, south, 0f, -15f), Facing(guerrique, south, 0f, 30f), 10f, 0.39f));
				m.Add(Strip(0xFFBFBF, twister, At(warrior + 300f, 22f), 5f, 0.39f));
			});
		}

		foreach (var step in (StratStep[])[spread, rings, follow])
		{
			step.Layout("DSR P5 Death of the Heavens Quake Markers", (_, m) =>
			{
				foreach (var radius in (float[])[6f, 12f, 18f, 24f])
				{
					m.Add(Ring(0x00FFEC, guerrique, radius));
				}
			});
		}

		foreach (var step in (StratStep[])[anchor, chains])
		{
			step.Layout("DSR P5 Death of the Heaven Playstation Knockback", (_, m) =>
			{
				void Sign(uint color, float x, float y, string sign) => m.Add(Ring(color, Facing(guerrique, south, x, y), 0.5f, sign) with { Thick = 6f, Fill = Filled, Dim = 0f, Size = 1.7f });
				Sign(0xFF0000, 2.5f, 9f, "\ue04a");
				Sign(0xFF0000, -2.5f, 9f, "\ue04a");
				Sign(0xFF0000, 1.95f, 10.9f, "\ue04b");
				Sign(0xFF0000, -1.95f, 10.9f, "\ue04d");
				Sign(0x0400FF, -1.92f, 7.15f, "\ue04b");
				Sign(0x0400FF, 1.95f, 7.15f, "\ue04d");
				Sign(0x0400FF, 0f, 6.12f, "\ue04c");
				Sign(0x0400FF, 0f, 11.94f, "\ue04c");
			});
		}

		// Only right with a fixed order.
		if (na)
		{
			const string script = Scripts + "P5_Death_of_the_Heavens";
			void Bearings(StratStep step, float[] doom, float[] other) => step.Script(script, (me, m) =>
			{
				var spots = IsDoomed(me) ? doom : other;
				m.Add(Ring(Bait, Facing(guerrique, south, spots[Place(me) * 2], spots[(Place(me) * 2) + 1]), 0.5f).Led() with { Thick = 6f });
			});
			foreach (var step in (StratStep[])[count, spread])
			{
				Bearings(step, [12.49f, 8.5f, 12.49f, -7.76f, -12.49f, -7.76f, -12.49f, 8.5f], [20.5f, 8.5f, 12.49f, 24.76f, -12.49f, 24.76f, -20.5f, 8.5f]);
			}

			foreach (var step in (StratStep[])[rings, follow, anchor])
			{
				Bearings(step, [6f, 13.5f, 2f, 13.5f, -2f, 13.5f, -6f, 13.5f], [8f, 9f, 1.4f, 7.6f, -1.4f, 7.6f, -9f, 9f]);
			}

			knock.Script(script, (me, m) =>
			{
				if (IsDoomed(me))
				{
					m.Add(Ring(Bait, knock.Spots[me], 0.35f).Led() with { Thick = 6f, Fill = Filled });
				}
			});
		}

		return new StratScene("P5 Death of the Heavens", steps)
			.Case("Your doom", p => IsDoomed(p) ? "Yes" : "No")
			.Case("Your place", p => Outer(p) ? "Outer" : "Inner")
			.Case("Your symbol", Symbol)
			.Case("Guerrique", Point(warrior));
	}
}
