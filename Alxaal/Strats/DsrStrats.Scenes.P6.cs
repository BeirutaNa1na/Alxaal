// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P6: Nidhogg in the west and Hraesvelgr in the east.
internal static partial class DsrStrats
{
	private const uint MortalVow = 2896;
	private const uint EntangledFlames = 2758;
	private const uint EntangledPyre = 2759;
	private const uint Boiling = 2898;
	private const uint Freezing = 2899;

	private static readonly Vector2 Nidhogg = Off(-22f, 0f);
	private static readonly Vector2 Hraesvelgr = Off(22f, 0f);
	private static readonly PartyPosition[] NonTanks = [H1, H2, M1, M2, R1, R2];

	private static void Dragons(StratStep step, bool nidhogg = true, bool hraesvelgr = true)
	{
		if (nidhogg)
		{
			step.Draw(Marker(StratTone.Boss, Nidhogg, "Nidhogg"));
		}

		if (hraesvelgr)
		{
			step.Draw(Marker(StratTone.Boss, Hraesvelgr, "Hraesvelgr"));
		}
	}

	/// <summary>The breath of the dragon each player is tethered to, and what the tanks take: 0 Nidhogg glows, 1 Hraesvelgr, 2 both.</summary>
	private static void Breaths(StratStep step, PartyPosition[] fire, int glow)
	{
		foreach (var p in NonTanks)
		{
			step.Draw(Cone(fire.Contains(p) ? StratTone.Fire : StratTone.Ice, fire.Contains(p) ? Nidhogg : Hraesvelgr, step.Spots[p], 12f, 60f));
		}

		step.Draw(Donut(StratTone.Danger, Center, 20f, 35f));
		if (glow == 2)
		{
			step.AddOn(StratTone.Stack, MT, 6f);
			return;
		}

		// The one that glows breathes a cone at its tank, the other one hits its tank with a large circle.
		var (cone, circle) = glow == 0 ? (MT, OT) : (OT, MT);
		step.Draw(Cone(StratTone.Danger, glow == 0 ? Nidhogg : Hraesvelgr, step.Spots[cone], 30f, 50f));
		step.AddOn(StratTone.Spread, circle, 15f);
	}

	private static readonly Vector2[] Triangle = [Off(-5.5f, 18.3f), Off(5f, 18.3f), Off(0f, 7.7f)];

	private static readonly string[] Corners = ["Southwest", "Southeast", "Front"];

	private static int BreathHome(bool na, PartyPosition p) => Array.FindIndex([0, 1, 2], i => BreathPair(na, i).Contains(p));

	/// <summary>Whose turn it is to trade when this pair has one color twice, and the other pair too.</summary>
	private static PartyPosition Trades(bool na, int pair, int other, bool practice = false) => pair switch
	{
		0 => BreathPair(na, 0)[1],

		// AsuMech's party has the same ones trade every time.
		_ when practice => pair == 1 ? R2 : M2,
		1 => na ? H2 : R1,

		// From the front whoever is on the side of the other pair.
		_ => other == 0 ? M1 : M2,
	};

	/// <summary>The corner of the triangle a player ends in: two pairs with one color each trade a player.</summary>
	private static int BreathEnd(bool na, PartyPosition p, Predicate<PartyPosition> fire, bool practice = false)
	{
		bool Same(int pair) => BreathPair(na, pair) is var two && fire(two[0]) == fire(two[1]);
		var home = BreathHome(na, p);
		var other = Same(home) ? Array.FindIndex([0, 1, 2], i => i != home && Same(i)) : -1;
		return other >= 0 && Trades(na, home, other, practice) == p ? other : home;
	}

	private static Vector2 BreathTank(bool west, int glow, bool practice = false) => glow == 2 ? Off(west ? -0.4f : 0.4f, practice ? -9f : -3f) : Off(west ? -12f : 12f, -12.5f);

	private static string TankWords(int glow, bool west) => glow == 2 ? "Both glow: together" : west ? "To Nidhogg, alone" : "To Hraesvelgr, alone";

	private static Vector2 VowSpread(PartyPosition p) => Center + Of(p, -0.8f, -2.9f, 0.8f, -2.9f, -0.9f, 4.4f, 0.9f, 4.4f, -12f, 3f, 14f, 3f, -9f, 16f, 7f, 17f);

