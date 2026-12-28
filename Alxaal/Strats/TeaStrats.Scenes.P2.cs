// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P2: Brute Justice and Cruise Chaser.
internal static partial class TeaStrats
{
	private const string NisiLetters = "P2 Nisi Debuffs";
	private const string NisiScript = Scripts + "TEA_P2_Nisi";
	private const string StackRings = "P2 Water/Lightning Debuff";

	// α, β, γ, δ: what everyone passes around, and what they need in the end.
	private static readonly uint[] Decrees = [2222, 2223, 2137, 2138];
	private static readonly uint[] Judgments = [2224, 2225, 2139, 2140];
	private static readonly string[] Letters = ["α", "β", "γ", "δ"];
	private static readonly uint[] LetterPapers = [0x005FFF, 0xFF6300, 0xAD00B4, 0x03AB00];

	private static readonly float[] Clock = [0f, -3.2f, 0f, 3.4f, -3.2f, 0f, 3.2f, 0f, 2.4f, -2.2f, -2.4f, -2.4f, -2.3f, 2.5f, 2.4f, 2.5f];

	private static readonly Vector2 WestTornado = Off(-13.75f, 0f);
	private static readonly Vector2 EastTornado = Off(13.75f, -8.25f);

	/// <summary>Who passes Nisi to whom twice: the healer or tank next to a DPS, counterclockwise.</summary>
	private static PartyPosition NisiPartner(PartyPosition p) => p switch { M1 => MT, M2 => H1, R1 => OT, R2 => H2, MT => M1, H1 => M2, OT => R1, _ => R2 };

	private static void Bosses(StratStep step, float x, float z, float chaserX, float chaserZ) =>
		step.Draw(Marker(StratTone.Boss, Off(x, z), "BJ"), Marker(StratTone.Boss, Off(chaserX, chaserZ), "CC"));

	/// <summary>A letter for each one who has it, and Splatoon's under their feet. Has: -1 for none.</summary>
	private static void Decree(StratStep step, Func<PartyPosition, int> has)
	{
		foreach (var p in Everyone)
		{
			if (has(p) >= 0)
			{
				step.Give(p, Decrees[has(p)]);
			}
		}

		step.Layout(NisiLetters, (_, m) =>
		{
			foreach (var p in Everyone)
			{
				if (has(p) is >= 0 and var letter)
				{
					m.Add(Words(p, Letters[letter], size: 1.5f) with { Paper = LetterPapers[letter] });
				}
			}
		});
	}

	/// <summary>The script's line to whoever you pass with.</summary>
	private static void PassTo(StratStep step, Func<PartyPosition, PartyPosition> partner) => step.Script(NisiScript, (me, m) =>
		m.Add(Ring(0xFF0000, step.Spots[partner(me)], 0.35f, "Pass it.").Led() with { Fill = Filled }));

	/// <summary>Compressed Water and Lightning, and Splatoon's rings in their last 4 seconds.</summary>
	private static void Links(StratStep step, PartyPosition water, PartyPosition lightning, bool now)
	{
		step.Give(water, CompressedWater, now ? 3 : 29).Give(lightning, CompressedLightning, now ? 3 : 29);
		if (now)
		{
			step.AddOn(StratTone.Stack, water, 8f);
			step.AddOn(StratTone.Lightning, lightning, 8f);
		}

		step.Layout("P2 Water/Lightning Text Reminders", (_, m) =>
		{
			m.Add(Words(water, "!! WATER !!"));
			m.Add(Words(lightning, "!! LIGHTNING !!"));
		});
		step.Layout(StackRings, (me, m) =>
		{
			foreach (var (p, color) in ((PartyPosition, uint)[])[(lightning, 0xBDC021u), (water, 0x21C0ADu)])
			{
				if (now && Vector2.Distance(step.Spots[me], step.Spots[p]) <= 8f)
				{
					m.Add(Ring(color, p, 7.39f) with { Fill = 0.39f });
				}
			}
		});
	}

