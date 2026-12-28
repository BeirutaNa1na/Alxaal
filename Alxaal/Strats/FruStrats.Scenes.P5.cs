// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P5.
internal static partial class FruStrats
{
	/// <summary>
	/// The healers after their tower: they run through to the part the second cleave leaves, clear of the MT's bait.
	/// </summary>
	/// <param name="first">The way to the first tower.</param>
	private static Vector2 ParadiseSpot(float first, bool lightFirst) => At(first + 180f, lightFirst ? 7.2f : 2.2f);

	private const string ParadiseWords = "Run through to here";

	/// <summary>
	/// Paradise Regained: healers in the first tower, light party 1's DPS in the one on the left behind it and light party 2's right. The
	/// tank with the cleave turns it away from the towers, the other one takes the bait: far out for light, close to her for dark.
	/// </summary>
	/// <param name="first">The way to the first tower.</param>
	/// <param name="second">From the first tower's hit on.</param>
	private static Vector2 ParadisePlace(PartyPosition p, float first, bool light, bool second)
	{
		var side = light ? -1f : 1f;
		return p switch
		{
			H1 or H2 => second ? ParadiseSpot(first, light) : At(first, 7f),
			MT => second ? At(first + 180f, light ? 2f : 14f) : At(first + (side * 120f), 8f),
			// The first bait well inside the part that the cleave leaves.
			OT => second ? At(first + (side * 60f), 8f) : light ? At(first - 45f, 14f) : At(first + 20f, 1.5f),
			_ => Turn(new Vector2(IsGroup1(p) ? 95.5f : 104.5f, second ? 95f : 108.5f), first - 180f),
		};
	}

	private static string ParadiseText(PartyPosition p, bool light, bool second) => p switch
	{
		H1 or H2 => second ? ParadiseWords : "Take the first tower",
		MT => second ? light ? "Bait: close to her" : "Bait: far out" : "Cleave this way",
		OT => second ? "Cleave this way" : light ? "Bait: far out" : "Bait: close to her",
		_ => second ? "Take your tower" : "Next to the first tower",
	};

	private static StratScene ParadiseScene(Random random)
	{
		// Seen with the first tower in the south; the other two come up left and right of it.
		var first = 60f + (random.Next(3) * 120f);
		var light = random.Next(2) == 0;
		var steps = new List<StratStep>();
		for (var i = 0; i < 2; i++)
		{
			var step = new StratStep(i == 0 ? "First tower" : "Second and third tower");
			step.Shapes.Add(Marker(StratTone.Boss, Center, "Pandora"));
			for (var t = i == 0 ? 0 : 1; t < (i == 0 ? 1 : 3); t++)
			{
				step.Shapes.Add(Circle(StratTone.Tower, At(first + (t * 120f), 7f), 3f));
			}

			foreach (var p in Everyone)
			{
				step.Spots[p] = ParadisePlace(p, first, light, i == 1);
			}

			// The cleave leaves a third of the arena, clockwise of the tank it's on for light and counterclockwise for dark.
			var on = i == 0 ? MT : OT;
			var isLight = light == (i == 0);
			step.Draw(Fan(StratTone.Danger, Center, Bearing(Center, step.Spots[on]) + (isLight ? -60f : 60f), 240f, 19f));
			// The bait hits whoever is furthest, or closest: the OT first, then the MT.
			var bait = i == 0 ? OT : MT;
			step.AddOn(StratTone.Danger, bait, 4f);
			steps.Add(step);
			var opening = i == 0;
			step.Guide(opening ? "First tower" : "Safe part", p => ParadiseText(p, light, !opening));
			step.Script(Scripts + "P5_Paradise_Regained", (me, m) =>
			{
				if (!IsSupport(me))
				{
					m.Add(Ring(Attention, step.Spots[me], 0.5f).Led() with { Thick = 5f });
					return;
				}

				// Its spots for tanks and healers come without a line.
				StratMark Here(Vector2 at, float radius) => Ring(Bait, at, radius, "<< Go Here >>") with { Fill = Filled, Thick = 6f, Size = 3f };
				m.Add(Ring(0xFF0000, bait, 5f) with { Fill = Filled, Thick = 6f });
				if (IsTank(me))
				{
					m.Add(Here(step.Spots[me], 0.5f));
					if (opening)
					{
						m.Add(Ring(0xFF0000, steps[1].Spots[me], 0.5f, "<< Next >>") with { Fill = Filled, Thick = 6f, Size = 3f });
					}
				}
				else if (opening)
				{
					m.Add(Here(step.Spots[me], 3f));
				}
			});
		}

		return new StratScene("P5 Paradise Regained", steps).Case("Wings", light ? "Light, then dark" : "Dark, then light");
	}

