// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Marks for P3: Titan, and P4: the limit breaks.
internal static partial class UwuStrats
{
	private const uint Upheaval = 11111;
	private const uint RockThrow = 11115;

	private static List<StratLive> LiveTitan()
	{
		const string Phase = "P3";
		const string Up = "P3 Upheaval";
		const string Gaols = "P3 Granite Gaols";
		const string Slides = "P3 Landslide";
		const string Weights = "P3 Weight of the Land";

		// As if he had jumped east.
		static Vector2 Spot(float wall, float x, float z) => Turn(Off(x, z), wall - 90f);

		static float? Jump(StratWorld w) => w.Keep<float>("wall", static w => w.Object(Titan) is { } titan && Vector2.Distance(titan.At, Center) is > 12f and < 16f && (w.Clock > 24f || w.Phase != Phase)
			? Quarter(Bearing(Center, titan.At)) : null);

		static float? SecondJump(StratWorld w) => w.Keep<float>("second wall", static w => w.Object(Titan) is { } titan && Vector2.Distance(titan.At, Center) is > 12f and < 16f && w.Clock is > 78f and < 95f
			? Quarter(Bearing(Center, titan.At)) : null);

		static StratCue? Away(StratWorld w, float? wall, float far)
		{
			// He turns to the wall before he is gone.
			var to = wall;
			if (to == null && w.Object(Titan) is { Hidden: false } titan && Vector2.Distance(titan.At, Center) < 11.5f)
			{
				foreach (var way in (float[])[0f, 90f, 180f, 270f])
				{
					if (MathF.Abs(Apart(Bearing(titan.At, At(way, 14f)), titan.Bearing)) < 3f && w.Recall<(float Way, float Since)?>("he looks")?.Way != way)
						w.Remember("he looks", (way, w.Clock));
				}
			}

			// Not while he only turns past it; still known while he is in the air.
			if (to == null && w.Recall<(float Way, float Since)?>("he looks") is { } look && w.Clock - look.Since is > 0.12f and < 8f)
				to = look.Way;

			return to is { } at ? new(Near(At(at + 180f, far), w.Position), "Across from where Titan jumps") : null;
		}

		// The side of the gap between the bombs, seen as if he had jumped east: 1 south, -1 north.
		static float? Gap(StratWorld w) => w.Keep<float>("gap", static w =>
		{
			if (Jump(w) is not { } wall)
				return null;

			foreach (var side in (float[])[1f, -1f])
			{
				if (w.Objects.Exists(o => o.Id == Boulder && Vector2.Distance(o.At, Spot(wall, -12f, 5f * side)) < 1.6f))
					return -side;
			}

			return null;
		});

		static StratCue? Aim(StratWorld w)
		{
			if (Jump(w) is not { } wall)
				return null;

			var titan = Spot(wall, 14f, 0f);
			if (Gap(w) is not { } gap)
				return new(Tight(Spot(wall, 10.2f, 0f), w.Position), "Into Titan: you get thrown across");

			var land = Spot(wall, -13.2f, 4f * gap);
			var stand = titan + (Vector2.Normalize(land - titan) * 3.8f);
			return new(Tight(stand, w.Position), "In line with the gap between the bombs") { Throw = PushFrom(titan, 24f) };
		}

		// Who gets a gaol: by their markers, or else by position. Null: not known yet.
		static List<StratPlayer>? Jailed(StratWorld w)
		{
			var ones = w.ThrownAt(RockThrow, 36f);
			foreach (var one in w.ThrownAt(11116, 36f))
			{
				if (!ones.Contains(one))
					ones.Add(one);
			}

			if (ones.Count < 3)
				return null;

			var signed = ones.TrueForAll(static p => p.Sign is >= 0 and < 3);
			ones.Sort((a, b) => signed ? a.Sign.CompareTo(b.Sign) : w.PositionOf(a).CompareTo(w.PositionOf(b)));
			return ones;
		}

		static StratCue? Gaol(StratWorld w)
		{
			if (Jump(w) is not { } wall || Gap(w) is not { } gap || Jailed(w) is not { } jailed)
				return null;

			var number = jailed.FindIndex(static p => p.You);
			if (number >= 0)
			{
				if (w.Clock < 42.05f)
				{
					return new(number switch
					{
						0 => Spot(wall, 5.5f, 3.6f * gap),
						1 => Spot(wall, 0f, 3.9f * gap),
						_ => Spot(wall, -6.7f, 3.9f * gap),
					}, $"Gaol {number + 1}: beside Titan's line");
				}

				return new(number switch
				{
					0 => Spot(wall, 6.7f, 0.5f * gap),
					1 => Spot(wall, 0f, 1f * gap),
					_ => Spot(wall, -7f, 1.2f * gap),
				}, $"Gaol {number + 1}: into the line") { Flows = w.Clock > 42.8f };
			}

			if (w.Position == MT)
			{
				return w.Clock < 40.4f ? new(Spot(wall, -11f, 0f), "Titan aims at you: down the middle")
					: w.Clock < 42.7f ? new(Spot(wall, -11f, -5f * gap), "Out of Titan's lines")
					: w.Clock < 45.2f ? new(Spot(wall, -11f, 0f), "Down the middle again")
					: w.Clock < 49f ? new(Spot(wall, -8f, -6f * gap), "Out of Titan's lines") : null;
			}

			return w.Clock < 40.6f ? new(Tight(Spot(wall, -9f, 0f), w.Position), "All through the middle")
				: w.Clock < 42.8f ? new(Tight(Spot(wall, -0.8f, -6.1f), w.Position), "Out of Titan's lines, Titan's right side")
				: w.Clock < 50f ? new(Tight(Spot(wall, 9.2f, -10f), w.Position), "On up that side") : null;
		}

		// Between two of his lines where the second hit misses too.
		static StratCue? Slide(StratWorld w)
		{
			var hits = Hits(w);
			return hits.Exists(static h => h.Half > 0f) && Dodge(w, "slide", hits, Others(w), Floor(w), 0.7f) is { } at
				? new(at, w.Cast(AwakeLandslideCast) != null ? "Where both hits miss" : w.Cast(11119) != null ? "Between two lines" : "The second hit goes through the gaps") : null;
		}

		static float Floor(StratWorld w) => w.Clock > 82f ? 10.8f : w.Clock > 27.5f ? 14.2f : 18f;

		// Each set lands where people stand as the one before goes off.
		static StratCue? Weigh(StratWorld w)
		{
			var hits = Hits(w);
			if (!hits.Exists(static h => h.Radius is 6f or 5f))
				return null;

			// Everyone to the same side and back again, so that the next set lands in one place.
			var together = w.Clock > 24f ? Others(w) : w.Clock < 19.4f ? Off(w.Position == MT ? -7f : 7f, 0f) : Off(0f, w.Position == MT ? 5.5f : -5f);
			return Dodge(w, "weights", hits, w.Practice ? together : w.You.At, Floor(w), stay: w.Practice ? 1.2f : 0.3f) is { } at ? new(at, "Out of the weights") : null;
		}

		// The last weights, with four bombs falling around the middle one after the other, clockwise, and his lines in between. The first bomb tells when and where the others fall and burst.
		static StratCue? Late(StratWorld w)
		{
			var known = w.Recall<List<(Hit Hit, float End)>>("late hits") ?? [];
			void Know(Hit hit, float end)
			{
				if (!known.Exists(k => k.Hit.Radius == hit.Radius && Vector2.Distance(k.Hit.At, hit.At) < 0.6f && MathF.Abs(Apart(k.Hit.Bearing, hit.Bearing)) < 4f && MathF.Abs(k.End - end) < 0.7f))
					known.Add((hit, end));
			}

			var bombs = w.Keep<(float Way, float Clock)>("bombs", static w => w.Objects.Find(static o => o.Id == Boulder && Vector2.Distance(o.At, Center) < 6f) is { Id: Boulder } bomb ? (Bearing(Center, bomb.At), w.Clock) : null);
			if (bombs is { } first)
			{
				for (var i = 0; i < 4; i++)
				{
					var at = At(first.Way + (90f * i), 4.24f);
					Know(new Hit(at, 3f, 0f), first.Clock + 1.1f + (2f * i));
					Know(new Hit(at, 5f, 0f), first.Clock + 6.4f + (2f * i));
				}
			}

			foreach (var hit in Hits(w))
			{
				if (bombs == null || hit.Radius != 5f)
					Know(hit, w.Clock + hit.Left);
			}

			w.Remember("late hits", known);
			return known.Count == 0 ? null : new(StratPath.Goal(w, "late", known.Count, known.ConvertAll(static k => new StratDanger(k.End, at => k.Hit.Reaches(at, 0.8f))), Floor(w), 0.8f), "Out of the weights and bombs") { Lead = 0f };
		}

		static Vector2? Tank(StratWorld w) => HasBoss(w, Titan) ? Off(0f, 5f) : Near(Off(0f, -5f), w.Position);

		static Vector2? AfterGaols(StratWorld w) => Jump(w) is not { } wall ? null
			: w.Position == MT ? Spot(wall, w.Clock < 58.4f ? 12.5f : 8f, 0f) : Tight(Spot(wall, 12f, -5.8f), w.Position);

		// Everyone goes around him together, and he turns to his tank.
		static StratCue? Second(StratWorld w)
		{
			if (Jump(w) is not { } wall)
				return null;

			if (w.Position == MT)
				return w.Clock < 65.3f ? new(Spot(wall, 1f, 0f), "Out of the first weight") : new(Spot(wall, 8f, 0f), "Back out of the second");

			return w.Clock < 65.3f ? new(Tight(Spot(wall, 12f, 5.8f), w.Position), "To Titan's other side") : new(Tight(Spot(wall, 4f, 8.5f), w.Position), "On, out of the second");
		}

		static StratCue? Last(StratWorld w)
		{
			if (SecondJump(w) is not { } wall)
				return null;

			var jailed = w.ThrownAtYou(RockThrow, 82f) || w.ThrownAtYou(11116, 82f);
			return jailed ? new(Spot(wall, -4f, 0f), "Your gaol: stay in the middle") : null;
		}

		static Vector2? AroundHim(StratWorld w) => SecondJump(w) is not { } wall ? null
			: w.Position == MT ? Spot(wall, 5f, 0f) : w.Position == R2 ? Spot(wall, -9.5f, 0f) : Tight(Spot(wall, -4f, 0f), w.Position);

		// The off tank takes him here, and later everyone goes behind him.
		static Vector2? Buster(StratWorld w) => SecondJump(w) is not { } wall ? null
			: w.Position == OT ? Spot(wall, 5.5f, 0f) : w.Clock > 118f ? Tight(Spot(wall, w.Position is R2 or H1 ? -9.5f : 9.8f, 0f), w.Position)
			: w.Position == MT ? Spot(wall, -3f, 0f) : null;

		return
		[
			new(Weights, "One", Phase, 16.4f, 23f, Weigh),
			Rest(Up, "Run", Phase, 0f, 16.4f, Tank, "Behind Titan"),
			Rest(Up, "Run", Phase, 19.4f, 21.8f, Tank, "Behind Titan"),
			// The gaols on their own in AsuMech: no phase yet, he only looks at the wall.
			new(Up, "Run", string.Empty, 0.6f, 12f, static w => w.Practice && w.Object(Titan) is { } ? Away(w, Jump(w), 13.5f) : null),
			new(Up, "Run", Phase, 21.8f, 27.7f, static w => Away(w, Jump(w), 13.5f)),
			new(Up, "Aim", Phase, 27.7f, 36.4f, Aim),
			new(Gaols, "Bait", Phase, 38.4f, 40.6f, Gaol),
			new(Gaols, "Dodge", Phase, 40.4f, 42.8f, Gaol),
			new(Gaols, "Line", Phase, 42.05f, 45.2f, Gaol),
			new(Gaols, "Burst", Phase, 45.2f, 50f, Gaol),
			new(Up, "Land", Phase, 36.7f, 38.9f, static w => w.Position == MT ? null : Jump(w) is { } wall && Gap(w) is { } gap ? new(Tight(Spot(wall, -9f, 0.8f * gap), w.Position), "Out of the gap: a bomb falls there") : null),
			Rest(Gaols, "Burst", Phase, 50f, 62.4f, AfterGaols, "Beside Titan"),
			new(Weights, "Two", Phase, 62.3f, 68.1f, Second),
			new(Slides, "First", Phase, 68.1f, 70.5f, Slide),
			new(Slides, "Second", Phase, 70.5f, 72.8f, Slide),
			new(Weights, "Gaol", Phase, 76f, 82.4f, static w => Away(w, SecondJump(w), 9.8f)),
			new(Weights, "Gaol", Phase, 84.2f, 96f, Last),
			new(Slides, "First", Phase, 96f, 99.1f, Slide),
			new(Slides, "Second", Phase, 99.1f, 101.4f, Slide),
			// He is gone at 115 when he dies in time. Otherwise three more weights with bombs and a Landslide in between.
			new(Weights, "Three", Phase, 118f, 132.9f, Late),
			Rest(Weights, "Gaol", Phase, 82.4f, 108f, AroundHim, "Behind Titan"),
			Rest(Weights, "One", Phase, 108f, 120.6f, Buster, "Behind Titan"),
			Rest(Weights, "Three", Phase, 132.6f, 150f, static w => SecondJump(w) is { } wall ? w.Position == MT ? Spot(wall, 9.5f, 0f) : Tight(Spot(wall, 2f, 0f), w.Position) : null, "Behind Titan"),
		];
	}

	private static List<StratLive> LiveBits() =>
	[
		new("P4 Limit breaks", "Caster", "P4", 0f, 9f, static w => w.Position == R2 ? new(Center, "Limit break: from the very middle") : null),
		new("P4 Limit breaks", "Tank", "P4", 37f, 47f, static w => w.Position == MT ? new(Off(0f, -3.5f), "Limit break, then hold Ultima north") : null),
	];
}