	/// <summary>Where everyone leaves their circle, clockwise from north, by where the Steam Chakrams come from: 0 to 135.</summary>
	private static float BlasterWall(PartyPosition p, float from)
	{
		float[] walls = from switch
		{
			0f => [46.5f, 219.7f, 270f, 90f, 60f, 33f, 232f, 133.3f],
			45f => [350f, 171f, 286f, 108f, 10f, 331f, 256f, 138f],
			90f => [0.3f, 180.6f, 319f, 122.8f, 19f, 342f, 222f, 150f],
			_ => [15f, 195f, 267f, 77f, 31f, 359f, 225f, 120f],
		};
		return walls[(int)p];
	}

	private static StratScene BlasterScene(Random random)
	{
		var from = random.Next(4) * 45f;
		float Wall(PartyPosition p) => BlasterWall(p, from);
		var clock = Step("Clock spots, nobody touches: Judgment Nisi is out", Clock);
		var out1 = new StratStep("To the wall beside the chakrams' line: Hawk Blasters come where you stand", p => At(Wall(p), 18.2f));
		var back = Step("Back to your clock spot for Photon", Clock);
		Bosses(clock, -0.2f, 0.1f, 1.5f, -0.3f);
		var justice = At(Wall(MT), 14f) - Center;
		var chaser = At(Wall(OT), 13f) - Center;
		Bosses(out1, justice.X, justice.Y, chaser.X, chaser.Y);
		foreach (var step in (StratStep[])[clock, out1])
		{
			step.Draw(Marker(StratTone.Object, At(from, 19.4f), "S"), Marker(StratTone.Object, At(from + 180f, 19.4f), "S"));
			step.Layout("P2/P3 Chakram Line AOE", (_, m) =>
			{
				foreach (var side in (float[])[0f, 180f])
				{
					m.Add(Strip(0xFF0000, At(from + side, 23f), At(from + side + 180f, 22f), 2.94f));
				}
			});
		}

		out1.Draw(Line(StratTone.Danger, At(from, 20f), At(from + 180f, 20f), 3f));
		foreach (var p in Everyone)
		{
			back.Draw(Circle(StratTone.Danger, out1.Spots[p], 10f));
		}

		return new StratScene("P2 Hawk Blasters", [clock, out1, back]).Case("Chakrams", $"{Point(from)} and {Point(from + 180f).ToLowerInvariant()}");
	}

	private static StratScene NisiScene(Random random)
	{
		var supports = random.Flip();
		var letters = random.Shuffled(0, 1, 2, 3);
		PartyPosition[] dps = [M1, M2, R1, R2];
		int Letter(PartyPosition p) => letters[Array.IndexOf(dps, IsSupport(p) ? NisiPartner(p) : p)];
		var deal = Step("The healers and tanks or the DPS get one each.", Clock);
		var first = Step("After Photon each DPS goes counterclockwise to the next healer or tank and touches", 0f, -3.2f, 0f, 3.4f, -3.2f, 0f, 3.2f, 0f, 1.1f, -3f, -3f, -1.3f, -1.1f, 3.2f, 3.3f, 1.2f);
		var second = Step("The same pairs again after the Enumerations; R1 waits until OT is done with the mines", 0f, -14.9f, 3f, 12.6f, -4f, -2f, 4.2f, -2.6f, 1.6f, -14.1f, -4.6f, -3.7f, 4.8f, 11.8f, 5.8f, -3.2f);
		Bosses(deal, -0.2f, 0.1f, 1.5f, -0.3f);
		Bosses(first, 0.1f, -6f, -1f, 6f);
		Bosses(second, 0.1f, -10.9f, -2.8f, 10f);

		// Whoever had it keeps it a little longer after a pass.
		Decree(deal, p => IsSupport(p) == supports ? Letter(p) : -1);
		Decree(first, Letter);
		Decree(second, p => IsSupport(p) == supports ? -1 : Letter(p));
		PassTo(second, NisiPartner);
		return new StratScene("P2 Nisi", [deal, first, second])
			.Case("Nisi on", supports ? "Healers and tanks" : "DPS")
			.Case("You", p => $"{Letters[Letter(p)]} with {NisiPartner(p)}");
	}

	private static Vector2 FirstWaterSpot(PartyPosition p, PartyPosition water, PartyPosition lightning) =>
		p == water ? WestTornado
		: p == Partner(water) ? water == H1 ? Off(-9.6f, -1.2f) : Off(-12.5f, -4.6f)
		: p == lightning ? Off(2.8f, -17f)
		: p switch { MT => Off(0f, -14.9f), OT => Off(-2f, 17.5f), M1 => Off(1.8f, -4.7f), M2 => Off(-2.2f, -5.1f), R1 => Off(-13.6f, 3.8f), _ => Off(-10.2f, 3.4f) };

