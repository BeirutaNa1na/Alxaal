// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P4. Three Grand Crosses hand out debuffs that are either true or a lie; NA and EU play it alike.
internal static partial class DmuStrats
{
	private const uint EyeStatus = 5543;
	private const uint ForkedStatus = 5544;
	private const uint WaterStatus = 5545;
	private const uint BombStatus = 5546;
	private const uint EntropyP4 = 5547;
	private const uint FluidP4 = 5548;
	private const uint FieldStatus = 454;

	private enum FirstDebuff : byte
	{
		Water,
		Lightning,
		Eye,
		LongBomb,
	}

	/// <summary>One pull's debuffs. Each role gets one of each FirstDebuff, then the other half of the set.</summary>
	private sealed class CrossSet
	{
		public CrossSet(Random random)
		{
			foreach (var group in (ReadOnlySpan<PartyPosition[]>)[[MT, OT, H1, H2], [M1, M2, R1, R2]])
			{
				var g = random.Shuffled(group);
				for (var i = 0; i < 4; i++)
				{
					First[g[i]] = (FirstDebuff)i;
				}

				// Whoever had water or lightning gets an eye with a long bomb or a short bomb, the other two water and lightning.
				SecondEye.Add(g[random.Next(2)]);
				SecondWater.Add(g[2 + random.Next(2)]);
			}

			FirstIsShort = random.Flip();
			Lies = [random.Flip(), random.Flip(), random.Flip()];
			EntropyLie = random.Flip();
			FluidLie = random.Flip();
			foreach (var p in Everyone)
			{
				_white[(int)p] = random.Flip();
			}
		}

		private readonly bool[] _white = new bool[8];

		public Dictionary<PartyPosition, FirstDebuff> First { get; } = [];

		public HashSet<PartyPosition> SecondEye { get; } = [];

		public HashSet<PartyPosition> SecondWater { get; } = [];

		/// <summary>Whether the first water and lightning run out first, or the second ones.</summary>
		public bool FirstIsShort { get; }

		/// <summary>Whether each Grand Cross is a lie.</summary>
		public bool[] Lies { get; }

		public bool EntropyLie { get; }

		public bool FluidLie { get; }

		public bool HasElementFirst(PartyPosition p) => First[p] is FirstDebuff.Water or FirstDebuff.Lightning;

		public bool HasWater(PartyPosition p) => HasElementFirst(p) ? First[p] == FirstDebuff.Water : SecondWater.Contains(p);

		public bool ShortBomb(PartyPosition p) => First[p] == FirstDebuff.Eye || (HasElementFirst(p) && !SecondEye.Contains(p));

		public bool Eye(PartyPosition p, bool second) => second ? SecondEye.Contains(p) : First[p] == FirstDebuff.Eye;

		/// <summary>White Wound, or Black Wound.</summary>
		public bool White(PartyPosition p) => _white[(int)p];

		/// <summary>Whether a player's water or lightning runs out in this set (0 the short ones).</summary>
		public bool ElementIn(PartyPosition p, bool second) => HasElementFirst(p) == (FirstIsShort != second);

		/// <summary>Which Grand Cross gave the bomb, for its truth.</summary>
		public bool BombLie(PartyPosition p) => Lies[HasElementFirst(p) ? 1 : 0];

		public bool ElementLie(PartyPosition p) => Lies[HasElementFirst(p) ? 0 : 1];

		/// <summary>True water stacks and true lightning spreads; a lie turns both around.</summary>
		public bool Stacks(PartyPosition p) => HasWater(p) != ElementLie(p);

		public void Give(StratStep step, int crosses, bool bombs = true)
		{
			foreach (var p in Everyone)
			{
				var early = HasElementFirst(p);
				if (early || crosses > 1)
				{
					step.Give(p, HasWater(p) ? WaterStatus : ForkedStatus);
				}

				if (bombs && (!early || crosses > 1))
				{
					step.Give(p, BombStatus);
				}

				if (Eye(p, false) || (crosses > 1 && Eye(p, true)))
				{
					step.Give(p, EyeStatus);
				}
			}
		}

