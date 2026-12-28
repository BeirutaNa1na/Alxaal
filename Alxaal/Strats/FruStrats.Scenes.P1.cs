// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P1.
internal static partial class FruStrats
{
	#region What several of its scripts and layouts share

	/// <summary>The scripts' own spot: magenta to cyan, with a line to you.</summary>
	private static StratMark Goal(Vector2 at, float radius, string text = "") => Ring(Bait, at, radius, text).Led() with { Fill = Filled, Thick = 6f };

	/// <summary>The spread layouts: blue on you, yellow on the others.</summary>
	private static void SpreadMarks(PartyPosition me, List<StratMark> m, float radius)
	{
		m.Others(me, p => Ring(0xFBFF00, p, radius) with { Fill = 0.19f });
		m.Add(Ring(0x00E6FF, me, radius, "<<< Spread >>>") with { Ink = 0x00F9FF });
	}

	/// <summary>The stack layouts: only on you.</summary>
	private static void StackMark(PartyPosition me, List<StratMark> m, string text) =>
		m.Add(Ring(0xFFAD00, me, 5f, text) with { Thick = 4f, Ink = 0xFF9400 });

	/// <summary>The seconds left over everyone with Dark Water. The layout isn't tied to a phase, so it's in P4 too.</summary>
	private static StratStep WaterSeconds(this StratStep step) => step.Layout("P3 - Dark Water", (_, m) =>
	{
		foreach (var (p, statuses) in step.Statuses)
		{
			foreach (var status in statuses)
			{
				if (status is { Id: 2461, Seconds: > 0 })
				{
					m.Add(Words(p, $"{status.Seconds}", status.Seconds <= 10 ? 0xFF0000u : status.Seconds < 30 ? 0xE8FF00u : 0x00FFF9u) with { Dim = 1f });
				}
			}
		}
	});

	#endregion

	/// <summary>Your own eighth of the arena's edge, where Powder Mark Trail's explosions go off too.</summary>
	private static Vector2 UtopianStart(PartyPosition p) => At(p switch
	{
		// A little closer to the MT than anyone else, as the mark also goes off on whoever is nearest.
		OT => 41f,
		R2 => 90f,
		_ => Clock(p),
	}, p == OT ? 18f : 19f);

	/// <summary>Where to be on the one lane nobody hits. Lane: clockwise from north, 0 to 135.</summary>
	private static Vector2 UtopianSpot(bool na, PartyPosition p, float lane, bool fire)
	{
		// Light party 1 has the end of it in the north to southwest, 2 the other.
		var end = lane + (lane == 0f == IsGroup1(p) ? 0f : 180f);
		return fire ? At(end, 12.5f)
			: IsMelee(p) ? At(end + 18f, 19f)
			: !IsSupport(p) ? At(end - 18f, 19f)
			: At(end, IsTank(p) == na ? 12.5f : 19f);
	}

	/// <summary>
	/// Whether you stack in the north after Turn of the Heavens, by the two with a tether. With both on one side, that side's last goes over
	/// and the other side's adjuster comes. AsuMech's NA party swaps others than NA parties do.
	/// </summary>
	private static bool HeavensNorth(bool na, bool practice, PartyPosition you, PartyPosition one, PartyPosition two)
	{
		PartyPosition[] north = na ? [H2, H1, OT, MT] : [H1, R1, M1, MT];
		PartyPosition[] south = na ? [M1, M2, R1, R2] : [OT, M2, R2, H2];
		var bots = na && practice;
		var (goes, comes) = (you, you);
		if (north.Contains(one) && north.Contains(two))
		{
			(goes, comes) = (bots ? (PartyPosition)Math.Max((int)one, (int)two) : Array.FindLast(north, p => p == one || p == two), na ? M1 : OT);
		}
		else if (south.Contains(one) && south.Contains(two))
		{
			(goes, comes) = (MT, bots ? (PartyPosition)Math.Max((int)one, (int)two) : Array.Find(south, p => p == one || p == two));
		}

		return goes == comes ? north.Contains(you) : you == comes || (you != goes && north.Contains(you));
	}

	/// <summary>The line before Fall of Faith.</summary>
	private static Vector2 FaithLine(bool na, PartyPosition p) =>
		Array.IndexOf(FaithOrder(na), p) is var place && na ? Off(-7f + (place * 2f), 4.5f) : Off(-5.5f, -7f + (place * 2f));