	private static StratScene FirstWaterScene(Random random)
	{
		var water = random.Flip() ? H1 : H2;
		var other = Partner(water);
		var lightning = random.Shuffled(M1, M2, R1, R2)[0];
		Vector2 Spot(PartyPosition p) => FirstWaterSpot(p, water, lightning);
		var setup = new StratStep("Water on the D marker with the other healer and the ranged, Lightning next to MT. OT takes Spin Crusher in the south", Spot);
		var after = new StratStep("Each jumps to someone else who was hit: Lightning to MT, Water in the west", Spot);
		foreach (var step in (StratStep[])[setup, after])
		{
			Bosses(step, 0.1f, -10.9f, -1.2f, 12.9f);
		}

		setup.Draw(Fan(StratTone.Cone, Off(-1.2f, 12.9f), 180f, 90f, 10f));
		Links(setup, water, lightning, true);

		// Someone of the water stack, never the one who had it.
		PartyPosition[] stack = [other, .. Array.FindAll((PartyPosition[])[R1, R2], p => p != lightning)];
		var next = stack[random.Next(stack.Length)];
		after.Give(water, WaterDown, 60).Give(lightning, LightningDown, 60);
		after.Draw(Marker(StratTone.Ice, WestTornado, "T"));
		Links(after, next, MT, false);
		return new StratScene("P2 Water and Lightning 1", [setup, after])
			.Case("Compressed Water", $"{water}")
			.Case("Compressed Lightning", $"{lightning}");
	}

	// Where OT and R1 bait the missiles, the others at their sides, and where the mines come.
	private static readonly float[] MissileSpots = [0f, -14.9f, -2.6f, 18f, -3f, -1.9f, 5.6f, -1.2f, 0.3f, -5.2f, -2.4f, -5.1f, 2.4f, 18f, 7.2f, -4.6f];
	private static readonly float[] MineSpots = [0f, -14.9f, -2.8f, 12.4f, -3f, -1.9f, 5.6f, -1.2f, 0.3f, -5.2f, -2.4f, -5.1f, 3f, 12.6f, 7.2f, -4.6f];

	/// <summary>Three in each circle. Swap: both circles are on one side, so M1 and R1 change places.</summary>
	private static Vector2 EnumerationSpot(PartyPosition p, bool swap, PartyPosition ice) => p switch
	{
		MT => ice == MT ? Off(-11.5f, -11.7f) : Off(0f, -14.9f),
		OT => ice == OT ? Off(-12.6f, 9.1f) : Off(-9f, 12.6f),
		H1 => Off(-3f, -1.9f),
		H2 => Off(5.6f, -1.2f),
		M1 => swap ? Off(9.6f, -2f) : Off(0.3f, -5.2f),
		M2 => Off(-2.4f, -5.1f),
		R1 => swap ? Off(0.3f, -5.2f) : Off(7.9f, -0.4f),
		_ => Off(7.3f, -3.6f),
	};

