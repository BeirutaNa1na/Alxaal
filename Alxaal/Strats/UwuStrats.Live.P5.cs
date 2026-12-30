// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Marks for P5: The Ultima Weapon.
internal static partial class UwuStrats
{
	private const string Weapon = "P5";
	private const uint SearingWindStatus = 1578;

	private static StratLive At5(string mechanic, string key, float from, float to, Func<StratWorld, StratCue?> cue) => new(mechanic, key, Weapon, from, to, cue);

	// --- Predation and Eruptions

	private readonly record struct Trio(Vector2 Pick, Vector2 One, Vector2 Two);

	// The three spots at the wall: as in the scene, for where the four stand now.
	private static Trio? Predation(StratWorld w) => w.Keep<Trio>("predation", static w =>
	{
		if (w.Object(Garuda) is not { } garuda || w.Object(Titan) is not { } titan || w.Object(Ifrit) is not { } ifrit || w.Object(UltimaWeapon) is not { } ultima
			|| Vector2.Distance(garuda.At, Center) is < 3f or > 6f || Vector2.Distance(titan.At, Center) < 14f
			|| Vector2.Distance(ifrit.At, Center) < 16f || Vector2.Distance(ultima.At, Center) < 14f)
			return null;

		var dash = Bearing(Center, ifrit.At);
		Trio? best = null;
		var least = float.MaxValue;
		foreach (var wall in (float[])[0f, 90f, 180f, 270f])
		{
			var middle = At(wall, 18f);
			if (Vector2.Distance(middle, garuda.At) < 20.5f || Vector2.Distance(middle, titan.At) < 10f)
				continue;

			// Near to where the party stands, then with the least way between the two.
			var start = Vector2.Distance(middle, Off(0f, -8f)) * 0.3f;
			for (var one = -7.6f; one <= 7.6f; one += 0.4f)
			{
				var first = Turn(Off(one, -18f), wall);
				if (Vector2.Distance(first, Center) > 19f || !OffLine(first, Center, dash, 9.8f) || !OffLine(first, Center, dash + 180f, 9.8f) || !OffLines(first, titan.At, titan.Bearing, FirstLines))
					continue;

				for (var two = -7.6f; two <= 7.6f; two += 0.4f)
				{
					var second = Turn(Off(two, -17.5f), wall);
					if (Vector2.Distance(second, ultima.At) < 14.8f || !OffLine(second, Center, wall, 5.6f) || !OffLines(second, titan.At, titan.Bearing, SecondLines))
						continue;

					var cost = start + MathF.Abs(one - two) + (0.2f * MathF.Abs(one));
					if (cost < least)
						(best, least) = (new Trio(middle, first, second), cost);
				}
			}
		}

		return best;
	});

