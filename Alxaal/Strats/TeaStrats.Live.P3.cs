// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Marks for Temporal Stasis (the timeline's P4) and Alexander Prime (its P5).
internal static partial class TeaStrats
{
	private const uint Plasmasphere = 11344;
	private const uint TrueHeart = 11346;
	private const uint AlexanderPrime = 11347;
	private const uint OrbTether = 12;
	private const uint WormholeOne = 0x1EA1DF;

	#region Temporal Stasis

	private static List<StratLive> LiveStasis(TeaStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		var red = picks.Christmas == TeaSide.Right ? 1f : -1f;

		StratCue? Frozen(StratWorld w)
		{
			// The debuffs come with the cast.
			if (w.Clock < 7.7f || !w.Party.Exists(static p => p.Statuses.ContainsKey(HouseArrest)) || w.Object(BruteJustice) is not { } justice)
			{
				return null;
			}

			var side = justice.At.X < Center.X ? -1f : 1f;
			var support = IsSupport(w.Position);
			var z = support ? -1.4f : 1.8f;
			if (w.Has(AggravatedAssault))
			{
				return new(Off(18.6f * side, support ? -0.9f : 0.9f), "Aggravated Assault: at the wall behind Brute Justice");
			}

			if (w.Has(HouseArrest))
			{
				return new(Off(6f * red, z), "House Arrest: at this boss");
			}

			if (!w.Has(RestrainingOrder))
			{
				return new(Off(-6f * red, z), "No debuff: at this boss");
			}

			// AsuMech's NA party takes the closer side.
			var west = w.Keep<bool>("far west", w => w.Practice && na && w.Party.Find(static p => !p.You && p.Statuses.ContainsKey(RestrainingOrder)) is { } other
				&& MathF.Abs(other.At.X - w.You.At.X) > 0.1f ? other.At.X > w.You.At.X : FarWest(na, w.Position)) == true ? -1f : 1f;
			return new(Off(west * (west == side ? 18.8f : 13.75f), 0f), "Restraining Order: far from your partner");
		}

		return
		[
			new("P3 Temporal Stasis", "Read", "P4", -10f, 7.7f, static w => new(Near(Off(0f, 3f), w.Position), "Wait here: read your debuff")),
			new("P3 Temporal Stasis", "Frozen", "P4", 7.5f, 16.5f, Frozen),
		];
	}

	#endregion

	#region Alexander Prime