	private static StratScene EnumerationScene(Random random)
	{
		var marked = random.Shuffled(M1, M2, R1, R2)[..2];
		var ice = random.Flip() ? MT : OT;
		var swap = marked.Contains(M1) == marked.Contains(M2);
		var bait = Step("OT and R1 bait the missiles in the south, the others go to their sides", MissileSpots);
		var mines = Step("Both step in, and the mines come where they stand now", MineSpots);
		var share = new StratStep(swap ? "Three in each circle, and M1 and R1 swap: both marks are on one side" : "Three in each circle: M1 M2 H1 west, R1 R2 H2 east", p => EnumerationSpot(p, swap, ice));
		var pop = new StratStep("OT sets off both mines, one after the other; everyone else stays away until then", p => p == OT ? Off(3f, 12.6f) : p == MT ? Off(0f, -14.9f) : share.Spots[p]);
		foreach (var step in (StratStep[])[bait, mines, share, pop])
		{
			Bosses(step, 0.1f, -10.9f, -2.8f, 9.2f);
		}

		foreach (var p in (PartyPosition[])[OT, R1])
		{
			bait.Draw(Circle(StratTone.Spread, bait.Spots[p], 5f) with { When = StratWhen.After, On = p });
			mines.Draw(Circle(StratTone.Danger, bait.Spots[p], 5f), Circle(StratTone.Object, mines.Spots[p], 5f) with { When = StratWhen.After });
			share.Draw(Circle(StratTone.Danger, mines.Spots[p], 5f));
			pop.Draw(Circle(StratTone.Object, mines.Spots[p], 5f));
		}

		foreach (var p in marked)
		{
			share.AddOn(StratTone.Tower, p, 5f);
		}

		foreach (var step in (StratStep[])[bait, mines, share])
		{
			step.Draw(Circle(StratTone.Danger, WestTornado, 8f));
		}

		share.Draw(Circle(StratTone.Ice, share.Spots[ice], 10f) with { On = ice, When = StratWhen.After });
		pop.Draw(Marker(StratTone.Ice, WestTornado, "G"));
		return new StratScene("P2 Enumerations", [bait, mines, share, pop])
			.Case("Circles", $"{(marked[0] < marked[1] ? marked[0] : marked[1])} and {(marked[0] < marked[1] ? marked[1] : marked[0])}")
			.Case("Ice, to freeze the tornado on D", $"{ice}");
	}

	// The healer who had Water first (tired) can't share it now. The other healer and both ranged do.
	private static PartyPosition[] SecondWaterStack(PartyPosition tired) => [Partner(tired), R1, R2];

	private static Vector2 SecondWaterSpot(PartyPosition p, PartyPosition water, PartyPosition tired)
	{
		var beside = Array.FindAll(SecondWaterStack(tired), x => x != water);
		return p == water ? EastTornado
			: p == beside[0] ? Off(15.6f, -4.6f)
			: p == beside[^1] ? Off(12.2f, -3.6f)
			: p == tired ? Off(5.1f, -15.7f)
			: p switch { MT => Off(0f, -14.9f), OT => Off(0.4f, 9.1f), M1 => Off(-5f, -7f), _ => Off(-2.2f, -5.1f) };
	}

	private static readonly float[] FlameSpots = [3.1f, -11.9f, 0.4f, 9.1f, 3.2f, 4.8f, 5.8f, 4f, -3.3f, -7.4f, -4.6f, -10.6f, 5.2f, 6.8f, 7.6f, 8.8f];

	private static StratScene SecondWaterScene(Random random)
	{
		// The healer who had Water first can't share it now and takes Lightning from MT.
		var tired = random.Flip() ? H1 : H2;
		var other = Partner(tired);
		var water = random.Shuffled(SecondWaterStack(tired))[0];
		var beside = Array.FindAll(SecondWaterStack(tired), p => p != water);
		var setup = new StratStep($"Water on the B marker with both ranged and {other}. {tired} had Water before and takes Lightning from MT", p => SecondWaterSpot(p, water, tired));
		var flame = new StratStep("MT turns the Flarethrower over the new tornado. The others break the Plasma Shield from its front within 6 seconds", p => Center + Of(p, FlameSpots));
		Bosses(setup, 0.1f, -10.9f, -3.1f, 10.9f);
		Bosses(flame, 0.1f, -10.9f, -5.9f, 10.9f);
		setup.Give(tired, WaterDown, 40);
		Links(setup, water, MT, true);
		flame.Give(water, WaterDown, 60).Give(MT, LightningDown, 60);
		flame.Draw(Marker(StratTone.Object, Off(-2.9f, 9.8f), "Shield"), Marker(StratTone.Ice, EastTornado, "T") with { When = StratWhen.Before },
			Cone(StratTone.Cone, Off(0.1f, -10.9f), flame.Spots[MT], 90f, 30f));
		Links(flame, beside[random.Next(2)], tired, false);
		return new StratScene("P2 Water and Lightning 2", [setup, flame])
			.Case("Had Water first", $"{tired}")
			.Case("Compressed Water", $"{water}");
	}