	private static StratScene UtopianScene(bool na, Random random)
	{
		var start = new StratStep("Start", UtopianStart);

		// Three of the four lanes are hit.
		var fire = random.Next(2) == 0;
		var lane = random.Next(4) * 45f;
		var west = lane == 0f ? lane : lane + 180f;
		var slice = new StratStep(fire ? "Fire: stack" : "Lightning: spread");
		for (var i = 0; i < 4; i++)
		{
			if (i * 45f != lane)
			{
				var bearing = i * 45f;
				slice.Shapes.Add(Line(StratTone.Danger, At(bearing, 20f), At(bearing + 180f, 20f), 8f));
				slice.Layout("P1 - Utopian Sky Attack highlight", (_, m) => m.Add(Strip(0xFF0000, At(bearing, 20f), At(bearing + 180f, 20f), 8f)));
			}
		}

		foreach (var p in Everyone)
		{
			slice.Spots[p] = UtopianSpot(na, p, lane, fire);
			if (!fire)
			{
				slice.AddOn(StratTone.Lightning, p, 5f);
			}
		}

		if (fire)
		{
			slice.Shapes.Add(Circle(StratTone.Fire, At(west, 12.5f), 6f));
			slice.Shapes.Add(Circle(StratTone.Fire, At(west + 180f, 12.5f), 6f));
		}

		const string Utopian = Scripts + "P1_Utopian_Sky";
		static StratMark Spot(Vector2 at) => Ring(Attention, at, 0.5f).Led() with { Fill = 0.25f, Thick = 5f };
		start.Script(Utopian, (me, m) => m.Add(Spot(start.Spots[me])));
		slice.Script(Utopian, (me, m) => m.Add(Spot(slice.Spots[me])));
		if (fire)
		{
			slice.Layout("P1 - Utopian sky stack", static (me, m) => StackMark(me, m, ">>> STACK <<<"));
		}
		else
		{
			slice.Layout("P1 - Utopian sky spreads", static (me, m) => SpreadMarks(me, m, 5.1f));
		}

		var marked = random.Shuffled(Everyone)[..2];
		var east = random.Next(2) == 0;
		var stack = new StratStep("Knockback and stacks");
		stack.Script(Utopian, (me, m) => m.Add(Spot(stack.Spots[me])));
		foreach (var p in Everyone)
		{
			stack.Spots[p] = At(HeavensNorth(na, false, p, marked[0], marked[1]) ? (east ? 60f : 300f) : east ? 120f : 240f, 10f);
			if (marked.Contains(p))
			{
				stack.Has[p] = "Stack marker";
			}
		}

		stack.Shapes.Add(Circle(StratTone.Stack, At(east ? 60f : 300f, 10f), 6f));
		stack.Shapes.Add(Circle(StratTone.Stack, At(east ? 120f : 240f, 10f), 6f));
		foreach (var p in marked)
		{
			stack.Tether(new Vector2(100f, 100f), p, StratTone.Fire);
		}

		return new StratScene("P1 Utopian Sky", [start, slice, stack])
			.Case("Attack", fire ? "Fire: stacks" : "Lightning: spread")
			.Case("Safe lane", $"{Compass[(int)(lane / 45f)]} to {Compass[(int)(lane / 45f) + 4]}")
			.Case("Stack marker", p => marked.Contains(p) ? "On you" : "Not on you")
			.Case("Knocked to", east ? "East" : "West");
	}

	/// <summary>
	/// A spot at one of the two sides. Lane: 0 in front with the tether that goes off, 1 behind it, 2 and 3 next to it for a
	/// lightning.
	/// </summary>
	private static Vector2 FaithSpot(bool na, int side, int lane)
	{
		var bearing = (na ? 270f : 0f) + (side * 180f);
		var aside = At(bearing + 90f, 1f) - Center;
		return lane switch
		{
			0 => At(bearing, 5f),
			1 => At(bearing, 7f),
			_ => At(bearing, 5f) + (aside * (lane == 2 ? 3f : -3f)),
		};
	}

