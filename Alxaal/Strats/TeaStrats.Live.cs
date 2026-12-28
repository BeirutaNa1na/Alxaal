// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Alxaal's own marks in The Epic of Alexander, for the steps of the scenes with the same mechanic and key. The times are the timeline's
// phase clock, which counts phases as FFLogs does. Checked against 12 EU and 12 NA kills; both regions stand in the same places in P1.
internal static partial class TeaStrats
{
	private const uint LivingLiquid = 11335;
	private const uint LiquidHand = 11336;
	private const uint LiquidRage = 11337;
	private const uint JagdDoll = 11338;
	private const uint Embolus = 11339;

	// What Liquid Hand looks like before Hand of Prayer (bosses apart) and Hand of Parting (together).
	private const byte PrayerForm = 19;
	private const byte PartingForm = 20;

	/// <summary>The steps Alxaal marks in the fight, in the order they're asked: the first one with a spot is shown.</summary>
	public static List<StratLive> Live(TeaStratPicks picks)
	{
		List<StratLive> all = [.. LiveP1(picks), .. LiveLimitCut(), .. LiveRobots(), .. LiveStasis(picks), .. LivePrime(picks), .. LivePerfect(picks)];

		// Drawn next to Splatoon's spots too.
		return StratLive.InOrder(all);
	}

	private static Vector2 Ahead(Vector2 from, float bearing, float distance) => from + (At(bearing, distance) - Center);

	#region P1