	/// <summary>
	/// Fulgent Blade: the first pair of lines goes off at Start and 45 degrees further on, and the next pairs go on that way. The safe part is
	/// 7 yalms off the middle, and everyone dodges around it, a step at each hit.
	/// </summary>
	/// <param name="Turn">45 clockwise, -45 counterclockwise.</param>
	private readonly record struct Blades(Vector2 Pocket, float Start, float Turn)
	{
		/// <param name="step">0 before the first hits, 1 to 5 after each further one.</param>
		public Vector2 Spot(int step)
		{
			var (x, z) = step switch
			{
				0 or 5 => (-0.5f, -1.2f),
				1 or 4 => (0.5f, 1.2f),
				2 => (-1.2f, 0.5f),
				_ => (1.2f, -0.5f),
			};
			return Pocket + (StratMap.Turn(Center + new Vector2(Turn > 0f ? -x : x, z), Start - 180f) - Center);
		}
	}

	/// <summary>The safe part from where blades stand, any two or more: each is 10 yalms from it, straight out from the middle of the arena.</summary>
	private static Vector2? BladePocket(List<Vector2> blades)
	{
		for (var way = 0f; way < 360f; way += 90f)
		{
			var pocket = At(way, 7f);
			if (blades.Count > 1 && blades.TrueForAll(b => MathF.Abs(Vector2.Distance(b, Center) - 10f - Vector2.Dot(pocket - Center, Vector2.Normalize(b - Center))) < 0.5f))
			{
				return pocket;
			}
		}

		return null;
	}

	/// <summary>The same with the way they go, from the first pair.</summary>
	private static Blades? ReadBlades(Vector2 one, Vector2 two)
	{
		static bool Straight(Vector2 blade) => MathF.Abs(MathF.IEEERemainder(Bearing(Center, blade), 90f)) < 10f;
		if (Straight(one) == Straight(two) || BladePocket([one, two]) is not { } pocket)
		{
			return null;
		}

		var (start, next) = Straight(one) ? (Bearing(Center, one), Bearing(Center, two)) : (Bearing(Center, two), Bearing(Center, one));
		return new(pocket, MathF.Round(start / 90f) * 90f, MathF.IEEERemainder(next - start, 360f) > 0f ? 45f : -45f);
	}

	/// <summary>Akh Morn's two stacks in front of Pandora: light party 1 on the left when you look at her.</summary>
	/// <param name="front">The way she faces, clockwise from north.</param>
	private static Vector2 PandoraSpot(PartyPosition p, float front) => At(front + (IsGroup1(p) ? 37f : -37f), 7.2f);

	private static string PandoraWords(PartyPosition p) => IsGroup1(p) ? "Stack in front, left" : "Stack in front, right";

