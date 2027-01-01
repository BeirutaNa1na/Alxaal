// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Alxaal's own marks in The Omega Protocol, P5 and P6.
internal static partial class TopStrats
{
	private const uint FinalMan = 15720;
	private const uint LateMan = 15721;
	private const uint LateWoman = 15722;
	private const uint BeetleOmega = 15724;
	private const uint AlphaOmega = 15725;

	// Omega-M in P5.
	private const uint OmegaDynamis = 15720;

	// Between the mechanics of P5: the tanks in front of him, everyone else behind him. AsuMech's runs begin before its clock is known.
	private static Vector2 DynamisHome(PartyPosition p) => Center + (p switch
	{
		PartyPosition.MT => new Vector2(-2f, -5f),
		PartyPosition.OT => new Vector2(2f, -5f),
		_ => new Vector2(0f, 7f),
	});

	private static List<StratLive> DynamisWaits()
	{
		const string Phase = "P5";
		return
		[
			new("P5 Dynamis", "Start", string.Empty, 0.3f, 12f, static w => w.Practice && w.Object(OmegaDynamis) != null && Vector2.Distance(w.You.At, DynamisHome(w.Position)) > 1f
				? new(DynamisHome(w.Position), IsTank(w.Position) ? "Your place at the boss" : "Behind Omega-M") : null),
			StratLive.Idle("P5 Dynamis Delta", "Behind Omega-M", Phase, 0f, 28f, static w => DynamisHome(w.Position), "Behind Omega-M"),
			StratLive.Idle("P5 Dynamis Sigma", "Behind Omega-M", Phase, 80.3f, 112f, static w => DynamisHome(w.Position), "Behind Omega-M"),
			StratLive.Idle("P5 Dynamis Sigma", "Behind Omega-M", Phase, 143f, 146.3f, static w => DynamisHome(w.Position), "Behind Omega-M"),
			StratLive.Idle("P5 Dynamis Omega", "Behind Omega-M", Phase, 172f, 200f, static w => DynamisHome(w.Position), "Behind Omega-M"),
		];
	}

	// Final Omega's screens, to its right and to its left.
	private const uint ScreensRight = 31638;
	private const uint ScreensLeft = 31639;

	// The arrows over things that turn.
	private const string TurnsRight = "turning_right";
	private const string TurnsLeft = "turning_left";

	// Whether you had this debuff at any time in this step. It's gone after the first of three hits.
	private static bool Had(StratWorld w, string name, uint status) => w.Keep(name, w => w.Has(status) ? true : (bool?)null) == true;

	private static bool? ScreenOf(StratPlayer p) => p.Statuses.ContainsKey(3452) ? true : p.Statuses.ContainsKey(3453) ? false : null;

	// --- Delta

