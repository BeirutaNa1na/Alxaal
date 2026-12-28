// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P4: Perfect Alexander.
internal static partial class TeaStrats
{
	private const string AlphaScript = Scripts + "TEA_P4_Fate_Projection_α";
	private const string BetaScript = Scripts + "TEA_P4_Fate_Projection_β";
	private const string TrineScript = Scripts + "TEA_P4_Exatrines";

	private const uint LightFollower = 2152;
	private const uint LightBeacon = 2153;
	private const uint DarkFollower = 2154;
	private const uint DarkBeacon = 2155;

	// The three sets of Almighty Judgment: the one with the middle, the one with the 4 marker, the one with the 3 marker.
	private static readonly (float X, float Z)[][] Trines =
	[
		[(-16f, -16f), (16f, -16f), (8f, -8f), (-8f, 0f), (0f, 0f), (8f, 0f), (-8f, 8f), (-16f, 16f), (16f, 16f)],
		[(-8f, -16f), (8f, -16f), (0f, -8f), (16f, -8f), (-16f, 0f), (8f, 8f), (16f, 8f), (0f, 16f)],
		[(0f, -16f), (-16f, -8f), (-8f, -8f), (16f, 0f), (-16f, 8f), (0f, 8f), (-8f, 16f), (8f, 16f)],
	];

	private static void Perfect(StratStep step) => step.Draw(Marker(StratTone.Boss, Center, "Alex"));

	/// <summary>One of the four clones in the north, from west to east.</summary>
	private static float CloneBearing(int i) => 292.5f + (i * 45f);

	private static StratScene FinalWordScene(Random random)
	{
		var order = random.Shuffled(Everyone);
		var motion = random.Flip();
		int Card(PartyPosition p) => Array.IndexOf(order, p);
		string Name(PartyPosition p) => Card(p) switch { 0 => "Light beacon", 1 => "Dark beacon", <= 4 => "Light", _ => "Dark" };
		Vector2 South(PartyPosition p) => Card(p) switch
		{
			0 => Off(0.1f, -15.4f),
			1 => Off(0f, 14.6f),
			var i and <= 4 => Off((i - 3) * 1.4f, 10.2f),
			var i => Off((i - 6) * 1.4f, 12f),
		};
		Vector2 North(PartyPosition p) => Card(p) < 2 ? South(p) : South(p) - new Vector2(0f, 20f);
		var word = motion ? "Keep moving" : "Stand still";
		var then = motion ? "stand still" : "keep moving";
		var line = new StratStep("Light beacon to the wall in the north, dark beacon on the C marker, everyone else right in front of it", South);
		var first = new StratStep($"{word} for the first one, then don't touch anyone in the march", South);
		var march = new StratStep($"The march takes light and dark 20 yalms north. For the second one {then}", North);
		foreach (var step in (StratStep[])[line, first, march])
		{
			Perfect(step);
			foreach (var p in Everyone)
			{
				step.Give(p, Card(p) switch { 0 => LightBeacon, 1 => DarkBeacon, <= 4 => LightFollower, _ => DarkFollower });
			}
		}

		march.Draw(Arrow(StratTone.Object, Off(-3.6f, 11f), Off(-3.6f, -9f)));
		return new StratScene("P4 Final Word", [line, first, march])
			.Case("First", motion ? "Ordained Motion" : "Ordained Stillness")
			.Case("You", Name);
	}

	private static float[] OpticalSpread(bool na) => na
		? [0f, -12f, 9.4f, -7.5f, 0f, 0f, -9.4f, -7.5f, -11.7f, 2.7f, 11.7f, 2.7f, -5.2f, 10.8f, 5.2f, 10.8f]
		: [0f, -9.5f, 0f, 9.5f, -9.5f, 0f, 9.5f, 0f, 9.5f, -9.5f, -9.5f, -9.5f, -9.5f, 9.5f, 9.5f, 9.5f];

	private static bool OpticalHome(bool na, PartyPosition p) => na ? IsFirst(p) : p is OT or H1 or M2 or R1;