	private static StratScene FulgentScene(Random random)
	{
		// Six blades on a ring of 10 yalms, 7 off the middle, and three pairs of them 4 seconds apart. Each sends a line both ways,
		// 5 yalms every 2 seconds (from five kills).
		var start = random.Next(4) * 90f;
		var turn = random.Flip() ? 45f : -45f;
		var off = random.Next(4) * 90f;
		var ring = At(off, 7f);
		float Side(int line) => start + (turn * line);
		Vector2 Out(int line) => At(Side(line), 1f) - Center;
		Vector2 Blade(int line)
		{
			// Each stands straight out from the middle of the arena.
			var away = 10f + Vector2.Dot(ring - Center, Out(line));
			return Center + (Out(line) * away);
		}

		// The script's six spots, from the corner between the last blade of the first pair and the first of the second one, turned so
		// that the latter is north.
		var corner = ring + Rotated(new Vector2(turn > 0f ? -4.142f : 4.142f, -10f));
		Vector2 Rotated(Vector2 v) => Turn(Center + v, Side(2)) - Center;
		Vector2[] dodges = turn > 0f
			? [new(5.7f, 10.8f), new(0.8f, 11.3f), new(0.8f, 11.3f), new(2.3f, 6.2f), new(2.3f, 6.2f), new(6.4f, 9.6f)]
			: [new(-5.5f, 12.9f), new(-0.4f, 12.3f), new(-0.4f, 12.3f), new(-2.4f, 6.1f), new(-2.4f, 6.1f), new(-5.6f, 10.7f)];

		// Which part of a line's way is hit at the end of a step, counted from 0; both ways.
		static int Part(int line, int time) => time - (line / 2 * 2);
		void Draw(StratStep step, int time, StratWhen when = StratWhen.Always)
		{
			for (var line = 0; line < 6; line++)
			{
				var part = Part(line, time);
				if (part is < 0 or > 7)
				{
					continue;
				}

				var along = (At(Side(line) + 90f, 26f) - Center);
				foreach (var way in (float[])[1f, -1f])
				{
					var middle = Blade(line) + (Out(line) * way * ((part * 5f) + 2.5f));
					if (MathF.Abs(Vector2.Dot(middle - Center, Out(line))) < 22.5f)
					{
						step.Draw(Line(line % 2 == 0 ? StratTone.Danger : StratTone.Lightning, middle - along, middle + along, 2.5f) with { When = when });
					}
				}

				// The game shows the first 5 yalms itself, the layouts have the other seven parts.
				if (part > 0)
				{
					var (from, way) = (Blade(line), Out(line));
					step.Layout($"Fulgent Blade {part}", (_, m) =>
					{
						m.Add(Strip(0xFF0000, from - (way * part * 5f), from - (way * ((part * 5f) + 5f)), 40f) with { When = when });
						m.Add(Strip(0xFF0000, from + (way * part * 5f), from + (way * ((part * 5f) + 5f)), 40f) with { When = when });
					});
				}
			}
		}

		const string Dodge = Scripts + "P5_Fulgent_Blade_Dodge";
		StratMark Reference() => Ring(0xFF0000, corner, 0.35f, "Ref") with { Fill = Filled };
		var steps = new List<StratStep>();
		for (var time = 1; time <= 6; time++)
		{
			var at = corner + Rotated(dodges[time - 1]);
			var step = new StratStep($"Lines, spot {time}", p => at + (At((int)p * 45f, 0.7f) - Center));
			for (var line = 0; line < 6; line++)
			{
				step.Draw(Marker(StratTone.Object, Blade(line), string.Empty));
			}

			if (time == 1)
			{
				Draw(step, 0, StratWhen.Before);
			}

			Draw(step, time, time == 1 ? StratWhen.After : StratWhen.Always);
			var number = time;
			steps.Add(step.Script(Dodge, (_, m) =>
			{
				m.Add(Reference());
				m.Add(Ring(0x00FF02, at, 0.35f, $"{number}").Led() with { Thick = 8f });
			}));
		}

		// Then two stacks in front of Pandora, one for each light party. She faces her tank: here where the last lines are past.
		bool Hit(Vector2 at)
		{
			for (var line = 0; line < 6; line++)
			{
				var far = MathF.Abs(Vector2.Dot(at - Blade(line), Out(line)));
				var part = Part(line, 8) * 5f;
				if (part < 40f && far > part - 2f && far < part + 7f)
				{
					return true;
				}
			}

			return false;
		}

		var front = 0f;
		for (var i = 0; i < 24; i++)
		{
			front = Bearing(Center, corner + Rotated(dodges[5])) + (i % 2 == 0 ? i * 7.5f : -(i + 1) * 7.5f);
			if (!Hit(PandoraSpot(MT, front)) && !Hit(PandoraSpot(OT, front)))
			{
				break;
			}
		}

		var morn = new StratStep("Akh Morn", p => PandoraSpot(p, front)).Guide("Akh Morn", PandoraWords);
		morn.Draw(Marker(StratTone.Boss, Center, "Pandora"), Arrow(StratTone.Boss, Center, At(front, 5f)), Circle(StratTone.Stack, PandoraSpot(MT, front), 4f), Circle(StratTone.Stack, PandoraSpot(OT, front), 4f));
		Draw(morn, 7, StratWhen.Before);
		Draw(morn, 8, StratWhen.After);
		morn.Script(Dodge, (_, m) => m.Add(Reference()));
		steps.Add(morn);
		return new StratScene("P5 Fulgent Blade", steps)
			.Case("First lines", $"{Compass[(int)(start / 45f)]} and {Compass[(((int)(start / 45f) + (turn > 0f ? 1 : -1)) + 8) % 8]}")
			.Case("Lines go", turn > 0f ? "Clockwise" : "Counterclockwise")
			.Case("Blades are more to the", Compass[(int)(off / 45f)]);
	}