	/// <summary>Who takes which side without a tether: the first two on this list the first one.</summary>
	private static PartyPosition[] FaithOrder(bool na) => na ? [R1, H1, M1, MT, OT, M2, H2, R2] : [H1, H2, MT, OT, M1, M2, R1, R2];

	private static string FaithWords(int lane, bool fire) => lane switch
	{
		0 => "Your tether: in front",
		1 when fire => "Stack behind",
		1 => "Behind",
		_ => "Next to the tether",
	};

	private static StratScene FaithScene(bool na, bool sidesOnly, Random random)
	{
		var tethered = random.Shuffled(Everyone)[..4];
		var free = Array.FindAll(FaithOrder(na), p => !tethered.Contains(p));
		var fire = new bool[4];
		for (var i = 0; i < 4; i++)
		{
			fire[i] = random.Next(2) == 0;
		}

		var sides = na ? (270f, 90f) : (0f, 180f);
		var steps = new List<StratStep>();
		for (var pair = 0; pair < 2; pair++)
		{
			var step = new StratStep(pair == 0 ? "Tethers 1 and 2" : "Tethers 3 and 4");
			step.Shapes.Add(Marker(StratTone.Boss, Center, "Boss"));
			for (var end = 0; end < 2; end++)
			{
				var bearing = end == 0 ? sides.Item1 : sides.Item2;
				var isFire = fire[(pair * 2) + end];
				step.Shapes.Add(Fan(isFire ? StratTone.Fire : StratTone.Lightning, Center, bearing, isFire ? 90f : 120f, 20f));
			}

			var turn = pair;
			int Lane(PartyPosition p) => Array.IndexOf(tethered, p) is >= 0 and var i ? i / 2 == turn ? 0 : 1
				: fire[(turn * 2) + EndOf(p)] ? 1 : 2 + (Array.IndexOf(free, p) % 2);
			foreach (var p in Everyone)
			{
				step.Spots[p] = FaithSpot(na, EndOf(p), Lane(p));
			}

			step.Guide(pair == 0 ? "First" : "Second", p => FaithWords(Lane(p), fire[(turn * 2) + EndOf(p)]));

			for (var i = 0; i < 4; i++)
			{
				step.Has[tethered[i]] = $"Tether {i + 1}, {(fire[i] ? "fire" : "lightning")}";
				step.Tether(Center, tethered[i], fire[i] ? StratTone.Fire : StratTone.Lightning);
			}

			for (var i = 0; i < 4; i++)
			{
				step.Has[free[i]] = "No tether";
			}

			var now = pair;
			if (sidesOnly)
			{
				// Everyone's tether and number. Its spot is only the side, 8 to 10y from where anyone stands: hidden.
				step.Hidden(Scripts + "P1_Fall_of_Faith").Script(Scripts + "P1_Fall_of_Faith", (_, m) =>
				{
					for (var i = 0; i < 4; i++)
					{
						m.Add(Ring(0xFF0000, tethered[i], 0.35f, $"{(fire[i] ? FaithFire : FaithLightning)}{i + 1}") with { Fill = Filled, Size = 2f });
					}
				});
			}
			else
			{
				step.Script(Scripts + "P1_Fall_of_Faith_EN", (me, m) => Exact(me, m, now));
			}

			steps.Add(step);
		}

		// Which of the two sides a player is on.
		int EndOf(PartyPosition p) => Array.IndexOf(tethered, p) is >= 0 and var i ? i % 2 : Array.IndexOf(free, p) / 2;

		// Your spot, whose turn it is, and a short line from the one in front to where you stand.
		void Exact(PartyPosition me, List<StratMark> m, int pair)
		{
			static StratMark Spot(Vector2 at, StratWhen when = StratWhen.Always) => Ring(0x17FF00, at, 0.35f).Led() with { Thick = 3f, When = when };
			var mine = Array.IndexOf(tethered, me);
			var end = EndOf(me);
			var bearing = end == 0 ? sides.Item1 : sides.Item2;
			for (var i = pair * 2; i < (pair * 2) + 2; i++)
			{
				var color = fire[i] ? 0xFF0000u : 0x00FFFFu;
				var text = (fire[i] ? "Fire tether" : "Lightning tether") + (mine == i ? " (>>>Your turn, stay forward<<<)" : string.Empty);
				m.Add(Words(tethered[i], text, color) with { Dim = 1f });
			}

			if (mine >= 0 && mine / 2 == pair)
			{
				m.Add(Spot(At(bearing, 5f)));
				return;
			}

			if (pair == 0)
			{
				m.Add(Spot(At(bearing, 7f), mine < 0 ? StratWhen.Before : StratWhen.Always));
			}

			var front = (pair * 2) + end;
			var way = fire[front] || mine >= 0 ? bearing : bearing + (Array.IndexOf(free, me) % 2 == 0 ? 90f : -90f);
			m.Add(Around(fire[front] ? 0xFF0000u : 0x00FFFFu, tethered[front], Vector2.Zero, At(way, 3f) - Center) with { Thick = 8f, When = StratWhen.After });
		}

		string Tether(PartyPosition p) => Array.IndexOf(tethered, p) is >= 0 and var i ? $"{i + 1}: {(fire[i] ? "fire" : "lightning")}" : "None";
		return new StratScene("P1 Fall of Faith", steps).Case("Your tether", Tether);
	}