	private static List<StratLive> LiveDelta(bool na)
	{
		const string Phase = "P5";
		const string Name = "P5 Dynamis Delta";
		const uint YellowFist = 15709;
		const uint BlueFist = 15710;
		const uint DefenseHit = 31528;
		const uint DefenseStatus = 2534;
		const uint SwivelRight = 31636;
		const uint SwivelLeft = 31637;
		uint[] blues = [3504, 1673, 3441, 3530];
		uint[] greens = [3440, 1672, 3503, 3529];

		// Everything as with the eye in the north, so Beetle Omega in the west. Not from the Optical Unit: until the tethers come it is still in the north from the end of P2, wherever the eye will be.
		float? Turned(StratWorld w) => w.Keep("delta turn", w =>
			Blue(w, w.You) != null && w.Objects.Find(static o => o.Id == BeetleOmega && Vector2.Distance(o.At, Center) > 14f) is { Id: not 0 } beetle ? Quarter(Bearing(Center, beetle.At) + 90f) : (float?)null);

		bool? Blue(StratWorld w, StratPlayer p) => w.Keep($"blue {p.Id}", _ =>
			Array.Exists(blues, p.Statuses.ContainsKey) ? true : Array.Exists(greens, p.Statuses.ContainsKey) ? false : (bool?)null);

		// Who is at the other end of your tether.
		static StratPlayer? Mate(StratWorld w)
		{
			var id = w.Keep("delta mate", static w =>
			{
				if (w.Tethers.Count == 0)
					return (ulong?)null;

				var close = w.Party.FindAll(p => !p.You && Vector2.Distance(p.At, w.Tethers[0]) < 0.5f);
				return close.Count == 1 ? close[0].Id : null;
			});
			return id is { } known ? w.Party.Find(p => p.Id == known) : null;
		}

		// The pairs choose their places themselves; from the fists on they are settled.
		int? Start(StratWorld w)
		{
			if (Turned(w) is not { } turn || Blue(w, w.You) is not { } blue || Mate(w) is not { } mate)
				return null;

			if (w.Clock > 36.1f && w.Shared("delta seat") is { } settled)
				return settled + (blue ? 0 : 4);

			var group = w.Party.FindAll(p => Blue(w, p) == blue);
			var lines = DeltaLines(na);
			return group.Count != 4 ? null
				: w.SharePairs("delta seat", mate, group, Turn(lines[blue ? 0 : 4], turn), Turn(lines[blue ? 1 : 5], turn), Turn(lines[blue ? 2 : 6], turn), Turn(lines[blue ? 3 : 7], turn)) + (blue ? 0 : 4);
		}

		// The inner pairs change places when a fist is the same color as that of the outer player on its side.
		int? Seat(StratWorld w) => w.Keep("delta place", w =>
		{
			if (w.Clock < 36.1f || Start(w) is not { } seat || Mate(w) is not { } mate || Turned(w) is not { } turn)
				return (int?)null;

			if ((seat & 2) != 0)
				return seat;

			var others = w.Party.FindAll(p => !p.You && p.Id != mate.Id && Blue(w, p) == seat < 4);
			var beside = Turn(DeltaLines(na)[seat ^ 2], turn);
			StratPlayer? fellow = null;
			foreach (var p in others)
			{
				if (fellow == null || Vector2.Distance(p.At, beside) < Vector2.Distance(fellow.At, beside))
					fellow = p;
			}

			return fellow == null || Fist(w, w.You) is not { } mine || Fist(w, fellow) is not { } theirs ? null : mine == theirs ? seat ^ 1 : seat;
		});

		static bool? Fist(StratWorld w, StratPlayer p)
		{
			var (yellow, nearest) = ((bool?)null, 6f);
			foreach (var thing in w.Objects)
			{
				if (thing.Id is YellowFist or BlueFist && Vector2.Distance(thing.At, p.At) is var away && away < nearest)
					(yellow, nearest) = (thing.Id == YellowFist, away);
			}

			return yellow;
		}

		StratCue? Arms(StratWorld w)
		{
			if (Seat(w) is not { } seat || Turned(w) is not { } turn)
				return null;

			if (DeltaArm(seat) is not { } arm)
				return new(Turn(DeltaMiddle(seat), turn), "Middle, bait the shield");

			var at = Turn(DeltaArms[arm], turn);
			bool Marked(string name) => w.MarkedAt(name, 40f).Exists(m => Vector2.Distance(m, at) < 6f);
			var clockwise = Marked(TurnsRight);
			return clockwise || Marked(TurnsLeft) ? new(Turn(DeltaBait(arm, clockwise), turn), "Bait the arm") : null;
		}

		// Final Omega looks at the middle from the east: its right is the eye's side, and the other one is safe.
		static float? Safe(StratWorld w) => w.Keep("delta screens", static w => w.Began(ScreensRight, 46f) ? 1f : w.Began(ScreensLeft, 46f) ? -1f : (float?)null);

		StratCue? Monitors(StratWorld w)
		{
			if (Seat(w) is not { } seat || Turned(w) is not { } turn || Safe(w) is not { } safe)
				return null;

			var hit = w.Has(DefenseStatus) || w.HitOnes(DefenseHit, 50f).Exists(static p => p.You);
			var screen = ScreenOf(w.You);
			var cue = new StratCue(Turn(DeltaMonitors(na, seat, hit, screen != null, safe), turn), DeltaMonitorWords(seat, hit, screen != null));
			return screen is { } right ? cue with { Look = ((safe > 0f ? 180f : 0f) + turn + (right ? 270f : 90f)) % 360f } : cue;
		}

		// The same for Beetle Omega, which looks at the middle from the west: its left is the eye's side.
		static float? Open(StratWorld w) => w.Keep("delta swivel", static w => w.Began(SwivelLeft, 58f) ? 1f : w.Began(SwivelRight, 58f) ? -1f : (float?)null);

		StratCue? Swivel(StratWorld w, bool end)
		{
			if (Seat(w) is not { } seat || Turned(w) is not { } turn || Open(w) is not { } open)
				return null;

			var (near, far) = (Had(w, "delta near", NearWorld), Had(w, "delta far", DistantWorld));
			return end ? new(Turn(DeltaEnd(seat, open), turn), seat is 6 or 7 ? "Break the last tether" : "Out of the way")
				: new(Turn(DeltaWorlds(seat, near, far, open), turn), DeltaWorldWords(seat, near, far));
		}

		return
		[
			new(Name, "Lines", Phase, 25f, 36.2f, w => Start(w) is { } seat && Turned(w) is { } turn ? new(Turn(DeltaLines(na)[seat], turn), DeltaWords(seat)) : null),
			new(Name, "Fists", Phase, 36.2f, 46.1f, w => Seat(w) is { } seat && Turned(w) is { } turn
				? new(Turn(DeltaReady(na, seat), turn), seat - (seat < 4 ? 0 : 4) != w.Shared("delta seat") ? "Swap with your partner" : "Stay on this side") : null),
			new(Name, "Laser", Phase, 46.1f, 47.8f, w => Seat(w) is { } seat && Turned(w) is { } turn
				? new(Turn(DeltaLanded(na, seat), turn), seat < 4 && (seat & 2) == DeltaEarly(na) ? "Break the tether, stack" : "Stack, out of the laser") : null),
			new(Name, "Arms", Phase, 47.8f, 53.3f, Arms),
			// Their arm still turns past the monitor's place.
			new(Name, "Monitors", Phase, 53.3f, 56f, w => Seat(w) is { } seat and > 3 && Turned(w) is { } turn && Safe(w) != null
				? new(Turn(Off(seat > 5 ? 9f : 0f, (seat > 5 ? 10f : 12f) * (seat % 2 == 0 ? -1f : 1f)), turn), "In, away from the arm") : null),
			new(Name, "Monitors", Phase, 53.3f, 61.5f, Monitors),

			// Both inner greens still hold their tether: it breaks once the first hits are over.
			new(Name, "Worlds", Phase, 61.5f, 66.8f, w => Seat(w) is { } seat and (4 or 5) && Turned(w) is { } turn && Open(w) != null ? new(Turn(Off(-9.5f, seat == 4 ? -9.5f : 9.5f), turn), "Wait, keep the tether") : null),
			new(Name, "Worlds", Phase, 61.5f, 74.4f, w => Swivel(w, false)),
			new(Name, "Last tether", Phase, 74.4f, 80.3f, w => Swivel(w, true)),
			.. DynamisWaits(),
		];
	}