	/// <summary>Who has which letter and who needs which: the four who hold one, and all eight for the Gavel.</summary>
	private static (bool Supports, int[] Has, int[] Needs) FinalLetters(Random random)
	{
		var supports = random.Flip();
		var has = new int[8];
		var needs = new int[8];
		var (held, first, second) = (random.Shuffled(0, 1, 2, 3), random.Shuffled(0, 1, 2, 3), random.Shuffled(0, 1, 2, 3));
		for (var i = 0; i < 8; i++)
		{
			has[i] = i < 4 == supports ? held[i % 4] : -1;
			needs[i] = i < 4 ? first[i] : second[i - 4];
		}

		return (supports, has, needs);
	}

	private static readonly float[] VerdictSpots = [0.5f, -7.8f, -0.3f, 9.1f, 0f, 3f, 0.3f, -2.6f, -6.3f, -4.6f, -6.6f, 3.4f, 7.6f, 2.2f, 7.2f, -4.8f];

	private static StratScene VerdictScene(Random random)
	{
		var (supports, has, needs) = FinalLetters(random);

		// A letter goes from the one who has it to the one who needs it, between a DPS and a healer or tank.
		PartyPosition Other(PartyPosition p) => has[(int)p] is >= 0 and var mine
			? Array.Find(Everyone, o => has[(int)o] < 0 && needs[(int)o] == mine)
			: Array.Find(Everyone, o => has[(int)o] == needs[(int)p]);
		Vector2 Home(PartyPosition p) => Center + Of(p, VerdictSpots);
		var read = new StratStep("Final Judgment: the letter you need for the Gavel. Look for who has it, or who needs yours", Home);
		var pass = new StratStep("DPS go to their healer or tank and touch: M1 and M2 through the west, R1 and R2 through the east", p =>
			IsSupport(p) ? Home(p) : Home(Other(p)) + new Vector2(p is M1 or M2 ? -1.7f : 1.7f, 0.2f));
		Decree(read, p => has[(int)p]);
		Decree(pass, p => has[(int)p] >= 0 ? has[(int)p] : needs[(int)p]);
		foreach (var step in (StratStep[])[read, pass])
		{
			Bosses(step, 0.1f, -10.9f, -5.9f, 10.9f);
			foreach (var p in Everyone)
			{
				step.Give(p, Judgments[needs[(int)p]], 40);
			}
		}

		PassTo(pass, Other);
		return new StratScene("P2 Verdict", [read, pass])
			.Case("Nisi on", supports ? "Healers and tanks" : "DPS")
			.Case("You need", p => Letters[needs[(int)p]])
			.Case("You pass with", p => $"{Other(p)}");
	}

	// Spark: the healer with Lightning. Tired: whoever had Water second and can't share it now.
	private static Vector2 ThirdWaterSpot(PartyPosition p, PartyPosition water, PartyPosition spark, PartyPosition tired) =>
		p == water ? EastTornado
		: p == tired ? Off(9f, 6.2f)
		: p == spark ? Off(-8.3f, 6.9f)
		: p switch { MT => Off(-3.5f, -11.6f), OT => Off(-12.8f, 8.4f), M1 => Off(7.5f, -11.5f), M2 => Off(7f, -7.7f), R1 => Off(14.9f, -4.6f), R2 => Off(11.8f, -3f), _ => Off(8.8f, -4.9f) };

	private static StratScene ThirdWaterScene(Random random)
	{
		// One healer still has Lightning. Whoever had Water second can't share it now.
		var spark = random.Flip() ? H1 : H2;
		var other = Partner(spark);
		var tired = random.Shuffled(other, R1, R2)[0];
		var ranged = Array.FindAll((PartyPosition[])[other, R1, R2], p => p != tired);
		var water = ranged[random.Next(2)];
		var setup = new StratStep($"Water on the B marker with M1, M2 and whoever else can. {tired} had Water before and stays southeast. {spark} takes Lightning to OT", p => ThirdWaterSpot(p, water, spark, tired));
		Bosses(setup, 0.1f, -10.9f, -9f, 11f);
		setup.Give(tired, WaterDown, 40).Give(MT, LightningDown, 40);
		Links(setup, water, spark, true);
		return new StratScene("P2 Water and Lightning 3", [setup])
			.Case("Had Water second", $"{tired}")
			.Case("Compressed Water", $"{water}")
			.Case("Compressed Lightning", $"{spark}");
	}

