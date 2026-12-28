// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P2 and the crystals after it.
internal static partial class FruStrats
{
	/// <summary>How far a light party runs around the arena from its knockback spot, clockwise in degrees.</summary>
	/// <param name="shiva">Where her reflection stands, clockwise from north.</param>
	private static float HolyTurn(bool na, float start, float shiva)
	{
		// EU always turns clockwise unless she is right there, NA away from her. On your own line you run on until the gaze, nearly to its other end.
		var ahead = (int)MathF.Round(((shiva - start + 720f) % 360f) / 45f) % 8;
		return ahead switch
		{
			0 or 4 => 125f,
			1 => na ? -90f : -95f,
			2 => na ? -90f : 95f,
			3 => na ? -90f : 125f,
			7 => na ? 90f : 125f,
			_ => na ? 90f : 95f,
		};
	}

	/// <summary>Where to be once this many of Sinbound Holy's four puddles are down.</summary>
	private static Vector2 HolySpot(float start, float turn, int down) => At(start + MathF.CopySign(down > 3 ? MathF.Abs(turn) : MathF.Min(22f * down, MathF.Abs(turn)), turn), 17.5f);

	private static string HolyWords(float turn) => turn > 0f ? "Run clockwise" : "Run counterclockwise";

	/// <summary>
	/// Where to be for a cleave of Shiva's reflection, on ice that takes you 32 yalms at once: behind her, or anywhere else. The spot
	/// you're on when it is safe, else the best one a slide away. Null: none.
	/// </summary>
	/// <param name="puddles">Holy's puddles that are still there: the way can't go through one.</param>
	/// <param name="next">What is still there for the other cleave after this one, which must be in reach from there. Null: no matter.</param>
	/// <param name="leave">Even when it's safe where you are.</param>
	private static Vector2? SlideSpot(Vector2 from, float shiva, bool behind, List<Vector2>? puddles = null, List<Vector2>? next = null, bool leave = false)
	{
		const float Puddle = 6.4f;
		var image = At(shiva, 10f);
		float Off(Vector2 at) => MathF.Abs(MathF.IEEERemainder(Bearing(image, at) - shiva, 360f));
		if (!leave && (behind ? Off(from) < 38f && Vector2.Distance(from, Center) > 11f : Off(from) > 55f))
		{
			return from;
		}

		// Already next to one: any way further out of it is fine.
		float Close(Vector2 p) => MathF.Min(Puddle, Vector2.Distance(p, from) - 0.01f);

		Vector2? best = null;
		var most = 0f;
		for (var way = 0f; way < 360f; way += 1.5f)
		{
			var to = from + ((At(way, 1f) - Center) * 32f);
			if (Vector2.Distance(to, Center) > 19f || (behind ? Off(to) > 43f : Off(to) < 50f)
				|| puddles?.Exists(p => ToLine(p, from, to) < Close(p)) == true || (next != null && SlideSpot(to, shiva, !behind, next) == null))
			{
				continue;
			}

			// The further from the cleave, the wall and the puddles, the better.
			var room = MathF.Min(20f - Vector2.Distance(to, Center), (behind ? 45f - Off(to) : Off(to) - 45f) * 0.0175f * Vector2.Distance(to, image));
			foreach (var p in puddles ?? [])
			{
				room = MathF.Min(room, MathF.Max(0.05f, ToLine(p, from, to) - Puddle + 0.4f));
			}

			if (room > most)
			{
				(best, most) = (to, room);
			}
		}

		return best;
	}

	/// <summary>How far a point is from the way between two others.</summary>
	private static float ToLine(Vector2 point, Vector2 from, Vector2 to)
	{
		var line = to - from;
		var along = line.LengthSquared() < 0.01f ? 0f : Math.Clamp(Vector2.Dot(point - from, line) / line.LengthSquared(), 0f, 1f);
		return Vector2.Distance(point, from + (line * along));
	}

	/// <summary>Your way out at the first icicles: on their line if you're marked, else between them. All clockwise from north.</summary>
	/// <param name="axis">The line the first two icicles are on.</param>
	private static float DustWay(PartyPosition p, bool marked, float axis) => (Eighth(axis) % 90f < 1f) == marked ? Spots(p).Intercardinal * 45f : Spots(p).Cardinal * 45f;

	private static float DustKick(bool circle, bool marked) => circle ? marked ? 19.5f : 16.5f : marked ? 3.5f : 2f;

	private static float DustDrop(bool circle, bool marked) => circle ? marked ? 19.5f : 0.5f : marked ? 8.5f : 2f;