	/// <summary>
	/// The stack in the west or the east, with the two marks in the order of the list. NA: healers and party lists, the later mark swaps
	/// with their counterpart. EU: the marks of one side are split by R1 and M1.
	/// </summary>
	private static Vector2 OpticalStack(bool na, PartyPosition p, PartyPosition one, PartyPosition two)
	{
		var both = OpticalHome(na, one) == OpticalHome(na, two);
		var flex = !na && (one is R1 or M1 || two is R1 or M1);
		var swaps = both && (flex ? p is R1 or M1 : p == two || p == Partner(two));
		return Off((OpticalHome(na, p) != swaps ? -7.5f : 7.5f) + ((((int)p % 4) - 1.5f) * 0.7f), -1.5f + (p < M1 ? -0.8f : 0.8f));
	}

	private static StratScene OpticalScene(bool na, Random random)
	{
		var spreadFirst = random.Flip();
		var marked = random.Shuffled(Everyone)[..2];
		if (marked[0] > marked[1])
		{
			(marked[0], marked[1]) = (marked[1], marked[0]);
		}

		var both = OpticalHome(na, marked[0]) == OpticalHome(na, marked[1]);
		var flex = !na && (marked.Contains(R1) || marked.Contains(M1));
		var spots = OpticalSpread(na);
		var spread = Step(na ? "Spread: H1 in the middle, everyone else around" : "Spread: the clock spots of P2, further out", spots);
		var stack = new StratStep(!both ? "Stack: one mark in each group, west and east"
			: flex ? "Stack: both marks on one side, so R1 and M1 trade places"
			: $"Stack: both marks on one side, so {marked[1]} and {Partner(marked[1])} trade places", p => OpticalStack(na, p, marked[0], marked[1]));
		foreach (var p in Everyone)
		{
			spread.AddOn(StratTone.Spread, p, 6f);
		}

		foreach (var p in marked)
		{
			stack.AddOn(StratTone.Stack, p, 6f);
		}

		Perfect(spread);
		Perfect(stack);
		return new StratScene("P4 Optical Sight", spreadFirst ? [spread, stack] : [stack, spread])
			.Case("First", spreadFirst ? "Spread" : "Stack")
			.Case("Stack on", $"{marked[0]} and {marked[1]}");
	}

	/// <summary>
	/// The spot by the clone without Sacrament. Card: 0 Defamation, 1 Shared Sentence, 2 to 4 nothing, 5 to 7 Aggravated Assault. Across
	/// from the clone, looking at it: the stack on the left and Aggravated Assault on the right.
	/// </summary>
	private static Vector2 AlphaSpot(float way, int card)
	{
		Vector2 South(float side, float far) => Facing(Center, way, side, -far);
		return card switch
		{
			0 => At(way, 17.6f),
			1 => South(-2.6f, 17.4f),
			<= 4 => South(-2.6f, 17.4f) + new Vector2((card - 3) * 1f, card == 3 ? 1.2f : -0.9f),
			_ => South(2.9f, 17.6f) + new Vector2((card - 6) * 1f, card == 6 ? 1f : -0.6f),
		};
	}