	private static string VowWords(PartyPosition p) => p >= M1 ? "Apart, one gets Mortal Vow" : "Middle, away from the DPS";

	private static string Glows(int glow) => glow switch { 0 => "Nidhogg", 1 => "Hraesvelgr", _ => "Both" };

	private static StratScene BreathScene(bool na, Random random)
	{
		var fire = random.Shuffled(NonTanks)[..3];
		var glow = random.Next(3);
		var vow = random.Shuffled(M1, M2, R1, R2)[0];
		int Pair(PartyPosition p) => BreathHome(na, p);
		int Ends(PartyPosition p) => BreathEnd(na, p, x => fire.Contains(x));
		var pre = new StratStep("Pairs to their corners of the triangle, tanks in front of it", p => IsTank(p)
			? Off(p == MT ? -2f : 2f, -3f)
			: Pair(p) switch { 0 => Off(-5f, 14f), 1 => Off(5f, 14f), _ => Off(0f, 5f) } + new Vector2(BreathPair(na, Pair(p))[0] == p ? -0.7f : 0.7f, 0f)).Guide("Pairs", p => IsTank(p) ? "In front" : Corners[Pair(p)]);
		var breath = new StratStep("Both colors in every pair: two pairs with one color twice trade a player", p => IsTank(p)
			? BreathTank(p == MT, glow)
			: Triangle[Ends(p)] + new Vector2(fire.Contains(p) ? 0.4f : -0.4f, 0f))
			.Guide("Breath", p => IsTank(p) ? TankWords(glow, p == MT) : Ends(p) != Pair(p) ? $"Trade: {Corners[Ends(p)].ToLowerInvariant()}" : Corners[Ends(p)]);
		var spread = new StratStep("Mortal Vow goes to a DPS: DPS apart, tanks and healers together", VowSpread).Guide("Vow", VowWords);
		foreach (var step in (StratStep[])[pre, breath, spread])
		{
			Dragons(step);
		}

		foreach (var step in (StratStep[])[pre, breath])
		{
			step.Hold(p => IsTank(p) ? null : fire.Contains(p) ? "Fire" : "Ice");
			foreach (var p in NonTanks)
			{
				step.Tether(fire.Contains(p) ? Nidhogg : Hraesvelgr, p, fire.Contains(p) ? StratTone.Fire : StratTone.Ice, step == pre ? StratWhen.Always : StratWhen.Before);
			}
		}

		Breaths(breath, fire, glow);
		spread.AddOn(StratTone.Spread, vow, 5f);
		spread.Give(vow, MortalVow, 34);
		breath.Script(Scripts + "P6_Wyrmsbreath_First", (me, m) =>
		{
			// It can't tell which of the two in the front has to go, so it isn't set up for them.
			if (me is M1 or M2)
			{
				return;
			}

			var at = IsTank(me)
				? glow == 2 ? Center : Off(me == MT ? -15f : 15f, -12f)
				: Ends(me) switch { 0 => Off(-5f, 18.5f), 1 => Off(5f, 18.5f), _ => Off(0f, 8f) };
			m.Add(Band(Bait, at, 1f, 1.35f).Led() with { Thick = 6f, Fill = Filled, HeadAt = true });
		});
		return new StratScene("P6 Wyrmsbreath 1", [pre, breath, spread])
			.Case("Your tether", p => IsTank(p) ? "None" : fire.Contains(p) ? "Fire" : "Ice")
			.Case("You trade", p => !IsTank(p) && Ends(p) != Pair(p) ? "Yes" : "No")
			.Case("Glowing", Glows(glow));
	}

	private static Vector2 AfahSpot(PartyPosition p) => Off(0f, IsFirst(p) ? -5.2f : 6f);

	private static string AfahWords(PartyPosition p) => IsFirst(p) ? "Light party 1 north" : "Light party 2 south";

	private static StratScene AfahScene(Random _)
	{
		var stack = new StratStep("Light party 1 north, 2 south: both dragons need the same HP", p => Near(AfahSpot(p), p)).Guide("Stack", AfahWords);
		Dragons(stack);
		stack.AddOn(StratTone.Stack, H1, 4f);
		stack.AddOn(StratTone.Stack, H2, 4f);
		stack.Layout("DSR P6 Akh Afah spots / アク・アファー", (_, m) =>
		{
			m.Add(Ring(0xFF0000, Off(0f, -4.7f), 1f) with { Thick = 5f, Fill = Filled });
			m.Add(Ring(0x00E6FF, Off(0f, 4.6f), 1f) with { Thick = 5f, Fill = Filled });
		});
		return new StratScene("P6 Akh Afah", [stack]);
	}