	// Who takes the hit in front, one after another.
	private static readonly PartyPosition[][] StrikeOrder = [[MT, M1, R1, H1], [OT, M2, R2, H2]];

	/// <summary>
	/// Behind Pandora, who faces north: light party 1 starts left of her back, 2 right. The one whose turn it is stands in front and
	/// changes sides after the hit. Each hit comes a second time: everyone steps out of the two lines, towards the back.
	/// </summary>
	/// <param name="round">0 to 3.</param>
	private static Vector2 StrikesSpot(PartyPosition p, int round, bool again)
	{
		var party = IsGroup1(p) ? 0 : 1;
		var place = Array.IndexOf(StrikeOrder[party], p);
		var left = party == 0 != (round > place);
		return again ? new(place == round ? 100f : left ? 96.5f : 103.5f, place == round ? 108f : 109.7f) : At(left ? 223f : 137f, place == round ? 6f : 9.7f);
	}

	private static string StrikesWords(PartyPosition p, int round, bool again)
	{
		var place = Array.IndexOf(StrikeOrder[IsGroup1(p) ? 0 : 1], p);
		return again ? place == round ? "Change sides" : "Out of the line" : place == round ? "Your hit: in front" : "Stack behind";
	}

	private static StratScene StrikesScene(Random _)
	{
		var steps = new List<StratStep>();
		for (var i = 0; i < 8; i++)
		{
			var (round, again) = (i / 2, i % 2 == 1);
			var step = new StratStep(again ? "Out of the lines" : $"Polarizing Strikes {round + 1} of 4", p => StrikesSpot(p, round, again));
			step.Guide($"{(again ? "Out" : "Hit")} {round + 1}", p => StrikesWords(p, round, again));
			step.Draw(Marker(StratTone.Boss, Center, "Pandora"), Arrow(StratTone.Boss, Center, new(100f, 95f)));
			steps.Add(step.Draw(Line(again ? StratTone.Danger : StratTone.Stack, Center, At(225f, 22f), 3f), Line(again ? StratTone.Danger : StratTone.Stack, Center, At(135f, 22f), 3f)));
		}

		return new StratScene("P5 Polarizing Strikes", steps);
	}
}