	private static StratScene AlphaScene(Random random)
	{
		// One of the two middle clones doesn't use Sacrament.
		var safe = 1 + random.Next(2);
		var way = CloneBearing(safe);
		var order = random.Shuffled(Everyone);
		var (first, second) = (random.Flip(), random.Flip());
		int Card(PartyPosition p) => Array.IndexOf(order, p);
		string Name(PartyPosition p) => Card(p) switch { 0 => "Defamation", 1 => "Shared Sentence", <= 4 => "Nothing", _ => "Aggravated Assault" };
		Vector2 Spot(PartyPosition p)
		{
			return AlphaSpot(way, Card(p));
		}

		string Moves(bool motion) => motion ? "keep moving" : "stand still";
		var watch = new StratStep("Watch your clone and remember it, there is no debuff. Three clones use Sacrament, one in the middle doesn't", p => Turn(Off(0f, -7f), 180f + (((int)p - 3.5f) * 22f)));
		var one = new StratStep($"Go by the clone without Sacrament: Defamation in front of it, the rest across. First: {Moves(first)}", Spot);
		var two = new StratStep($"All of it goes off. Second: {Moves(second)}", Spot);
		foreach (var step in (StratStep[])[watch, one, two])
		{
			for (var i = 0; i < 4; i++)
			{
				step.Draw(Marker(i == safe ? StratTone.Safe : StratTone.Boss, At(CloneBearing(i), 19.2f), $"{i + 1}"));
			}

			step.Hold(Name);
			step.Script(AlphaScript, (me, m) =>
			{
				// Three lines over the middle of the arena, one above the other.
				m.Add(Words(Off(0f, -3.4f), first ? "Move in the first half!" : "Don't move in the first half.", step == one ? 0xFF0000 : 0xFFFFFFu, 5f));
				m.Add(Words(Center, Card(me) switch
				{
					0 => "Defamation: Go up",
					1 => "Shared Sentence: Go to the bottom left",
					<= 4 => "Nothing: Go to the bottom left",
					_ => "Aggravated Sentence: Go to the bottom right",
				}, size: 5f));
				m.Add(Words(Off(0f, 3.4f), second ? "Move in the second half!" : "Don't move in the second half.", step == two ? 0xFF0000 : 0xFFFFFFu, 5f));

				// Splatoon counts from the clone, which looks at the middle.
				var clone = At(way, 23.5f);
				var (x, z, radius) = Card(me) switch { 0 => (0f, 7f, 3f), <= 4 => (2.5f, 41.5f, 1f), _ => (-2.5f, 41.5f, 1f) };
				m.Add(Ring(Bait, Facing(clone, way + 180f, x, z), radius).Led() with { Thick = 10f });
			});
		}

		for (var i = 0; i < 4; i++)
		{
			if (i != safe)
			{
				var bearing = CloneBearing(i);
				two.Draw(Line(StratTone.Danger, At(bearing, 23f), At(bearing + 180f, 23f), 8f));
			}
		}

		two.AddOn(StratTone.Stack, order[1], 4f);
		return new StratScene("P4 Fate Calibration α", [watch, one, two])
			.Case("Safe clone", safe == 1 ? "Second from the left" : "Third from the left")
			.Case("Your clone has", Name)
			.Case("First", first ? "Motion" : "Stillness")
			.Case("Second", second ? "Motion" : "Stillness");
	}

	private static StratScene PunishmentScene(Random random)
	{
		var share = Step("First one: both tanks share the three hits in the north", -0.8f, -9.3f, 0.8f, -9.3f, 2.2f, 5.1f, 0.6f, 7.3f, -2f, 7.3f, -6.6f, 4.9f, -4.1f, 3.2f, -0.9f, 8.7f);
		var alone = Step("Then the one who holds the boss steps away for the last hit, and the other tank provokes", -11.1f, -4.5f, 5.4f, -8.2f, 2.2f, 5.1f, 0.6f, 7.3f, -2f, 7.3f, -6.6f, 4.9f, -4.1f, 3.2f, -0.9f, 8.7f);
		var later = Step("Later ones: one tank takes everything with their invulnerability, the other provokes after the last hit", 0f, -9.3f, 9.8f, -5f, 2.2f, 5.1f, 0.6f, 7.3f, -2f, 7.3f, -6.6f, 4.9f, -4.1f, 3.2f, -0.9f, 8.7f);
		foreach (var step in (StratStep[])[share, alone, later])
		{
			Perfect(step);
		}

		share.AddOn(StratTone.Stack, MT, 4f);
		alone.AddOn(StratTone.Spread, MT, 5f);
		later.AddOn(StratTone.Spread, MT, 5f);
		return new StratScene("P4 Ordained Punishment", [share, alone, later]);
	}

	private enum BetaPart : byte
	{
		LightBeacon,
		DarkBeacon,
		LightFar,
		DarkFar,
		LightNear,
		DarkNear,
		LightShared,
		Dark,
	}

	private static Vector2 BetaBefore(BetaPart part) => part switch
	{
		BetaPart.LightBeacon => Off(-7f, -16.4f),
		BetaPart.DarkBeacon => Off(13.8f, -0.1f),
		BetaPart.LightFar => Off(12.4f, -2.4f),
		BetaPart.LightNear => Off(13.2f, -4f),
		BetaPart.LightShared => Off(12f, -1.2f),
		BetaPart.DarkNear => Off(11.4f, -2.4f),
		BetaPart.DarkFar => Off(12.1f, 1.6f),
		_ => Off(10.9f, -0.1f),
	};