	/// <summary>Half the arena under Hraesvelgr's glowing wing, and what Splatoon shows of it.</summary>
	private static void Wing(StratStep step, bool north)
	{
		var z = north ? -11f : 11f;
		step.Draw(Line(StratTone.Danger, Off(22f, z), Off(-22f, z), 11f));
		step.Layout("DSR P6 Hallowed Wings (main)", (_, m) => m.Add(Strip(0x00FFF9, Off(22f, z), Off(-22f, z), 11f, 0.27f)));
		step.Layout("DSR P6 Arena Quarter", (_, m) =>
		{
			m.Add(Strip(0xFF0000, Off(0f, -20f), Off(0f, 20f)));
			m.Add(Strip(0xFF0000, Off(-20f, 0f), Off(20f, 0f)));
		});
	}

	private static void Busters(StratStep step)
	{
		step.AddOn(StratTone.Spread, MT, 10f);
		step.AddOn(StratTone.Spread, OT, 10f);
	}

	private static void BusterMarks(StratStep step) => step.Layout("DSR P6 TankBusters", (_, m) =>
	{
		m.Add(Ring(0x1000FF, MT, 10f) with { Fill = 0.27f });
		m.Add(Ring(0x1000FF, OT, 10f) with { Fill = 0.27f });
	});

	/// <summary>Where Splatoon rings the party's spots, in yalms west of Hraesvelgr and to both sides of him.</summary>
	private static void Rings(StratStep step, string name, params (float Side, float Away)[] spots) => step.Layout(name, (_, m) =>
	{
		foreach (var (side, away) in spots)
		{
			m.Add(Ring(0x00FF08, Off(22f - away, -side), 3f) with { Thick = 5f, Fill = Filled });
		}
	});

	private const string GiveWords = "Pass Mortal Vow on";
	private const string TakeWords = "Take Mortal Vow";

	/// <summary>The one with Mortal Vow and the one who takes it meet, everyone else stays away.</summary>
	private static StratStep Pass(string title, PartyPosition from, PartyPosition to, Vector2 at, Vector2 others)
	{
		var pass = new StratStep(title, p => p == from ? at - new Vector2(0.5f, 0f) : p == to ? at + new Vector2(0.5f, 0f) : Near(others, p))
			.Guide("Pass", p => p == from ? GiveWords : p == to ? TakeWords : null).Rest(p => p != from && p != to);
		pass.AddOn(StratTone.Stack, from, 5f);
		pass.Give(from, MortalVow, 1);
		return pass;
	}

	private const float WingWait = 5f;
	private const string WingWaitWords = "Safe side, close to the middle";

	/// <summary>
	/// Hallowed Wings with Nidhogg's dive. Place: 0 the tank in the middle, 1 the tank at the wall, 2 the party. Safe: 1 for the south
	/// half, -1 for the north. Head down hits the two closest to Hraesvelgr, head up the two farthest.
	/// </summary>
	private static Vector2 WingSpot(bool down, bool east, float safe, int place)
	{
		var (tanks, party) = (down, east) switch
		{
			(true, false) => (-2.5f, new Vector2(-16.5f, 11.5f)),
			(true, true) => (19.5f, new Vector2(3.5f, 11.5f)),
			(false, false) => (-16.5f, new Vector2(-2.5f, 9f)),
			_ => (3f, new Vector2(19f, 8.5f)),
		};
		var at = place switch { 0 => new Vector2(tanks, 3f), 1 => new Vector2(tanks, 18f), _ => party };
		return Off(at.X, at.Y * safe);
	}

	/// <summary>The same with Nidhogg's Hot Tail or Hot Wing.</summary>
	private static Vector2 SecondWingSpot(bool down, bool tail, float safe, int place) => Off(place switch
	{
		0 => down ? 2f : -1f,
		1 => down ? 19.5f : -19.5f,
		_ => down ? -17.5f : 17.5f,
	}, safe * (tail ? 13.5f : 2.2f));