	// --- Sigma

	private static List<StratLive> LiveSigma(bool na)
	{
		const string Phase = "P5";
		const string Name = "P5 Dynamis Sigma";
		const string Hello = "P5 Sigma: Hello, World";
		const string CannonMark = "lockon8_t0w";
		const uint SoloTower = 2013245;
		const uint PairTower = 2013246;

		static float? North(StratWorld w) => w.Keep("sigma north", static w =>
			w.Objects.Find(static o => o.Id == FinalMan && Vector2.Distance(o.At, Center) is > 16f and < 24f) is { Id: not 0 } omega ? Eighth(Bearing(Center, omega.At)) : (float?)null);

		static bool? Far(StratWorld w) => w.Keep("sigma far", static w => w.Has(RemoteGlitch) ? true : w.Has(MidGlitch) ? false : (bool?)null);

		static int? Sign(StratWorld w, StratPlayer p) => SignOf(w, p, 107f);

		static int Row(int sign) => Array.IndexOf(SignRows, sign);

		// Nothing says which of the two goes where: they agree by where they stand.
		int? Column(StratWorld w)
		{
			if (w.Clock > 118f && w.Shared("sigma column") is { } settled)
				return settled;

			return North(w) is { } north && Sign(w, w.You) is { } sign && Fellow(w, p => Sign(w, p)) is { } other
				? w.Share("sigma column", [w.You, other], -1, SigmaLine(na, Row(sign), true, north), SigmaLine(na, Row(sign), false, north)) : null;
		}

		// Your spot of the eight for the wave cannon.
		int? Place(StratWorld w) => w.Keep("sigma place", w =>
		{
			var marked = w.MarkedOnes(CannonMark, 118f);
			if (marked.Count != 6 || Column(w) is not { } column || Sign(w, w.You) is not { } sign)
				return (int?)null;

			bool Both(int kind) => marked.FindAll(p => Sign(w, p) == kind).Count == 2;
			var both = Both(sign);
			var leads = !Array.Exists(SignRows, s => s != sign && Both(s) == both && Row(s) < Row(sign));
			return SigmaPlace(na, both, leads, column == 0, marked.Exists(static p => p.You));
		});

		// Which way around the towers came: from Omega-M's side, or from the other one.
		static float? TowerNorth(StratWorld w) => w.Keep("sigma towers", static w =>
		{
			var seen = w.Objects.FindAll(static o => o.Id is SoloTower or PairTower && Vector2.Distance(o.At, Center) is > 14f and < 20f);
			if (North(w) is not { } north || Far(w) is not { } far || seen.Count < (far ? 5 : 6))
				return (float?)null;

			float Off(float from)
			{
				var off = 0f;
				foreach (var (bearing, _) in far ? FarTowers : CloseTowers)
				{
					var least = 180f;
					foreach (var o in seen)
						least = MathF.Min(least, MathF.Abs(Apart(Bearing(Center, o.At), from + bearing)));

					off += least;
				}

				return off;
			}

			return Off(north) <= Off(north + 180f) ? north : north + 180f;
		});

		StratCue? Towers(StratWorld w, float radius, string words) => Place(w) is { } place && TowerNorth(w) is { } from && Far(w) is { } far && North(w) is { } north
			? new(At(from + SigmaTower(far, place, north), radius), words) : null;

		// Omega-F, who jumped in from the side.
		static float? Woman(StratWorld w) => w.Keep("rear north", static w =>
			w.Objects.Find(static o => o.Id == FinalMan && Vector2.Distance(o.At, Center) is > 7f and < 13f) is { Id: not 0 } omega ? Eighth(Bearing(Center, omega.At)) : (float?)null);

		static bool? Clockwise(StratWorld w) => w.Keep("rear turn", static w => w.MarkedAt(TurnsRight, 143f).Count > 0 ? true : w.MarkedAt(TurnsLeft, 143f).Count > 0 ? false : (bool?)null);

		static SigmaRole? Role(StratWorld w) => Had(w, "sigma near", NearWorld) ? SigmaRole.NearHolder : Had(w, "sigma far world", DistantWorld) ? SigmaRole.FarHolder : w.You.Sign switch
		{
			Bind1Sign => SigmaRole.LeftArm,
			Bind2Sign => SigmaRole.RightArm,
			0 => SigmaRole.Far1,
			1 => SigmaRole.Near1,
			2 => SigmaRole.Near2,
			3 => SigmaRole.Far2,
			_ => null,
		};

		static StratCue? World(StratWorld w, bool late, bool end)
		{
			if (Role(w) is not { } role || Woman(w) is not { } north || Clockwise(w) is not { } clockwise)
				return null;

			if (end && role is SigmaRole.LeftArm or SigmaRole.RightArm)
			{
				// The binds agree on their sides themselves: usually the first one goes left. AsuMech's turn them with the laser.
				var fellow = role == SigmaRole.LeftArm ? SigmaRole.RightArm : SigmaRole.LeftArm;
				var taken = w.Party.Exists(p => !p.You && p.Sign is Bind1Sign or Bind2Sign && Vector2.Distance(p.At, SigmaEnd(role, clockwise, north)) < 6f);
				role = (w.Practice ? clockwise : taken) ? fellow : role;
			}

			// The laser turns ahead of near world's way.
			end &= role != SigmaRole.NearHolder || w.Clock > 162f;

			// She still changes her weapon until then.
			var legs = w.Objects.Exists(static o => o.Id == FinalMan && o.Form == OtherWeapon);
			return end ? new(SigmaEnd(role, clockwise, north), SigmaWords(role))
				: new(SigmaWait(role, clockwise, late && legs, north), !late ? "Out of the laser" : legs ? "In line with Omega-F" : "Stay");
		}

		return
		[
			new(Name, "Lines", Phase, 112f, 120.4f, w => Column(w) is { } column && North(w) is { } north && Sign(w, w.You) is { } sign
				? new(SigmaLine(na, Row(sign), column == 0, north), "Your sign's place") : null),
			new(Name, "Spread", Phase, 120.4f, 129.7f, w => Place(w) is { } place && Far(w) is { } far && North(w) is { } north
				? new(SigmaSpread(far, place, north), w.MarkedOnes(CannonMark, 118f).Exists(static p => p.You) ? "Marked: spread here" : "No mark: this spot") : null),
			new(Name, "Knockback", Phase, 132f, 138.2f, w => Towers(w, 1.8f, "Knockback to your tower") is { } cue ? cue with { Throw = PushFrom(Center, 13f) } : null),
			// Remote Glitch: your partner is in the tower across, and that is only far enough away from the walls.
			new(Name, "Towers", Phase, 138.2f, 142.2f, w => Towers(w, Far(w) == true ? 19f : 16.5f, "Your tower")),
			new(Hello, "Wait", Phase, 146.3f, 156.5f, static w => World(w, false, false)),
			new(Hello, "Omega-F", Phase, 156.5f, 160.2f, static w => World(w, true, false)),
			new(Hello, "Worlds", Phase, 160.2f, 167.6f, static w => World(w, true, true)),
		];
	}