	private static List<StratLive> LivePredation()
	{
		const string Trios = "P5 Ultimate Predation";
		const string Plumes = "P5 Eruptions";
		const string Between = "Between the plumes and the bombs";

		static StratCue? Bait(StratWorld w, float x, float z) =>
			w.Position is R1 or R2 ? new(Off(w.Position == R1 ? -x : x, z), "Bait the next Eruption") : null;

		static StratCue? Wall(StratWorld w, string text) => new(Tight(Off(0f, -18f), w.Position), text);

		static Vector2? Front(StratWorld w) => w.Position == MT ? Off(-1.5f, -10f) : w.Position is R1 or R2 ? Near(Off(0f, 8f), w.Position) : Near(Off(0f, -8f), w.Position);
		static Vector2? Halves(StratWorld w) => w.Position == MT ? Off(5f, -12f) : Tight(Off(-5f, -14f), w.Position);

		return
		[
			At5(Trios, "Pick", 30.3f, 33.6f, static w => Predation(w) is { } to ? new(Tight(to.Pick, w.Position), "This wall is out of Garuda's reach") : null),
			At5(Trios, "One", 33.6f, 38.8f, static w => Predation(w) is { } to ? new(Tight(to.One, w.Position), "Out of the dash and the first lines") : null),
			At5(Trios, "Two", 38.8f, 43.3f, static w => Predation(w) is { } to ? new(Tight(to.Two, w.Position), "Out of the second hits") { Flows = true } : null),
			At5(Trios, "Two", 43.4f, 46.2f, static w => Feathers(w, "predation feathers", 43.4f, Off(0f, w.Position is R1 or R2 ? 8f : -8f))),
			Rest(Trios, "Two", Weapon, 45.8f, 55.4f, Front, "Behind Ultima"),
			At5(Plumes, "Bait", 55.3f, 57.3f, static w => Bait(w, 4f, 15f)),
			At5(Plumes, "Bait", 57.3f, 59.5f, static w => Bait(w, 10.5f, 8.5f) is { } to ? to with { Flows = true } : null),
			At5(Plumes, "Bait", 59.5f, 61.4f, static w => Bait(w, 15f, -1f) is { } to ? to with { Flows = true } : null),
			At5(Plumes, "Bait", 61.4f, 63.4f, static w => Bait(w, 13f, -8.5f) is { } to ? to with { Flows = true } : null),
			At5(Plumes, "Between", 63.4f, 71.3f, static w => w.Practice || w.Position is R1 or R2 || w.Clock > 66f ? new(Tight(Off(0f, -8.9f), w.Position), Between) : null),
			At5(Plumes, "Wall", 71.3f, 73.3f, static w => Wall(w, "Out to the wall")),
			At5(Plumes, "Step", 73.3f, 75.7f, static w => w.Object(Titan) is { } titan && MathF.Abs(titan.At.X - Center.X) > 5f
				? new(Tight(Off(titan.At.X > Center.X ? 3.75f : -3.75f, -17.5f), w.Position), "A few steps to Titan's side") { Flows = true } : null),
			At5(Plumes, "Back", 75.7f, 78f, static w => Wall(w, "Back to the middle for the second hit")),
			// Twice where everyone stands: in and back out again, all together.
			At5(Plumes, "Back", 90.75f, 94.3f, static w => new(Tight(Off(w.Position == MT ? 5f : -5f, -7.5f), w.Position), "Move: feathers")),
			At5(Plumes, "Back", 94.3f, 96.8f, static w => Halves(w) is { } at ? new(at, "And back: feathers again") : null),
			Rest(Plumes, "Back", Weapon, 78f, 99f, Halves, "Your side of Ultima"),
		];
	}

	// --- Annihilation

	// The healer with Searing Wind, or whom Ifrit's howl goes for. Null: not known yet.
	private static PartyPosition? Searing(StratWorld w) => w.Keep<PartyPosition>("searing", static w =>
		w.Party.Find(static p => p.Statuses.ContainsKey(SearingWindStatus)) is { } on ? w.PositionOf(on) : null);

	// Ultima's cast before the plumes and the knockback that follow Annihilation when she isn't pushed under half in time. AsuMech plays that.
	private const uint Vulcan = 11133;
	private const float VulcanHits = 172.6f;

	// Ifrit's own, in the middle: from the usual places it throws just out of the arena or right to its edge.
	private const float IfritsBurst = 11.9f;

	// Whether Alxaal presses the player's knockback immunity now. It lasts 6s.
	public static bool Braces(StratWorld w) =>
		(w.Phase == Weapon && w.Clock is > VulcanHits - 3.5f and < VulcanHits && w.Began(Vulcan, 158f))
		|| (w.Phase == "P2" && w.Clock is > IfritsBurst - 3.5f and < IfritsBurst && w.Object(Ifrit) is { } ifrit && Vector2.Distance(ifrit.At, Center) < 6f);