	/// <summary>Which end of the first icicles' line your light party is thrown to: the first one has the one in the north to southwest half.</summary>
	private static float DustSide(PartyPosition p, float axis) => IsGroup1(p) == axis is 0f ? axis : axis + 180f;

	/// <summary>That way, turned as far as needed to land clear of the needles from where the stones fell.</summary>
	private static float ClearOfNeedles(float side, List<Vector2> stars)
	{
		float Room(float way)
		{
			var room = 3f;
			var at = At(way, 17.5f);
			foreach (var star in stars)
			{
				var off = at - star;
				room = MathF.Min(room, off.Length() - 5f);
				for (var line = 0f; line < 180f; line += 45f)
				{
					var along = At(line, 1f) - Center;
					room = MathF.Min(room, MathF.Abs((off.X * along.Y) - (off.Y * along.X)) - 2.5f);
				}
			}

			return room;
		}

		var (best, most) = (side, Room(side));
		for (var turn = 1f; turn <= 26f; turn++)
		{
			foreach (var way in (ReadOnlySpan<float>)[side + turn, side - turn])
			{
				if (Room(way) > most + 0.05f)
				{
					(best, most) = (way, Room(way));
				}
			}
		}

		return best;
	}

	private static string SlideWords(Vector2 from, Vector2 to) => Vector2.Distance(from, to) < 3f ? "Stay" : "Slide over here";

	private static StratScene DiamondScene(bool na, Random random)
	{
		var circle = random.Next(2) == 0;
		var axis = random.Next(4);
		var onCardinals = axis % 2 == 0;
		var supportsMarked = random.Next(2) == 0;

		float Direction(PartyPosition p) => DustWay(p, IsSupport(p) == supportsMarked, axis * 45f);

		StratStep Step(string title, Func<PartyPosition, bool, Vector2> spot)
		{
			var step = new StratStep(title);
			foreach (var p in Everyone)
			{
				var marked = IsSupport(p) == supportsMarked;
				step.Spots[p] = spot(p, marked);
				step.Has[p] = marked ? "Puddle" : "Bait a cone";
			}

			step.Shapes.Add(Marker(StratTone.Boss, Center, "Shiva"));
			return step;
		}

		var kick = Step(circle ? "Axe Kick" : "Scythe Kick", (p, marked) => At(Direction(p), DustKick(circle, marked)));
		kick.Shapes.Add(circle ? Circle(StratTone.Danger, Center, 16f) : new StratShape(StratShapeKind.Donut, StratTone.Danger, Center, 20f) { Inner = 4f });

		var drop = Step("Drop the puddles", (p, marked) => At(Direction(p), DustDrop(circle, marked)));
		drop.Shapes.Add(Circle(StratTone.Danger, At(axis * 45f, 16f), 10f));
		drop.Shapes.Add(Circle(StratTone.Danger, At((axis * 45f) + 180f, 16f), 10f));
		foreach (var p in Everyone)
		{
			if (IsSupport(p) == supportsMarked)
			{
				drop.AddOn(StratTone.Spread, p, 5f);
			}
		}

		// Light party 1 has the end of the first icicles' axis in the north to southwest half.
		var knock = Step("Knockback", (p, _) => At(DustSide(p, axis * 45f), 5f));
		knock.Has.Clear();
		knock.Draw(Arrow(StratTone.Ice, At(axis * 45f, 5f), At(axis * 45f, 17f)), Arrow(StratTone.Ice, At((axis * 45f) + 180f, 5f), At((axis * 45f) + 180f, 17f)));
		const string Dust = Scripts + "P2_Diamond_Dust";
		static StratMark Predict(Vector2 at, float radius) => Ring(0xFF0000, at, radius).Led() with { Fill = Filled, Thick = 6f, Next = true };
		kick.Script(Dust, (me, m) =>
		{
			m.Add(Goal(kick.Spots[me], circle ? 1f : 0.5f));
			if (!circle && IsSupport(me) == supportsMarked)
			{
				m.Add(Predict(At(Direction(me), 8.5f), 0.5f));
			}
		});
		drop.Script(Dust, (me, m) =>
		{
			m.Add(Goal(drop.Spots[me], circle ? 1f : 0.5f));
			m.Add(Predict(knock.Spots[me], 1f));
		});
		knock.Script(Dust, (me, m) => m.Add(Goal(knock.Spots[me], 1f)));

		// Shiva's reflection lands on one of eight spots, 10 yalms from the middle.
		var shiva = random.Next(8) * 45f;
		float Start(PartyPosition p) => DustSide(p, axis * 45f);
		float Turn(PartyPosition p) => HolyTurn(na, Start(p), shiva);
		var image = At(shiva, 10f);
		var run = new StratStep("Sinbound Holy", p => HolySpot(Start(p), Turn(p), 2));
		run.Guide("Run", p => HolyWords(Turn(p)), 14f).Draw(Marker(StratTone.Boss, image, "Shiva"));
		if (!na)
		{
			run.Script(Dust, (me, m) => m.Add(Around(0xFFFD00, me, Vector2.Zero, At(Start(me) + (MathF.CopySign(110f, Turn(me))), 5f) - Center) with { HeadTo = true, Thick = 8f }));
		}

		foreach (var healer in (ReadOnlySpan<PartyPosition>)[H1, H2])
		{
			run.AddOn(StratTone.Stack, healer, 6f);
			run.Draw(Circle(StratTone.Danger, HolySpot(Start(healer), Turn(healer), 0), 6f), Circle(StratTone.Danger, HolySpot(Start(healer), Turn(healer), 1), 6f));
		}

		// The gaze is from Shiva herself, at the wall in any direction.
		var eye = At(random.Next(8) * 45f, 20f);
		var gaze = new StratStep("Shining Armor", p => HolySpot(Start(p), Turn(p), 4));
		gaze.Gaze(eye, true);
		gaze.Guide("Gaze", "Look away").Draw(Marker(StratTone.Boss, eye, "Shiva"), Marker(StratTone.Object, image, "Reflection"));

		var stillness = random.Flip();
		StratStep Slide(StratStep before, bool front, bool second)
		{
			var step = new StratStep(second ? "Then the other side" : stillness ? "Twin Stillness: front first" : "Twin Silence: back first",
				p => SlideSpot(before.Spots[p], shiva, front) ?? before.Spots[p]);
			step.Guide(second ? "Slide again" : "Slide", p => SlideWords(before.Spots[p], step.Spots[p]));
			step.Draw(Fan(StratTone.Danger, image, front ? shiva + 180f : shiva, front ? 270f : 90f, 30f), Marker(StratTone.Boss, image, "Reflection"));
			foreach (var p in Everyone)
			{
				step.Give(p, 911);
			}

			return step;
		}

		var slide = Slide(gaze, stillness, false);
		return new StratScene("P2 Diamond Dust", [kick, drop, knock, run, gaze, slide, Slide(slide, !stillness, true)])
			.Case("You", p => IsSupport(p) == supportsMarked ? "Marked: puddle" : "Not marked: cone")
			.Case("Kick", circle ? "Axe" : "Scythe")
			.Case("First icicles", onCardinals ? "Cardinals" : "Intercardinals")
			.Case("Ice", stillness ? "Stillness: front first" : "Silence: back first");
	}