	private static readonly PartyPosition[] TowerHolders = [H1, R2, H2];

	/// <summary>Which of the three towers is whose, from north to south, by how many players each takes.</summary>
	private static Dictionary<PartyPosition, int> TowerLanes(bool na, int[] counts)
	{
		var lanes = new Dictionary<PartyPosition, int>();
		var left = (int[])counts.Clone();
		for (var i = 0; i < 3; i++)
		{
			lanes[TowerHolders[i]] = i;
			left[i]--;
		}

		// EU: stay in the tower next to you unless it takes one player. The others fill what's open, from the north.
		PartyPosition[] flex = na ? [M1, M2, R1] : [M1, R1, M2];
		for (var i = 0; i < 3 && !na; i++)
		{
			if (counts[i] > 1)
			{
				lanes[flex[i]] = i;
				left[i]--;
			}
		}

		foreach (var p in flex)
		{
			if (!lanes.ContainsKey(p) && Array.FindIndex(left, static l => l > 0) is >= 0 and var open)
			{
				lanes[p] = open;
				left[open]--;
			}
		}

		return lanes;
	}

	/// <summary>The three towers from north to south. Side: 1 when they're in the east, -1 in the west.</summary>
	private static Vector2 TowerAt(int lane, float side) => new(100f + (side * (lane == 1 ? 16f : 13f)), 91f + (lane * 9f));

	/// <summary>
	/// Where to stand for Burnt Strike, the line through the middle: next to it, and then for fire in the middle, to be knocked into
	/// the tower, or for lightning further out. EU tanks share their marks' explosions, NA tanks are apart.
	/// </summary>
	private static Vector2 StrikeSpot(bool na, PartyPosition p, int lane, float side, bool wide, bool second)
	{
		var far = IsTank(p) ? !second ? 7f : wide ? 12f : 3f : !second ? 7f : wide ? 13f : 1f;
		var z = !IsTank(p) ? 91f + (lane * 9f) : !na ? 100f : p == MT ? 95f : 105f;
		return new(100f + ((IsTank(p) ? -side : side) * far), z);
	}

	/// <summary>Burnt Strike's fire pushes everyone 15 yalms away from the line through the middle.</summary>
	private static Vector2 StrikeThrow(Vector2 at) => at with { X = at.X + (at.X > 100f ? 15f : -15f) };

	private static string StrikeWords(bool second, bool wide) => !second ? "Next to the line" : wide ? "Further out" : "Knockback from here";

	private static string TowerWords(bool na, bool tank) => !tank ? "Your tower" : na ? "Away from the other tank" : "Tanks together";