	private static Vector2 BetaJump(BetaPart part) => part switch
	{
		BetaPart.DarkBeacon => Off(18.4f, 0f),
		BetaPart.DarkFar => Off(-0.2f, 18.2f),
		BetaPart.Dark => Off(-18.3f, 0.2f),
		BetaPart.LightBeacon => Off(-4.8f, -15f),
		BetaPart.LightFar => Off(-3.4f, -16f),
		BetaPart.LightNear => Off(-2f, -15.4f),
		BetaPart.LightShared => Off(-3.4f, -14.4f),
		_ => Off(-2.2f, -13.8f),
	};

	private static Vector2 BetaOptical(BetaPart part, bool spread) => spread
		? part switch
		{
			BetaPart.DarkBeacon => Off(13.9f, 5.4f),
			BetaPart.DarkFar => Off(-0.1f, 14.4f),
			BetaPart.Dark => Off(-13.1f, 6f),
			BetaPart.LightBeacon => Off(-11.8f, -9.9f),
			BetaPart.LightFar => Off(0f, -15.5f),
			BetaPart.LightNear => Off(10.5f, -10.3f),
			BetaPart.LightShared => Off(-3.4f, -7.3f),
			_ => Off(4.4f, -1f),
		}
		: part switch
		{
			BetaPart.LightBeacon => Off(-2.8f, -13.4f),
			BetaPart.LightFar => Off(-2.6f, -12f),
			BetaPart.LightNear => Off(-0.8f, -13.2f),
			BetaPart.LightShared => Off(-1.2f, -11.8f),
			BetaPart.DarkBeacon => Off(1f, 0.4f),
			BetaPart.Dark => Off(-1.2f, 1f),
			BetaPart.DarkFar => Off(0f, 2f),
			_ => Off(0f, -0.6f),
		};