	// Where everyone stands around a mirror, or Shiva, for the four cones from it: degrees clockwise from the way out of the arena
	// (for Shiva: away from the blue mirror), as in 8 EU and 8 NA kills. MT, OT, H1, H2, M1, M2, R1, R2. At the red ones it goes by
	// which way round the two are, as in 11 EU and 19 NA kills: the healers' and ranged players' clockwise of the other one, or not.
	private static readonly float[] FirstMirrorEU = [-20f, 35f, 142f, -140f, -90f, 100f, 105f, -105f];
	private static readonly float[] FirstMirrorNA = [-33f, 38f, -103f, 107f, -93f, 90f, -138f, 138f];
	private static readonly float[] RedClockwiseEU = [104f, -104f, 140f, -179f, 180f, -141f, 104f, -106f];
	private static readonly float[] RedOtherEU = [-104f, 103f, -178f, -141f, 180f, 142f, 104f, -104f];
	private static readonly float[] RedClockwiseNA = [-102f, 104f, -105f, 104f, -141f, -177f, 172f, 137f];
	private static readonly float[] RedOtherNA = [-103f, 102f, -103f, 106f, 180f, 142f, -139f, 179f];

	private static bool AtShiva(PartyPosition p) => IsTank(p) || IsMelee(p);

	/// <summary>Your place in the donut's hole at the first two. Way: the way out of the arena from there.</summary>
	private static Vector2 MirrorSpot(bool na, PartyPosition p, Vector2 at, float way) =>
		at + (At(way + (na ? FirstMirrorNA : FirstMirrorEU)[(int)p], 2.4f) - Center);

	/// <summary>The same at your own red mirror.</summary>
	/// <param name="clockwise">Whether the healers' and ranged players' mirror is clockwise of the other one.</param>
	private static Vector2 RedMirrorSpot(bool na, PartyPosition p, float mirror, bool clockwise)
	{
		var turn = (na ? clockwise ? RedClockwiseNA : RedOtherNA : clockwise ? RedClockwiseEU : RedOtherEU)[(int)p];
		return At(mirror, 20f) + (At(mirror + turn, 2.4f) - Center);
	}