		public string Round(PartyPosition p, bool second)
		{
			var length = FirstIsShort != second ? "short" : "long";
			return HasElementFirst(p) != second ? $"{(HasWater(p) ? "Water" : "Lightning")}, {length}"
				: ShortBomb(p) ? second ? "Short bomb" : "Eye and short bomb"
				: second ? "Eye and long bomb" : "Long bomb";
		}

		public StratScene Cases(StratScene scene) => scene
			.Case("First cross", p => Round(p, false))
			.Case("Second cross", p => Round(p, true))
			.Case("First cross is", Truth(Lies[0]))
			.Case("Second cross is", Truth(Lies[1]));
	}

	#region What P4_Debuff_Reminder draws

	private const string Reminder = Scripts + "P4_Debuff_Reminder";
	private const string FireAndWater = "Dmad P4 - Entropy/fluid in/out";

	private static readonly Vector2 ReminderMiddle = new(99.61f, 99.88f);

	/// <summary>What it writes in the chat as the debuffs of a Grand Cross arrive.</summary>
	private static void CrossChat(CrossSet set, bool second, PartyPosition me, List<StratMark> m)
	{
		var lie = set.Lies[second ? 1 : 0];
		var element = set.HasElementFirst(me) != second;
		if (element && !set.Stacks(me))
		{
			m.Add(Chat(set.ElementIn(me, true) ? "LONG SPREAD on YOU" : "SHORT SPREAD on YOU", 0xFF7B1A));
		}

		if (set.Eye(me, second))
		{
			m.Add(Chat($"{(second ? "LONG" : "SHORT")} GAZE on YOU {(lie ? "(Look At)" : "(Look Away)")}", lie ? 0xE5004Fu : 0xDC0000u));
		}

		if (!element)
		{
			m.Add(lie ? Chat("Inverted acceleration bomb on YOU (MOVE)", 0xFFFF66) : Chat("Acceleration bomb on YOU (DON'T MOVE)", 0xE1C500));
		}
	}