	private static StratScene TowersScene(bool na, Random random)
	{
		var counts = random.Next(2) == 0 ? random.Shuffled(1, 2, 3) : random.Next(2) == 0 ? random.Shuffled(1, 1, 4) : [2, 2, 2];
		var lanes = TowerLanes(na, counts);
		var side = random.Flip() ? 1f : -1f;
		int Lane(PartyPosition p) => lanes.GetValueOrDefault(p, 1);

		// The tanks stay on the other side, where the Powder Mark explodes right after the towers.
		var step = new StratStep("Towers", p => IsTank(p) ? StrikeSpot(na, p, 1, side, false, false) : TowerAt(Lane(p), side));
		for (var i = 0; i < 3; i++)
		{
			step.Shapes.Add(Circle(StratTone.Tower, TowerAt(i, side), 4f, $"{counts[i]}"));
		}

		// The line through the middle comes first: fire then pushes everyone 15 yalms off it, lightning makes it twice as wide.
		var wide = random.Flip();
		var line = new StratStep(wide ? "Burnt Strike: lightning" : "Burnt Strike: fire", p => StrikeSpot(na, p, Lane(p), side, wide, false));
		line.Draw(Line(wide ? StratTone.Lightning : StratTone.Fire, new(100f, 78f), new(100f, 122f), 5f));
		var after = new StratStep(wide ? "The wide hit" : "Knockback", p => StrikeSpot(na, p, Lane(p), side, wide, true));
		if (wide)
		{
			after.Draw(Line(StratTone.Lightning, new(100f, 78f), new(100f, 122f), 10f));
		}
		else
		{
			after.Draw(Arrow(StratTone.Fire, new(100f + side, 91f), new(100f + (side * 16f), 91f)), Arrow(StratTone.Fire, new(100f + side, 109f), new(100f + (side * 16f), 109f)));
		}

		line.Guide("Line", StrikeWords(false, wide));
		after.Guide("After", StrikeWords(true, wide)).Throw(p => wide ? null : StrikeThrow(after.Spots[p]));
		step.Guide("Towers", p => TowerWords(na, IsTank(p)));
		foreach (var before in (ReadOnlySpan<StratStep>)[line, after])
		{
			foreach (var shape in step.Shapes)
			{
				before.Draw(shape with { Tone = StratTone.Tower });
			}
		}

		// The script sends everyone to their tower from the start, into the line and too far out for the knockback: hidden.
		foreach (var each in (ReadOnlySpan<StratStep>)[line, after, step])
		{
			_ = each.Hidden(Scripts + "P1_Burn_Strike_Tower");
		}

		foreach (var each in (ReadOnlySpan<StratStep>)[line, after])
		{
			var hit = each == line;
			each.Layout("P1 - Burnt Strike with towers", (_, m) =>
			{
				if (wide)
				{
					m.Add(Strip(0xFF0000, new(100f, 80f), new(100f, 120f), 10f, 0.47f));
					return;
				}

				if (hit)
				{
					m.Add(Strip(0xFFF700, new(100f, 80f), new(100f, 120f), 5.5f, 0.6f));
				}

				m.Add(Strip(0xFFF700, new(100f, 80f), new(100f, 120f)) with { Thick = 8f });
			});
		}

		var mark = random.Flip() ? MT : OT;
		step.Layout("P1 - Tankbuster Explosion", (_, m) => m.Add(Ring(0xFF0000, mark, 10f) with { Fill = 0.3f }));
		step.Give(mark, PowderMark, 1);
		step.AddOn(StratTone.Danger, MT, 10f);
		step.AddOn(StratTone.Danger, OT, 10f);
		return new StratScene("P1 Towers", [line, after, step])
			.Case("Players, north to south", string.Join(", ", counts))
			.Case("Towers in the", side > 0f ? "East" : "West")
			.Case("Burnt Strike", wide ? "Lightning: wide" : "Fire: knockback");
	}

	private const uint PowderMark = 4166;

	/// <summary>
	/// The clock spots of Cyclonic Break, Banish III and The House of Light, clockwise from north in degrees: each support has the DPS
	/// of its waymark next to it. The same in both regions.
	/// </summary>
	private static float Clock(PartyPosition p) => p switch
	{
		MT => 0f,
		R2 => 45f,
		OT => 90f,
		M2 => 135f,
		H2 => 180f,
		M1 => 225f,
		H1 => 270f,
		_ => 315f,
	};

	/// <summary>
	/// The cones go where the players were for the ones before, so everyone turns half a step to their partner and back: supports
	/// counterclockwise, DPS clockwise.
	/// </summary>
	/// <param name="cone">0 to 3.</param>
	/// <param name="ahead">The image's last ones: a line through the middle from west to east comes next, so H1 and OT turn away from it.</param>
	private static Vector2 BreakSpot(PartyPosition p, int cone, bool pairs, bool ahead = false) =>
		At(Clock(p) + (cone % 2 == 0 ? 0f : IsSupport(p) && !(ahead && cone == 3 && p is H1 or OT) ? -22.5f : 22.5f), pairs ? 7f : IsTank(p) || IsMelee(p) ? 6f : 14f);

