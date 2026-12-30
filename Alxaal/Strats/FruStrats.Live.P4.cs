// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's marks for P4.
internal static partial class FruStrats
{
	private static List<StratLive> LiveP4(bool na, bool fast)
	{
		const string Phase = "P4";
		const string Rhai = "P4 Akh Rhai";
		const string Darklit = "P4 Darklit Dragonsong";
		const string Morn = "P4 Akh Morn and Morn Afah";
		const string Crystals = "P4 Crystallize Time";
		const uint Claw = 3263;
		const uint Fang = 3264;
		const uint Fragment = 17841;
		const uint Gaia = 17835;

		// The chains, and what they turn into.
		const uint Chain = 110;
		const uint Curse = 111;

		static Vector2? Middle(StratWorld w) => Near(Center, w.Position);

		// AsuMech's party always plays it from the middle.
		StratCue? AtRhai(StratWorld w, bool moves) =>
			na || w.Practice ? new(RhaiSpot(true, w.Position, moves, 0f), RhaiWords(true, moves))
			: w.Keep("shiva", static w => w.Cast(40246) is { } cast ? cast.At.Y > 100f ? 180f : 0f : (float?)null) is { } shiva
				? new(RhaiSpot(false, w.Position, moves, shiva), RhaiWords(false, moves))
				: null;

		// From the chains and the waters. AsuMech's own places too, as its party spreads another way.
		(DarklitPlace Place, Vector2 Spread)? Seat(StratWorld w)
		{
			const uint Water = 2461;
			if (w.Pairs.FindAll(static p => p.Id is Chain or Curse) is not { Count: 4 } chains || w.Party.FindAll(static p => p.Statuses.ContainsKey(Water)).Count != 2)
				return null;

			return w.Whoever<(DarklitPlace, Vector2)>(who =>
			{
				var places = DarklitPlaces(na, w.Practice, p => chains.Exists(c => c.From == who(p).Id || c.To == who(p).Id),
					(a, b) => chains.Exists(c => (c.From == who(a).Id && c.To == who(b).Id) || (c.From == who(b).Id && c.To == who(a).Id)),
					p => who(p).Statuses.ContainsKey(Water));
				return places.TryGetValue(w.Position, out var mine)
					? (mine, w.Practice ? PracticePathSpot(na, w.Position, places) : mine.Tower ? PathSpot(mine.North, mine.West) : ConeSpot(na, mine.West, mine.Out))
					: null;
			});
		}

		StratCue? Towers(StratWorld w) => w.Keep("darklit seat", Seat) is { } seat ? new(DarklitSpot(seat.Place), DarklitWords(seat.Place)) : null;

		// From where everyone stands as the towers and cones go off: parties fix it between them when someone is in the wrong place.
		DarklitPlace? Place(StratWorld w) => w.Keep<DarklitPlace>("darklit", w =>
		{
			if (w.Clock < 45f)
				return null;

			static bool InTower(Vector2 at) => MathF.Abs(at.Y - 100f) > 4.3f;
			var you = w.You.At;
			var (tower, north, west) = (InTower(you), you.Y < 100f, you.X < 100f);
			var other = w.Party.Find(p => !p.You && InTower(p.At) == tower && (tower ? p.At.Y < 100f == north : p.At.X < 100f == west));
			return tower
				? new DarklitPlace(true, north, other == null || you.X < other.At.X, false)
				: new DarklitPlace(false, north, west, other == null || GoesOut(na, w.Position, RoleOf(other), you.Y < other.At.Y));
		});

		static PartyPosition RoleOf(StratPlayer p) => p.Tank ? MT : p.Healer ? H1 : p.Melee ? M1 : R1;

		StratCue? Taker(StratWorld w) => w.Practice && w.Keep("darklit seat", Seat) is { } seat ? new(seat.Spread, "Spread")
			: Place(w) is { } mine ? new(mine.Tower ? PathSpot(mine.North, mine.West) : ConeSpot(na, mine.West, mine.Out), "Spread")
			: null;

		// The half that Hallowed Wings leaves.
		StratCue? Waters(StratWorld w) => Place(w) is { } mine && Which(w, 45f, 40227, 40228) is { } east
			? new(WaterSpot(mine.North, east ? 1f : -1f), "Stack")
			: null;

		static StratCue? Somber(StratWorld w, bool second)
		{
			// The half that Hallowed Wings leaves.
			if (Which(w, 45f, 40227, 40228) is not { } east || PlaceAt(w, "stack half", 52.5f) is not { } half)
				return null;

			// The farthest from Gaia: on the side across from where Spirit Taker brought her.
			var gaia = w.Keep("gaia side", static w => w.Object(Gaia) is { } her && MathF.Abs(her.At.X - 100f) > 4f ? her.At.X < 100f : Which(w, 45f, 40227, 40228)) ?? east;

			// In AsuMech either tank may go: the other one has left by now, or it's you.
			var side = east ? 1f : -1f;
			if (w.Practice && w.You.Tank)
			{
				static Vector2 Other(StratWorld w) => w.Party.Find(static p => p is { You: false, Tank: true })?.At ?? Center;
				var before = w.Keep<Vector2>("other tank", static w => Other(w)) ?? Center;
				var goes = w.Clock < 53.65f ? false : w.Keep<bool>("other tank goes", w => Vector2.Distance(Other(w), before) > 0.7f);
				return Go(goes == false);
			}

			// Some parties send the other tank: if they are already out there and you aren't, you stay in.
			var spot = SomberSpot(true, second, gaia ? 1f : -1f, half.Y < 100f);
			var taken = Vector2.Distance(w.You.At, spot) > 6f
				&& w.Party.Exists(p => p is { You: false, Tank: true, Dead: false } && Vector2.Distance(p.At, spot) < 4f);
			var baits = w.Position == MT && !taken;
			return Go(baits);

			// The second time right behind her, wherever she landed.
			StratCue Go(bool baits) => new(
				baits && second && w.Clock > 57.3f && w.Object(Gaia) is { } her && Vector2.Distance(her.At, Center) > 5f ? her.At + (Vector2.Normalize(her.At - Center) * 2f)
				: SomberSpot(baits, second, baits ? gaia ? 1f : -1f : side, half.Y < 100f), SomberWords(baits, second));
		}

		static StratCue? AkhMorn(StratWorld w, PartyPosition alone)
		{
			// One tank out there is enough, whoever it is.
			var taken = !w.Practice && w.Party.Exists(static p => p is { You: false, Tank: true, Dead: false } && Vector2.Distance(p.At, MornSpot(true)) < 2f);
			var mine = w.Position == (w.Practice ? MT : alone) && !taken;
			return new(MornSpot(mine), MornWords(mine));
		}

		// What you have, from the debuffs: they're there from the start, and the short ones go before the heads do.
		static CrystalDebuff? Debuff(StratWorld w) => w.Keep("crystal debuff", static w =>
			w.Has(Claw) ? w.Has(2463) ? CrystalDebuff.RedWind : w.Has(2462) ? CrystalDebuff.RedIce : null
			: !w.Has(Fang) ? null
			: w.Has(2460) ? CrystalDebuff.Eruption : w.Has(2461) ? CrystalDebuff.Water : w.Has(2454) ? CrystalDebuff.Holy
			: w.Has(2462) ? CrystalDebuff.BlueIce : (CrystalDebuff?)null);

		// The side of the last hourglasses: from their tethers, else from the eruption, who stands in the north next to them.
		static bool? Mirrored(StratWorld w) => w.Keep("crystal mirrored", static w =>
		{
			const uint LateGlass = 133;
			var link = w.Links.FindIndex(static l => l.Id == LateGlass && MathF.Abs(l.From.X - 100f) > 5f && MathF.Abs(l.From.Y - 100f) > 3f);
			if (link >= 0)
			{
				var from = w.Links[link].From - Center;
				return from.X * from.Y > 0f;
			}

			return w.Clock > 106.5f && w.Party.Find(static p => p.Statuses.ContainsKey(2460)) is { } eruption && MathF.Abs(eruption.At.X - 100f) > 6f
				? eruption.At.X < 100f
				: (bool?)null;
		});

		// The reds' sides: healers and tanks go west of the DPS, H2 first; from the first hourglasses on it's where they went.
		static int? Side(StratWorld w) => w.Keep("crystal side", static w =>
			w.Clock > 107.3f && MathF.Abs(w.You.At.X - 100f) > 6f ? w.You.At.X < 100f ? -1 : 1 : (int?)null)
			?? w.Keep("crystal side by list", static w => w.Whoever<int>(who =>
			{
				var debuff = w.Has(2463) ? 2463u : 2462u;
				PartyPosition[] order = [H2, H1, OT, MT, M1, M2, R1, R2];
				var first = Array.Find(order, p => who(p).Statuses.ContainsKey(Claw) && who(p).Statuses.ContainsKey(debuff));
				return first == w.Position ? -1 : 1;
			}));

		static Vector2? Pool(StratWorld w, CrystalDebuff has)
		{
			const uint Puddle = 0x1EBD41;
			var usual = CrystalPuddle(has);
			var near = w.Objects.FindAll(o => o.Id == Puddle && Vector2.Distance(o.At, usual) < 5f);
			near.Sort((a, b) => Vector2.DistanceSquared(a.At, usual).CompareTo(Vector2.DistanceSquared(b.At, usual)));
			return near.Count > 0 ? near[0].At : null;
		}

		StratCue? AtCrystals(StratWorld w)
		{
			if (Debuff(w) is not { } has || Mirrored(w) is not { } mirrored)
				return null;

			// AsuMech's party plays the fast one.
			var pops = fast || w.Practice;
			var red = has is CrystalDebuff.RedIce or CrystalDebuff.RedWind;
			var side = red ? Side(w) : 0;
			var busy = w.Has(red ? Claw : Fang);

			// With the slow dragon the winds take their heads later, as Splatoon shows it.
			if (side is not { } mine || (!pops && w.Clock >= WindsTurn && has == CrystalDebuff.RedWind && (busy || w.Clock < FirstWaveHalf)))
				return null;

			var waves = w.Started(40252);
			var first = waves.Count > 0 ? waves[0].At.X > 100f ? 1 : -1 : 0;
			var second = waves.Count > 1 ? waves[1].At.Y > 100f ? 1 : -1 : 0;
			var cue = CrystalMove(new(has, mine, mirrored), w.Position, w.Clock, w.You.At, Pool(w, has), first, second, busy);

			// Away from where the wind in your corner really stands.
			return cue is { Throw: not null } thrown && WindNear(w) is { } wind ? thrown with { Throw = PushFrom(wind, WindPush) } : cue;
		}

		static Vector2? WindNear(StratWorld w)
		{
			Vector2? near = null;
			foreach (var p in w.Party)
			{
				if (p is { You: false, Dead: false } && p.Statuses.ContainsKey(Claw) && p.Statuses.ContainsKey(2463)
					&& (near is not { } other || Vector2.Distance(p.At, w.You.At) < Vector2.Distance(other, w.You.At)))
					near = p.At;
			}

			return near;
		}

		// Splatoon's script shows where to go in the end, but not when: it is only taken down while Alxaal has a spot.
		StratLive Crystal(string key, float from, float to) => new(Crystals, key, Phase, from, to, AtCrystals)
		{
			Wrong = Scripts + "P4_Crystallize_Time",
			If = w => AtCrystals(w) != null,
		};

		// The dragon heads' hitboxes. Yours is the nearest one, once it's your turn: the ices' heads are still whole, the winds' were hit once and are half as big. Everyone else must stay out of
		// them.
		static List<Vector2[]> HeadBoxes(StratWorld w, bool yours)
		{
			const uint Head = 17836;
			const int Sides = 24;
			var heads = w.Objects.FindAll(static o => o.Id == Head && o.Radius > 0f);
			heads.Sort((a, b) => Vector2.DistanceSquared(a.At, w.You.At).CompareTo(Vector2.DistanceSquared(b.At, w.You.At)));
			var turn = w.Has(Claw) && Debuff(w) switch
			{
				CrystalDebuff.RedIce => true,
				CrystalDebuff.RedWind => w.Clock >= WindsTurn,
				_ => false,
			};
			var mine = Math.Min(turn ? 1 : 0, heads.Count);
			return (yours ? heads.GetRange(0, mine) : heads.GetRange(mine, heads.Count - mine)).ConvertAll(static head =>
			{
				var ring = new Vector2[Sides];
				for (var i = 0; i < Sides; i++)
					ring[i] = head.At + (At(360f * i / Sides, head.Radius) - Center);

				return ring;
			});
		}

		StratCue? LastTaker(StratWorld w)
		{
			// Everyone placed their return in the corner between the first two walls of water.
			var lights = w.Started(40252);
			if (lights.Count < 2)
				return null;

			var corner = Bearing(Center, lights[0].At + lights[1].At - Center);

			// R2's way there goes between two others. AsuMech's party runs from whoever comes near, and one of them ended up next to you.
			if (w.Practice && !na && w.Position == R2)
				return new(w.Keep("last taker", static w => (Vector2?)w.You.At) ?? w.You.At, "Stay, the others spread");

			// AsuMech's NA party makes room for you wherever you stand.
			return new(w.Practice && !na ? PracticeLastTaker(w.Position, corner) : LastTakerSpot(w.Position, corner), "Spread");
		}

		return
		[
			new(Rhai, "Bait", Phase, 5.2f, 19.5f, w => AtRhai(w, false)),
			new(Rhai, "Move", Phase, 19.5f, 23.5f, w => AtRhai(w, true)),
			new(Darklit, "Towers", Phase, 34.5f, 45.5f, Towers),
			new(Darklit, "Spirit Taker", Phase, 45.5f, 48.45f, Taker),
			new(Darklit, "Stacks", Phase, 48.45f, 52.6f, Waters),
			new(Darklit, "Somber 1", Phase, 52.6f, 56.6f, static w => Somber(w, false)),
			new(Darklit, "Somber 2", Phase, 56.6f, 60f, static w => Somber(w, true)),
			StratLive.Idle(Darklit, "Wait", Phase, 60f, 65.8f, Middle, "In the middle"),
			new(Morn, "Akh Morn", Phase, 65.8f, 74.9f, static w => AkhMorn(w, OT)),
			new(Morn, "Morn Afah", Phase, 74.9f, 81.6f, static _ => new(MornSpot(false), "Everyone stacks")),
			StratLive.Idle(Crystals, "Wait", Phase, 81.6f, 96.3f, Middle, "In the middle"),
			Crystal("Heads", 96.3f, 110.9f),
			Crystal("Dodge", 110.9f, HolyHits),
			Crystal("Gather", HolyHits, FirstWaveHalf),
			Crystal("Cross", FirstWaveHalf, SecondWaveKnown),
			Crystal("Cleanse", SecondWaveKnown, SecondWaveHalf),
			Crystal("Return", SecondWaveHalf, 129.3f),
			// Only the heads' hitboxes, next to whoever marks the spot.
			new(Crystals, "Head hitboxes", Phase, 96.3f, 129.3f, static _ => null)
			{
				Danger = static w => HeadBoxes(w, false),
				Touch = static w => HeadBoxes(w, true),
			},
			new(Crystals, "Last Spirit Taker", Phase, 129.6f, 134f, LastTaker),
			StratLive.Idle(Morn, "Wait", Phase, 143f, 148.2f, Middle, "In the middle"),
			new(Morn, "Akh Morn 2", Phase, 148.2f, 157.3f, static w => AkhMorn(w, MT)),
			new(Morn, "Morn Afah", Phase, 157.3f, 164.1f, static _ => new(MornSpot(false), "Everyone stacks")),

			// An AsuMech run of this phase whose place isn't known yet: they all begin in the middle.
			new(Rhai, "Bait", string.Empty, 0f, 20f, static w => w.Practice && w.Object(Fragment) != null ? new(Near(Center, w.Position), "Into the middle") : null),
		];
	}
}