	/// <summary>Your stack or spread, and your bomb.</summary>
	private static void ElementMarks(CrossSet set, bool second, string left, PartyPosition me, List<StratMark> m)
	{
		static StratMark Goal(Vector2 at, string text, uint ink) =>
			Band(Attention, at, 3f, 3.5f, text).Led() with { Fill = 0.5f, Thick = 4f, Ink = ink, Dim = 0.62f };

		m.Add(set.ElementIn(me, second) && !set.Stacks(me)
			? Goal(new(IsSupport(me) ? 89f : 111f, 100f), $"Spread in {left}", 0xF5FF00)
			: Goal(new(100f, IsSupport(me) ? 89f : 111f), $"Stack in {left}", 0x00FF1B));
		if (set.ShortBomb(me) == second)
		{
			return;
		}

		var move = set.BombLie(me);
		m.Add(Words(me, $"{(move ? "Move" : "Don't move")} in {left}", 0xFF00DE));
		foreach (var way in (ReadOnlySpan<Vector2>)[new(-1f, -1f), new(1f, 1f), new(1f, -1f), new(-1f, 1f)])
		{
			m.Add(Around(move ? 0x00FF21u : 0xFF0000u, me, way * 0.5f, way * 2f) with { Thick = 4f, HeadAt = !move, HeadTo = move, Flash = true });
		}
	}

	/// <summary>The players with an eye that runs out next, and where you look.</summary>
	private static void EyeMarks(CrossSet set, bool second, string left, StratStep step, PartyPosition me, List<StratMark> m)
	{
		var lie = set.Lies[second ? 1 : 0];
		foreach (var p in Everyone)
		{
			if (set.Eye(p, second))
			{
				m.Add((lie ? Ring(0x29FF00, p, 0f, $"Look at in {left}") with { Ink = 0x10FF00 } : Ring(0xFF0000, p, 0f, $"Look AWAY in {left}") with { Ink = 0xFF0000 })
					with { Tether = p != me, Thick = 3f, Dim = 0.6f });
			}
		}

		var at = step.Spots[me];
		m.Add(Wedge(0xFFF700, me, step.Looks.GetValueOrDefault(me, Bearing(at, Center)), 90f, 15f, 0.12f) with { Thick = 3f });
		if (set.Eye(me, second))
		{
			m.Add(Band(Attention, ReminderMiddle, 4f, 4.5f) with { Fill = 0.5f, Thick = 6f, Tether = Vector2.Distance(at, ReminderMiddle) > 4f });
		}
	}

	#endregion

	/// <summary>Around Kefka, while there is nothing to dodge.</summary>
	private static Vector2 KefkaWait(PartyPosition p) => p == MT ? new(100f, 95f) : Of(p, 0, 0, 102, 103, 98, 104, 102, 105, 99, 102, 101, 102, 97, 102, 103, 104);

	private static StratScene CrossScene(Random random)
	{
		var set = new CrossSet(random);
		var steps = new List<StratStep>();
		for (var i = 0; i < 3; i++)
		{
			var second = i == 1;
			steps.Add(MagicStep(random, $"Ice and lightning {i + 1}"));
			var step = new StratStep($"Grand Cross {i + 1}: {(set.Lies[i] ? "a lie" : "true")}", KefkaWait);
			steps.Add(step.Draw(Kefka()).Rest());
			if (i == 2)
			{
				Wounds(step, set);
				continue;
			}

			set.Give(step, i + 1);
			step.Hold(p => set.Round(p, second)).Script(Reminder, (me, m) => CrossChat(set, second, me, m));

			var lie = second ? set.FluidLie : set.EntropyLie;
			var chaos = new StratStep($"{(second ? "Tsunami" : "Inferno")}: {(lie ? "a lie" : "true")}", KefkaWait);
			chaos.Draw(Kefka()).Rest().Script(Reminder, (_, m) => m.Add(second
				? lie ? Chat("- Water is AOE (fake)", 0xB38CFF) : Chat("- Water is Donut (real)", 0x5990FF)
				: lie ? Chat("- Fire is Donut (fake)", 0xE9C29C) : Chat("- Fire is AOE (real)", 0xFFA666)));
			foreach (var p in Everyone)
			{
				chaos.Give(p, second ? FluidP4 : EntropyP4);
			}

			steps.Add(chaos);
		}

		return set.Cases(new StratScene("P4 Grand Cross", steps));
	}

	private static void Wounds(StratStep step, CrossSet set)
	{
		var lie = set.Lies[2];
		foreach (var p in Everyone)
		{
			step.Give(p, set.White(p) ? lie ? 4887u : 5541u : lie ? 4888u : 5542u);
			step.Give(p, set.HasWater(p) ? FieldStatus : lie ? 5464u : 1382u);
			step.Has[p] = $"{(set.White(p) ? "White" : "Black")} Wound, {(set.HasWater(p) ? "Allagan Field" : "Beyond Death")}";
		}
	}

	/// <summary>In your half, 4 yalms from the middle line. White: the way to the white half.</summary>
	private static Vector2 FloodSpot(PartyPosition p, float white, bool toWhite) => Facing(Center, white, ((int)p - 3.5f) * 1.2f, toWhite ? 4f : -4f);

	private static StratScene AntilightScene(Random random)
	{
		var set = new CrossSet(random);
		var white = random.Next(8) * 45f;
		bool ToWhite(PartyPosition p) => set.White(p) != set.HasWater(p);

		var step = new StratStep("Flood of Naught", p => FloodSpot(p, white, ToWhite(p))).Guide("Flood", p => ToWhite(p) ? "White half" : "Black half");
		Wounds(step, set);
		var edge = At(white + 90f, 20f) - Center;
		step.Draw(Half(StratTone.White, Center, white), Half(StratTone.Black, Center, white + 180f));

		// The half that kills you, in red.
		step.Script(Reminder, (me, m) =>
		{
			var bad = At(ToWhite(me) ? white + 180f : white, 10.5f);
			m.Add(Strip(0xFF0000, bad - edge, bad + edge, 10.5f, 0.6f));
		});
		return new StratScene("P4 Flood of Naught", [step])
			.Case("Your wound", p => set.White(p) ? "White" : "Black")
			.Case("With it", p => set.HasWater(p) ? "Allagan Field" : "Beyond Death")
			.Case("White half", Compass8[(int)(white / 45f)]);
	}

	// Water and lightning, bombs, magic, eyes and Chaos's circle or ring: once with the short debuffs, once with the long. The
	// seconds left are what the fight leaves between them.
	private static Vector2 GroupSpot(PartyPosition p) => new(100f, IsSupport(p) ? 91f : 109f);

	/// <summary>Alone with a spread, on the side.</summary>
	private static Vector2 SpreadSpot(PartyPosition p) => new(IsSupport(p) ? 89f : 111f, 100f);

	/// <summary>Out of Chaos's circle, or inside of the ring.</summary>
	private static Vector2 ChaosSpot(PartyPosition p, bool circle) => circle ? GroupSpot(p) : At((int)p * 45f, 1f);

	/// <summary>Clear of Chaos's circle in the middle, or well inside of the ring.</summary>
	private static bool ChaosMisses(Vector2 at, bool circle) => Vector2.Distance(at, Center) is var off && (circle ? off > 7.5f : off < 5f);

	/// <summary>In a row through the middle for the eyes, supports in the north: whoever has one close to it, the others behind.</summary>
	/// <param name="lane">The way the row goes, from either end.</param>
	private static Vector2 EyeSpot(PartyPosition p, bool eye, float lane) =>
		At(MathF.IEEERemainder(lane, 180f) + (IsSupport(p) ? 0f : 180f), eye ? 3f : 7f);

	private static StratScene CrossResolveScene(bool second, Random random)
	{
		var set = new CrossSet(random);
		bool Spreads(PartyPosition p) => set.ElementIn(p, second) && !set.Stacks(p);
		bool Bomb(PartyPosition p) => set.ShortBomb(p) != second;

		var hit = new StratStep($"Water, lightning and {(second ? "long" : "short")} bombs", p => Spreads(p) ? SpreadSpot(p) : GroupSpot(p));
		hit.Guide("Elements", p => Spreads(p) ? "Spread: alone" : "Stack").Draw(Kefka()).Script(Reminder, (me, m) => ElementMarks(set, second, "5.0", me, m));
		foreach (var p in Everyone)
		{
			var element = set.ElementIn(p, second);
			var has = element ? $"{(set.HasWater(p) ? "Water" : "Lightning")} ({(set.ElementLie(p) ? "lie" : "true")})" : string.Empty;
			var bomb = Bomb(p) ? $"Bomb ({(set.BombLie(p) ? "lie" : "true")})" : string.Empty;
			hit.Has[p] = has.Length > 0 && bomb.Length > 0 ? $"{has}, {bomb.ToLowerInvariant()}" : has.Length + bomb.Length > 0 ? has + bomb : "Nothing running out";
			if (element)
			{
				hit.Give(p, set.HasWater(p) ? WaterStatus : ForkedStatus, 5);
				hit.AddOn(set.Stacks(p) ? StratTone.Stack : StratTone.Spread, p, 8f);
			}

			if (Bomb(p))
			{
				hit.Give(p, BombStatus, 5);
			}
		}

		// Kefka lets go of what he charged: lightning first, ice the second time.
		var magic = Magic.Pick(random, ice: second, lightning: !second);
		var lie = random.Flip();
		var dodge = new StratStep(second ? "Ice" : "Lightning", p => magic.Dodge(second ? hit.Spots[p] : EyeSpot(p, set.Eye(p, false), magic.Along))).Guide(second ? "Elements" : "Magic", "Safe spot");
		dodge.Hold(_ => second ? lie ? "Ice is a lie" : "Ice is true" : lie ? "Lightning is a lie" : "Lightning is true").Draw(Kefka(lie));
		magic.Draw(dodge);
		magic.Mark(dodge);
		dodge.Aside(Reminder).Script(Reminder, (me, m) => EyeMarks(set, second, second ? "7.8" : "3.0", dodge, me, m));

		var away = !set.Lies[second ? 1 : 0];
		var eyes = Array.FindAll(Everyone, p => set.Eye(p, second));
		var gaze = new StratStep("Eyes", p => second ? EyeSpot(p, eyes.Contains(p), 0f) : dodge.Spots[p])
			.Guide("Eyes", p => $"{(eyes.Contains(p) ? "Eye on you" : "Behind the eye")}: {(away ? "look away" : "look at the other")}").Aside(Reminder);
		gaze.Gaze(gaze.Spots[eyes[0]], away, eyes[0]);
		gaze.Gaze(gaze.Spots[eyes[1]], away, eyes[1]);
		gaze.Hold(p => eyes.Contains(p) ? $"Eye ({(away ? "true" : "lie")})" : null);
		foreach (var p in Everyone)
		{
			if (eyes.Contains(p))
			{
				gaze.Give(p, EyeStatus, 1);
				dodge.Give(p, EyeStatus, second ? 8 : 3);
			}
			else
			{
				gaze.Looks[p] = (Bearing(gaze.Spots[p], Center) + (away ? 180f : 0f)) % 360f;
			}
		}

		gaze.Script(Reminder, (me, m) => EyeMarks(set, second, "1.0", gaze, me, m));

		// True Entropy is a circle and true Dynamic Fluid a ring; a lie turns them around.
		var chaosLie = second ? set.FluidLie : set.EntropyLie;
		var circle = second == chaosLie;
		var name = second ? "Dynamic Fluid" : "Entropy";
		var bait = new StratStep($"{name}: bait", static p => At((int)p * 45f, 1f)).Guide("Bait", circle ? "Middle, then out" : "Middle, then stay in");
		bait.Hold(_ => $"{name} ({(chaosLie ? "lie" : "true")})").Draw(Kefka()).Script(Reminder, (_, m) =>
			m.Add(Band(Attention, ReminderMiddle, 3f, 3.5f, circle ? "Drop AOE in 5.0" : "Drop donut in 5.0").Led() with { Fill = 0.5f, Thick = 6f, Ink = 0xFF9400 }));
		foreach (var p in Everyone)
		{
			bait.Give(p, second ? FluidP4 : EntropyP4, 5);
		}

		// The second one comes down together with everything Kefka still holds.
		var release = Magic.Pick(random);
		var (iceLie, lightningLie) = (random.Flip(), random.Flip());
		var after = new StratStep(second ? $"Mana Release with a {(circle ? "circle" : "ring")}" : $"{name}: a {(circle ? "circle" : "ring")}",
			p => second ? release.Dodge(Center, at => ChaosMisses(at, circle)) : ChaosSpot(p, circle));
		after.Guide("Chaos", second ? "Safe spot" : circle ? "Out of the circle" : "Stay in the middle");
		if (second)
		{
			after.Hold(_ => $"Ice {(iceLie ? "is a lie" : "is true")}, lightning {(lightningLie ? "is a lie" : "is true")}");
			release.Draw(after);
			release.Mark(after);
			_ = after.Script(Reminder, (_, m) => m.Add(Chat((iceLie, lightningLie) switch
			{
				(true, true) => "> STAND: IN BOTH",
				(false, true) => "> STAND: IN LIGHTNING",
				(true, false) => "> STAND: IN CONE",
				_ => "> STAND: OUT BOTH",
			}, 0xFA89B6)));
		}

		after.Draw(Kefka(), circle ? Circle(StratTone.Danger, Center, 6f) : Donut(StratTone.Danger, Center, 6f, 40f));
		after.Layout(FireAndWater, (_, m) => m.Add((circle ? Ring(0xFF0000, Center, 6f) : Band(0xFF0000, Center, 6f, 36f)) with { Fill = 0.15f }));
		if (!second)
		{
			// The long water, lightning and bombs are already close.
			after.Aside(Reminder).Script(Reminder, (me, m) => ElementMarks(set, true, "7.0", me, m));
		}

		var scene = new StratScene(second ? "P4 Second debuffs" : "P4 First debuffs", [hit, dodge, gaze, bait, after])
			.Case("Your debuff", p => (set.ElementIn(p, second), Bomb(p)) switch
			{
				(true, true) => $"{(set.HasWater(p) ? "Water" : "Lightning")} and bomb",
				(true, false) => set.HasWater(p) ? "Water" : "Lightning",
				(false, true) => "Bomb",
				_ => "None",
			})
			.Case("Water / lightning is", p => set.ElementIn(p, second) ? Truth(set.ElementLie(p)) : "Not on you")
			.Case("Bomb is", p => Bomb(p) ? Truth(set.BombLie(p)) : "Not on you")
			.Case("Eye", p => eyes.Contains(p) ? "On you" : "Not on you")
			.Case("Eyes are", Truth(!away))
			.Case(name, circle ? "Circle" : "Ring");
		return scene;
	}
}