	private static List<StratLive> LivePrime(TeaStratPicks picks)
	{
		const string Phase = "P5";
		const string Orbs = "P3 Inception orbs";
		const string Flame = "P3 Flarethrowers";
		const string Cross = "P3 Sacrament";
		const string Swords = "P3 Alpha Sword";
		const string Hole = "P3 Wormhole";
		const string Last = "P3 Enumerations";
		const string Holy = "P3 Divine Judgment";
		var na = picks.Region == StratRegion.NA;
		var (first, second) = Flames(picks);

		// South of him, or north when he comes in the north. The bosses' own places don't trade sides.
		static Vector2? Side(StratWorld w, float x, float z) => w.Keep<float>("alexander's side", static w => w.Clock > 32.3f && w.Object(AlexanderPrime) is { } him
			&& MathF.Abs(him.At.Y - Center.Y) > 15f ? him.At.Y < Center.Y ? -1f : 1f : null) is { } flip ? Off(x, z * flip) : null;

		// Your orb's dot, 0 to 3, or 10 to 13: which crystal of the box.
		static int? Job(StratWorld w) => w.Keep<int>("orb or crystal", static w =>
		{
			var ties = w.Links.FindAll(static l => l.Id == OrbTether);
			if (ties.Count < 4 || Side(w, 0f, 21.5f) is not { } alexander)
			{
				return null;
			}

			if (ties.FindIndex(l => l.To == w.You.Id) is >= 0 and var mine)
			{
				// Across the arena: the closer one of the two on a side goes to the side, the other one to the corner next to him.
				var from = ties[mine].From;
				var closer = !ties.Exists(l => l.To != w.You.Id && l.From.X < Center.X == from.X < Center.X && Vector2.Distance(l.From, alexander) < Vector2.Distance(from, alexander));
				return (from.X < Center.X ? 0 : 2) + (closer ? 0 : 1);
			}

			var place = 0;
			foreach (var p in (ReadOnlySpan<PartyPosition>)[MT, OT, M1, M2, H1, H2, R1, R2])
			{
				if (p == w.Position)
				{
					return 10 + Math.Min(place, 3);
				}

				if (w.Who(p) is { } other && !ties.Exists(l => l.To == other.Id))
				{
					place++;
				}
			}

			return null;
		});

		static StratCue? Place(StratWorld w)
		{
			if (Job(w) is not { } job)
			{
				return null;
			}

			var (x, z) = job switch
			{
				0 => (18f, -0.2f),
				1 => (13f, 12.9f),
				2 => (-18f, -0.2f),
				3 => (-13f, 12.9f),
				10 => (5.4f, -17.4f),
				11 => (-5.4f, -17.4f),
				12 => (-5.2f, -7f),
				_ => (5.2f, -7f),
			};
			if (Side(w, x, z) is not { } at)
			{
				return null;
			}

			if (job >= 10)
			{
				return w.Clock < 46.9f ? new(at, "Crystal: your corner of the box") : null;
			}

			// It goes off as it touches you.
			var done = w.Keep<bool>("orb is gone", w => w.Clock > 52.8f
				|| (w.Clock > 43f && w.Objects.Exists(o => o.Id == Plasmasphere && Vector2.Distance(o.At, w.You.At) < 1.1f)) ? true : null) == true;
			return done ? null : new(at, "Orb: wait for it on this dot");
		}

		// Close to him while the True Heart breaks the crystals. The first tank stays in the west, close to where Brute Justice comes.
		StratCue? Shatter(StratWorld w)
		{
			var (x, z) = w.Position == first ? (-11.6f, 3.4f) : w.Position == second ? (-5f, 10.5f) : Job(w) switch
			{
				0 => (2.6f, 13.5f),
				1 => (5.4f, 13f),
				2 => (-2.6f, 13.5f),
				3 => (-5.4f, 13f),
				10 => (1.6f, 16.5f),
				11 => (-1.6f, 16.5f),
				12 => (-3.6f, 15f),
				_ => (3.6f, 15f),
			};
			return Side(w, x, z) is { } at ? new(at, w.Position == first ? "First flame: wait here" : "Away from the crystals") { Lead = Job(w) < 10 ? 0.3f : null } : null;
		}

		StratCue? Flames3(StratWorld w)
		{
			var (x, z, text) = w.Position == first
				? w.Clock < 57.9f ? (-17.7f, -4.3f, "First flame: right at him") : (-13.8f, -11.5f, "Out of the flames")
				: w.Position == second
				? w.Clock < 57.8f ? (-9f, 3.5f, "Second flame: wait") : w.Clock < 60.1f ? (-15.1f, 0.1f, "Second flame: right at him") : (-6f, -5.5f, "Out of the flame")
				: (-15.2f, 9f, "Everyone shares the third flame");
			if (!IsTank(w.Position))
			{
				var near = Near(Center, w.Position) - Center;
				(x, z) = (x + (near.X * 0.7f), z + (near.Y * 0.7f));
			}

			return Side(w, x, z) is { } at ? new(at, text) : null;
		}

		// Where the True Heart lands: from its way over the arena.
		static float? Heart(StratWorld w)
		{
			if (w.Clock < 70f || w.Object(TrueHeart) is not { } heart)
			{
				return w.Keep<float>("heart", static _ => null);
			}

			var from = w.Keep<Vector2>("heart from", w => w.Clock < 70.5f ? heart.At : null);
			return w.Keep<float>("heart", _ =>
			{
				if (from is not { } start || Vector2.Distance(start, heart.At) < 1.2f)
				{
					return null;
				}

				var ahead = Vector2.Normalize(heart.At - start);
				var at = start - Center;
				var reach = Vector2.Dot(at, ahead);
				var land = Center + at + (ahead * (-reach + MathF.Sqrt(MathF.Max(0f, (reach * reach) - at.LengthSquared() + (21.5f * 21.5f)))));
				return 22.5f + (45f * (MathF.Round((Bearing(Center, land) - 22.5f) / 45f) % 8f));
			});
		}

		static bool HadOrder(StratWorld w) => w.Keep<bool>("had restraining order", static w => w.Clock is > 65.5f and < 77f ? w.Has(RestrainingOrder) : null) == true;

		StratCue? Split(StratWorld w)
		{
			_ = HadOrder(w);
			if (Heart(w) is not { } way)
			{
				return null;
			}

			var tanks = way + (picks.Tanks == TeaSide.Left ? -90f : 90f);
			var party = tanks + 180f;
			if (IsTank(w.Position))
			{
				return new(StratMap.At(tanks + (w.Position == MT ? -4f : 4f), 17.6f), "Tanks: this side");
			}

			if (w.Has(SharedSentence))
			{
				return new(StratMap.At(tanks, 16.4f), "Shared Sentence: with the tanks");
			}

			if (w.Has(RestrainingOrder))
			{
				return new(StratMap.At(party, 18.2f), "Restraining Order: at the wall");
			}

			if (w.Has(AggravatedAssault))
			{
				// The other one's side is only known in the order of the list.
				var left = !Array.Exists(Everyone, p => p < w.Position && w.Who(p) is { } other && other.Statuses.ContainsKey(AggravatedAssault));
				return new(StratMap.At(party + (left ? -5f : 5f), 17.4f), "Aggravated Assault: apart from the other one");
			}

			return new(StratMap.At(party + (w.Position == H1 ? -2.4f : 2.4f), 15.8f), "Healers: across from the tanks");
		}

		StratCue? Sword(StratWorld w)
		{
			if (w.Position == (na ? H1 : H2))
			{
				return new(Off(0f, -2f), "Alpha Sword: north of him");
			}

			if (w.Position == (na ? H2 : H1))
			{
				return new(Off(0f, 2.5f), "Alpha Sword: south of him");
			}

			if (w.Position == OT)
			{
				return new(Off(18.5f, 0f), "Super Jump: at the wall");
			}

			if (HadOrder(w) && !IsTank(w.Position))
			{
				return new(Off(-3f, 0.2f), "Alpha Sword: west of him");
			}

			// After the third one a little further away from OT.
			var place = w.Position switch { MT => Off(0f, -0.6f), M1 => Off(0.9f, 0f), M2 => Off(0.2f, 0.6f), R1 => Off(1f, -1f), _ => Off(1f, 0.9f) } - Center;
			return new((w.Clock < 85.4f ? Off(7.2f, 0f) : Off(6f, 3.6f)) + place, w.Clock < 85.4f ? "Wait here" : "Away from the jump");
		}

		StratCue? Enumerations(StratWorld w)
		{
			var marked = w.MarkedOnes("alex2_robo_ballistick1t", 157.5f);
			if (marked.Count < 2)
			{
				return null;
			}

			var (one, two) = (w.PositionOf(marked[0]), w.PositionOf(marked[1]));
			if (one > two)
			{
				(one, two) = (two, one);
			}

			// The first one of the list goes east: a melee, if there is one.
			var east = one;
			if (w.Position == one || w.Position == two)
			{
				return w.Position == east ? new(Off(4.4f, -0.3f), "Circle: with the tanks") : new(Off(-5.2f, -0.3f), "Circle: with the healers");
			}

			return w.Position switch
			{
				MT => new(Off(5.2f, 0.7f), "Into the east circle"),
				OT => new(Off(5.2f, -1.3f), "Into the east circle"),
				H1 => new(Off(-6f, 0.7f), "Into the west circle"),
				H2 => new(Off(-6f, -1.3f), "Into the west circle"),
				_ => new(Array.Exists(Everyone, p => p >= M1 && p < w.Position && p != one && p != two) ? Off(-0.8f, -8f) : Off(0f, -6.6f), "Out of the circles"),
			};
		}

		// Behind him for the party, in front for who holds him: walked, not marked.
		static Vector2? Fight(StratWorld w, float holds, float other) => w.Position switch
		{
			MT => Off(holds, -6f),
			OT => Off(other, -5.4f),
			_ => Center + Of(w.Position, [0f, 0f, 0f, 0f, -0.7f, 6f, -2.3f, 7.4f, -3.7f, 7f, 1.1f, 7.4f, 0.5f, 5.9f, 2.2f, 8f]),
		};

		return
		[
			StratLive.Idle(Orbs, "Before", Phase, 0f, 22.4f, w => !IsTank(w.Position) ? Fight(w, 0f, 0f) : (w.Position == OT) == picks.OffTankFirst ? Off(0f, -6.1f) : Off(-6.4f, 1f)),
			new(Orbs, "Wait", Phase, 28.5f, 41f, static w => Job(w) == null ? new(Near(Center, w.Position), "Wait in the middle") : null),
			new(Orbs, "Place", Phase, 34f, 53f, Place),
			new(Orbs, "Run", Phase, 46.9f, 54.4f, Shatter),
			new(Flame, "Flame", Phase, 54.4f, 62.6f, Flames3),
			new(Cross, "Wait", Phase, 62.2f, 74.5f, w => Heart(w) == null && Side(w, 0f, -1f) is { } at ? new(IsTank(w.Position) ? Center + ((at - Center) * 9.4f) + new Vector2(w.Position == MT ? -1.5f : 1.5f, 0f)
				: Near(Center + ((at - Center) * 2f), w.Position), "Wait: watch where the True Heart flies") : null),
			new(Cross, "Split", Phase, 70.4f, 78f, Split),
			new(Swords, "Sword", Phase, 78f, 88.2f, Sword),
			StratLive.Idle(Swords, "After", Phase, 88.2f, 121f, static w => Fight(w, -0.4f, w.Clock > 110f ? 0.8f : 4f)),
			new(Hole, "Wait", Phase, 120.8f, 132f, static w => NumberAgain(w) == null ? new(Near(Center, w.Position), "Wait in the middle") : null),
			new(Hole, "Number", Phase, 130.3f, 160f, static w => Wormhole(w) is not { } cue ? null
				: PushIn(w) is { } push && push < PushTold ? cue with { Text = $"{cue.Text} + {Brace(w)}!" } : cue),
			new(Last, "Circles", Phase, 158.4f, 163.9f, Enumerations),
			new(Holy, "Holy", Phase, 163.8f, 180.6f, static w => IsTank(w.Position) ? null : new(Near(Off(-0.9f, 5.6f), w.Position), "Everyone together: Mega Holy")),
			StratLive.Idle(Holy, "Holy", Phase, 163.8f, 193f, static w => Fight(w, 0f, 1.6f)),
			new(Holy, "Adds", Phase, 192f, 204f, static w => new(Near(Off(2.4f, 6.4f), w.Position), "Between the two of them")),
			StratLive.Idle(Holy, "Adds", Phase, 204f, 239f, static w => Near(Off(1.6f, 6.4f), w.Position), "Between the two of them"),
			new(Holy, "Judgment", Phase, 239.3f, 253f, static w => new(Near(Off(0f, 3f), w.Position), IsTank(w.Position) ? "Divine Judgment: a tank's limit break" : "Everyone together")),
		];
	}