	private static string WingWords(bool down, int place) => place switch
	{
		0 => "Tank in the middle",
		1 => "Tank at the wall",
		_ => down ? "Far from Hraesvelgr" : "Close to Hraesvelgr",
	};

	private static StratScene WingsScene(Random random)
	{
		var north = random.Flip();
		var down = random.Flip();
		var east = random.Flip();
		var vow = random.Shuffled(M1, M2, R1, R2)[0];
		var safe = north ? 1f : -1f;
		var wait = new StratStep("Close to the middle, on the side without the glowing wing", p => Near(Off(0f, WingWait * safe), p)).Guide("Wait", WingWaitWords);
		var dodge = new StratStep(down ? "Head down: tanks close to Hraesvelgr, party far. Out of Nidhogg's dive" : "Head up: tanks far from Hraesvelgr, party close. Out of Nidhogg's dive",
			p => p == OT ? WingSpot(down, east, safe, 0) : p == MT ? WingSpot(down, east, safe, 1) : Near(WingSpot(down, east, safe, 2), p))
			.Guide("Wings", p => WingWords(down, p == OT ? 0 : p == MT ? 1 : 2));
		var pass = Pass("A tank takes Mortal Vow in the middle (WAR > GNB > PLD > DRK), others away", vow, MT, Center, Off(0f, 11f));
		foreach (var step in (StratStep[])[wait, dodge])
		{
			Dragons(step, nidhogg: false);
			Wing(step, north);
			BusterMarks(step);
			step.Give(vow, MortalVow, step == wait ? 17 : 9);
			(float, float)[] rings = down ? [(-11f, 40f), (11f, 40f), (-11f, 18f), (11f, 18f)] : [(-11f, 4f), (11f, 4f), (-11f, 26f), (11f, 26f)];
			Rings(step, "DSR P6 Hallowed Wings (1) Safe spots", rings);
		}

		var dive = Off(east ? -11f : 11f, 0f);
		dodge.Draw(Line(StratTone.Danger, dive - new Vector2(0f, 25f), dive + new Vector2(0f, 25f), 11f));
		dodge.Layout("DSR P6 Nidhogg's Cauterize", (_, m) => m.Add(Strip(0xFF4A00, dive - new Vector2(0f, 22f), dive + new Vector2(0f, 22f), 11f)));
		Busters(dodge);
		Dragons(pass);
		return new StratScene("P6 Hallowed Wings 1", [wait, dodge, pass])
			.Case("Glowing wing", north ? "North" : "South")
			.Case("Head", down ? "Down" : "Up")
			.Case("Nidhogg dives", east ? "West half" : "East half")
			.Case("Your Mortal Vow", p => p == vow ? "Yes" : "No");
	}

	private const string FlameStartWords = "Together in the corner";
	private const string FlameWalkWords = "Together, puddle to puddle";

	// Nobody has a fixed order for it. In the kills melees are mostly the ones close to Nidhogg.
	private static int FlameRank(PartyPosition p) => p switch { M1 => 0, M2 => 1, R1 => 2, R2 => 3, H1 => 4, H2 => 5, MT => 6, _ => 7 };

	/// <summary>
	/// Where to start for Akh Morn: the side of the last orbs, away from Hraesvelgr's dive, and next to Nidhogg when he dives in the
	/// middle. Lane: -1 west, 0 middle, 1 east. Second: north (negative) or south, where the second set of orbs is.
	/// </summary>
	private static Vector2 FlameCorner(int lane, float second) => new(lane < 0 ? 1f : -1f, second < 0f ? 1f : -1f);

	private static Vector2 FlamePath(Vector2 corner, int hit) =>
		Center + (corner * (hit switch { 0 => new(19.6f, 14.2f), 1 => new(18f, 14.4f), 2 => new(11.4f, 14.2f), 3 => new Vector2(3f, 12f), _ => Vector2.Zero }));

	private static float FlameRow(Vector2 corner, bool tail) => tail ? -corner.Y * 13f : 0f;

	/// <summary>From west to east: four spreads, then the two stacks.</summary>
	private static Vector2 FlameSpot(int place, float row) => Off(place < 4 ? -20f + (6.5f * place) : place == 4 ? 7.5f : 17f, row);

	private static string FlameWords(int kind) => kind switch { 0 => "Spread", 1 => "Stack, with one without a debuff", _ => "No debuff: into a stack" };