	// --- Omega

	private static List<StratLive> LiveOmega()
	{
		const string Phase = "P5";
		const string Name = "P5 Dynamis Omega";
		const string Hello = "P5 Omega: Hello, World";
		const uint FrontFirst = 31643;
		const uint SidesFirst = 31644;

		// All four stand there from the start; the second pair can only be seen later. Kept: where Omega-F of the first pair is.
		static float? First(StratWorld w) => w.Keep("omega first", static w =>
		{
			var women = w.Objects.FindAll(static o => o.Id == LateWoman && Vector2.Distance(o.At, Center) > 5f);
			var seen = women.FindAll(static o => !o.Hidden);
			return seen.Count == 1 && w.Clock < 205f ? Bearing(Center, seen[0].At) : (float?)null;
		});

		static StratCue? Dodge(StratWorld w, int set)
		{
			if (First(w) is not { } first || w.Keep("omega cones", static w => w.Began(FrontFirst, 200f) ? true : w.Began(SidesFirst, 200f) ? false : (bool?)null) is not { } front)
				return null;

			var women = w.Objects.FindAll(static o => o.Id == LateWoman && Vector2.Distance(o.At, Center) > 5f);
			var index = women.FindIndex(o => MathF.Abs(Apart(Bearing(Center, o.At), first)) < 10f == (set == 0));
			if (index < 0)
				return null;

			var woman = women[index];
			var opposite = Center - (woman.At - Center);
			var man = w.Objects.Find(o => o.Id == LateMan && Vector2.Distance(o.At, opposite) < 4f);
			if (man.Id == 0)
				return null;

			// He holds the sword and she the staff, unless they changed. Remembered, as they are gone a moment before the hit.
			var (sword, staff) = w.Keep($"omega forms {set}", _ => ((bool, bool)?)(man.Form != OtherWeapon, woman.Form != OtherWeapon)) ?? default;
			var safe = OmegaSafe(Bearing(Center, woman.At), sword, staff, front == (set == 0));
			return new(OmegaDodge(safe, sword, staff), OmegaDodgeWords(sword, staff));
		}

		static bool Holds(StratWorld w, bool second, uint world) => w.Keep($"omega {world} {second}", w => w.Has(InLine[second ? 1 : 0]) && w.Has(world) ? true : (bool?)null) == true;

		static OmegaRole? Role(StratWorld w, bool second) => Holds(w, second, NearWorld) ? OmegaRole.NearHolder
			: Holds(w, second, DistantWorld) ? OmegaRole.FarHolder : w.You.Sign switch
			{
				Bind1Sign => OmegaRole.Bind1,
				Bind2Sign => OmegaRole.Bind2,
				>= 0 and <= 3 => (OmegaRole)((int)OmegaRole.Mark1 + w.You.Sign),
				_ => null,
			};

		static StratCue? World(StratWorld w) => Role(w, false) is { } role
			&& w.Keep("omega screens", static w => w.Began(ScreensRight, 219f) ? true : w.Began(ScreensLeft, 219f) ? false : (bool?)null) is { } east
			? new(OmegaWorldSpot(role, false, east, 0f), OmegaWords(role, false)) : null;

		static float? Beetle(StratWorld w) => w.Keep("omega beetle", static w =>
			w.Objects.Find(static o => o.Id == BeetleOmega && Vector2.Distance(o.At, Center) > 14f) is { Id: not 0 } beetle ? Quarter(Bearing(Center, beetle.At)) : (float?)null);

		// The party is marked again for the second round. Until someone's sign changed, the ones there are the old ones.
		static bool Marked(StratWorld w)
		{
			if (w.Keep("omega marked", static _ => (bool?)null) != null)
				return true;

			foreach (var p in w.Party)
			{
				var before = w.Keep($"omega sign {p.Id}", _ => (int?)p.Sign);
				if (p.Sign >= 0 && p.Sign != before)
					return w.Keep("omega marked", static _ => (bool?)true) == true;
			}

			return false;
		}

		static StratCue? Tethers(StratWorld w)
		{
			if (!Marked(w) || Beetle(w) is not { } beetle)
				return new(Center, "Middle");

			return Role(w, true) is { } role ? new(OmegaTether(role, beetle), role is OmegaRole.Bind1 or OmegaRole.Bind2 ? "Take a tether" : "Middle") : null;
		}

		return
		[
			// Its spots were outside of the arena, and there is no time to wait for them.
			new(Name, "1st", Phase, 200f, 214.4f, static w => Dodge(w, 0)) { Wrong = Scripts + "P5_Dynamis_Omega_Safe_Guide" },
			// The first cones land at 214.8 and the second ones at 218.8: from the wall to the middle takes three seconds.
			new(Name, "2nd", Phase, 214.4f, 219.4f, static w => Dodge(w, 1)) { Wrong = Scripts + "P5_Dynamis_Omega_Safe_Guide" },
			new(Hello, "First", Phase, 221f, 233.9f, World),
			new(Hello, "Tethers", Phase, 233.9f, 240f, Tethers),
			new(Hello, "Second", Phase, 240f, 251.9f, static w => Marked(w) && Beetle(w) is { } beetle && Role(w, true) is { } role
				? w.Clock < 245f && role is OmegaRole.Bind1 or OmegaRole.Bind2 && w.Links.Count > 0 && w.Tethers.Count == 0 ? new(OmegaTether(role, beetle), "Take a tether first")
				: new(OmegaWorldSpot(role, true, false, beetle), OmegaWords(role, true)) : null),
		];
	}