	/// <summary>Your group's red mirror out of the two: the closer one, or clockwise when both are as far. All clockwise from north.</summary>
	private static float RedMirror(PartyPosition p, float blue, float one, float two)
	{
		var from = AtShiva(p) ? blue + 180f : blue;
		float Far(float mirror) => MathF.Abs(MathF.IEEERemainder(mirror - from, 360f));
		return MathF.Abs(Far(one) - Far(two)) > 20f ? Far(one) < Far(two) ? one : two
			: MathF.IEEERemainder(one - from, 360f) > 0f ? one : two;
	}

	// Yalms from the middle towards your own red mirror, and clockwise. Pairs are at one spot.
	private static readonly float[] AfterPairsEU = [11.5f, 4.8f, 10.6f, -7.1f, 9.5f, 4.6f, 16.1f, -4.5f, 11.5f, 4.8f, 10.6f, -7.1f, 9.5f, 4.6f, 16.1f, -4.5f];
	private static readonly float[] AfterPairsNA = [11.4f, -4.6f, 11.4f, 6f, 12.9f, -5.6f, 14f, 2.6f, 11.4f, -4.6f, 11.4f, 6f, 12.9f, -5.6f, 14f, 2.6f];
	private static readonly float[] AfterSpreadEU = [16.8f, 4.3f, 16.2f, -5.8f, 7.5f, 2.1f, 11.7f, -5f, 7.8f, 3.5f, 7f, -5.8f, 1.5f, 9f, 19.2f, -3.2f];
	private static readonly float[] AfterSpreadNA = [16.7f, -4.6f, 17.2f, 4.1f, 13.2f, -7.9f, 4.2f, 2.8f, 6.6f, -3.5f, 8f, 4f, 2.9f, 13.7f, 18.2f, 1.5f];

	/// <summary>Banish III right after the red mirrors, with each group still at its own.</summary>
	/// <param name="clockwise">Whether the healers' and ranged players' mirror is clockwise of the other one.</param>
	private static Vector2 AfterMirrorSpot(bool na, PartyPosition p, bool pairs, float mirror, bool clockwise)
	{
		// With the mirrors the other way round it is mirrored, to stay off the others: all of it in EU, in NA only the spread of the healers
		// and ranged players. Those trade places where that keeps them on the side they stood on.
		var turned = !clockwise && (!na || (!pairs && !AtShiva(p)));
		var place = !turned ? p : p switch { H1 => H2, H2 => H1, R1 when !na => R2, R2 when !na => R1, _ => p };
		var spot = Of(place, pairs ? na ? AfterPairsNA : AfterPairsEU : na ? AfterSpreadNA : AfterSpreadEU);
		var way = At(mirror, 1f) - Center;
		return Center + (way * spot.X) + (new Vector2(-way.Y, way.X) * (turned ? -spot.Y : spot.Y));
	}

	// Where AsuMech's party goes for it: yalms from the middle out between the two red mirrors, and from there towards the tanks' and melee's.
	private static readonly float[] PracticePairsEU = [9.1f, 6.3f, 4.8f, 13.7f, 1.9f, -6.6f, 14.8f, -2.8f, 4.8f, 13.7f, 9.1f, 6.3f, 1.9f, -6.6f, 14.8f, -2.8f];
	private static readonly float[] PracticeSpreadEU = [12.7f, 9.1f, 7.7f, 15.8f, 0.8f, -11f, 4f, -2.7f, 6.3f, 5.1f, 2f, 11.6f, 7.2f, -17.8f, 16.1f, -4.6f];

	private static Vector2 PracticeAfterMirror(bool na, PartyPosition p, bool pairs, float one, float other)
	{
		// One: the tanks' and melee's mirror, other: the healers' and ranged players'.
		var (melee, ranged) = (At(one, 1f) - Center, At(other, 1f) - Center);
		var (outward, along) = (Vector2.Normalize(melee + ranged), Vector2.Normalize(melee - ranged));
		Vector2 spot;
		if (na)
		{
			// In NA each group stays on its side of its mirror; the tanks and ranged players go out further.
			var clockwise = MathF.IEEERemainder(AtShiva(p) ? other - one : one - other, 360f) > 0f;
			spot = (pairs, IsGroup1(p) != clockwise, IsTank(p) || !IsSupport(p) && !IsMelee(p)) switch
			{
				(true, true, _) => new(13f, 5.5f),
				(true, false, _) => new(6.5f, 12f),
				(false, true, true) => new(15.5f, 9.4f),
				(false, true, false) => new(9f, 3.9f),
				(false, false, true) => new(9.5f, 15.7f),
				_ => new(3f, 9.8f),
			};
			spot.Y *= AtShiva(p) ? 1f : -1f;
		}
		else
		{
			spot = Of(p, pairs ? PracticePairsEU : PracticeSpreadEU);
		}

		return Center + (outward * spot.X) + (along * spot.Y);
	}