	private static StratScene WrothScene(Random random)
	{
		var order = random.Shuffled(Everyone);
		var spreads = order[..4];
		var stacks = order[4..6];
		var none = order[6..];
		foreach (var group in (PartyPosition[][])[spreads, stacks, none])
		{
			Array.Sort(group, static (a, b) => FlameRank(a).CompareTo(FlameRank(b)));
		}

		var lane = random.Next(3) - 1;
		var second = new Vector2(random.Flip() ? 1f : -1f, random.Flip() ? 1f : -1f);
		var tail = random.Flip();

		var corner = FlameCorner(lane, second.Y);
		Vector2 Path(int hit) => FlamePath(corner, hit);

		// Hot Tail: across from where they walked, away from the puddles.
		var row = FlameRow(corner, tail);
		Vector2 Place(PartyPosition p) => FlameSpot(Array.IndexOf(spreads, p) is var i and >= 0 ? i : 4 + Math.Max(Array.IndexOf(stacks, p), Array.IndexOf(none, p)), row)
			+ new Vector2(spreads.Contains(p) ? 0f : stacks.Contains(p) ? -0.5f : 0.5f, 0f);
		var start = new StratStep("Stack in the corner of the last orbs, out of Hraesvelgr's dive", p => Tight(Path(0), p)).Guide("Start", FlameStartWords);
		var walk = new StratStep("Akh Morn on one of you: together from puddle to puddle", p => Tight(Path(2), p)).Guide("Walk", FlameWalkWords);
		var middle = new StratStep("After the third hit turn in, then to the middle", p => Near(Path(4), p)).Guide("Middle", "Middle, wait for the last orbs");
		var line = new StratStep(tail ? "Hot Tail: line up on the other side" : "Hot Wing: line up in the middle", Place)
			.Guide("Line", p => FlameWords(spreads.Contains(p) ? 0 : stacks.Contains(p) ? 1 : 2));
		var pass = Pass("The other tank takes Mortal Vow in the middle, others away", MT, OT, Center, Off(0f, 11f));

		// Three rows of orbs per set, one in each column.
		var sets = new Vector2[3][];
		Vector2[] middles = [Center, Center + (second * 13f), Center - (second * 13f)];
		for (var set = 0; set < 3; set++)
		{
			var columns = random.Shuffled(-6f, 0f, 6f);
			sets[set] = [middles[set] + new Vector2(columns[0], -6f), middles[set] + new Vector2(columns[1], 0f), middles[set] + new Vector2(columns[2], 6f)];
		}

		void Blast(StratStep step, int set)
		{
			foreach (var orb in sets[set])
			{
				step.Draw(Line(StratTone.Danger, orb - new Vector2(44f, 0f), orb + new Vector2(44f, 0f), 3f), Line(StratTone.Danger, orb - new Vector2(0f, 44f), orb + new Vector2(0f, 44f), 3f));
			}
		}

		foreach (var step in (StratStep[])[start, walk, middle])
		{
			for (var set = step == middle ? 1 : 0; set < 3; set++)
			{
				foreach (var orb in sets[set])
				{
					step.Draw(Circle(StratTone.Object, orb, 1f));
				}
			}

			step.AddOn(StratTone.Stack, order[7], 6f);
		}

		foreach (var step in (StratStep[])[start, walk, middle, line])
		{
			Dragons(step, hraesvelgr: step == line);
			foreach (var p in Everyone)
			{
				var left = step == start ? 16 : step == walk ? 11 : step == middle ? 8 : 1;
				if (!none.Contains(p))
				{
					step.Give(p, spreads.Contains(p) ? EntangledFlames : EntangledPyre, left);
				}
			}

			for (var hit = 0; hit < (step == start ? 0 : step == walk ? 2 : 4); hit++)
			{
				step.Draw(Circle(StratTone.Danger, Path(hit), 6f));
			}
		}

		start.Draw(Line(StratTone.Danger, Off(lane * 11f, -25f), Off(lane * 11f, 25f), 11f));
		Blast(walk, 0);
		Blast(middle, 1);
		Blast(middle, 2);
		if (tail)
		{
			line.Draw(Line(StratTone.Danger, Off(-22f, 0f), Off(28f, 0f), 8f));
		}
		else
		{
			line.Draw(Line(StratTone.Danger, Off(-22f, -14.5f), Off(28f, -14.5f), 10.5f), Line(StratTone.Danger, Off(-22f, 14.5f), Off(28f, 14.5f), 10.5f));
		}

		foreach (var p in spreads)
		{
			line.AddOn(StratTone.Spread, p, 5f);
		}

		foreach (var p in stacks)
		{
			line.AddOn(StratTone.Stack, p, 4f);
		}

		Dragons(pass);

		// Splatoon's own layouts: one per corner.
		var name = $"{(corner.Y < 0f ? "N" : "S")}{(corner.X < 0f ? "W" : "E")}";
		foreach (var step in (StratStep[])[start, walk, middle])
		{
			step.Layout($"DSR P6 WF Move {name}", (_, m) =>
			{
				m.Add(Ring(0xFF0000, Center + (corner * new Vector2(20f, 15f)), 5f, "Start") with { Thick = 5f, Fill = Filled, Paper = 0xFF0000 });
				m.Add(Ring(0xFF0000, Center + (corner * new Vector2(12f, 15f)), 5f, "Puddle 2") with { Thick = 5f, Fill = Filled, Paper = 0xFF0000 });
				m.Add(Strip(0xFF0000, Center + (corner * new Vector2(9f, 9f)), Center + (corner * new Vector2(9f, 22f))) with { Thick = 5f });
				m.Add(Strip(0x04FF00, Center + (corner * new Vector2(4f, 22f)), Center + (corner * new Vector2(4f, 8.5f))) with { Thick = 5f });
			});
		}

		start.Layout("DSR P6 Hraesvelgr's Cauterize", (_, m) => m.Add(Strip(0xFF4A00, Off(lane * 11f, -22f), Off(lane * 11f, 22f), 11f)));
		// It comes on a timer, while the first orbs are about to explode in the middle.
		foreach (var step in (StratStep[])[walk, middle])
		{
			step.Layout("DSR P6 WF Move Center", (_, m) => m.Add(Ring(0x00FFF3, Center, 2f).Led() with { Thick = 5f, Fill = Filled }));
		}

		line.Layout("DSR P6 spread/stack debuff aoe markers", (_, m) =>
		{
			foreach (var p in order[..6])
			{
				m.Add(Ring(spreads.Contains(p) ? 0xFF0000u : 0x00FF27u, p, 5f) with { Fill = 0.2f });
			}
		});
		HotMarks(line, tail);
		const string script = Scripts + "P6_Wroth_Flames";
		_ = walk.Aside("DSR P6 WF Move Center").Aside($"DSR P6 WF Move {name}");
		foreach (var step in (StratStep[])[start, walk, middle])
		{
			// The very corner, 6y outside the group, all the way through.
			_ = step.Hidden(script);
		}

		line.Script(script, (me, m) =>
		{
			var i = Array.IndexOf(spreads, me) is var a and >= 0 ? a : 4 + Math.Max(Array.IndexOf(stacks, me), Array.IndexOf(none, me));
			m.Add(Ring(Attention, Off(-21f + (8.4f * i), tail ? -corner.Y * 15f : 0f), 1f).Led() with { Thick = 5f });
		});
		return new StratScene("P6 Wroth Flames", [start, walk, middle, line, pass])
			.Case("Your debuff", p => spreads.Contains(p) ? "Spread" : stacks.Contains(p) ? "Stack" : "None")
			.Case("Your marker", p => spreads.Contains(p) ? (Array.IndexOf(spreads, p) + 1).ToString() : Math.Max(Array.IndexOf(stacks, p), Array.IndexOf(none, p)) == 0 ? "Ignore" : "Bind")
			.Case("Hraesvelgr", lane switch { -1 => "West", 0 => "Middle", _ => "East" })
			.Case("Last orbs", $"{(second.Y > 0f ? "North" : "South")}{(second.X > 0f ? "west" : "east")}")
			.Case("Nidhogg", tail ? "Hot Tail" : "Hot Wing");
	}