	// --- P6

	// Where AsuMech's bots stand together at the start of P6 and after the first Cosmo Dive.
	private static Vector2 BotCorner(bool na) => At(na ? 225f : 135f, 11f);

	// Which region's P6 to play. In practice it is the one of AsuMech's bots, seen from the corner they start in: its strat isn't always the one picked in Alxaal, and being on the other side for Cosmo
	// Dive wipes the party.
	private static bool PlaysNa(StratWorld w, bool na)
	{
		if (!w.Practice)
			return na;

		// Its run of the second Wave Cannon has only NAUR's.
		return w.Start > SecondCannon - 1f || (w.Keep("p6 corner", static w => Together(w, true) ? true : Together(w, false) ? false : (bool?)null) ?? na);

		static bool Together(StratWorld w, bool na) => w.Party.FindAll(p => !p.You && Vector2.Distance(p.At, BotCorner(na)) < 3.5f).Count >= 4;
	}

	private static List<StratLive> LiveP6(bool na, PartyPosition picked)
	{
		// The physical ranged, who is in the north for the limit break. In AsuMech always R1.
		PartyPosition Ranged(StratWorld w) => w.Practice ? R1 : picked;

		const string Phase = "P6";
		const string Arrow = "P6 Cosmo Arrow";
		const string Dive = "P6 Cosmo Dive";
		const string Flares = "P6 Unlimited Wave Cannon";
		const string Cannon = "P6 Wave Cannon";
		const string Meteor = "P6 Cosmo Meteor";
		const uint ArrowCast = 31651;
		const uint FlareCast = 31661;
		const string FlareMark = "all_at8s_0v";
		const float Again = 77f;
		const float Early = 0.6f;

		// The first lines go through the middle, or along the four sides.
		static bool? In(StratWorld w, float since) => w.Keep($"arrows {since}", w =>
		{
			var lines = w.Started(ArrowCast).FindAll(a => a.Start >= since);
			return lines.Count == 0 ? (bool?)null : MathF.Min(MathF.Abs(lines[0].At.X - Center.X), MathF.Abs(lines[0].At.Y - Center.Y)) < 3f;
		});

		// The first flare and the way around they go.
		static (float Free, float Way)? Flare(StratWorld w, float since) => w.Keep($"flares {since}", w =>
		{
			var flares = w.Started(FlareCast).FindAll(f => f.Start >= since);
			if (flares.Count < 2)
				return ((float, float)?)null;

			var start = Eighth(Bearing(Center, flares[0].At));
			var way = Apart(Eighth(Bearing(Center, flares[1].At)), start) > 0f ? 1f : -1f;
			return (start - (way * 45f), way);
		});

		StratCue? Arrows(StratWorld w, int hit) => In(w, 15f) is { } first && hit < ArrowWords(first).Length ? new(ArrowSpot(na, w.Position, first, hit), ArrowWords(first)[hit]) : null;

		// The second time: in the corners, and to the beams once the lines through the middle are over.
		StratCue? Corners(StratWorld w, bool beams)
		{
			if (In(w, 90f) is not { } first)
				return null;

			var spots = ArrowSpots(first);
			var hit = Math.Clamp((int)MathF.Ceiling((w.Clock + 0.4f - 29.6f - Again) / 2f), 0, spots.Length - 1);
			return hit >= (first ? 5 : 4) != beams ? null
				: beams ? new(CannonAgain(na, w.Position, spots[hit]), "Your beam")
				: new(CannonCorner(na, w.Position, first, hit), ArrowWords(first)[hit]);
		}

		// AsuMech's bots stay in their corner, where kills differ.
		Vector2 AfterDive(StratWorld w) => w.Practice && !IsTank(w.Position) ? Near(BotCorner(na), w.Position) : DiveSpot(na, w.Position, true);

		var steps = new List<StratLive> { new(Dive, "First", Phase, 39.6f, 44.8f, w => IsTank(w.Position) || w.Clock > 41f ? new(DiveSpot(na, w.Position, false), DiveWords(w.Position)) : null) };
		for (var i = 0; i < 8; i++)
		{
			var hit = i;
			steps.Add(new(Arrow, $"Hit {i + 1}", Phase, i == 0 ? 21.6f : 27.6f + (2f * i), 29.6f + (2f * i), w => Arrows(w, hit)));
		}

		steps.Add(new(Dive, "Autos", Phase, 44.8f, 49.6f, w => new(AfterDive(w), w.Position switch { MT => "Auto: stay close", OT => "Auto: farthest away", _ => "Between the tanks' spots" })));
		foreach (var since in (float[])[55f, 131.7f])
		{
			for (var i = 0; i < Puddles.Length; i++)
			{
				var puddle = i;

				// It counts where you stand as the next one begins.
				var drop = since + 10.7f + (2f * i);
				// Two seconds aren't enough to see the next spot first and then go: it shows a moment before you may leave.
				steps.Add(new(Flares, $"Puddle {i + 1}", Phase, i == 0 ? since + 1.6f : drop - 2f - Early, drop - Early, w => Flare(w, since) is var (free, way)
					? new(PuddleSpot(free, way, puddle), $"Puddle {puddle + 1}") { Lead = puddle == 0 ? null : Early + 0.05f } : null));
			}
		}

		steps.Add(new(Flares, "Clock", Phase, 75.7f - Early, 78.8f, w =>
		{
			// It lands three seconds after you dropped it: until then neither your spot nor the way there may touch it.
			var spot = ClockAt(na, w.Position);
			return Flare(w, 55f) is var (free, way) && (w.Clock < 77.2f || Away(PuddleSpot(free, way, Puddles.Length - 1), w.You.At, spot) < 7f)
				? new(PuddleSpot(free, way, Puddles.Length), "On, out of the last puddle")
				: new(spot, "Your spot for the beams");
		}));

		// How close the straight way between two spots comes to a third one.
		static float Away(Vector2 from, Vector2 one, Vector2 two)
		{
			var way = two - one;
			return Vector2.Distance(from, one + (way * Math.Clamp(Vector2.Dot(from - one, way) / MathF.Max(way.LengthSquared(), 0.01f), 0f, 1f)));
		}

		steps.Add(new(Cannon, "Beams", Phase, 78.8f, 84.1f, w => new(ClockAt(na, w.Position), "Your beam")));
		steps.Add(new(Cannon, "Stack", Phase, 84.1f, 90.4f, static w => new(CannonStack(w.Position), CannonWords(w.Position))));
		steps.Add(new(Cannon, "Corners", Phase, 98.6f, 114.6f, w => Corners(w, false)));
		steps.Add(new(Cannon, "Again", Phase, 112.6f, 117.7f, w => Corners(w, true)));
		steps.Add(new(Cannon, "Stack", Phase, 117.7f, 124.1f, static w => new(CannonStack(w.Position), CannonWords(w.Position))));

		// The party goes on to where the third of the flares was.
		steps.Add(new(Dive, "Second", Phase, 152.4f, 158.6f, w => Flare(w, 131.7f) is var (free, way) ? new(DiveAgain(w.Position, free + (way * 135f)), DiveWords(w.Position)) : null));
		steps.Add(new(Meteor, "Bait", Phase, 172.6f, 178f, static _ => new(Center, "Bait the puddles")));
		steps.Add(new(Meteor, "Spread", Phase, 178f, 184.1f, w => new(MeteorSpots[Array.IndexOf(MeteorOrder(na, Ranged(w)), w.Position)], "Spread here")));
		steps.Add(new(Meteor, "Flares", Phase, 190.1f, 201.2f, w =>
		{
			var marked = w.MarkedOnes(FlareMark, 184f);
			if (marked.Count != 3)
				return null;

			// AsuMech's bots each take the nearest wall, whatever the lineup.
			if (w.Practice && marked.Exists(static p => p.You) && w.Whoever<bool>(by => marked.Exists(m => m.Id == by(R1).Id)) is { } south)
			{
				float[] walls = south ? [0f, 90f, 270f] : [90f, 180f, 270f];
				return w.Share("flare walls", marked, -1, At(walls[0], 18.5f), At(walls[1], 18.5f), At(walls[2], 18.5f)) is { } wall ? new(At(walls[wall], 18.5f), "Flare: to the wall") : null;
			}

			var at = w.Whoever<Vector2>(by => MeteorEnd(na, Ranged(w), w.Position, Array.FindAll(Everyone, p => marked.Exists(m => m.Id == by(p).Id))));
			return at is { } spot ? new(spot, marked.Exists(static p => p.You) ? "Flare: to the wall" : "Stack") : null;
		}));

		// Until someone has a flare. One of the healers goes to the middle, and nothing tells which.
		steps.Add(new(Meteor, "Again", Phase, 184.1f, 194.5f, w => IsHealer(w.Position) ? null : new(MeteorSpots[Array.IndexOf(MeteorOrder(na, Ranged(w)), w.Position)], "Stay spread")));

		// The autos go to the closest and the farthest one.
		Vector2 Autos(PartyPosition p) => p switch
		{
			MT => At(0f, 7f),
			OT => At(na ? 120f : 102f, 15f),
			_ => Near(At(na ? 195f : 170f, 8.5f), p),
		};

		// Only for practice: with the bots.
		Vector2 Opening(PartyPosition p) => IsTank(p) ? Autos(p) : Near(BotCorner(na), p);

		string Words(StratWorld w) => w.Position switch { MT => "Auto: stay close", OT => "Auto: farthest away", _ => "Between the tanks" };
		steps.Add(new(Arrow, "Autos", string.Empty, 0f, 6f, w => w.Practice && w.Object(AlphaOmega) != null ? new(Opening(w.Position), Words(w)) : null));
		steps.Add(StratLive.Idle(Arrow, "Autos", Phase, 0f, 21.6f, w => Opening(w.Position), "Between the autos"));
		steps.Add(StratLive.Idle(Dive, "Autos", Phase, 49.6f, 56.6f, w => AfterDive(w), "Between the autos"));
		steps.Add(StratLive.Idle(Cannon, "Autos", Phase, 90.4f, 98.6f, w => Autos(w.Position), "Between the autos"));
		steps.Add(StratLive.Idle(Cannon, "Autos", Phase, 124.1f, 133.3f, w => Autos(w.Position), "Between the autos"));
		steps.Add(StratLive.Idle(Dive, "Autos", Phase, 158.6f, 172.6f, w => Flare(w, 131.7f) is var (free, way) ? w.Position switch
		{
			MT => At(free + (way * 135f) + 180f, 6.5f),
			OT => At(free + (way * 135f) + 255f, 15.5f),
			_ => Near(At(free + (way * 135f), 9f), w.Position),
		} : null, "Between the autos"));
		steps.Add(StratLive.Idle(Meteor, "End", Phase, 201.2f, 235f, w => Near(Center, w.Position), "Middle"));
		return steps;
	}
}