	private static List<StratLive> LiveP1(TeaStratPicks picks)
	{
		const string Phase = "P1";
		const string Cascade = "P1 Cascade";
		const string Dolls = "P1 Jagd Dolls";
		const string First = "P1 Protean Wave 1";
		const string Lines = "P1 Throttle";
		const string Second = "P1 Protean Wave 2";
		const string Hands = "P1 Hand of Prayer / Parting";

		// The side without a tornado, for the first and the second three.
		static float? Open(StratWorld w, bool second) => w.Keep<float>(second ? "open again" : "open", w =>
		{
			if (second && w.Clock < 91.5f)
			{
				return null;
			}

			var three = w.Objects.FindAll(static o => o.Id == LiquidRage && Vector2.Distance(o.At, Center) is > 13f and < 17f);
			if (three.Count != 3)
			{
				return null;
			}

			var sum = Vector2.Zero;
			foreach (var rage in three)
			{
				sum += rage.At - Center;
			}

			return Eighth(Bearing(Center, Center - sum));
		});

		// The water is there as long as the tornadoes are, and the balls roll slowly: nobody walks through either.
		static StratCue Dry(StratWorld w, Vector2 at, string text)
		{
			var pools = w.Objects.FindAll(static o => o.Id == LiquidRage && Vector2.Distance(o.At, Center) > 13f).ConvertAll(static o => (o.At, 8.1f));
			foreach (var ball in w.Objects.FindAll(static o => o.Id == Embolus))
			{
				for (var ahead = 0f; ahead <= 4f; ahead += 2f)
				{
					pools.Add((Ahead(ball.At, ball.Bearing, ahead), 2.4f));
				}
			}

			return new(at, text) { Pools = pools };
		}

		static StratCue? Spot(StratWorld w, bool second, float[] spots, Func<PartyPosition, string?> words)
		{
			if (Open(w, second) is not { } way || words(w.Position) is not { } text)
			{
				return null;
			}

			// A doll comes right there when the open side is a corner: the first healer stands on its other side.
			var off = Of(w.Position, spots);
			if (w.Position == H1 && spots == SplitSpots && way % 90f != 0f)
			{
				off.X = -off.X;
			}

			return Dry(w, Turn(Center + off, way), text);
		}

		// AsuMech's MT baits the wave from further in than real ones do, so it also goes over OT's spot: a little short of it until then.
		static StratCue? Join(StratWorld w) => Spot(w, false, DollSpots, static _ => "Bosses together") is not { } join ? null
			: w.Practice && w.Clock < 36.6f && Open(w, false) is { } way ? join with { At = Turn(Off(-2.6f, 6.5f), way), Text = "Wait for the wave" } : join;

		// H2 when it goes with the bosses. The same wave crosses that spot in AsuMech.
		static StratCue? Healer(StratWorld w) => Open(w, false) is not { } way ? null
			: w.Clock < (w.Practice ? 36.6f : 32f) ? Dry(w, Turn(Center + HealerMiddle, way), "Wait in the middle")
			: Dry(w, Turn(Center + HealerWithBosses, way), "Wait with the bosses");

		static Func<StratWorld, StratCue?> At(bool second, float[] spots, Func<PartyPosition, string?> words) => w => Spot(w, second, spots, words);

		// Liquid Hand shows which one it will be five seconds before.
		static bool? Together(StratWorld w, float since) => w.Clock < since ? null
			: w.Object(LiquidHand) is { Form: PrayerForm or PartingForm } hand ? hand.Form == PartingForm : null;

		// How far from a boss its tank stands when it has stopped.
		static float Reach(StratObject boss) => (boss.Radius > 0f ? boss.Radius : 3f) + 2.5f;

		// Past the middle, so that the boss stops there. Once it has, beside it.
		static StratCue? ToMiddle(StratWorld w, uint id, float[] rest, string text)
		{
			if (Open(w, false) is not { } way)
			{
				return null;
			}

			var at = Turn(Center + Of(w.Position, rest), way);
			if (w.Clock < 52f && w.Object(id) is { } boss && Vector2.Distance(boss.At, Center) > 2f)
			{
				at = Center + (Vector2.Normalize(Center - boss.At) * Reach(boss));
			}

			return Dry(w, at, text);
		}

		// Dolls that chase you.
		static List<StratObject> Yours(StratWorld w) => w.Objects.FindAll(static o => o.Id == JagdDoll && o.OnYou && o.Hp > 0f);

		static StratCue? Doll(StratWorld w)
		{
			if (Open(w, false) is not { } way || IsSupport(w.Position))
			{
				return null;
			}

			var side = MathF.Floor(((DollOrder(w.Position) * 90f) + way) / 90f) * 90f;
			return Dry(w, StratMap.At(side + 67.5f, 7f), "Your doll");
		}

		// Into a boss once every doll on you is below 25%, the closer one, from the side it doesn't look at.
		static StratCue? Feed(StratWorld w)
		{
			var dolls = Yours(w);
			// They run at a healer until someone hits them.
			if (dolls.Count == 0 || IsSupport(w.Position) || Open(w, false) is not { } way)
			{
				return null;
			}

			var ranged = w.Position is R1 or R2;
			if (w.Clock < (ranged ? 50.1f : 39.4f) || dolls.Exists(static d => d.Hp >= 0.25f))
			{
				return Dry(w, Turn(Center + Of(w.Position, DollHold), way), "Hold your doll here");
			}

			StratObject? best = null;
			foreach (var boss in w.Objects)
			{
				if (boss.Id is LivingLiquid or LiquidHand && (best is not { } b || Vector2.Distance(boss.At, w.You.At) < Vector2.Distance(b.At, w.You.At) - 1f))
				{
					best = boss;
				}
			}

			if (best is not { } to)
			{
				return null;
			}

			var side = Bearing(to.At, w.You.At);
			var off = MathF.IEEERemainder(side - to.Bearing, 360f);
			return Dry(w, Ahead(to.At, MathF.Abs(off) < 60f ? to.Bearing + MathF.CopySign(60f, off) : side, 0.5f), "Feed your doll");
		}

		// Second time: where the bosses and the party go is clear of both balls' ways.
		static float Clear(StratWorld w, Vector2 at)
		{
			var clear = 20f;
			foreach (var ball in w.Objects)
			{
				if (ball.Id == Embolus && Vector2.Distance(ball.At, Center) > 2f)
				{
					clear = MathF.Min(clear, Beside(at, ball.At, Ahead(ball.At, ball.Bearing, 26f)));
				}
			}

			return clear;

			static float Beside(Vector2 p, Vector2 a, Vector2 b) =>
				Vector2.Distance(p, a + ((b - a) * Math.Clamp(Vector2.Dot(p - a, b - a) / (b - a).LengthSquared(), 0f, 1f)));
		}

		// The closest of these to a point that keeps this far from the balls' ways, or else the clearest.
		static Vector2 Safest(StratWorld w, Vector2 near, float keep, float within, StratObject? swings = null)
		{
			var (best, score) = (near, float.MinValue);
			for (var x = -within; x <= within; x += 1f)
			{
				for (var z = -within; z <= within; z += 1f)
				{
					var at = StratMap.Off(x, z);
					if (Vector2.Distance(at, Center) <= within
						&& (swings is not { } boss || MathF.Abs(MathF.IEEERemainder(Bearing(boss.At, at) - boss.Bearing, 360f)) > 70f)
						&& (10f * MathF.Min(Clear(w, at), keep)) - Vector2.Distance(at, near) is var value && value > score)
					{
						(best, score) = (at, value);
					}
				}
			}

			return best;
		}

		// The way from a boss with nobody else near it.
		static float Widest(StratWorld w, Vector2 boss)
		{
			var others = w.Party.FindAll(static p => !p.You && !p.Dead).ConvertAll(p => Bearing(boss, p.At));
			var (best, widest) = (0f, -1f);
			for (var way = 0f; way < 360f; way += 15f)
			{
				var gap = 180f;
				foreach (var other in others)
				{
					gap = MathF.Min(gap, MathF.Abs(MathF.IEEERemainder(other - way, 360f)));
				}

				if (gap > widest)
				{
					(best, widest) = (way, gap);
				}
			}

			return best;
		}

		static StratCue? Hand(StratWorld w)
		{
			if (Open(w, true) is not { } way)
			{
				return null;
			}

			var tank = IsTank(w.Position);
			var together = w.Clock < 118.8f ? null : w.Keep<bool>("hand", static w => Together(w, 118.5f));
			if (together == null)
			{
				return tank ? Dry(w, Turn(Center + Of(w.Position, BeforeHand), way), w.Position == MT ? "Pull it north" : "Hold the hand here")
					: Dry(w, Turn(Center + Of(w.Position, BeforeHand), way), "Wait in the middle");
			}

			// Both balls are there from 119.6 and aim at the bosses.
			if (w.Clock < 119.8f)
			{
				return null;
			}

			if (together == false)
			{
				return tank ? Dry(w, Turn(Center + Of(w.Position, ApartSpots), way), "Bosses apart")
					: Dry(w, w.Keep("hand party", static w => (Vector2?)Near(Safest(w, Center, 4.5f, 8f), w.Position)) ?? Center, "Wait here");
			}

			// Fluid Swing at the end hits everyone in front.
			if (w.Clock > 126f && w.Object(LivingLiquid) is { } liquid)
			{
				if (!tank)
				{
					return Dry(w, w.Keep("hand party late", w => (Vector2?)Safest(w, w.You.At, 4.5f, 8f, liquid)) ?? Center, "Wait here");
				}

				if (w.Position == OT)
				{
					return Dry(w, Ahead(liquid.At, liquid.Bearing + 180f, 4f), "Behind Living Liquid");
				}

				return w.Keep("turned", w => (Vector2?)Ahead(liquid.At, Widest(w, liquid.At), Reach(liquid) - 1f)) is { } away ? Dry(w, away, "Turn it away") : null;
			}

			if (!tank)
			{
				return Dry(w, w.Keep("hand party", static w => (Vector2?)Near(Safest(w, Center, 4.5f, 8f), w.Position)) ?? Center, "Wait here");
			}

			var (own, other) = w.Position == MT ? (LivingLiquid, LiquidHand) : (LiquidHand, LivingLiquid);
			if (w.Object(own) is not { } yours || w.Object(other) is not { } theirs)
			{
				return null;
			}

			// AsuMech's tank goes its own way with its boss: yours follows that.
			var meet = w.Practice ? theirs.At : w.Keep("meet", w => (Vector2?)Safest(w, (yours.At + theirs.At) / 2f, 5.5f, 8f)) ?? Center;
			return Dry(w, Vector2.Distance(meet, yours.At) < 1.5f ? w.You.At : meet + (Vector2.Normalize(meet - yours.At) * Reach(yours)), "Bosses together");
		}

		return
		[
			new(Cascade, "Wait", Phase, 4f, 20.2f, static w => w.Holds(LivingLiquid) ? new(StratMap.Off(0f, -3.9f), "Turn it north") : IsTank(w.Position) && w.Position == MT ? null
				: new(Near(StratMap.Off(0f, 3.5f), w.Position), "Wait in the middle")),
			new(Dolls, "Healer", Phase, 20.2f, 44f, Healer) { If = w => picks.DollHealerWithBosses && w.Position == H2 },
			new(Cascade, "Split", Phase, 20.2f, 33f, At(false, SplitSpots, static p => p switch
			{
				MT => "Pull it here, bait the wave",
				OT => "Hold the hand here",
				R1 or R2 => "Bait the wave",
				H1 or H2 => "Wait here",
				_ => null,
			})) { If = static w => w.Position != OT || Together(w, 29.5f) == null },
			new(Cascade, "Dodge", Phase, 33f, 36.2f, At(false, DodgeSpots, static p => p is MT or R1 or R2 ? "Out of the wave" : null)),
			new(Cascade, "Back", Phase, 36.2f, 38.6f, At(false, SplitSpots, static p => p is MT or R1 or R2 ? "Back: second wave" : null)),
			new(Dolls, "Takes", Phase, 29.5f, 41.5f, static w => w.Position == OT ? Join(w)
				: w.Clock > 32.4f && w.Position is M1 or M2 && w.Clock < 39.4f && Yours(w).TrueForAll(static d => d.Hp >= 0.25f) ? Doll(w) : null),
			new(Dolls, "Feed", Phase, 34f, 66f, Feed),
			new(Dolls, "Middle", Phase, 41.5f, 58.3f, static w => w.Position == MT ? ToMiddle(w, LivingLiquid, BusterSpots, "Pull it to the middle")
				: w.Position == OT ? w.Clock < 45f ? Spot(w, false, DollSpots, static _ => "Bosses together") : ToMiddle(w, LiquidHand, BusterSpots, "Hand to the middle")
				: w.Clock > (w.Position is H1 or H2 ? 41.5f : 44f) ? Spot(w, false, LineSpots, static _ => "Wait north of it") : null),
			new(First, "Line", Phase, 58.3f, 66.6f, At(false, LineSpots, static p => IsTank(p) ? "Tanks south" : "Line up north")),
			new(First, "Melee", Phase, 66.6f, 71.5f, At(false, MeleeSpots, static p => IsTank(p) || p is M1 or M2 ? "Take the wave" : "Bait outside")),
			new(First, "Ranged", Phase, 71.5f, 74.9f, At(false, RangedSpots, static p => IsTank(p) || p is M1 or M2 ? "Out" : "In: take the wave")),
			new(First, "Drainage", Phase, 74.9f, 87.2f, At(false, DrainageSpots, static p => IsTank(p) ? "Take a tether here" : "Wait north")),
			new(Lines, "Wait", Phase, 87.2f, 103.7f, static w => Open(w, true) != null || IsTank(w.Position) ? null : new(Near(Center, w.Position), "Wait in the middle")),
			new(Lines, "Line", Phase, 91.5f, 103.7f, At(true, ThrottleSpots, static p => p switch
			{
				H1 => "Cleanse the north line",
				H2 => "Cleanse the south line",
				MT or OT or R2 => "North line",
				_ => "South line",
			})),
			new(Second, "Melee", Phase, 103.7f, 106.6f, static w => w.Position == M1 && Open(w, true) is { } way ? Dry(w, Turn(StratMap.Off(-2.5f, 2.5f), way), "Out of the line") : null),
			new(Second, "Melee", Phase, 103.7f, 109.3f, At(true, SecondMelee, static p => p switch
			{
				H1 => "Bait outside",
				H2 or R1 or R2 => "Bait the tornado",
				_ => "Take the wave",
			})),
			new(Second, "Ranged", Phase, 109.3f, 111.6f, At(true, SecondRanged, static p => IsTank(p) || p is M1 or M2 ? "Out" : "In: take the wave")) { If = LiquidIsThere },
			new(Second, "Tornado", Phase, 111.6f, 115f, At(true, SecondTornado, static p => p is OT or M1 or M2 ? "Take the tornado's wave" : "Stay")) { If = LiquidIsThere },
			new(Hands, "Hand", Phase, 115f, 134f, Hand) { If = LiquidIsThere },
		];
	}

	#endregion
}