	private static void HotMarks(StratStep step, bool tail) => step.Layout("DSR P6 Hot tail / Hot wings", (_, m) =>
	{
		if (tail)
		{
			m.Add(Strip(0xFFDE00, Nidhogg, Hraesvelgr, 8f));
			return;
		}

		m.Add(Strip(0xFFDE00, Off(-22f, -13f), Off(22f, -13f), 9f));
		m.Add(Strip(0xFFDE00, Off(-22f, 13f), Off(22f, 13f), 9f));
	});

	private static StratScene SecondWingsScene(Random random)
	{
		var north = random.Flip();
		var down = random.Flip();
		var tail = random.Flip();
		var safe = north ? 1f : -1f;

		// Mortal Vow so far: a DPS, the main tank, the off tank. Next is the first melee who didn't start with it.
		var first = random.Shuffled(M1, M2, R1, R2)[0];
		var next = first == M1 ? M2 : M1;
		var wait = new StratStep("Close to the middle, on the side without the glowing wing", p => Near(Off(0f, WingWait * safe), p)).Guide("Wait", WingWaitWords);
		var dodge = new StratStep($"{(tail ? "Hot Tail: to the outside" : "Hot Wing: next to the middle line")}. {(down ? "Head down: tanks close, party far" : "Head up: tanks far, party close")}",
			p => p == MT ? SecondWingSpot(down, tail, safe, 1) : p == OT ? SecondWingSpot(down, tail, safe, 0) : Near(SecondWingSpot(down, tail, safe, 2), p))
			.Guide("Wings", p => WingWords(down, p == OT ? 0 : p == MT ? 1 : 2));
		var pass = Pass("The first melee takes Mortal Vow in the middle, others away", OT, next, Center, Off(0f, 11f));
		foreach (var step in (StratStep[])[wait, dodge])
		{
			Dragons(step);
			Wing(step, north);
			BusterMarks(step);
			step.Give(OT, MortalVow, step == wait ? 17 : 9);
			(float, float)[] rings = down ? [(-15f, 40f), (0f, 40f), (15f, 40f)] : [(15f, 4f), (0f, 4f), (-15f, 4f)];
			Rings(step, "DSR P6 Hallowed Wings (2) Safe spots", rings);
		}

		Busters(dodge);
		if (tail)
		{
			dodge.Draw(Line(StratTone.Danger, Off(-22f, 0f), Off(28f, 0f), 8f));
		}
		else
		{
			dodge.Draw(Line(StratTone.Danger, Off(-22f, -14.5f), Off(28f, -14.5f), 10.5f), Line(StratTone.Danger, Off(-22f, 14.5f), Off(28f, 14.5f), 10.5f));
		}

		HotMarks(dodge, tail);
		Dragons(pass);
		return new StratScene("P6 Hallowed Wings 2", [wait, dodge, pass])
			.Case("Glowing wing", north ? "North" : "South")
			.Case("Head", down ? "Down" : "Up")
			.Case("Nidhogg", tail ? "Hot Tail" : "Hot Wing")
			.Case("First Mortal Vow", first.ToString());
	}