	private static string BreakWords(int cone, bool pairs) => cone switch
	{
		0 => "Your clock spot",
		1 => pairs ? "Pair up" : "Turn: spread",
		2 => "Back",
		_ => "Turn again",
	};

	private static StratScene BreakScene(Random random)
	{
		var pairs = random.Flip();
		var images = random.Flip();
		var steps = new List<StratStep>();
		for (var i = 0; i < 4; i++)
		{
			var cone = i;
			var step = new StratStep(i switch { 0 => "Cones on everyone", 1 => pairs ? "Pairs" : "Spread", 2 => "Third cones", _ => "Last cones" }, p => BreakSpot(p, cone, pairs));
			step.Guide($"Cone {i + 1}", BreakWords(i, pairs));

			// Where the players stood for the cones before; the first ones go to where they stand now.
			foreach (var p in Everyone)
			{
				if (i != 2 || IsSupport(p))
				{
					step.Draw(Fan(StratTone.Danger, Center, Bearing(Center, BreakSpot(p, Math.Max(i - 1, 0), pairs)), 22.5f, 20f));
				}
			}

			if (i == 1)
			{
				foreach (var p in Everyone)
				{
					if (!pairs || IsSupport(p))
					{
						step.AddOn(pairs ? StratTone.Stack : StratTone.Spread, p, pairs ? 5f : 6f);
					}
				}
			}

			// The script turns its cones by 22 degrees as each hit after the first lands, so they show the hit before.
			var turned = Math.Max(i - 1, 0) * 22f;
			step.Script(Scripts + "P1_Cyclonic_Break", (_, m) =>
			{
				foreach (var p in Everyone)
				{
					m.Add(Wedge(0xFF0000, Center, Clock(p) + turned, 24f, 20f));
				}
			});
			if (i < 2)
			{
				step.Layout(pairs ? "P1 - Cyclonic Break Pairs" : "P1 - Cyclonic Break Spread", (me, m) =>
				{
					if (pairs)
					{
						StackMark(me, m, ">>> PAIRS <<<");
					}
					else
					{
						SpreadMarks(me, m, 6.1f);
					}
				});
			}

			steps.Add(step.Draw(Marker(StratTone.Boss, Center, images ? "Image" : "Boss")));
		}

		return new StratScene("P1 Cyclonic Break", steps).Case("With the cones", pairs ? "Fire: pairs" : "Lightning: spread");
	}

	private static string PowderWords(PartyPosition p) => IsTank(p) ? "Explosion out here" : "Your start spot";

	private static StratScene PowderScene(Random random)
	{
		// The mark goes off on both tanks while everyone is at their start of Utopian Sky, which is the script's own spot.
		var marked = random.Flip() ? MT : OT;
		var step = new StratStep("Powder Mark explodes", UtopianStart);
		step.Guide("Explosion", PowderWords).Hold(p => p == marked ? "Powder Mark" : null);
		step.Script(Scripts + "P1_Utopian_Sky", (me, m) => m.Add(Ring(Attention, step.Spots[me], 0.5f).Led() with { Fill = 0.25f, Thick = 5f }));
		step.Layout("P1 - Tankbuster Explosion", (_, m) => m.Add(Ring(0xFF0000, marked, 10f) with { Fill = 0.3f }));
		step.Script(Scripts + "P1_Powder_Mark_Trail", static (me, m) =>
		{
			foreach (var p in (ReadOnlySpan<PartyPosition>)[MT, OT])
			{
				m.Add(Ring(0xFF0000, p, 10f) with { Fill = p == me ? 0f : Filled });
			}
		});
		step.Give(marked, PowderMark, 5);
		step.AddOn(StratTone.Danger, MT, 10f);
		step.AddOn(StratTone.Danger, OT, 10f);
		step.Draw(Marker(StratTone.Boss, Center, "Boss"));
		return new StratScene("P1 Powder Mark Trail", [step]).Case("Mark", marked == MT ? "On MT" : "On OT");
	}
}