	private static StratScene MirrorScene(bool na, Random random)
	{
		// The two red mirrors are always a quarter apart, and never where the blue one is.
		var blue = random.Next(8) * 45f;
		var one = blue + random.Shuffled(45f, 90f, 135f, 180f, 225f, 315f)[0];
		var two = one + 90f;
		var shiva = At(blue + 180f, 8f);
		float Red(PartyPosition p) => RedMirror(p, blue, one, two);
		StratStep Mirrors(string title, Func<PartyPosition, Vector2> spot, bool red)
		{
			var step = new StratStep(title, spot).Draw(Marker(StratTone.Boss, shiva, "Shiva"), Marker(StratTone.Ice, At(blue, 20f), "Blue"),
				Marker(StratTone.Fire, At(one, 20f), "Red"), Marker(StratTone.Fire, At(two, 20f), "Red"));
			foreach (var p in Everyone)
			{
				// A donut around each of the two they stand at, and a cone from it at everyone.
				var from = red ? At(Red(p), 20f) : AtShiva(p) ? shiva : At(blue, 20f);
				if (p is MT or H1)
				{
					step.Draw(Donut(StratTone.Danger, from, 4f, 10f));
				}

				step.Draw(Cone(StratTone.Cone, from, step.Spots[p], 30f, 12f));
			}

			return step.Script(Scripts + "P2_Mirror_Mirror", (me, m) =>
				m.Add(Band(0xFF0000, red ? At(Red(me), 20f) : At(AtShiva(me) ? blue + 180f : blue, 20f), 4f, 14f).Led() with { Fill = 0.4f, Thick = 6f }));
		}

		var kick = Mirrors("Scythe Kick", p => AtShiva(p) ? MirrorSpot(na, p, shiva, blue + 180f) : MirrorSpot(na, p, At(blue, 20f), blue), false);
		var clockwise = MathF.IEEERemainder(Red(H1) - Red(MT), 360f) > 0f;
		var second = Mirrors("Red mirrors", p => RedMirrorSpot(na, p, Red(p), clockwise), true);
		kick.Guide("First", MirrorWords);
		second.Guide("Second", "At the red mirror");

		var pairs = random.Flip();
		var banish = BanishStep(pairs, p => AfterMirrorSpot(na, p, pairs, Red(p), clockwise));
		banish.Guide("Banish", BanishWords(pairs));
		return new StratScene("P2 Mirror, Mirror", [kick, second, banish])
			.Case("Blue mirror", Compass[(int)(blue / 45f)])
			.Case("Your red mirror", p => Compass[(int)(Red(p) / 45f) % 8])
			.Case("Banish III", pairs ? "Pairs" : "Spread");
	}

	private static string MirrorWords(PartyPosition p) => p == MT ? "Pull her here" : AtShiva(p) ? "At Shiva" : "At the blue mirror";

	private static string BanishWords(bool pairs) => pairs ? "Pair up" : "Spread";

	private static StratStep BanishStep(bool pairs, Func<PartyPosition, Vector2> spot)
	{
		var step = new StratStep($"Banish III: {(pairs ? "pairs" : "spread")}", spot);
		foreach (var p in Everyone)
		{
			if (!pairs || IsSupport(p))
			{
				step.AddOn(pairs ? StratTone.Stack : StratTone.Spread, p, 5f);
			}
		}

		return step;
	}

	/// <summary>Banish III around Shiva: the clock spots, and for pairs the supports turn to the DPS of their waymark.</summary>
	private static Vector2 BanishSpot(PartyPosition p, bool pairs) => At(Clock(p) - (pairs && IsSupport(p) ? 45f : 0f), 9.5f);