	private static List<StratLive> LiveAnnihilation(UwuStratPicks picks)
	{
		const string All = "P5 Ultimate Annihilation";
		var melee = picks.Orbs == UwuOrbs.ThreeThreeOneOne;
		var both = picks.Orbs == UwuOrbs.TwoEach;

		bool Early(StratWorld w) => w.You.Tank || (melee && !w.Practice && w.Position == M1);

		// AsuMech's party gives the last two to the off tank, players to the main tank.
		bool Late(StratWorld w) => w.You.Tank && (both || w.Position == (w.Practice ? OT : MT));
		static bool Burning(StratWorld w) => w.You.Healer && w.You.Statuses.ContainsKey(SearingWindStatus);
		static Vector2 OnOrb(PartyPosition p) => p == MT ? Off(1.6f, -3.3f) : p == OT ? Off(2.7f, -4.4f) : Off(1.4f, -4.7f);
		static Vector2 North(StratWorld w) => Tight(Off(-0.8f, -17.5f), w.Position);
		static Vector2 Stack(StratWorld w) => Tight(Off(-6.5f, -7.5f), w.Position);
		static float? ToIfrit(StratWorld w) => w.Keep<float>("ifrit's side", static w =>
			w.Object(Titan) is { } titan && titan.At.Y > Center.Y + 5f && MathF.Abs(titan.At.X - Center.X) > 5f ? titan.At.X > Center.X ? -1f : 1f : null);

		StratCue? Orb(StratWorld w)
		{
			if (Early(w))
				return new(OnOrb(w.Position), "Into the orb once the others are out");

			return w.Position == R1 ? w.Clock < 119.2f ? new(Off(-1f, 6.5f), "Take the tether, away from the others") : new(Off(-8.5f, -3f), "Back to the others")
				: w.You.Healer ? Burning(w) ? new(Off(-3f, 14f), "Searing Wind: far away south")
				: w.Clock > 120.2f && Searing(w) != null ? new(North(w), "Out of Searing Wind") : new(Near(Off(-11f, 3f), w.Position), "Healers west: one of you gets Searing Wind")
				: new(Tight(Off(-6.5f, -12.5f), w.Position), "Out of the third weight");
		}

		StratCue? Move(StratWorld w) => w.Position == MT ? new(Off(-0.5f, -10f), "Move: feathers") : w.Position == OT ? new(Off(8.5f, -7.5f), "Move: feathers")
			: Burning(w) ? new(Off(0f, 17.5f), "Move: feathers. Far away from the others")
			: w.Position == R1 ? new(Off(-10.5f, -8f), "Move: feathers")
			: Early(w) ? new(Off(4.5f, -10.5f), "Move: feathers") : new(North(w), "Move: feathers");

		StratCue? Second(StratWorld w) => Early(w) ? w.Clock < 124.8f ? new(OnOrb(w.Position), "Into the second orb") : new(w.Position == MT ? Off(-1.5f, -15.5f) : w.Position == OT ? Off(1f, -16.5f) : North(w), "To the north wall")
			: Burning(w) ? new(Off(0f, 17.5f), "Searing Wind: stay far away")
			: w.Position == R1 && w.Clock < 125f ? new(Off(-10.5f, -8f), "Out of the orb's reach") : new(North(w), "Ifrit and the first lines miss here");

		StratCue? Lines(StratWorld w) => Burning(w) ? ToIfrit(w) is { } side ? new(Off(7.5f * side, 15f), "Between the lines, on Ifrit's side") : null
			: Late(w) ? new(w.Position == MT && both ? Off(7.5f, -12.2f) : Off(7.5f, -11f), "Where the first lines just hit")
			: new(w.You.Tank ? Off(-8.5f, -10f) : Tight(Off(-9.5f, -12.5f), w.Position), "Where the first lines just hit");

		StratCue? Last(StratWorld w) => Burning(w) ? new(Off(0f, 10.5f), "Take the tether, away from the others")
			: Late(w) ? new(OnOrb(w.Position), "Into the last two orbs") : new(Stack(w), "Out of the orbs' reach, off the storm");

		StratCue? MoveAgain(StratWorld w) => new(Burning(w) ? Off(5f, 11.5f) : Late(w) ? Off(6.5f, -9.5f) : w.Position == MT ? Off(-0.5f, -14.5f) : w.Position == OT ? Off(1f, -14.5f)
			: Tight(Off(-3.4f, -2.2f), w.Position), "Move: feathers");

		static Vector2? After(StratWorld w) => Burning(w) ? Off(0.5f, 11f) : w.Position == MT ? Off(0f, -7.7f) : w.Position == OT ? Off(7.3f, -3.7f) : Stack(w);

		return
		[
			At5(All, "Weight", 100.4f, 111.1f, static w => new(Tight(Off(-5.5f, -4.6f), w.Position), "Together on Ultima's southwest side")),
			At5(All, "Weight", 111.1f, 113.4f, static w => new(Tight(Off(2.5f, -3.9f), w.Position), "Out of the first weight")),
			At5(All, "Crush", 113.4f, 116.6f, static w => new(Tight(Off(-5.4f, -4.6f), w.Position), "Back out of the second: share Flaming Crush, stay inside")),
			At5(All, "Orb", 116.6f, 121.4f, Orb),
			At5(All, "Second", 121.4f, 123.4f, Move),
			At5(All, "Second", 123.4f, 124.8f, Second),
			At5(All, "North", 124.8f, 128.2f, Second),
			At5(All, "Lines", 128.2f, 131.4f, Lines),
			At5(All, "Last", 131.4f, 138.9f, Last),
			At5(All, "Last", 138.9f, 141.2f, MoveAgain),
			Rest(All, "Last", Weapon, 141.1f, 157.5f, After, "Off the storm"),
			// He is pushed under half before this. If not: once more a plume at the wall, a cone at the tank and a knockback.
			At5(All, "Last", 161.8f, 166.2f, static w => w.Began(Vulcan, 158f) || w.Casts.Exists(static c => c.Action == 11105) ? new(w.Position == MT ? Off(0f, -16f) : w.Position == OT ? Off(10.5f, -10.5f) : Tight(Off(-10.5f, -10.5f), w.Position), "Out of the plumes") : null),
			// The clock goes back to 157 as Suppression is cast; its own marks wait for that.
			At5(All, "Last", 166f, 177.8f, static w => w.Began(Vulcan, 158f) ? new(w.Position == MT ? Off(0.5f, -8.3f) : w.Position == OT ? Off(6.5f, -4.5f) : Tight(Off(-7.5f, -3.5f), w.Position), w.Clock < VulcanHits ? "Knockback immunity on" : "Off the storm") : null),
		];
	}