	private static StratScene SecondBreathScene(bool na, Random random)
	{
		var fire = random.Shuffled(NonTanks)[..3];
		var glow = random.Next(3);
		var west = random.Flip();
		var last = random.Flip() ? M1 : M2;
		var spots = SecondBreath(na, x => fire.Contains(x), H1);
		var breath = new StratStep(na ? "Everyone alone in their own spot" : "The regen healer south, five north: fire stretches east, ice west", p => IsTank(p) ? SecondBreathTank(na, p == MT, glow) : spots[p])
			.Guide("Breath", p => IsTank(p) ? SecondTankWords(glow) : SecondBreathWords(na, fire.Contains(p)));
		var wait = new StratStep("Together in the north, tanks in front", p => IsTank(p) ? Off(p == MT ? -4f : 4f, -14f) : Near(Off(0f, -8f), p))
			.Guide("Wait", p => IsTank(p) ? "North, in front" : "Together in the north");

		// Nidhogg burns, Hraesvelgr freezes: each takes the other's dive.
		var burn = west ? -1f : 1f;
		var lanes = new StratStep("Fire under Hraesvelgr, ice under Nidhogg, a tank first in each lane", p => IsTank(p) ? LaneTank(p) : Near(Lane(fire.Contains(p) ? -burn : burn), p))
			.Guide("Lanes", p => IsTank(p) ? "First in the lane" : LaneWords(fire.Contains(p)));
		var north = new StratStep("Everyone to the north wall for the landing", p => Near(NorthWall, p)).Guide("North", "North wall");
		var pass = Pass("The caster takes the last Mortal Vow there, others away", last, R2, NorthWall, Off(0f, -10f));
		Dragons(breath);
		breath.Hold(p => IsTank(p) ? null : fire.Contains(p) ? "Fire" : "Ice");
		foreach (var p in NonTanks)
		{
			breath.Tether(fire.Contains(p) ? Nidhogg : Hraesvelgr, p, fire.Contains(p) ? StratTone.Fire : StratTone.Ice, StratWhen.Before);
			foreach (var step in (StratStep[])[wait, lanes])
			{
				step.Give(p, fire.Contains(p) ? Boiling : Freezing, step == wait ? 7 : 1);
			}
		}

		Breaths(breath, fire, glow);
		foreach (var step in (StratStep[])[wait, lanes])
		{
			step.Draw(Marker(StratTone.Boss, Off(burn * 11f, -24f), "Nidhogg"), Marker(StratTone.Boss, Off(-burn * 11f, -24f), "Hraesvelgr"));
		}

		lanes.Draw(Line(StratTone.Fire, Off(burn * 11f, -25f), Off(burn * 11f, 25f), 11f), Line(StratTone.Ice, Off(-burn * 11f, -25f), Off(-burn * 11f, 25f), 11f));
		north.Draw(Circle(StratTone.Danger, Center, 10f), Circle(StratTone.Danger, Off(0f, 25f), 10f));
		north.Give(last, MortalVow, 5);
		return new StratScene("P6 Wyrmsbreath 2", [breath, wait, lanes, north, pass])
			.Case("Your tether", p => IsTank(p) ? "None" : fire.Contains(p) ? "Fire" : "Ice")
			.Case("Glowing", Glows(glow))
			.Case("Nidhogg dives", west ? "West" : "East");
	}