	private static int? NumberAgain(StratWorld w) => w.Clock < 130f ? null : w.Keep<int>("number again", static w =>
	{
		for (var n = 1; n <= 8; n++)
		{
			if (w.MarkedOnes($"m0361trg_a{n}t", 129f).Exists(static p => p.You))
			{
				return n;
			}
		}

		return null;
	});

	// When Cruise Chaser hits 1 to 8, from 24 kills. He throws the odd ones 5y ahead, and the even ones back unless they look at him: out of
	// the arena from the corners, so everyone presses Surecast or Arm's Length for it.
	private static readonly float[] PushedAt = [140.3f, 142f, 144.6f, 146.2f, 148.75f, 150.4f, 153f, 154.75f];

	// Told this long before, and pressed by Alxaal a bit later: it lasts 6 seconds.
	private const float PushTold = 5f;
	private const float PushPressed = 4.5f;

	/// <summary>Seconds until Cruise Chaser throws you in the Wormhole. Null: not yet, already done, or nothing can throw you.</summary>
	private static float? PushIn(StratWorld w) => NumberAgain(w) is { } number && PushedAt[number - 1] - w.Clock is >= 0f and var left && !w.Has(StratPlayer.Immune) ? left : null;

	/// <summary>Whether Alxaal presses the player's knockback immunity now.</summary>
	public static bool Braces(StratWorld w) => PushIn(w) is <= PushPressed;