	// --- Suppression

	private enum Duty : byte
	{
		None,
		Eruption,
		Gaol,
		Song,
		Pillar,
	}

	private static Duty Suppressed(StratWorld w)
	{
		if (w.You.Tank)
			return Duty.None;

		if (w.ThrownAtYou(RockThrow, 168f) || w.ThrownAtYou(11116, 168f))
			return Duty.Gaol;

		if (w.MarkedOnes(SongMark, 160f).Exists(static p => p.You))
			return Duty.Song;

		// The first circles are drawn where they stand.
		var three = w.Keep<(ulong, ulong, ulong)>("eruptions", static w =>
		{
			var on = w.Casts.FindAll(static c => c.Action == 11098).ConvertAll(c =>
			{
				var near = 0ul;
				var least = 2.5f;
				foreach (var p in w.Party)
				{
					if (Vector2.Distance(p.At, c.At) < least)
						(near, least) = (p.Id, Vector2.Distance(p.At, c.At));
				}

				return near;
			});
			return on.Count == 3 ? (on[0], on[1], on[2]) : null;
		});
		if (three is { } ids && (ids.Item1 == w.You.Id || ids.Item2 == w.You.Id || ids.Item3 == w.You.Id))
			return Duty.Eruption;

		return w.Clock > 171.2f && three != null ? Duty.Pillar : Duty.None;
	}