	// Blue, purple, orange, green, away from the frozen tornado.
	private static Vector2 Letter(int letter) => letter switch { 0 => Off(-10.18f, 0f), 2 => Off(-7.19f, 0f), 1 => Off(-3.61f, 0f), _ => Off(-0.08f, 0f) };

	private static StratScene GavelScene(Random random)
	{
		var (_, _, needs) = FinalLetters(random);
		PartyPosition Other(PartyPosition p) => Array.Find(Everyone, o => IsSupport(o) != IsSupport(p) && needs[(int)o] == needs[(int)p]);
		var line = new StratStep("Healers and tanks in a line east of the frozen tornado: α γ β δ. The DPS wait next to their letter",
			p => Letter(needs[(int)p]) + new Vector2(0f, IsSupport(p) ? 0f : needs[(int)p] is 0 or 1 ? 4.4f : -4.4f));
		var gavel = new StratStep("DPS touch the one with their letter and stay: the ice also blocks Propeller Wind", p => Letter(needs[(int)p]) + new Vector2(0f, IsSupport(p) ? -0.4f : 0.7f));
		Bosses(line, -2.9f, -8.4f, -17.4f, 0.1f);
		Bosses(gavel, 1.6f, -3.8f, -17.4f, 0.1f);
		Decree(line, p => IsSupport(p) ? needs[(int)p] : -1);
		Decree(gavel, p => needs[(int)p]);
		foreach (var step in (StratStep[])[line, gavel])
		{
			step.Draw(Marker(StratTone.Ice, WestTornado, "G"), Line(StratTone.Safe, WestTornado, Off(3f, 0f), 1.6f));
			foreach (var p in Everyone)
			{
				step.Give(p, Judgments[needs[(int)p]], 15);
			}

			step.Layout("P2 BPOG Positions", (_, m) =>
			{
				foreach (var (letter, color) in ((int, uint)[])[(0, 0x0046FFu), (2, 0xEF00FFu), (1, 0xFF8800u), (3, 0x00FF1Bu)])
				{
					m.Add(Ring(color, Letter(letter), 0.35f, Letters[letter]) with { Thick = 5f, Fill = 0.78f });
				}
			});
		}

		PassTo(line, Other);
		return new StratScene("P2 Gavel", [line, gavel])
			.Case("You need", p => Letters[needs[(int)p]])
			.Case("You pass with", p => $"{Other(p)}");
	}

	private static readonly float[] PunchSpots = [-17f, -3.6f, -16.4f, -4.6f, -11.2f, 3.2f, -8.1f, -1.5f, -11.6f, -7.6f, -9.4f, -5.2f, 14f, 0f, -8.4f, 2.4f];
	private static readonly float[] JumpSpots = [-16.6f, -3.6f, -15.8f, -5.4f, -15.4f, 3.2f, -17.6f, 1.4f, -17f, -1f, -14.8f, -2.4f, 17.5f, 0f, -16f, 5f];

	private static readonly float[] RaySpots = [-16.6f, -3.6f, -15.8f, -5.4f, -15.4f, 3.2f, -17.6f, 1.4f, -17f, -1f, -14.8f, -2.4f, 16.8f, -5.6f, -16f, 5f];

	private static StratScene JumpScene(Random random)
	{
		var punch = Step("Double Rocket Punch: both tanks on one spot. R1 already goes far east", PunchSpots);
		var jump = Step("Super Jump goes to the farthest one: R1 in the east, everyone else at the west wall", JumpSpots);
		var ray = Step("R1 steps out of Apocalyptic Ray to the north; it doesn't reach the west wall", RaySpots);
		Bosses(punch, -13.2f, -3.4f, -10.8f, -1.8f);
		Bosses(jump, -13.2f, -3.4f, -10.8f, -1.8f);
		Bosses(ray, 17.2f, 0f, -10.8f, -1.8f);
		punch.Draw(Circle(StratTone.Stack, Off(-16.7f, -4.1f), 3f));
		jump.AddOn(StratTone.Spread, R1, 10f);
		ray.Draw(Fan(StratTone.Danger, Off(17.2f, 0f), 270f, 90f, 25.5f));
		return new StratScene("P2 Super Jump", [punch, jump, ray]);
	}
}