	private static StratScene RampantScene(bool na, Random random)
	{
		var puddles = random.Shuffled(Everyone)[..2];
		var tethered = Tethered(puddles[0], puddles[1]);
		bool[] isFirst = [DropsFirst(na, puddles[0], puddles[1]), DropsFirst(na, puddles[1], puddles[0])];

		var steps = new List<StratStep>();
		foreach (var end in (bool[])[false, true])
		{
			var step = new StratStep(end ? "Puddles down" : "Towers and puddles");
			var spots = RampantTowers;
			foreach (var at in spots)
			{
				step.Shapes.Add(Circle(StratTone.Tower, at, 4f));
			}

			for (var i = 0; i < 6; i++)
			{
				step.Spots[tethered[i]] = spots[i];
				step.Has[tethered[i]] = "Tether";
				step.Draw(Line(StratTone.Tether, spots[i], spots[(i + 1) % 6]));
			}

			for (var i = 0; i < 2; i++)
			{
				var path = PuddlePath(na, isFirst[i]);
				step.Spots[puddles[i]] = path[end ? ^1 : 0];
				step.Has[puddles[i]] = "Puddles";
				for (var k = 1; end && k < path.Length; k++)
				{
					step.Shapes.Add(Circle(StratTone.Spread, path[k - 1], 5f));
				}
			}

			if (end)
			{
				// Splatoon's circle stays where the way began.
				step.Guide("Puddles", p => puddles.Contains(p) ? "Last puddle here" : null).Aside(Scripts + "P2_Light_Rampant", p => puddles.Contains(p));
			}

			step.Script(Scripts + "P2_Light_Rampant", (me, m) =>
			{
				var tower = tethered.IndexOf(me);
				if (tower >= 0)
				{
					m.Add(Ring(GreenRed, spots[tower], 3f).Led() with { Fill = Filled, Thick = 6f });
					return;
				}

				PuddleMarks(m, na, isFirst[Array.IndexOf(puddles, me)]);
			});
			steps.Add(step);
		}

		// Where a player ended up decides north or south for the stacks; then the orbs, three at a time.
		var ends = steps[1].Spots;
		bool North(PartyPosition p) => ends[p].Y < 100f;
		var northFirst = random.Flip();
		for (var i = 0; i < 2; i++)
		{
			var second = i == 1;
			var step = new StratStep(second ? "The other orbs" : "Stacks and the first orbs", p => OrbSpot(North(p), northFirst, second ? 2 : 1));
			step.Guide(second ? "Orbs" : "Stacks", OrbWords(second ? 2 : 0));
			for (var k = 0; k < 3; k++)
			{
				step.Draw(Circle(StratTone.Danger, At((northFirst != second ? 0f : 60f) + (k * 120f), 16f), 11f));
			}

			if (!second)
			{
				step.Draw(Circle(StratTone.Stack, OrbSpot(true, northFirst, 1), 5f), Circle(StratTone.Stack, OrbSpot(false, northFirst, 1), 5f));
			}

			steps.Add(step);
		}

		// Whoever can still take light goes into the middle tower.
		var low = random.Shuffled(Everyone)[..4];
		var tower = new StratStep("Middle tower", p => LightTowerSpot(p, low.Contains(p)));
		tower.Guide("Tower", p => LightTowerWords(low.Contains(p)));
		tower.Hold(p => low.Contains(p) ? "Lightsteeped: 2 or fewer" : "Lightsteeped: 3 or more").Draw(Circle(StratTone.Tower, Center, 4f));
		foreach (var p in Everyone)
		{
			tower.Give(p, Lightsteeped);
		}

		steps.Add(tower);
		var pairs = random.Flip();
		var banish = BanishStep(pairs, p => BanishSpot(p, pairs)).Draw(Marker(StratTone.Boss, Center, "Shiva"));
		steps.Add(banish.Guide("Banish", BanishWords(pairs)));
		var house = new StratStep("House of Light", HouseSpot).Guide("House", "Your clock spot");
		house.Draw(Marker(StratTone.Boss, Center, "Shiva"));
		foreach (var p in Everyone)
		{
			house.Draw(Fan(StratTone.Cone, Center, Clock(p), 30f, 20f));
		}

		steps.Add(house);
		steps.Insert(0, new StratStep("Before the tethers", RampantStart).Guide("Start", "Your start spot").Draw(Marker(StratTone.Boss, Center, "Shiva")));
		return new StratScene("P2 Light Rampant", steps)
			.Case("You", p => puddles.Contains(p) ? "Puddles" : "Tether and tower")
			.Case("Lightsteeped", p => low.Contains(p) ? "2 or fewer" : "3 or more")
			.Case("Banish III", pairs ? "Pairs" : "Spread");
	}

	private const uint Lightsteeped = 2257;

	/// <summary>The ring everyone waits on until the tethers and puddles are given out: the same in 5 EU and 9 NA kills.</summary>
	private static Vector2 RampantStart(PartyPosition p) => At(22.5f + (45f * p switch
	{
		MT => 0,
		OT => 1,
		M2 => 2,
		M1 => 3,
		R2 => 4,
		R1 => 5,
		H1 => 6,
		_ => 7,
	}), 8f);