	private static List<StratLive> LiveSuppression()
	{
		const string All = "P5 Ultimate Suppression";
		var east = Off(6.7f, 0f);

		static StratCue? Spread(StratWorld w)
		{
			if (w.You.Tank)
				return new(w.Position == MT ? Off(-5.2f, 8.1f) : Off(-5.8f, 7.6f), "In front of the sister: take the song");

			var spots = new Vector2[6];
			for (var i = 0; i < spots.Length; i++)
				spots[i] = At(270f + (18f * i), 18.5f);

			return w.Share("suppression", w.Party.FindAll(static p => !p.Tank), -1, spots) is { } mine ? new(spots[mine], "Spread along the wall") : null;
		}

		// The second circles lie on the way they came: as far as they let you. Null: the way is free.
		static Vector2? Around(StratWorld w)
		{
			var goal = Off(-8f, 10f);
			var circles = Hits(w).FindAll(static h => h.Left < 2f);
			bool Free(Vector2 to) => InTime(circles, w.You.At, to, 0f) && InTime(circles, w.You.At, to, 0.4f) && InTime(circles, w.You.At, to, 0.9f);
			if (Free(goal))
				return null;

			var held = w.Hold("around", at => Clear(circles, at, 0.2f), () =>
			{
				Vector2? best = null;
				for (var x = -8f; x <= 6f; x += 0.5f)
				{
					for (var z = -3f; z <= 12f; z += 0.5f)
					{
						var at = Off(x, z);
						if (Clear(circles, at, 0.6f) && Free(at) && (best is not { } known || Vector2.Distance(at, goal) < Vector2.Distance(known, goal)))
							best = at;
					}
				}

				return best;
			});
			return held ?? Tight(Off(2f, 2f), w.Position);
		}

		// After "Around the circles" they know where it goes: a second reaction is 0.3s too late for the song (AsuMech, 2026-12-29).
		static float? OnFrom(StratWorld w) => w.Clock > 172.2f ? 0.1f : null;

		static StratCue? Split(StratWorld w) => w.You.Tank ? null : Suppressed(w) switch
		{
			Duty.Song or Duty.Pillar when w.Clock < 173.4f && Around(w) is { } around =>
				new(around, "Around the circles") { Flows = true },
			Duty.Song => new(Tight(Off(-8f, 10f), w.Position), "Behind the tanks: they take the song") { Flows = true, Lead = OnFrom(w) },
			Duty.Pillar => new(Tight(Off(-8f, 10f), w.Position), "Light Pillar on you: behind the tanks") { Flows = true, Lead = OnFrom(w) },
			Duty.Eruption when w.Clock > 174.9f => new(Tight(Off(12f, -2f), w.Position), "The last Eruption away from the gaol") { Flows = true },
			Duty.Eruption or Duty.Gaol => new(Tight(Off(8f, 8f), w.Position), "Eruptions and gaol to the southeast") { Flows = true },
			_ => null,
		};

		static StratCue? ToGaol(StratWorld w) => Suppressed(w) switch
		{
			Duty.Gaol => null,
			Duty.Eruption => new(Tight(Off(6f, -5f), w.Position), "Out of the feathers"),
			Duty.Pillar => w.Clock < 179.75f ? new(Off(-12f, -2f), "Lead the pillars around: west") { Flows = true }
				: w.Clock < 181.5f ? new(Off(-4f, -7f), "North") { Flows = true }
				: w.Clock < 183.8f ? new(Off(6f, -5f), "Northeast") { Flows = true } : new(Off(6.25f, 0f), "Back to the others") { Flows = true },
			_ => new(Tight(Off(8f, 8f), w.Position), "To the gaol, out of the feathers"),
		};

		static StratCue? Together(StratWorld w) => Suppressed(w) switch
		{
			Duty.Gaol => null,
			Duty.Pillar when w.Clock < 185f => ToGaol(w),
			_ => new(Tight(Off(6f, 4f), w.Position), "Next to the gaol: break it"),
		};

		return
		[
			At5(All, "Spread", 160.1f, 168.85f, static w => w.Began(11090, 158f) ? null : Spread(w)),
			// Not before the first Eruptions are down, whatever the clock says: one aimed at someone on the way to the middle kills everybody there.
			At5(All, "Split", 168.85f, 172.2f, w => w.You.Tank ? null : !w.Began(11098, 164f) ? Spread(w)
				: Suppressed(w) != Duty.None && w.Clock > (Suppressed(w) is Duty.Song or Duty.Pillar ? 171.4f : 171.8f) ? Split(w) : new(Tight(Center, w.Position), "Together to the middle")),
			At5(All, "Split", 172.2f, 173.1f, w => w.You.Tank || Suppressed(w) != Duty.None ? null : new(Tight(Off(2f, 2f), w.Position), "On through the middle") { Flows = true }),
			At5(All, "Split", 172.2f, 177.1f, Split),
			At5(All, "Gaol", 177.1f, 179.2f, ToGaol),
			At5(All, "Gaol", 179.2f, 185f, Together),
			At5(All, "Lasers", 185f, 187.35f, w => new(Tight(east, w.Position), "East, out of the lasers")),
			At5(All, "Land", 187.35f, 189.6f, w => w.Position == MT ? new(Off(-5.5f, -7.2f), "Take Garuda's tether")
				: new(Tight(Off(7f, 5f), w.Position), "Out of the first lines")),
			At5(All, "Crush", 189.6f, 195.6f, w => w.Position == MT ? w.Clock < 193f ? new(Off(-5.5f, -7.2f), "Take Garuda's tether") : null
				: new(Tight(east, w.Position), "Back in: share Flaming Crush")),
			At5(All, "Crush", 195.6f, 198.2f, static w => Feathers(w, "last feathers", 195.5f, Off(7f, 5f))),
		];
	}

	// --- Boom and Roulette