	private static StratScene BetaScene(Random random)
	{
		var order = random.Shuffled(Everyone);
		BetaPart Part(PartyPosition p) => (BetaPart)Array.IndexOf(order, p);
		bool Light(PartyPosition p) => Part(p) is BetaPart.LightBeacon or BetaPart.LightFar or BetaPart.LightNear or BetaPart.LightShared;
		PartyPosition Who(BetaPart part) => order[(int)part];
		string Name(PartyPosition p) => Part(p) switch
		{
			BetaPart.LightBeacon => "Light beacon",
			BetaPart.DarkBeacon => "Dark beacon",
			BetaPart.LightFar => "Light, Restraining Order",
			BetaPart.DarkFar => "Dark, Restraining Order",
			BetaPart.LightNear => "Light, House Arrest",
			BetaPart.DarkNear => "Dark, House Arrest",
			BetaPart.LightShared => "Light, Shared Sentence",
			_ => "Dark, nothing else",
		};
		var spread = random.Flip();

		// Which of the three jumps shows Radiant Sacrament: the one in the east, the south or the west.
		var donut = random.Next(3);
		var place = donut switch { 0 => Off(18.4f, 0f), 1 => Off(-0.2f, 18.2f), _ => Off(-18.3f, 0.2f) };

		// The script keeps the spot where that clone landed in the projection.
		var shown = donut switch { 0 => Off(17.5f, 7.3f), 1 => Off(7.3f, 17.5f), _ => Off(-17.5f, 7.3f) };
		var before = new StratStep("Watch your clone. Dark beacon on the 2 marker; the march goes away from it, so stand on the side you want to leave to", p => BetaBefore(Part(p)));
		var march = new StratStep("The march: light goes to the light beacon, dark away from the dark one", p => Part(p) switch
		{
			BetaPart.LightBeacon or BetaPart.DarkBeacon => before.Spots[p],
			BetaPart.DarkNear or BetaPart.DarkFar or BetaPart.Dark => before.Spots[p] + (Vector2.Normalize(before.Spots[p] - before.Spots[Who(BetaPart.DarkBeacon)]) * 20f),
			_ => before.Spots[p] + (Vector2.Normalize(before.Spots[Who(BetaPart.LightBeacon)] - before.Spots[p]) * 20f),
		});
		var jumps = new StratStep("The four lights and dark House Arrest together in the north. The other three to the wall in the east, south and west for the jumps", p => BetaJump(Part(p)));
		var optical = new StratStep(spread ? "Optical Sight: spread" : "Optical Sight: lights stack in the north, darks in the middle", p => BetaOptical(Part(p), spread));
		var under = new StratStep("Radiant Sacrament: under the clone that showed it", p => place + (Vector2.Normalize(Center - place) * 2.2f) + ((Near(Center, p) - Center) * 0.9f));
		StratStep[] steps = [before, march, jumps, optical, under];
		foreach (var step in steps)
		{
			step.Hold(Name);
			step.Draw(Line(StratTone.Tether, step.Spots[Who(BetaPart.LightFar)], step.Spots[Who(BetaPart.DarkFar)]),
				Line(StratTone.Safe, step.Spots[Who(BetaPart.LightNear)], step.Spots[Who(BetaPart.DarkNear)]));
			if (step == under)
			{
				continue;
			}

			step.Script(BetaScript, (me, m) =>
			{
				var part = Part(me);
				if (step != optical)
				{
					m.Add(Ring(0x0000FF, part switch
					{
						BetaPart.DarkBeacon => Off(15f, 0f),
						BetaPart.LightBeacon => Off(-8f, -16f),
						BetaPart.Dark => Off(12f, 0f),
						BetaPart.DarkFar => Off(12f, 1.5f),
						_ => Off(12f, -1.5f),
					}, 0.35f).Led() with { Thick = 5f, Fill = Filled });
					if (part != BetaPart.LightBeacon)
					{
						m.Add(Words(Off(0f, -3.4f), "Afterwards, move to the outer edge", size: 5f));
					}
				}

				m.Add(Words(Center, spread ? "Spread out" : Light(me) ? "Stack Go North" : "Stack Go South", step == optical ? 0xFF0000 : 0xFFFFFFu, 5f));
				m.Add(Ring(0x0000FF, shown, 1f, "Move beneath the enemy") with { Size = 2f, Thick = 5f, Fill = Filled });
			});
		}

		under.Shapes.Clear();
		under.Script(BetaScript, (_, m) => m.Add(Ring(0x0000FF, shown, 1f, "Move beneath the enemy").Led() with { Size = 2f, Thick = 5f, Fill = Filled }));
		foreach (var part in (BetaPart[])[BetaPart.DarkBeacon, BetaPart.DarkFar, BetaPart.Dark])
		{
			jumps.AddOn(StratTone.Spread, Who(part), 10f);
		}

		jumps.AddOn(StratTone.Stack, Who(BetaPart.LightShared), 4f);
		if (spread)
		{
			foreach (var p in Everyone)
			{
				optical.AddOn(StratTone.Spread, p, 6f);
			}
		}
		else
		{
			optical.Draw(Circle(StratTone.Stack, Off(-1.7f, -12.7f), 6f), Circle(StratTone.Stack, Off(0f, 0.8f), 6f));
		}

		foreach (var step in (StratStep[])[optical, under])
		{
			step.Draw(Marker(StratTone.Boss, Off(18.4f, 0f), "E"), Marker(StratTone.Boss, Off(-0.2f, 18.2f), "S"), Marker(StratTone.Boss, Off(-18.3f, 0.2f), "W"));
		}

		under.Draw(Donut(StratTone.Danger, place, 8f, 45f));
		return new StratScene("P4 Fate Calibration β", [.. steps])
			.Case("Your clone has", Name)
			.Case("Optical Sight", spread ? "Spread" : "Stack")
			.Case("Radiant Sacrament from", donut switch { 0 => "The east jump", 1 => "The south jump", _ => "The west jump" });
	}

	/// <summary>Where only the last set hits, next to a spot of the first one, and that spot.</summary>
	private static (Vector2 Start, Vector2 Goal) TrineSpots(int first, int last)
	{
		var (a, b, c, d) = (Center, Off(8f, 0f), Off(0f, 8f), Off(8f, 8f));
		var start = last switch { 2 => c, 1 => d, _ => first == 2 ? a : b };
		return (start, first switch { 2 => c, 1 => d, _ => start == d ? b : a });
	}