	private static readonly Vector2 NorthWall = Off(0f, -19.8f);

	private static Vector2 Lane(float side) => Off(7f * side, -9f);

	private static Vector2 LaneTank(PartyPosition p) => Off(p == MT ? -9f : 9f, -19.8f);

	private static string LaneWords(bool fire) => fire ? "Fire: under Hraesvelgr, then stand still" : "Ice: under Nidhogg, keep moving";

	private static Vector2 SecondBreathTank(bool na, bool main, int glow) => glow == 2 ? Off(main ? -0.4f : 0.4f, 0f)
		: main ? Off(-14f, na ? -12f : 11.5f) : Off(14f, 11.5f);

	private static string SecondTankWords(int glow) => glow == 2 ? "Both glow: together" : "Alone";

	private static string SecondBreathWords(bool na, bool fire) => na ? "Your own spot" : fire ? "Fire: stretch from Nidhogg" : "Ice: stretch from Hraesvelgr";

	/// <summary>
	/// Everyone alone. NAUR has fixed spots. LPDU: one healer in the south, the others in the north; fire goes east, ice west and one
	/// stays in the middle.
	/// </summary>
	private static Dictionary<PartyPosition, Vector2> SecondBreath(bool na, Predicate<PartyPosition> fire, PartyPosition south)
	{
		if (na)
		{
			return new() { [H1] = Off(0f, -19.3f), [R2] = Off(7.3f, -17.9f), [M2] = Off(3f, -10.5f), [H2] = Off(0f, 19.3f), [R1] = Off(-7.4f, 18f), [M1] = Off(-3f, 10.5f) };
		}

		var spots = new Dictionary<PartyPosition, Vector2> { [south] = Off(0f, 19.4f) };
		PartyPosition[] dps = [M1, M2, R1, R2];
		var east = new List<PartyPosition>(Array.FindAll(dps, fire));
		var west = new List<PartyPosition>(Array.FindAll(dps, p => !fire(p)));
		var stays = south == H1 ? H2 : H1;
		var middle = stays;
		if (fire(H1) == fire(H2))
		{
			var crowded = east.Count > west.Count ? east : west;
			middle = crowded[^1];
			crowded.RemoveAt(crowded.Count - 1);
			(fire(stays) ? east : west).Add(stays);
		}

		spots[middle] = Off(0f, -19.4f);
		foreach (var (side, way) in ((List<PartyPosition>, float)[])[(east, 1f), (west, -1f)])
		{
			for (var i = 0; i < side.Count; i++)
			{
				spots[side[i]] = i == 0 ? Off(13f * way, -13.7f) : Off(7.3f * way, -17.9f);
			}
		}

		return spots;
	}
}