	private static List<StratLive> LiveRoulette(UwuStratPicks picks)
	{
		const string Boom = "P5 Aetheric Boom";
		const string Wheel = "P5 Primal Roulette";
		const uint Vented = 11475;
		const uint Burned = 11476;
		const uint Landed = 11477;
		(uint Absorb, string Primal)[] primals = [(Vented, "Garuda"), (Burned, "Ifrit"), (Landed, "Titan")];
		var north = Off(0f, -17.5f);
		var corner = Off(-12f, -12.5f);

		// AsuMech's party always goes right.
		float Side(StratWorld w) => (w.Practice || picks.Boom == UwuBoom.Right ? 1f : -1f) * (w.You.Tank ? -1f : 1f);
		Vector2 On(StratWorld w, float x, float z) => Tight(Off(Side(w) * x, z), w.Position);

		// Which primal it is, how long ago he took it in, and where everyone stood before.
		(string Primal, float Since, string Before)? Now(StratWorld w)
		{
			(string Primal, float Since, float Start)? now = null;
			var before = string.Empty;
			var last = -1f;
			foreach (var (absorb, primal) in primals)
			{
				foreach (var (_, start) in w.Started(absorb))
				{
					if (start < 238f || start > w.Clock)
						continue;

					if (now is not { } known || start > known.Start)
					{
						if (now is { } older && older.Start > last)
							(before, last) = (older.Primal, older.Start);

						now = (primal, w.Clock - start, start);
					}
					else if (start > last)
						(before, last) = (primal, start);
				}
			}

			return now is { } it && it.Since < 21.7f ? (it.Primal, it.Since, before) : null;
		}

		StratCue? Turn3(StratWorld w, string key)
		{
			if (Now(w) is not { } now)
				return null;

			var from = now.Before == "Ifrit" ? corner : north;
			var other = from == north ? corner : north;

			// Garuda came second here only if Ifrit was first: then everyone waits for her feathers on the corner's side.
			var side = now.Primal == "Titan" && w.Began(Burned, 238f) ? corner : north;

			// The feathers fall where you are 2.6s after the next one is taken in: be on the way by then.
			float? lead = now.Before == "Garuda" && now.Since < 3.6f ? now.Since < 1.7f ? 0f : 0.6f : null;
			var (step, at, text) = now switch
			{
				// Her last feathers fall where everyone stands as the next one comes.
				{ Before: "Garuda", Since: < 1.7f } => ("Garuda in", At(Bearing(Center, side), 3.5f), "Stay in until Garuda's feathers"),
				{ Primal: "Titan", Since: < 3.6f } => ("Titan", from, "Titan: stay, then run from each weight"),
				{ Primal: "Titan", Since: < 6.6f } => ("Titan", other, "Out of the first weight: sprint"),
				{ Primal: "Titan", Since: < 9.6f } => ("Titan back", from, "Back out of the second"),
				{ Primal: "Titan", Since: < 16.3f } => ("Titan back", other, "Over again, out of the third"),
				{ Primal: "Titan" } => ("Titan back", north, "To the north wall"),
				{ Primal: "Ifrit", Since: < 5.8f } => ("Ifrit", north, "Ifrit: together for the Eruptions"),
				{ Primal: "Ifrit" } => ("Ifrit run", corner, "Sprint off the Eruptions and both dashes"),
				{ Since: < 0.9f } => ("Garuda", from, "Garuda: next to Wicked Wheel"),
				{ Since: < 8.7f } => ("Garuda", At(Bearing(Center, from), 10.5f), "Garuda: next to Wicked Wheel"),
				_ => ("Garuda in", At(Bearing(Center, from), 3.5f), "In right away, under the tornado"),
			};
			return step == key ? new(Tight(at, w.Position), text) { Lead = lead } : null;
		}

		StratLive Roulette(string key) => At5(Wheel, key, 238f, 312f, w => Turn3(w, key));

		return
		[
			At5(Boom, "Stand", 216f, 219.8f, w => new(On(w, 4f, w.You.Tank ? 3.7f : 4.3f), "Right beside Ultima: you get knocked outward") { Throw = PushFrom(Center, 8f) }),
			At5(Boom, "South", 219.9f, 224f, w => new(On(w, 9.5f, 6.5f), "Into the south orb")),
			At5(Boom, "North", 224f, 227.1f, w => new(On(w, 9.5f, -6.5f), "Into the north orb") { Flows = true }),
			At5(Wheel, "Ifrit", 227.1f, 243f, w => new(Tight(north, w.Position), "Together at the north wall")),
			Roulette("Titan"),
			Roulette("Titan back"),
			Roulette("Ifrit"),
			Roulette("Ifrit run"),
			Roulette("Garuda"),
			Roulette("Garuda in"),
			At5(Wheel, "Garuda in", 303.8f, 309f, w => Now(w) == null ? new(Tight(north, w.Position), "To the north wall") : null),
			Rest(Boom, "Stand", Weapon, 199f, 216.2f, w => On(w, 4f, w.You.Tank ? 3.5f : 4.5f), "Your side of Ultima"),
		];
	}
}