	private static StratScene TrineScene(Random random)
	{
		var sets = random.Shuffled(0, 1, 2);
		var (a, b, c) = (Center, Off(8f, 0f), Off(0f, 8f));
		var (start, goal) = TrineSpots(sets[0], sets[2]);
		string Mark(Vector2 at) => at == a ? "the middle" : at == b ? "the 1 marker" : at == c ? "the 3 marker" : "the 4 marker";
		var wait = new StratStep("Wait on the 3 marker and watch the order of the three sets", p => Near(c, p));
		var hide = new StratStep($"To {Mark(start)}: only the last set hits it", p => Near(start, p));
		var move = new StratStep($"The first set is over: step to {Mark(goal)}", p => Near(goal, p));
		var stay = new StratStep("Stay there for the last set", p => Near(goal, p));
		var grace = new StratStep("Irresistible Grace: everyone shares it", p => Near(goal, p));
		StratStep[] steps = [wait, hide, move, stay, grace];
		for (var i = 0; i < 4; i++)
		{
			var step = steps[i];
			var index = i;
			Perfect(step);
			step.Layout("P4 Trines 1", (_, m) => Dots(m, sets[0], 0xFF0000, "Final Dodge"));
			step.Script(TrineScript, (_, m) =>
			{
				m.Add(Ring(0x00FF00, start, 0.5f) with { Fill = 1f });
				m.Add(Ring(0x00FF00, goal, 0.5f) with { Fill = 1f });
				m.Add(Strip(0x00FF00, start, goal) with { Thick = 5f, HeadTo = true });

				// The first set makes room for the last one after the second hit.
				if (index < 3)
				{
					Waves(m, sets[0], 0xFF0000);
				}
				else
				{
					Waves(m, sets[2], 0xFF0000);
				}

				Waves(m, sets[1], 0x000000);
			});
			if (i > 0)
			{
				step.Layout("P4 Trines 3", (_, m) => Dots(m, sets[2], 0x0008FF, "First Dodge"));
				foreach (var (x, z) in Trines[sets[i - 1]])
				{
					step.Draw(Circle(StratTone.Danger, Off(x, z), 6f));
				}
			}
			else
			{
				foreach (var (x, z) in Trines[sets[0]])
				{
					step.Draw(Circle(StratTone.Shown, Off(x, z), 6f));
				}
			}
		}

		grace.Draw(Circle(StratTone.Stack, goal, 6f));
		return new StratScene("P4 Almighty Judgment", [.. steps])
			.Case("First set", Set(sets[0]))
			.Case("Last set", Set(sets[2]));

		string Set(int set) => set switch { 0 => "With the middle and 1", 1 => "With 4", _ => "With 3" };

		static void Dots(List<StratMark> m, int set, uint color, string words)
		{
			foreach (var (x, z) in Trines[set])
			{
				m.Add(Ring(color, Off(x, z), 0.5f, words) with { Thick = 1f, Fill = 1f });
			}
		}

		static void Waves(List<StratMark> m, int set, uint color)
		{
			foreach (var (x, z) in Trines[set])
			{
				m.Add(Ring(color, Off(x, z), 6f) with { Fill = 0.5f });
			}
		}
	}

	private static StratScene PrisonScene(bool na)
	{
		var order = Prisoners(na);
		var free = Array.Find(Everyone, p => !order.Contains(p));
		var wait = new StratStep("Everything you have left into the boss. The first circle comes after 10 seconds, then one every 5", p => Near(Off(0f, 4.6f), p));
		var taken = new StratStep($"One at a time in this order, clockwise from the northeast: {Names(order)}. {free} stays on the boss", p =>
			p == free ? Off(0f, 4.6f) : At(45f + (45f * Array.IndexOf(order, p)), 12f));
		Perfect(wait);
		Perfect(taken);
		for (var i = 0; i < 7; i++)
		{
			taken.Draw(Circle(StratTone.Tower, At(45f + (45f * i), 12f), 4f));
		}

		taken.Hold(p => p == free ? null : $"{Array.IndexOf(order, p) + 1}");
		return new StratScene("P4 Temporal Prison", [wait, taken]);
	}
}