	/// <summary>The towers in the order the chain goes: northeast, south, northwest, southeast, north, southwest.</summary>
	private static readonly Vector2[] RampantTowers = [new(114f, 92f), new(100f, 116f), new(86f, 92f), new(114f, 108f), new(100f, 84f), new(86f, 108f)];

	/// <summary>The six with a chain, in the order of the towers they take: the same in 16 kills.</summary>
	private static List<PartyPosition> Tethered(PartyPosition puddle, PartyPosition other)
	{
		var tethered = new List<PartyPosition> { H1, H2, MT, OT, M2, M1, R2, R1 };
		tethered.RemoveAll(p => p == puddle || p == other);
		if (tethered.FindAll(IsSupport).Count == 2)
		{
			tethered.Insert(0, tethered[5]);
			tethered.RemoveAt(6);
		}

		return tethered;
	}

	/// <summary>
	/// Whether you drop the puddles from the north (EU) or the west (NA), and not the other one with them. EU: supports north, and of two
	/// supports or DPS the first in line. NA: whoever stood further west.
	/// </summary>
	private static bool DropsFirst(bool na, PartyPosition you, PartyPosition other)
	{
		PartyPosition[] order = na ? [R1, H1, R2, H2, M1, MT, M2, OT] : [H1, H2, MT, OT, R1, R2, M1, M2];
		return Array.IndexOf(order, you) < Array.IndexOf(order, other);
	}

	/// <summary>Where to be for each of the five puddles: north and south at first in EU, west and east in NA.</summary>
	private static Vector2[] PuddlePath(bool na, bool first) => (na, first) switch
	{
		(false, true) => [new(100.6f, 91.2f), new(106f, 95.5f), new(108f, 101.5f), new(109f, 108f), new(105f, 117f)],
		(false, false) => [new(100f, 108.3f), new(94f, 105f), new(92f, 99f), new(92.5f, 92f), new(95.5f, 85.5f)],
		(true, true) => [new(80.9f, 99.9f), new(88f, 100f), new(94f, 99.5f), new(94f, 92f), new(93f, 85.5f)],
		_ => [new(119.3f, 100f), new(112.5f, 100f), new(106f, 100.5f), new(107f, 107f), new(110f, 113f)],
	};

	/// <summary>
	/// The stacks at the wall and then the orbs, which go off in threes: a bit clockwise of your end, and further once the stack has
	/// hit when an orb is right there. Then to the nearest gap between the second three that no puddle still covers.
	/// </summary>
	/// <param name="northFirst">Whether one of the first three orbs is in the north.</param>
	/// <param name="step">0: the stack, 1: the first three orbs, 2: the other three.</param>
	private static Vector2 OrbSpot(bool north, bool northFirst, int step)
	{
		var atYours = north == northFirst;
		var (turn, far) = (step, atYours) switch
		{
			(0, true) => (27f, 18f),
			(1, true) => (41f, 18f),
			(2, true) => (10f, 10.5f),
			(2, false) => (48f, 14f),
			_ => (19f, 18f),
		};
		return At((north ? 0f : 180f) + turn, far);
	}

	private static string OrbWords(int step) => step switch
	{
		0 => "Stack",
		1 => "Clear of the first orbs",
		_ => "Clear of the next orbs",
	};

	private static Vector2 LightTowerSpot(PartyPosition p, bool soaks) => At(Clock(p), soaks ? 2f : 8.5f);

	private static string LightTowerWords(bool soaks) => soaks ? "Into the tower" : "Out of the tower";

	private static Vector2 HouseSpot(PartyPosition p) => At(Clock(p), 7f);

	// The script's four ways: north and south in EU, west and east in NA.
	private static void PuddleMarks(List<StratMark> m, bool na, bool first)
	{
		float[] way = (na, first) switch
		{
			(false, true) => [100.63f, 91.18f, 104.35f, 91.03f, 107.92f, 94.45f, 107.9f, 94.38f, 108.71f, 99.65f, 108.72f, 99.71f, 106.07f, 104.79f, 106f, 104.83f, 99.18f, 117.68f],
			(false, false) => [100.06f, 108.1f, 96.07f, 107.04f, 92.52f, 102.39f, 92.52f, 102.31f, 93.41f, 94.93f, 93.48f, 95.04f, 97.42f, 89.76f, 97.42f, 89.76f, 100.1f, 81.48f],
			(true, true) => [80.91f, 99.9f, 84.01f, 100.01f, 93.69f, 99.75f, 93.69f, 99.75f, 95.48f, 83.61f],
			_ => [119.3f, 99.95f, 115.84f, 99.94f, 105.76f, 99.99f, 105.8f, 100.04f, 104.58f, 116.24f],
		};
		m.Add(Ring(0x10FF00, new Vector2(way[0], way[1]), 5f).Led() with { Thick = 4f });
		for (var i = 2; i < way.Length; i += 4)
		{
			m.Add(Strip(0xFF0000, new(way[i], way[i + 1]), new(way[i + 2], way[i + 3])) with { Thick = 4f, HeadTo = true });
		}
	}