	private static string Brace(StratWorld w) => w.You.Magical ? "Surecast" : "Arm's Length";

	private static StratCue? Wormhole(StratWorld w)
	{
		if (NumberAgain(w) is not { } number || w.Keep<float>("wormhole turn", static w => w.Object(AlexanderPrime) is { } him && Vector2.Distance(him.At, Center) > 15f
			? him.At.Y < Center.Y ? 180f : 0f : null) is not { } turn)
		{
			return null;
		}

		Vector2 T(float x, float z) => Turn(Off(x, z), turn);

		// Brute Justice on the left, away from Alexander: he jumps at 4. On the right: at 3.
		var four = w.Keep<bool>("jumps at four", w => w.Object(BruteJustice) is { } him && Vector2.Distance(him.At, Center) > 15f ? Turn(him.At, -turn).X < Center.X : null) == true;

		// The two shapes the puddles can have: known once they lie there.
		var holes = w.Keep<bool>("mirrored", w => w.Objects.Find(static o => o.Id == WormholeOne) is { Id: WormholeOne } hole
			? Turn(hole.At, -turn) is var at && at.X < Center.X == at.Y > Center.Y : null);
		var mirrored = holes == true;
		(float, float) Either(float x, float z, float mirrorX, float mirrorZ) => mirrored ? (mirrorX, mirrorZ) : (x, z);
		StratCue Go((float X, float Z) at, string text, float? lead = null, float? look = null) => new(T(at.X, at.Z), $"{number}: {text}") { Lead = lead, Look = look is { } l ? (l + turn) % 360f : null };

		var t = w.Clock;
		if (t < 138.2f || holes == null)
		{
			var (x, z) = number switch
			{
				1 => (-13f, -13f),
				2 => (13f, -13f),
				3 => four ? (-13.4f, 12.6f) : (-12.4f, 12.3f),
				4 => four ? (12.4f, 12.3f) : (13.7f, 12.7f),
				5 => (-15.8f, -8.6f),
				6 => (14.8f, -7.2f),
				7 => (-17.3f, -6f),
				_ => (16.6f, -5.6f),
			};
			return new(Out(w, T(x, z)), $"{number}: {(number <= 4 ? "your corner" : "between the corners")}") { Look = Corner(number) is { } look ? (look + turn) % 360f : null };
		}

		float? Corner(int number) => number switch { 1 or 5 => 315f, 3 or 7 => 225f, _ => null };
		(float, float) cornerWest = mirrored ? (-14f, 12.8f) : (-13.4f, 12.6f), cornerEast = mirrored ? (13.4f, 12.6f) : (14f, 12.8f);
		var stay = Out(w, T(number is 1 or 3 ? -13f : 13f, number <= 2 ? -13f : 12.5f));
		var middle = new StratCue(Near(Center, w.Position), $"{number}: middle");
		return number switch
		{
			1 => t < 143.9f ? new(stay, "1: look outside") { Look = (315f + turn) % 360f }
				: t < 149.6f ? Go(Either(-18.4f, -2.4f, -18.3f, -1f), "wait at the wall", 0.75f)
				: t < 152.5f ? Go(Either(-11.3f, -4.2f, -11.3f, 2.8f), "into the wormhole") : middle with { Lead = 0.7f },
			2 => t < 143.9f ? new(stay, "2: take the dash")
				: t < 149.6f ? Go(Either(18.9f, -1f, 18.9f, 1.5f), "wait at the wall", 0.75f)
				: t < 152.5f ? Go(Either(11.4f, 3.2f, 11.4f, -4.2f), "into the wormhole") : middle with { Lead = 0.7f },
			3 => t < 139.6f && !four ? new(Out(w, T(-12.4f, 12.3f)), "3: Super Jump, stay") { Look = (225f + turn) % 360f }
				: t < 143.95f ? Go(cornerWest, "look outside", 0.8f, 225f)
				: t < 150.6f ? Go(Either(-17.4f, 1f, -18.2f, -4.2f), "wait at the wall", 0.75f) : middle,
			4 => t < 139.6f && four ? new(Out(w, T(12.4f, 12.3f)), "4: Super Jump, stay")
				: t < 145f ? Go(cornerEast, "take the dash", 0.8f)
				: t < 150.6f ? Go(Either(18f, 2f, 18.2f, 4.5f), "wait at the wall", 0.75f) : middle,
			5 => t < 143.9f ? Go(Either(-17f, -5f, -17f, 1f), "into the wormhole")
				: t < 149.3f ? Go((-13f, -13f), "look outside", 0.75f, 315f) : middle with { Lead = 0.75f },
			6 => t < 143.9f ? Go(Either(17f, 1.4f, 17f, -4.7f), "into the wormhole")
				: t < 149.3f ? Go((13f, -13f), "take the dash", 0.75f) : middle with { Lead = 0.8f },
			7 => t < 143.9f ? Go(Either(-18f, 1.5f, -17.5f, -3f), "wait at the wall")
				: t < 148.2f ? Go(Either(-13f, 0.6f, -15.5f, 5f), "into the wormhole", 0.8f)
				: t < 153.5f ? Go(cornerWest, "look outside", 0.7f, 225f) : middle,
			_ => t < 143.9f ? Go(Either(18.3f, -3f, 18.5f, 2.5f), "wait at the wall")
				: t < 148.2f ? Go(Either(16f, 3.6f, 13f, -0.6f), "into the wormhole", 0.8f)
				: t < 153.7f ? Go(cornerEast, "take the dash", 0.7f) : middle,
		};

		// Out of the lines of the two chakrams, and it stays there.
		static Vector2 Out(StratWorld w, Vector2 spot)
		{
			if (w.Keep<Vector2>("out of the line", w => w.Clock < 131.6f ? null : Clear(w, spot)) is { } kept)
			{
				return kept;
			}

			return spot;
		}

		static Vector2? Clear(StratWorld w, Vector2 spot)
		{
			const float Width = 4.4f;
			var saws = w.Objects.FindAll(static o => o.Id == SteamChakram);
			if (saws.Count < 2)
			{
				return null;
			}

			foreach (var saw in saws)
			{
				var along = At(saw.Bearing, 1f) - Center;
				var ahead = Vector2.Dot(spot - saw.At, along);
				var side = spot - (saw.At + (along * ahead));
				if (ahead > 0f && side.Length() < Width)
				{
					var away = side.Length() > 0.05f ? Vector2.Normalize(side) : new Vector2(-along.Y, along.X);
					spot = saw.At + (along * ahead) + (away * Width);
				}
			}

			return Vector2.Distance(spot, Center) > 18.5f ? Center + (Vector2.Normalize(spot - Center) * 18.5f) : spot;
		}
	}

	#endregion
}