	private static readonly Vector2 SlapSpot = new(100f, 95f);

	private static StratScene SlapScene(Random _)
	{
		StratStep Hit(bool second)
		{
			// Both on the same tank, with an invulnerability; the others have nowhere to be.
			var step = new StratStep(second ? "Quadruple Slap, second hit" : "Quadruple Slap",
				p => p == MT ? SlapSpot : Of(p, 0, 0, 103, 98, 94.5f, 100, 100, 104.7f, 95.5f, 103.5f, 103.5f, 103, 95.8f, 96.3f, 104.8f, 96.4f));
			step.Guide(second ? "Slap again" : "Slap", static p => p == MT ? "Tankbuster" : null).Rest(static p => p != MT);
			step.Hold(static p => p == MT ? "Tankbuster" : null).Draw(Marker(StratTone.Boss, Center, "Shiva"));
			step.Tether(Center, MT, StratTone.Danger);
			return step;
		}

		return new StratScene("P2 Quadruple Slap", [Hit(false), Hit(true)]);
	}

	private static StratScene RayScene(Random random)
	{
		// One line for everyone, in any direction: in the fight Alxaal goes by where the others stand.
		var target = Everyone[random.Next(8)];
		var step = new StratStep("Hallowed Ray", p => new(100f, p == target ? 110f : 105f + ((int)p * 0.5f)));
		step.Guide("Ray", "Stack in one line").Hold(p => p == target ? "Marked" : null);
		step.Draw(Marker(StratTone.Boss, Center, "Shiva"), Line(StratTone.Stack, Center, new(100f, 121f), 3f));
		return new StratScene("P2 Hallowed Ray", [step]).Case("Marked", p => p == target ? "You" : "Someone else");
	}

	/// <summary>Your crystal, clockwise from north: tanks and melee have the light ones, the others the dark ones.</summary>
	private static float Crystal(PartyPosition p) => p switch { M2 => 180f, H2 => 135f, M1 => 270f, H1 => 225f, _ => Clock(p) };

	private static Vector2 ZeroSpot(PartyPosition p) => At(Crystal(p), 3.5f);

	/// <summary>
	/// At the light crystals, puddles make you change between their two sides. The dark ones' cones are baited outwards from right
	/// behind them.
	/// </summary>
	private static Vector2 CrystalSpot(bool na, PartyPosition p, bool second) => AtShiva(p) ? At(Crystal(p) + (second == (p == OT && !na) ? 13.8f : -13.8f), 17f) : At(Crystal(p), 10.6f);

	private static string CrystalWords(PartyPosition p, bool second) => !AtShiva(p) ? "Behind the dark crystal" : second ? "To its other side" : "Your crystal";

	private static StratScene ZeroScene(bool na, Random _)
	{
		var push = new StratStep("Knockback", ZeroSpot).Guide("Knockback", "Knockback from here").Throw(static p => At(Crystal(p), 13.5f));
		foreach (var p in Everyone)
		{
			push.Draw(Arrow(StratTone.Ice, ZeroSpot(p), At(Crystal(p), 13.5f)));
		}

		StratStep Kill(bool second)
		{
			var step = new StratStep(second ? "Crystals: the next puddle" : "Crystals", p => CrystalSpot(na, p, second)).Guide(second ? "Other side" : "Crystals", p => CrystalWords(p, second));
			foreach (var p in Everyone)
			{
				step.Draw(Marker(AtShiva(p) ? StratTone.Safe : StratTone.Boss, At(Crystal(p), AtShiva(p) ? 15f : 8f), AtShiva(p) ? "Light" : "Dark"));
				if (!AtShiva(p))
				{
					step.Draw(Fan(StratTone.Cone, At(Crystal(p), 8f), Crystal(p), 20f, 12f));
				}
				else if (second)
				{
					step.Draw(Circle(StratTone.Danger, CrystalSpot(na, p, false), 4f));
				}
			}

			return step;
		}

		return new StratScene("P2 Crystals", [push, Kill(false), Kill(true)]);
	}
}
