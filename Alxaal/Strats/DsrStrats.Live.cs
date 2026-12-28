// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Alxaal's own marks in Dragonsong's Reprise, for the steps of the scenes with the same mechanic and key. The times are the timeline's
// phase clock; its P5 is the intermission, so the fifth to the seventh phase are P6 to P8 there. Checked against 8 EU and 8 NA kills.
internal static partial class DsrStrats
{
	// The names of the marks on players.
	private const string SlashMark = "lockon6_t0t";
	private const string LeapMark = "r1fz_skywl_s9x";
	private const string OneSword = "m0244trg_a1t";
	private const string TwoSwords = "m0244trg_a2t";
	private const string DiveMark = "bahamut_wyvn_glider_target_02tm";
	private const string BlueMark = "m0005sp_19o0t";
	private static readonly (string Mark, string Symbol)[] Symbols =
		[("r1fz_firechain_01x", "Circle"), ("r1fz_firechain_02x", "Triangle"), ("r1fz_firechain_03x", "Square"), ("r1fz_firechain_04x", "Cross")];

	private const uint ShieldBash = 25297;
	private const uint BashTether = 0x54;
	private const uint Adelphel = 12601;
	private const uint Janlenoux = 12632;
	private const uint Zephirin = 12592;
	private const uint Guerrique = 12637;
	private const uint Thordan = 12604;

	private const uint P3Nidhogg = 12605;
	private const uint OtherThordan = 12611;
	private const uint LeftEye = 12609;
	private const uint NidhoggDragon = 12612;
	private const uint HraesvelgrDragon = 12613;
	private const uint ScarletPrice = 13238;
	private const uint DragonKing = 12616;

	private const uint EyeOpens = 0x00020001;

	// Where AsuMech's party goes when nothing assigns it: the four slash marks by position, and the row for the dooms from left to right.
	private static readonly int[] SlashOrder = [1, 2, 0, 3];
	private static readonly PartyPosition[] PracticeRowNA = [H1, M1, R1, MT, OT, R2, M2, H2];
	private static readonly PartyPosition[] PracticeRowEU = [M1, OT, H1, MT, M2, R2, H2, R1];

	/// <summary>The steps Alxaal marks in the fight, in the order they're asked: the first one with a spot is shown.</summary>
	public static List<StratLive> Live(DsrStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		List<StratLive> all = [.. LiveP1(), .. LiveP2(na), .. LiveP3(na, picks.Hogg == DsrHogg.West), .. LiveP4(na), .. LiveP5(na), .. LiveP6(na), .. LiveP7(picks)];
		return StratLive.InOrder(all);
	}

	#region Reading the fight

	/// <summary>Which of two casts it is this time. Null: neither has begun.</summary>
	private static bool? Which(StratWorld w, float since, uint yes, uint no) => w.Began(yes, since) ? true : w.Began(no, since) ? false : null;

	/// <summary>Away from two gazes at once: opposite of the middle between them.</summary>
	private static float LookAway(Vector2 you, Vector2 first, Vector2 second)
	{
		var one = Bearing(you, first);
		return (one + (Apart(Bearing(you, second), one) / 2f) + 540f) % 360f;
	}

	/// <summary>Where the giant eye opened, clockwise from north.</summary>
	private static float? Eye(StratWorld w, float since) => w.Effect(EyeOpens, 0, 7, since) is { } place ? place * 45f : null;

	/// <summary>Your symbol for the chains and who else has it.</summary>
	private static (string Symbol, StratPlayer Other)? Chained(StratWorld w, float since)
	{
		foreach (var (mark, symbol) in Symbols)
		{
			var two = w.MarkedOnes(mark, since);
			if (two.Count == 2 && two.Exists(static p => p.You))
			{
				return (symbol, two[0].You ? two[1] : two[0]);
			}
		}

		return null;
	}

	#endregion

	#region P1

	private static List<StratLive> LiveP1()
	{
		const string Phase = "P1";
		const string Slash = "P1 Hyperdimensional Slash";
		const string Blade = "P1 Shining Blade";
		const string Chains = "P1 Holy Chains";
		const string Heart = "P1 Pure of Heart";
		const float LastHit = 66.3f;

		static StratCue? SlashAt(StratWorld w, bool second)
		{
			// The second four are the ones who weren't marked first: known as soon as the first lines went off.
			var first = w.MarkedOnes(SlashMark, 0f);
			if (first.Count < 4)
			{
				return null;
			}

			first = first[..4];
			var four = second ? w.Party.FindAll(p => !first.Exists(f => f.Id == p.Id)) : first;
			four.Sort((a, b) => w.PositionOf(a).CompareTo(w.PositionOf(b)));
			var usual = four.FindIndex(static p => p.You) is var you and >= 0 ? SlashOrder[you] : (int?)null;
			var place = w.Share($"slash {second}", four, usual, second ? SouthSlash : NorthSlash);
			return new(place is { } mine ? (second ? SouthSlash : NorthSlash)[mine] : SlashStack(w.Position, second), SlashWords(place != null, second));
		}

		static float? Lands(StratWorld w) => w.Keep("lands", static w =>
			w.Clock > 54f && w.Object(Adelphel) is { } him && Vector2.Distance(him.At, Center) > 17f ? Quarter(Bearing(Center, him.At)) : (float?)null);

		// Before his first dash he turns to where it goes.
		static float? Dash(StratWorld w) => Lands(w) is { } lands ? w.Keep("dash", w =>
		{
			if (w.Clock < 60.5f || w.Object(Adelphel) is not { } him)
			{
				return null;
			}

			var at = Quarter(Bearing(Center, him.At));
			var turned = Apart(him.Bearing, lands + 180f);
			return Vector2.Distance(him.At, Center) > 17f && MathF.Abs(Apart(at, lands)) is 90f ? at
				: MathF.Abs(turned) is > 25f and < 65f ? lands - (90f * MathF.Sign(turned)) : (float?)null;
		}) : null;

		static StratCue? Safe(StratWorld w)
		{
			if (Lands(w) is not { } lands || Dash(w) is not { } dash)
			{
				return null;
			}

			var hit = w.Clock > LastHit && OnYou(w);
			return new(BladeSafe(w.Position, lands, dash, hit), BladeWords(hit));
		}

		// Execution goes to the tank who didn't take the bash before.
		static bool OnYou(StratWorld w) => w.You.Tank
			&& (Bashed(w) is { } bashed ? !bashed : w.Holds(Adelphel));

		// AsuMech doesn't say whom an attack hit: there it's whoever has the tether at the end.
		static bool? Bashed(StratWorld w) => w.Keep("bashed", static w => w.HitOnes(ShieldBash, 0f).Find(static p => p.Tank) is { } tank ? (bool?)tank.You
			: w.Practice && w.Clock is > 22f and < 24f && w.Links.FindIndex(static l => l.Id == BashTether) is var i and >= 0
				&& w.Party.Find(p => p.Id == w.Links[i].To) is { Tank: true } last ? last.You : null);

		static float? Way(StratWorld w)
		{
			if (Chained(w, 79f) is not var (symbol, other))
			{
				return null;
			}

			return symbol != "Circle" ? ChainWay(w.Position, symbol)
				: w.Keep("circle", w => w.Clock > 86f ? w.You.At.X < 100f : (bool?)null) is { } west ? west ? 270f : 90f
				: w.Share("circles", [w.You, other], EastCircle(w.Position, w.PositionOf(other)) ? 1 : 0, At(270f, 2f), At(90f, 2f)) == 0 ? 270f : 90f;
		}

		static bool EastCircle(PartyPosition you, PartyPosition other) =>
			(you is M1 or M2) == (other is M1 or M2) ? you < other : you is M1 or M2;

		StratLive Home(string mechanic, string key, float from, float to) => StratLive.Idle(mechanic, key, Phase, from, to, static w => Base(w.Position), "At the boss");

		StratLive Cone(int now, float from, float to) => new(Heart, Places[now], Phase, from, to, w => new(PrisonSpot(w.Position, now), PrisonWords(w.Position, now)));

		return
		[
			// The tether starts on someone in the party: he walks into it and back.
			new("P1 Empty / Full Dimension", "First", Phase, 13f, 23.8f, static w => w.Position == OT && w.Links.FindIndex(static l => l.Id == BashTether) is var i and >= 0
				&& w.Links[i] is var (_, from, to) && w.Party.Find(p => p.Id == to) is { Tank: false } holder ? new((from + holder.At) / 2f, "Take the tether") : null),
			Home("P1 Empty / Full Dimension", "Start", 1f, 18f),
			new("P1 Empty / Full Dimension", "First", Phase, 18f, 29.2f, static w =>
			{
				_ = Bashed(w);
				// AsuMech's tank walks to where the tether is now, so nobody moves it until he has it.
				return new(w.Practice && !IsTank(w.Position) && w.Clock < 20.4f ? Base(w.Position) : BashSpot(w.Position), BashWords(w.Position));
			}),
			Home(Slash, "Before", 29.6f, 38f),
			new(Slash, "First", Phase, 38f, 45.4f, static w => SlashAt(w, false)),
			new(Slash, "Second", Phase, 45.4f, 52.5f, static w => SlashAt(w, true)),
			Home(Blade, "Before", 52.8f, 54.4f),
			new(Blade, "Start", Phase, 54f, 60.4f, static w => Lands(w) is { } lands ? new(BladeStart(w.Position, lands), "Knockback from here") { Throw = BladeThrow(w.Position, lands) } : null),
			new(Blade, "Safe", Phase, 60.4f, LastHit, Safe),
			new(Blade, "Last hit", Phase, LastHit, 69.2f, Safe),
			Home(Chains, "Before", 69.8f, 79f),
			new(Chains, "Start", Phase, 79f, 86.6f, static w => Way(w) is { } way && Chained(w, 79f) is var (symbol, _) ? new(ChainStart(way), ChainWords(symbol)) { Throw = ChainEnd(way) } : null),
			new(Chains, "End", Phase, 86.6f, 88.5f, static w => Way(w) is { } way ? new(ChainEnd(way), "Alone, break the chain") : null),
			Home("P1 Empty / Full Dimension", "Before", 89.3f, 98.3f),
			new("P1 Empty / Full Dimension", "Second", Phase, 98f, 104.8f, static w =>
				Which(w, 95f, 25307, 25306) is { } full ? new(DimensionSpot(w.Position, full), DimensionWords(full)) : null),
			Home(Heart, "Before", 105.2f, 109f),
			Cone(0, 111f, 125.3f),
			Cone(1, 125.3f, 130.2f),
			Cone(2, 130.2f, 135.3f),
			Cone(3, 135.3f, 140.6f),
			new(Heart, "Last puddles", Phase, 140.6f, 145.6f, static w => new(PrisonSpot(w.Position, 4), IsTank(w.Position) ? "Drop your puddle" : "Wait behind him")),
			new(Heart, "Last puddles", Phase, 145.6f, 149f, static w => new(PrisonSpot(w.Position, 5), "Off the puddles")),
		];
	}

	#endregion

	#region P2

	private static List<StratLive> LiveP2(bool na)
	{
		const string Phase = "P2";
		const string Mercy = "P2 Ascalon's Mercy Concealed";
		const string Strength = "P2 Strength of the Ward 1";
		const string Leap = "P2 Strength of the Ward 2";
		const string Plunge = "P2 Sanctity of the Ward 1";
		const string Meteor = "P2 Sanctity of the Ward 2";
		const string Swing = "P2 Broad Swing";
		const uint Dragoons = 25556;
		const uint FirstTowers = 29564;

		// The cones go to where everyone stood when his cast ended.
		static StratCue? OutOfCones(StratWorld w, bool second)
		{
			var key = second ? "turn" : "move";
			return w.Keep(key, static w => (Vector2?)MercyMove(w.You.At, w.Party.FindAll(static p => !p.Dead).ConvertAll(static p => Bearing(Center, p.At)))) is { } at
				? new(at, "Out of the cones")
				: null;
		}

		static float? FreeLine(StratWorld w) => w.Keep("free line", static w =>
		{
			var lines = w.Casts.FindAll(static c => c.Action == Dragoons).ConvertAll(static c => Eighth(Bearing(Center, c.At)) % 180f);
			return lines.Count < 3 ? null : (float?)Array.Find([0f, 45f, 90f, 135f], line => !lines.Contains(line));
		});

		static Vector2? Rings(StratWorld w) => w.Keep("guerrique", static w => w.Object(Guerrique)?.At);

		StratCue? Spread(StratWorld w) => FreeLine(w) is { } free && Rings(w) is { } guerrique ? new(StrengthSpread(na, w.Position, free, guerrique), "Spread here") : null;

		StratCue? In(StratWorld w) => FreeLine(w) is not { } free || Rings(w) is not { } guerrique ? null
			: w.Clock < 44.9f ? new(StrengthWait(na, w.Position, free, guerrique), "Wait for his ring")
			: new(StrengthBait(w.Position, free), "In, stack");

		static float? Land(StratWorld w) => w.Keep("land", static w =>
			w.Clock > 50.8f && w.Object(Thordan) is { } him && Vector2.Distance(him.At, Center) > 18f ? Eighth(Bearing(Center, him.At)) : (float?)null);

		// AsuMech's NA tanks start the other way round.
		PartyPosition Paladin(StratWorld w) => na && w.Practice ? Partner(w.Position) : w.Position;

		StratCue? Leaps(StratWorld w, int step)
		{
			if (Land(w) is not { } land)
			{
				return null;
			}

			if (IsTank(w.Position))
			{
				return new(LeapTank(Paladin(w), land, step > 0), LeapWords(true, false, step));
			}

			var marked = w.MarkedOnes(LeapMark, 48f);
			if (marked.Count < 3)
			{
				return null;
			}

			var yours = marked.Exists(static p => p.You);
			var group = yours ? marked : w.Party.FindAll(p => !p.Tank && !marked.Contains(p));
			var spots = step == 2 ? LeapTowers(land, yours) : LeapSpots(land, yours);
			return w.Share($"leap {step}", group, spots) is { } place ? new(spots[place], LeapWords(false, yours, step)) : null;
		}

		// As soon as the tethers are there: into the one of the paladin next to you, then across with it.
		StratCue? Tether(StratWorld w)
		{
			if (Land(w) is not { } land || !IsTank(w.Position))
			{
				return null;
			}

			var start = LeapTank(Paladin(w), land, false);
			var ties = w.Links.FindAll(static l => l.Id == BashTether);
			if (ties.Count == 0)
			{
				return null;
			}

			ties.Sort((a, b) => Vector2.Distance(a.From, start).CompareTo(Vector2.Distance(b.From, start)));
			var (_, from, to) = ties[0];
			var taken = w.Keep("bash taken", _ => to == w.You.Id ? true : (bool?)null) == true;
			var at = taken || w.Party.Find(p => p.Id == to) is not { } holder ? LeapTank(Paladin(w), land, true) : from + (Vector2.Normalize(holder.At - from) * 4.5f);
			return new(at, "Take the tether, then to his side") { Flows = true };
		}

		static float? DarkKnight(StratWorld w) => w.Keep("dark knight", static w =>
			w.Clock > 102.5f && w.Object(Zephirin) is { } him && Vector2.Distance(him.At, Center) > 10f ? Eighth(Bearing(Center, him.At)) : (float?)null);

		static bool? Clockwise(StratWorld w) => w.Keep("paladins", static w =>
			w.Clock > 102.5f && w.Object(Adelphel) is { } him && MathF.Abs(MathF.Abs(him.At.X - 100f) - 5f) < 2f ? him.At.X > 100f : (bool?)null);

		// The spheres of the second charge land either where you start or where you dodge to: then you go once they are gone.
		static bool SpheresFirst(StratWorld w) => DarkKnight(w) is { } knight && Clockwise(w) is { } clockwise
			&& MathF.Abs(((knight + (clockwise ? 0f : 90f)) % 180f) - 45f) < 1f;

		static StratCue? Plunges(StratWorld w, bool dodge)
		{
			if (DarkKnight(w) is not { } knight || Clockwise(w) is not { } clockwise
				|| w.MarkedOnes(OneSword, 100f) is not [var one, ..] || w.MarkedOnes(TwoSwords, 100f) is not [var two, ..])
			{
				return null;
			}

			var away = w.Keep("away", w => w.Whoever<bool>(who =>
			{
				PartyPosition Place(StratPlayer player) => Array.Find(Everyone, p => who(p).Id == player.Id);
				return PlungeAway(w.Position, Place(one), Place(two));
			}));
			if (away is not { } far)
			{
				return null;
			}

			var at = PlungeSpot(w.Position, knight, far, clockwise ? 1f : -1f, dodge);
			return new(at, PlungeWords(far, dodge))
			{
				Look = w.Clock < 113.2f && w.Object(Thordan) is { } thordan && Eye(w, 98f) is { } eye ? LookAway(at, thordan.At, At(eye, 23.5f)) : null,
			};
		}

		// Who has which meteor and where the first towers are. By position, so it needs everyone's.
		static MeteorPlan? Meteors(StratWorld w, bool towers)
		{
			var hit = w.Party.FindAll(static p => p.Statuses.ContainsKey(Prey)).ConvertAll(w.PositionOf);
			if (w.Keep("meteors", _ => hit.Count == 2 && w.KnowsAll ? (hit[0], hit[1]) : ((PartyPosition, PartyPosition)?)null) is not var (one, two))
			{
				return null;
			}

			var walls = new Dictionary<float, float[]>();
			var middle = new List<float>();
			var all = w.Started(FirstTowers);
			if (towers && all.Count < 8)
			{
				return null;
			}

			foreach (var (at, _) in towers ? all : [])
			{
				var way = Bearing(Center, at);
				if (Vector2.Distance(at, Center) < 12f)
				{
					middle.Add(Eighth(way));
					continue;
				}

				var quarter = Quarter(way);
				walls[quarter] = [.. walls.GetValueOrDefault(quarter, []), MathF.Round(Apart(way, quarter) / 30f) * 30f];
			}

			foreach (var list in walls.Values)
			{
				Array.Sort(list, static (a, b) => TowerOrder(a).CompareTo(TowerOrder(b)));
			}

			return towers && walls.Count < 4 ? null : new MeteorPlan([one, two], walls, [.. middle]);
		}

		static StratCue? Run(StratWorld w)
		{
			if (Meteors(w, true) is not { } plan)
			{
				return null;
			}

			// AsuMech throws you out a little earlier: straight on to the tower, out of the fire.
			if (w.Practice && w.Clock > 145.6f && !plan.Runs(w.Position) && !plan.Wall(w.Position))
			{
				return new(plan.SecondTower(w.Position, w.Practice), "Your tower");
			}

			// A step ahead of where to be now, so that the comets fall behind you.
			var part = Math.Clamp((w.Clock + 0.8f - 135.2f) / 11.8f, 0f, 1f);
			return new(plan.Run(w.Position, part), plan.RunWords(w.Position)) { Around = plan.Runs(w.Position) ? 14f : 0f, Throw = plan.Throw(w.Position, w.Practice) };
		}

		static StratCue? Swings(StratWorld w, bool second, bool side)
		{
			var since = second ? 181.5f : 173f;
			if (w.Cast(25536, 25537) is { } cast && w.Clock > since)
			{
				_ = w.Keep($"swing {second}", _ => ((Vector2, float, bool)?)(cast.At, cast.Bearing, cast.Action == 25536));
			}

			if (w.Keep($"swing {second}", static _ => ((Vector2, float, bool)?)null) is not var (at, faces, right))
			{
				return null;
			}

			var way = side ? faces + (right ? 60f : -60f) : faces + 180f;
			return new(Near(at + (At(way, side ? 4f : 2.5f) - Center), w.Position), side ? "Where he hit first" : "Behind him");
		}

		return
		[
			// AsuMech's run has no clock before his first cast.
			new(Mercy, "Bait", string.Empty, 0.3f, 15f, static w => w.Practice && w.Object(Thordan) != null ? new(MercyBait(w.Position), w.Position == MT ? "Turn him north" : "Stack behind him") : null),
			new(Mercy, "Bait", Phase, 0f, 12.2f, static w => new(MercyBait(w.Position), w.Position == MT ? "Keep him north" : "Stack behind him")),
			new(Mercy, "Move", Phase, 12.2f, 14.2f, static w => OutOfCones(w, false)),
			StratLive.Idle(Strength, "Before", Phase, 14.6f, 36.5f, static w => MercyBait(w.Position), "Around him"),
			new(Strength, "Spread", Phase, 35f, 43.1f, Spread),
			new(Strength, "Bait", Phase, 43.1f, 47.9f, In),
			new(Strength, "Turn", Phase, 47.9f, 50.2f, static w => OutOfCones(w, true)),
			new(Leap, "Tether", Phase, 53f, 59.9f, Tether),
			new(Leap, "Start", Phase, 50.4f, 57f, w => Leaps(w, 0)),
			new(Leap, "Cross", Phase, 57f, 59.7f, w => Leaps(w, 1)),
			new(Leap, "Towers", Phase, 59.7f, 63.2f, w => Leaps(w, 2)),
			StratLive.Idle(Plunge, "Before", Phase, 63.6f, 105f, static w => w.Position == MT ? Off(0f, 6f) : w.Position == OT ? Off(-5.6f, 0.4f) : Near(Off(0f, -5.5f), w.Position)),
			new(Plunge, "Start", Phase, 103f, 115.6f, static w => Plunges(w, false)),
			new(Plunge, "Dodge", Phase, 115.6f, 118.9f, static w => Plunges(w, w.Clock > 116.4f || !SpheresFirst(w))),
			new(Meteor, "Meteors", Phase, 119f, 130.9f, static w => Meteors(w, false) is { } plan ? new(MeteorHome(plan.Side[w.Position], w.Position), plan.SwapWords(w.Position)) : null),
			new(Meteor, "Pairs", Phase, 119f, 130.9f, static w => new(MeteorHome(HomeCardinal(w.Position), w.Position), "Your pair's spot")),
			new(Meteor, "Towers", Phase, 130.9f, 134.4f, static w => Meteors(w, true) is { } plan ? new(plan.Soak(w.Position), "Your tower") : null),
			// The first comet falls 0.4s after the towers, and the next one has to be 5 yalms further on.
			new(Meteor, "Run", Phase, 134.4f, 146.4f, Run),
			new(Meteor, "Second towers", Phase, 146.4f, 148.6f, static w => Meteors(w, true) is { } plan ? new(plan.SecondTower(w.Position, w.Practice), "Your tower") : null),
			StratLive.Idle(Swing, "Before", Phase, 149.2f, 173.4f, static w => w.Position == MT ? Off(0f, -13f) : Near(Off(0f, -4.2f), w.Position)),
			new(Swing, "Behind", Phase, 173f, 178.9f, static w => Swings(w, false, false)),
			new(Swing, "Side", Phase, 178.9f, 180.9f, static w => Swings(w, false, true)),
			new(Swing, "Behind again", Phase, 181.5f, 187.3f, static w => Swings(w, true, false)),
			new(Swing, "Side again", Phase, 187.3f, 189.4f, static w => Swings(w, true, true)),
		];
	}

	// The tower on the cardinal comes first, then the one clockwise of it.
	private static float TowerOrder(float way) => MathF.Abs(way) - (way > 0f ? 1f : 0f);

	#endregion

	#region P3

	private static List<StratLive> LiveP3(bool na, bool west)
	{
		const string Phase = "P3";
		const string Grace = "P3 Dive from Grace";
		const string Four = "P3 Four towers";
		const uint Landing = 26385;
		const uint SoulTether = 0x54;

		// How AsuMech's party stands apart in one place.
		static Vector2 BotApart(PartyPosition p) => new Vector2(((int)p % 3) - 1, ((int)p / 3) - 1) * 0.5f;

		static Vector2 Around(StratWorld w) => w.Position == MT ? Off(0f, -6f) : Near(Off(0f, 6f), w.Position);

		static int? Number(StratWorld w, StratPlayer p) => w.Keep($"number {p.Id}", _ => Array.FindIndex(InLine, p.Statuses.ContainsKey) is var i and >= 0 ? i : (int?)null);

		static uint? Dive(StratWorld w, StratPlayer p) => w.Keep($"dive {p.Id}", _ => p.Statuses.ContainsKey(DiveUp) ? DiveUp
			: p.Statuses.ContainsKey(DiveDown) ? DiveDown : p.Statuses.ContainsKey(DiveCircle) ? DiveCircle : (uint?)null);

		// Your number and place. Without arrows you claim a place by standing there; everyone goes back to theirs after the stack.
		(int Number, int Place)? Yours(StratWorld w)
		{
			if (Number(w, w.You) is not { } number || Dive(w, w.You) is not { } dive)
			{
				return null;
			}

			var line = w.Party.FindAll(p => Number(w, p) == number);
			if (ArrowPlace(dive, line.Exists(p => Dive(w, p) is DiveUp or DiveDown), west) is { } place)
			{
				return (number, place);
			}

			ReadOnlySpan<Vector2> spots = number == 1 ? EvenSpots : OddSpots;
			var open = w.Clock < 23f || number switch { 0 => w.Clock < 27.9f, 1 => w.Clock is > 31f and < 37.8f, _ => w.Clock is > 33f and < 35f };
			return (open ? w.Share($"line {number}", line, spots) : w.Shared($"line {number}")) is { } pick ? (number, number == 1 ? pick * 2 : pick) : null;
		}

		// Your tower of a line: where it is about to land, before that where it should.
		Vector2? Mine(StratWorld w, int line)
		{
			if (Yours(w) is not var (number, place) || TakesTower(line, number, place) is not (>= 0 and var side))
			{
				return null;
			}

			var plan = DiveSpot(line, side);
			foreach (var (at, start) in w.Started(Landing))
			{
				if (start > 30f + (line * 10f) && start < 40f + (line * 10f) && Vector2.Distance(at, plan) < 6f)
				{
					return at;
				}
			}

			return plan;
		}

		StratCue? Drop(StratWorld w, int line, string others) => Yours(w) is not var (number, place) ? null
			: number == line ? new(DiveSpot(line, place), FaceWords(Dive(w, w.You) ?? DiveCircle, west)) { Look = Dive(w, w.You) == DiveCircle ? null : west ? 270f : 90f, Exact = true }
			: new(DiveNorth(w.Position), others);

		StratCue? Wheel(StratWorld w, int line, bool second)
		{
			if (Yours(w) is null || Which(w, line == 0 ? 15f : 38f, 26387, 26386) is not { } lash)
			{
				return null;
			}

			var tower = Mine(w, line);
			var inside = lash != second;
			return new(DiveWheel(w.Position, tower, inside), WheelWords(tower != null, inside, second));
		}

		StratCue? Bait(StratWorld w, int line) => Mine(w, line) is { } at ? new(Beyond(at, 4f), "Bait outwards") : null;

		// How many each of the four towers asks for, from the northeast clockwise.
		static int? Tower(StratWorld w) => w.Keep("tower", static w =>
		{
			var need = new int[4];
			for (var many = 1u; many <= 4; many++)
			{
				foreach (var (at, _) in w.Started(26390 + many))
				{
					need[(int)(Bearing(Center, at) / 90f) % 4] = (int)many;
				}
			}

			return Array.TrueForAll(need, static n => n > 0) && need[0] + need[1] + need[2] + need[3] == 8 ? TakeTowers(need)[w.Position] : (int?)null;
		});

		// Where AsuMech's party waits for the four towers. From the east the way there crosses his auto-attacks, so you stay on that side.
		StratCue? Gather(StratWorld w) => w.Position == MT ? new(na ? LanceSpot(MT) : Off(0f, -6f), na ? "Turn him northeast" : "Turn him north")
			: w.Keep("gather east", static w => (bool?)(w.You.At.X > 101.5f)) == true ? new(na ? Off(6f, 3f) : Off(5f, -5f), "Wait on this side") : new(Off(-6f, -6f), "Together northwest");

		// AsuMech's other tank takes the tether that is the shorter way for both. Only right in the line it counts.
		static StratCue? PracticeTether(StratWorld w)
		{
			var his = w.Links.FindIndex(static l => l.Id == SoulTether && Vector2.Distance(l.From, Center) <= 6f);
			var other = w.Links.FindIndex(static l => l.Id == SoulTether && Vector2.Distance(l.From, Center) > 6f);
			if (his < 0 || other < 0)
			{
				return null;
			}

			// Whoever has it first runs to the side they are on, so that's where the line will be.
			Vector2 Into(int link)
			{
				var (_, from, to) = w.Links[link];
				var side = w.Keep($"tether side {link == his}", w => w.Party.Find(p => p.Id == to) is { Tank: false } first ? first.At.X > Center.X ? 1f : -1f : (float?)null) ?? 1f;
				var end = w.Clock > 79f && w.Party.Find(p => p.Id == to) is { Tank: false } holder ? holder.At : Off(15f * side, 0f);
				return from + (Vector2.Normalize(end - from) * 3.5f);
			}

			var intoHis = Into(his);
			var intoOther = Into(other);
			if (w.Links[his].To == w.You.Id || w.Links[other].To == w.You.Id)
			{
				return new(w.Links[his].To == w.You.Id ? intoHis : intoOther, "Stay here with the tether");
			}

			var mate = w.Party.Find(static p => p.Tank && !p.You);
			var free = mate != null && w.Links[his].To == mate.Id ? other : mate != null && w.Links[other].To == mate.Id ? his : -1;
			if (free < 0)
			{
				var you = w.Position == OT;
				float Way(bool yourself, int link) => Vector2.Distance(yourself || mate == null ? w.You.At : mate.At, link == his ? intoHis : intoOther);
				var plain = MathF.Max(Way(you, other), Way(!you, his));
				var turned = MathF.Max(Way(!you, other), Way(you, his));
				var otherTanks = w.Keep("tether split", _ => (bool?)(plain <= turned)) ?? true;
				free = you == otherTanks ? other : his;

				// When both are as far it's a guess: then he has the one he walks to.
				if (mate != null && w.Keep("mate from", w => w.Clock > 77.4f ? mate.At : (Vector2?)null) is { } start && Vector2.Distance(start, mate.At) > 1.5f)
				{
					_ = w.Keep("mate goes", _ => (bool?)(Vector2.Distance(start, intoHis) - Vector2.Distance(mate.At, intoHis) > Vector2.Distance(start, intoOther) - Vector2.Distance(mate.At, intoOther)));
				}

				free = w.Keep("mate goes", static _ => (bool?)null) switch { true => other, false => his, _ => free };
			}

			return new(free == his ? intoHis : intoOther, free == his ? "Take his tether" : "Take the dragon's tether");
		}

		StratCue? Split(StratWorld w)
		{
			if (Tower(w) is not { } tower)
			{
				return null;
			}

			if (!IsTank(w.Position))
			{
				// AsuMech's tanks step into the tethers of a party that stands further out, and only there.
				return new(w.Practice ? At(tower < 2 ? 90f : 270f, 15f) + BotApart(w.Position) : SplitSide(w.Position, tower), tower < 2 ? "East" : "West");
			}

			if (w.Practice)
			{
				return PracticeTether(w);
			}

			if (na)
			{
				ReadOnlySpan<Vector2> sides = [At(0f, 8f), At(180f, 8f)];
				return w.Share("tethers", w.Party.FindAll(static p => p.Tank), sides) is { } side ? new(sides[side], "Take a tether here") : null;
			}

			// Nidhogg's tether is the main tank's, the other one comes from a dragon at one of the towers.
			var other = w.Links.FindIndex(static l => l.Id == SoulTether && Vector2.Distance(l.From, Center) > 6f);
			return w.Position == MT ? new(Off(0f, 1.5f), "Take his tether")
				: other >= 0 ? new(At(Bearing(Center, w.Links[other].From), 8f), "Take the dragon's tether") : null;
		}

		return
		[
			new(Grace, "Before", string.Empty, 0.3f, 25f, static w => w.Practice && w.Object(P3Nidhogg) != null ? new(Around(w), w.Position == MT ? "Turn him north" : "Behind him") : null),
			StratLive.Idle(Grace, "Before", Phase, 0f, 19f, static w => Around(w)),
			new(Grace, "Claim", Phase, 18f, 24.3f, w => Yours(w) is var (number, place) ? new(DiveSpot(number, place), $"{Places[number]} in line") : null),
			// The stack hits 0.9s earlier in AsuMech, and the swing after it with it.
			new(Grace, "1st swing", Phase, 27.7f, 28.6f, w => w.Practice ? Wheel(w, 0, false) : null),
			new(Grace, "1st dives", Phase, 24.3f, 28.6f, w => Drop(w, 0, "Stack")),
			new(Grace, "1st swing", Phase, 28.6f, 31.9f, w => Wheel(w, 0, false)),
			new(Grace, "1st towers", Phase, 31.9f, 35.2f, w => Wheel(w, 0, true)),
			// Splatoon already sends the first ones to their towers here, into the dives.
			new(Grace, "2nd dives", Phase, 35.2f, 38.2f, w => Bait(w, 0) ?? Drop(w, 1, "Wait north")) { Far = 5f },
			new(Grace, "2nd towers", Phase, 38.2f, 45.2f, w => Mine(w, 1) is { } at ? new(Beyond(at, 2f), "Take this tower")
				: Mine(w, 0) is { } old && w.Clock < 42.2f ? new(At(Bearing(Center, old), 4f), "In, off the line")
				: Drop(w, 2, "Wait north")),
			new(Grace, "3rd dives", Phase, 47f, 47.8f, w => w.Practice && Mine(w, 1) != null ? Drop(w, 2, "Stack") : null),
			new(Grace, "2nd baits", Phase, 45.2f, 47.8f, w => Bait(w, 1) ?? Drop(w, 2, "Wait north")),
			new(Grace, "2nd swing", Phase, 49.3f, 50.2f, w => w.Practice ? Wheel(w, 2, false) : null),
			new(Grace, "3rd dives", Phase, 47.8f, 50.2f, w => Drop(w, 2, "Stack")),
			new(Grace, "2nd swing", Phase, 50.2f, 53.4f, w => Wheel(w, 2, false)),
			new(Grace, "3rd towers", Phase, 53.4f, 56.3f, w => Wheel(w, 2, true)),
			new(Grace, "3rd baits", Phase, 56.3f, 59f, w => w.Practice && w.Clock > 58.4f ? Gather(w) : Bait(w, 2) ?? (Yours(w) != null ? new(DiveNorth(w.Position), "Wait north") : null)),
			// The towers are there once his cone is out.
			new(Four, "Towers", Phase, 69f, 72.6f, static w => Tower(w) is { } tower ? new(TowerCorner(tower, 11.31f) + TowerApart(w.Position), "Your tower") : null),
			// Drachenlance goes where he looks when it begins, so the main tank steps out of it.
			new(Four, "Start", Phase, 59f, 63.2f, w => w.Practice ? Gather(w) : null),
			// AsuMech's EU party has him look north for it.
			new(Four, "Start", Phase, 63.2f, 69.9f, w => !w.Practice || na ? null
				: w.Position != MT ? new(Off(0f, 6f), "South, out of his cone") : w.Clock < 65.1f ? new(Off(0f, -6f), "Turn him north") : new(Off(2f, 6f), "Out of his cone")),
			new(Four, "Start", Phase, 63.2f, 72.6f, static w => w.Position == MT && w.Clock is > 65.1f and < 68.8f ? new(Off(6f, 2.5f), "Out of his cone")
				: new(LanceSpot(w.Position), w.Position == MT ? "Turn him northeast" : "Next to your tower")),
			new(Four, "Towers", Phase, 72.6f, 75.2f, static w => Tower(w) is { } tower ? new(TowerCorner(tower, 11.31f) + TowerApart(w.Position), "Your tower") : null),
			// Every tower has a healer or a ranged to bait, so the tanks go straight to the tethers. In AsuMech only once the lines are aimed:
			// they walk close to the dragons, whose lines go to whoever is closest.
			new(Four, "Bait", Phase, 75.2f, 77.7f, w => IsTank(w.Position) && w.Clock > (w.Practice ? 76.75f : 75.8f) && Split(w) is { } tether ? tether
				: Tower(w) is { } tower ? new(w.Practice ? TowerCorner(tower, 16f) + BotApart(w.Position) : TowerCorner(tower, 15f) + TowerApart(w.Position), "Bait outwards") : null),
			new(Four, "Split", Phase, 77.7f, 83.5f, Split),
			StratLive.Idle(Four, "After", Phase, 82f, 101.2f, static w => w.Position == MT ? Off(0f, 6f) : DiveNorth(w.Position), "Behind him"),
			StratLive.Idle(Four, "After", Phase, 101.2f, 110f, static w => DiveNorth(w.Position), "North, behind him"),
		];
	}

	#endregion

	#region P4

	private static List<StratLive> LiveP4(bool na)
	{
		const string Phase = "P4";
		const string Orbs = "P4 Orbs";
		const string Mirage = "P4 Mirage Dive";
		const uint DiveHit = 3131;
		const float FirstDive = 42.5f;
		const float Between = 5.1f;

		static StratCue? Trade(StratWorld w)
		{
			if (!w.Has(Clawbound, Fangbound))
			{
				return null;
			}

			var wrong = w.Has(Clawbound) != Fighter(w.Position);
			return new(OrbTrade(w.Position, wrong), TradeWords(w.Position, wrong));
		}

		// The corners of the two who were hit by a dive, seen the moment they get the debuff.
		int[]? Hit(StratWorld w, int dive)
		{
			if (w.Keep($"hit {dive}", w =>
			{
				if (w.Clock < FirstDive + (dive * Between))
				{
					return null;
				}

				var hit = w.Party.FindAll(p => p.Statuses.ContainsKey(DiveHit) && w.Keep($"was hit {p.Id}", _ => (int?)dive) == dive);
				return hit.Count == 2 && Near(hit[0]) is var a && Near(hit[1]) is var b && a != b ? (a, b) : ((int, int)?)null;
			}) is not var (one, two))
			{
				return null;
			}

			return [one, two];

			int Near(StratPlayer p)
			{
				var best = 0;
				for (var place = 1; place < 4; place++)
				{
					if (Vector2.Distance(p.At, DiveCorner(na, place)) < Vector2.Distance(p.At, DiveCorner(na, best)))
					{
						best = place;
					}
				}

				return best;
			}
		}

		// Your corner for a dive, or none: healers and ranged first, then the tanks, the melee and the first two swap in for whoever was hit.
		StratCue? Dive(StratWorld w, int dive)
		{
			var corner = Array.IndexOf(DiveHomes, w.Position);
			for (var last = 0; last < dive; last++)
			{
				if (Hit(w, last) is not { } hit)
				{
					return null;
				}

				var swaps = last switch
				{
					0 => IsTank(w.Position) ? IsFirst(w.Position) : null,
					1 => w.Position is M1 or M2 ? IsFirst(w.Position) : null,
					_ => Hit(w, 0) is { } first && Array.IndexOf(DiveHomes, w.Position) is var home and >= 0 && first.Contains(home) ? DiveSwap(na, first, true) == home : (bool?)null,
				};
				corner = swaps is { } one ? DiveSwap(na, hit, one) : hit.Contains(corner) ? -1 : corner;
			}

			return corner >= 0 ? new(DiveCorner(na, corner), "Your corner") : new(InBlueEye(w.Position), "Into the blue eye");
		}

		// Nothing needs the tanks in the blue eye before the first dive.
		static StratCue RedEyeAgain(StratWorld w) => new(OnRedEye(w.Position), "Hit the red eye");

		return
		[
			// AsuMech's run starts with Alphinaud's buffs and has no clock before the tethers. In a real pull they come during the cutscene.
			new(Orbs, "Start", string.Empty, 0.3f, 17.6f, static w => w.Practice && w.Object(LeftEye) != null ? new(Near(Off(0f, 8.8f), w.Position), "Stack on Alphinaud") : null),
			new(Orbs, "Start", string.Empty, 17.6f, 31f, static w => w.Practice && w.Object(LeftEye) != null ? new(OrbHit(w.Position), IsSupport(w.Position) ? "Hit the red eye" : "Hit the blue eye") : null),
			new(Orbs, "Start", Phase, 0f, 16.8f, static w => new(OrbHit(w.Position), IsSupport(w.Position) ? "Hit the red eye" : "Hit the blue eye")),
			new(Orbs, "Trade", Phase, 16.8f, 23.2f, Trade),
			new(Orbs, "Yellow", Phase, 23.2f, 25.4f, static w => Fighter(w.Position) ? new(InYellow(w.Position), "Pop the orb when it grows") : new(BesideBlue(w.Position, 3.1f), "Wait here")),
			new(Orbs, "Pass", Phase, 25.4f, 28.4f, static w => Fighter(w.Position) == w.Has(Clawbound)
				? new(BesideBlue(w.Position, Fighter(w.Position) ? 4.1f : 3.1f), Fighter(w.Position) ? "Pass red here" : "Get red here") : null),
			// The blue orbs are grown at 29.3, and popping one before that kills.
			new(Orbs, "Blue", Phase, 25.4f, 31f, static w => IsTank(w.Position) ? RedEyeAgain(w) : Fighter(w.Position) ? new(InBlueEye(w.Position), "Into the blue eye")
				: w.Clock < 29.3f ? new(BesideBlue(w.Position, 3.1f), "Wait for the orb to grow") : new(BesideBlue(w.Position, 1.2f), "Pop the orb")),
			new(Mirage, DiveKeys[0], Phase, 31f, 43f, w => IsTank(w.Position) && w.Clock < 35f ? RedEyeAgain(w) : Dive(w, 0)),
			new(Mirage, DiveKeys[1], Phase, 43f, 48.1f, w => Dive(w, 1)),
			new(Mirage, DiveKeys[2], Phase, 48.1f, 53.2f, w => Dive(w, 2)),
			new(Mirage, DiveKeys[3], Phase, 53.2f, 58.6f, w => Dive(w, 3)),
			StratLive.Idle(Mirage, "After", Phase, 58.6f, 75f, static w => InBlueEye(w.Position), "At the blue eye"),
		];
	}

	#endregion

	#region P5, and the intermission before it

	private static List<StratLive> LiveP5(bool na)
	{
		const string Phase = "P6";
		const string Heart = "P4 Pure of Heart";
		const string Wrath = "P5 Wrath of the Heavens";
		const string Death = "P5 Death of the Heavens";
		const uint Vedrfolnir = 12646;
		const uint Grinnaux = 12602;
		const uint DarkThordan = 12611;
		const uint SpiralTether = 0x05;
		const uint LargePuddle = 25573;
		const uint SmallPuddle = 27537;

		static float? Knight(StratWorld w, string name, uint id, float after, float least, float most) => w.Keep(name, w =>
			w.Clock > after && w.Object(id) is { } he && Vector2.Distance(he.At, Center) is var far && far > least && far < most ? Quarter(Bearing(Center, he.At)) : (float?)null);

		static float? North(StratWorld w) => Knight(w, "wrath north", Vedrfolnir, 33.2f, 18f, 30f);

		static float? Warrior(StratWorld w) => Knight(w, "grinnaux", Grinnaux, 39f, 5f, 14f);

		// Who has a tether from which side of the dragon, and who has the blue mark.
		static int? Tethered(StratWorld w, StratPlayer p, float north) => w.Keep($"spiral {p.Id}", w =>
			w.Links.FindIndex(l => l.Id == SpiralTether && l.To == p.Id) is var i and >= 0
				? Apart(Bearing(Center, w.Links[i].From), north) > 0f ? PartIgnasse : PartVellguine : (int?)null);

		static bool Blue(StratWorld w, StratPlayer p) => w.MarkedOnes(BlueMark, 33f) is [var blue, ..] && blue.Id == p.Id;

		static bool Bomb(StratWorld w, StratPlayer p) => w.MarkedOnes(DiveMark, 39f) is [var bomb, ..] && bomb.Id == p.Id;

		static List<StratPlayer>? Others(StratWorld w, float north)
		{
			var rest = w.Party.FindAll(p => Tethered(w, p, north) == null && !Blue(w, p));
			return rest.Count == 5 && w.Party.Count == 8 ? rest : null;
		}

		static Vector2 AtThordan(StratWorld w) => w.Position == MT ? Off(0f, 4.5f) : Near(Off(0f, -4f), w.Position);

		static StratCue? Start(StratWorld w)
		{
			if (North(w) is not { } north || Others(w, north) is not { } rest)
			{
				return null;
			}

			if (Tethered(w, w.You, north) is { } tether)
			{
				return new(WrathMarked(north, tether), WrathWords(tether));
			}

			return Blue(w, w.You) ? new(WrathMarked(north, PartBlue), WrathWords(PartBlue))
				: w.Share("wrath row", rest, WrathRow(north, 0), WrathRow(north, 1), WrathRow(north, 2), WrathRow(north, 3), WrathRow(north, 4)) is { } place
					? new(WrathRow(north, place), WrathWords(PartPlain)) : null;
		}

		static int? Part(StratWorld w, float north, float warrior)
		{
			if (Tethered(w, w.You, north) is { } tether)
			{
				// AsuMech's party goes by position here, not by dragoon.
				return !w.Practice ? tether : w.Party.Exists(p => !p.You && w.PositionOf(p) < w.Position && Tethered(w, p, north) != null) ? PartIgnasse : PartVellguine;
			}

			if (Blue(w, w.You) || Bomb(w, w.You))
			{
				return Blue(w, w.You) ? PartBlue : PartBomb;
			}

			if (w.Clock > 47f)
			{
				return w.Shared("wrath cones") + PartPlain;
			}

			var plain = Others(w, north)?.FindAll(p => !Bomb(w, p));
			return plain is { Count: 4 } ? w.Share("wrath cones", plain, WrathCone(north, warrior, 4), WrathCone(north, warrior, 5), WrathCone(north, warrior, 6), WrathCone(north, warrior, 7)) + PartPlain : null;
		}

		static StratCue? Cones(StratWorld w) => North(w) is { } north && Warrior(w) is { } warrior && Part(w, north, warrior) is { } part
			? new(WrathCone(north, warrior, part), WrathConeWords(part)) : null;

		// The large ones are cast where someone with a mark stands, the small ones hit someone without any.
		static StratCue? Puddles(StratWorld w)
		{
			if (North(w) is not { } north || Warrior(w) is not { } warrior || Part(w, north, warrior) is not { } part)
			{
				return null;
			}

			if (part is PartBomb && w.Clock < 48.2f)
			{
				return new(WrathCone(north, warrior, part), WrathConeWords(part));
			}

			// Each step shows a moment before the last puddle is left: nobody moves that fast.
			var large = part < PartBomb && w.Keep("large", w => w.Cast(LargePuddle) is { } cast ? Vector2.Distance(cast.At, w.You.At) < 4f : (bool?)null) == true;
			var small = part >= PartPlain && w.Keep("small", static w => w.WasHit(SmallPuddle, 2f) ? true : (bool?)null) == true;
			if ((large && w.Clock > 50.7f) || (small && w.Clock > 51.05f))
			{
				return Under(w);
			}

			if (large)
			{
				return new(WrathLarge(north, warrior, part, w.Clock < 48.2f ? 1 : w.Clock < 49.7f ? 2 : 3), "Keep dropping your puddles");
			}

			if (small)
			{
				return new(WrathSmall(north, warrior, part, w.Clock < 47.9f ? 1 : w.Clock < 49.1f ? 2 : w.Clock < 50.3f ? 3 : 4), "Keep dropping your puddles");
			}

			return w.Clock < (w.Practice ? 51.2f : 49.5f) ? new(At(WrathWay(north, warrior, part), 1.2f), "Middle") : Under(w);
		}

		static StratCue? Under(StratWorld w)
		{
			if (Warrior(w) is not { } warrior)
			{
				return null;
			}

			// The debuff is gone a moment before the lightning hits.
			var struck = w.Party.FindAll(p => w.Keep($"struck {p.Id}", _ => p.Statuses.ContainsKey(Thunderstruck) ? true : (bool?)null) == true);
			return struck.Exists(static p => p.You)
				? w.Share("struck", struck, StruckSide(w, struck, warrior), WrathStruck(warrior, 0), WrathStruck(warrior, 1)) is { } side ? new(WrathStruck(warrior, side), "Under his far side, lightning") : null
				: new(WrathHuddle(warrior, (int)w.Position % 6), "Under Grinnaux");
		}

		// AsuMech's party: whoever still drops puddles stays on their side, else the first one goes to the right. The others are in the middle then.
		static int StruckSide(StratWorld w, List<StratPlayer> struck, float warrior)
		{
			bool Drops(StratPlayer p) => p.You ? w.Keep("large", static _ => (bool?)null) == true || w.Keep("small", static _ => (bool?)null) == true
				: w.Keep($"drops {p.Id}", w => w.Clock is > 49.3f and < 50.6f ? Vector2.Distance(p.At, Center) > 7f : (bool?)null) == true;

			var order = new List<StratPlayer>(struck);
			order.Sort((a, b) => (Drops(a) ? 0 : 1, w.PositionOf(a)).CompareTo((Drops(b) ? 0 : 1, w.PositionOf(b))));
			var first = order[0];
			var side = Drops(first) ? w.Keep("drops side", _ => w.Clock > 50.4f ? Vector2.Dot(first.At - Center, At(warrior + 90f, 1f) - Center) < 0f ? 0 : 1 : (int?)null)
				?? (Vector2.Dot(first.At - Center, At(warrior + 90f, 1f) - Center) < 0f ? 0 : 1) : 1;
			return first.You ? side : 1 - side;
		}

		static float? Guerriques(StratWorld w) => Knight(w, "death warrior", Guerrique, 93.6f, 5f, 14f);

		// Kept for everyone, as the puddles take it away before the chains are broken.
		static bool? Doomed(StratWorld w) => w.Keep("doomed", static w =>
		{
			if (w.Party.FindAll(static p => p.Statuses.ContainsKey(Doom)).Count != 4)
			{
				return null;
			}

			foreach (var p in w.Party)
			{
				_ = w.Keep($"doom {p.Id}", _ => (bool?)p.Statuses.ContainsKey(Doom));
			}

			return w.Has(Doom) ? true : (bool?)false;
		});

		static bool HadDoom(StratWorld w, StratPlayer p) => w.Keep($"doom {p.Id}", static _ => (bool?)null) == true;

		// Your place among the dooms or the others: counted in the row, then whoever is closest.
		int? DeathPlace(StratWorld w, float warrior, bool doom)
		{
			if (w.Clock > 106.1f)
			{
				return w.Shared("death");
			}

			var group = w.Party.FindAll(p => p.Statuses.ContainsKey(Doom) == doom);
			var row = na ? PracticeRowNA : PracticeRowEU;
			var usual = group.FindAll(p => Array.IndexOf(row, w.PositionOf(p)) < Array.IndexOf(row, w.Position)).Count;
			return w.Share("death", group, w.Clock < 101f, usual,
				DeathSpread(warrior, doom, 0), DeathSpread(warrior, doom, 1), DeathSpread(warrior, doom, 2), DeathSpread(warrior, doom, 3));
		}

		// NAUR has an order for it. LPDU doesn't: there it's whoever stands further left.
		StratCue? Row(StratWorld w)
		{
			if (Guerriques(w) is not { } warrior)
			{
				return null;
			}

			var right = At(warrior + 90f, 1f) - Center;
			var place = w.Practice ? Array.IndexOf(na ? PracticeRowNA : PracticeRowEU, w.Position)
				: na ? Array.IndexOf(DeathOrder, w.Position)
				: w.Party.FindAll(p => !p.You && Vector2.Dot(p.At - Center, right) < Vector2.Dot(w.You.At - Center, right)).Count;
			return new(DeathRow(warrior, place, -2f), na || w.Practice ? "Your place in the row" : "Next to each other, in a row");
		}

		StratLive In(string key, float from, float to, Func<StratWorld, float, bool, int, StratCue?> cue) => new(Death, key, Phase, from, to, w =>
			Guerriques(w) is { } warrior && Doomed(w) is { } doom && DeathPlace(w, warrior, doom) is { } place ? cue(w, warrior, doom, place) : null);

		// Across from whoever has the same symbol; two crosses share the way to the warrior and away from him.
		static float? ChainWays(StratWorld w, float warrior, bool doom, int place)
		{
			if (doom)
			{
				return DeathAnchor(place);
			}

			if (Chained(w, 110f) is not var (_, other))
			{
				return null;
			}

			if (!HadDoom(w, other))
			{
				return w.Share("crosses", [w.You, other], DeathChain(warrior, 0f, false), DeathChain(warrior, 180f, false)) is { } side ? side * 180f : null;
			}

			// The corner of a doom, by where it stands now.
			return w.Keep("across", _ =>
			{
				var way = Apart(Bearing(Center, other.At), warrior);
				return Vector2.Distance(other.At, Center) > 1.5f ? (MathF.Abs(way) < 112f ? way < 0f ? -90f : 90f : way < 0f ? -135f : 135f) + 180f : (float?)null;
			});
		}

		static StratCue? Chains(StratWorld w, float warrior, bool doom, int place)
		{
			if (ChainWays(w, warrior, doom, place) is not { } way)
			{
				return null;
			}

			var at = DeathChain(warrior, way, doom && DeathOuter(place));
			return new(at, Chained(w, 110f) is var (symbol, _) ? $"{symbol}, across from the other one" : "Your corner")
			{
				Look = w.Object(DarkThordan) is { } thordan && Vector2.Distance(thordan.At, Center) > 15f && Eye(w, 107f) is { } eye ? LookAway(at, thordan.At, At(eye, 40f)) : null,
				Throw = At(warrior + way, 16f),
			};
		}

		// The puddle that is closest to where your way ends, on its side away from the wall.
		static Vector2 PuddleFor(StratWorld w, float warrior, int place)
		{
			var plan = DeathPuddle(warrior, place);
			for (var i = 0; i < 4; i++)
			{
				if (w.Keep($"puddle {i}", static _ => (Vector2?)null) is { } at && Vector2.Distance(at, plan) < 6f)
				{
					return at;
				}
			}

			return plan;
		}

		// They are left where the ones without doom stood when the lightning hit.
		static void SeePuddles(StratWorld w)
		{
			var others = w.Party.FindAll(static p => !p.Dead && !p.Statuses.ContainsKey(Doom));
			for (var i = 0; i < 4 && i < others.Count && w.Clock > 106f; i++)
			{
				var at = others[i].At;
				_ = w.Keep($"puddle {i}", _ => (Vector2?)at);
			}
		}

		StratLive Cone(int now, float from, float to) => new(Heart, Places[now], "P5", from, to, w => new(PrisonSpot(w.Position, now), PrisonWords(w.Position, now)));

		return
		[
			Cone(0, 4f, 16f),
			Cone(1, 16f, 21.1f),
			Cone(2, 21.1f, 26.1f),
			Cone(3, 26.1f, 31.3f),
			new(Wrath, "Before", string.Empty, 0.3f, 12f, static w => w.Practice && w.Object(OtherThordan) != null ? new(AtThordan(w), w.Position == MT ? "Turn him south" : "Behind him") : null),
			StratLive.Idle(Wrath, "Before", Phase, 0f, 25.2f, static w => AtThordan(w)),
			StratLive.Idle(Wrath, "Before", Phase, 25.2f, 38f, static w => Near(Off(0f, -2f), w.Position), "In the middle"),
			StratLive.Idle(Wrath, "After", Phase, 54.6f, 62f, static w => Warrior(w) is { } warrior ? WrathHuddle(warrior, (int)w.Position % 6) : null, "Under Grinnaux"),
			StratLive.Idle(Death, "Row", Phase, 85f, 93.8f, static w => AtThordan(w)),
			StratLive.Idle(Death, "After", Phase, 122.6f, 132f, static w => Near(Center, w.Position), "In the middle"),
			StratLive.Idle(Wrath, "After", Phase, 62f, 85f, static w => Warrior(w) is not { } warrior ? null : w.Position == MT ? At(warrior + 180f, 4f) : WrathHuddle(warrior, (int)w.Position % 6)),
			new(Wrath, "Start", Phase, 33.4f, 40.4f, Start),
			// Whoever has nothing or the dive mark sees which at 40.8.
			new(Wrath, "Cones", Phase, 40.4f, 47.1f, Cones),
			new(Wrath, "Start", Phase, 40.4f, 40.9f, Start),
			new(Wrath, "Puddles", Phase, 47.1f, 51.9f, Puddles),
			new(Wrath, "Under", Phase, 51.9f, 54.6f, Under),
			new(Death, "Row", Phase, 93.8f, 96.8f, Row),
			new(Death, "Step", Phase, 96.8f, 98.4f, static w => Guerriques(w) is { } warrior && Doomed(w) is { } doom
				? new(w.Keep("step", w => (Vector2?)TowardWarrior(warrior, doom ? -0.5f : -3.5f, Vector2.Dot(w.You.At - Center, At(warrior + 90f, 1f) - Center))) ?? Center, doom ? "Doom: step toward him" : "Step back") : null),
			In("Spread", 98.4f, 106.2f, static (w, warrior, doom, place) => new(DeathSpread(warrior, doom, place), DeathWords(doom, place))),
			In("Rings", 106.2f, 107.6f, static (w, warrior, doom, place) =>
			{
				SeePuddles(w);
				return new(DeathRings(warrior, doom, place, false), "In behind the ring");
			}),
			In("Next rings", 107.6f, 109.5f, static (_, warrior, doom, place) => new(DeathRings(warrior, doom, place, true), "In behind the ring")),
			In("Anchor", 109.5f, 114.1f, static (_, warrior, doom, place) => new(doom ? DeathChain(warrior, DeathAnchor(place), DeathOuter(place)) : DeathMiddle(warrior, place),
				!doom ? "Middle" : DeathOuter(place) ? "Far out for the circle" : "Your corner")),
			// The gazes hit with the knockback: until then it says which way to look.
			In("Chains", 114.1f, 119.75f, Chains),
			In("Knockback", 119.75f, 122.6f, static (w, warrior, doom, place) => doom ? new(PuddleFor(w, warrior, place) is var at && Vector2.Distance(at, Center) > 19.5f ? At(Bearing(Center, at), 19.5f) : at, "Into the puddle")
				: ChainWays(w, warrior, doom, place) is { } way ? new(At(warrior + way, 16f), "Alone, break the chain") : null),
		];
	}

	#endregion

	#region P6 and P7

	// Jobs, from the first choice to the last one.
	private static readonly uint[] VowTanks = [21, 37, 19, 32];
	private static readonly uint[] MiddleTanks = [37, 32, 19, 21];
	private static readonly uint[] RegenHealers = [24, 33];

	/// <summary>The tank whose job comes first in this order. The same job twice, or one that isn't in it: the main tank.</summary>
	private static StratPlayer? TankBy(StratWorld w, uint[] order)
	{
		static int Rank(uint[] order, uint job) => Array.IndexOf(order, job) is var at and >= 0 ? at : order.Length;
		StratPlayer? best = null;
		foreach (var tank in w.Party.FindAll(static p => p.Tank))
		{
			if (best == null || Rank(order, tank.Job) < Rank(order, best.Job)
				|| (Rank(order, tank.Job) == Rank(order, best.Job) && w.PositionOf(tank) < w.PositionOf(best)))
			{
				best = tank;
			}
		}

		return best;
	}

	private static List<StratLive> LiveP6(bool na)
	{
		const string Phase = "P7";
		const string First = "P6 Wyrmsbreath 1";
		const string Afah = "P6 Akh Afah";
		const string Wings = "P6 Hallowed Wings 1";
		const string Wroth = "P6 Wroth Flames";
		const string SecondWings = "P6 Hallowed Wings 2";
		const string Second = "P6 Wyrmsbreath 2";
		const uint Atonement = 2897;

		// 0: Nidhogg glows, 1: Hraesvelgr, 2: both.
		static int? Glow(StratWorld w, float since) => w.Keep($"glow {since}", w =>
			(w.Began(27955, since), w.Began(27957, since), w.Began(27954, since) || w.Began(27956, since)) switch
			{
				(true, true, _) => 2,
				(true, _, true) => 0,
				(_, true, true) => 1,
				_ => (int?)null,
			});

		// Who is tethered to Nidhogg, one bit for each position. A tether that is too short looks the same from both, so it goes by where it starts.
		static int? Fires(StratWorld w, float since) => w.Clock < since ? null : w.Keep($"fire {since}", w =>
		{
			var (fire, tied) = (0, 0);
			foreach (var p in NonTanks)
			{
				if (w.Who(p) is { } player && w.Links.Find(l => l.To == player.Id) is { Id: not 0 } link)
				{
					tied++;
					fire |= link.From.X < Center.X ? 1 << (int)p : 0;
				}
			}

			return tied == NonTanks.Length ? fire : (int?)null;
		});

		static Predicate<PartyPosition> Burning(int fires) => p => (fires & (1 << (int)p)) != 0;

		StratCue? Breath(StratWorld w)
		{
			if (IsTank(w.Position))
			{
				return Glow(w, -1f) is { } glow ? new(BreathTank(w.Position == MT, glow, w.Practice), TankWords(glow, w.Position == MT)) : null;
			}

			if (Fires(w, 0f) is not { } fires)
			{
				return null;
			}

			var end = BreathEnd(na, w.Position, Burning(fires), w.Practice);
			return new(Triangle[end], end != BreathHome(na, w.Position) ? $"Trade: {Corners[end].ToLowerInvariant()}" : Corners[end]);
		}

		StratCue? Waiting(StratWorld w) => IsTank(w.Position) ? Pairs(w)
			: new(BreathHome(na, w.Position) switch { 0 => Off(-5f, 14f), 1 => Off(5f, 14f), _ => Off(0f, 5f) }, Corners[BreathHome(na, w.Position)]);

		StratCue? Pairs(StratWorld w) => IsTank(w.Position) ? new(Off(w.Position == MT ? -2f : 2f, -3f), "In front")
			: new(Triangle[BreathHome(na, w.Position)], Corners[BreathHome(na, w.Position)]);

		static StratPlayer? Holder(StratWorld w) => w.Party.Find(static p => p.Statuses.ContainsKey(MortalVow));

		// A tank, the other tank, the first melee who can, the caster.
		static StratPlayer? Next(StratWorld w, int pass)
		{
			static bool Free(StratPlayer p) => !p.Dead && !p.Statuses.ContainsKey(MortalVow) && !p.Statuses.ContainsKey(Atonement);
			switch (pass)
			{
				case 0:
					return w.Practice ? w.Who(MT) : TankBy(w, VowTanks);
				case 1:
					return w.Party.Find(static p => p.Tank && Free(p));
				case 2:
					var melee = w.Party.FindAll(p => w.PositionOf(p) is M1 or M2 && Free(p));
					return melee.Find(p => w.PositionOf(p) == M1) ?? (melee.Count > 0 ? melee[0] : null);
				default:
					return w.Party.Find(p => w.PositionOf(p) == R2);
			}
		}

		static StratLive Pass(string mechanic, int pass, float from, float to) => new(mechanic, "Pass", Phase, from, to, w =>
		{
			if (Holder(w) is not { } holder)
			{
				return null;
			}

			var at = pass == 3 ? NorthWall : pass == 1 && w.Practice ? Off(2f, -6f) : Center;
			// Known long before in the flames: off as soon as they have hit, it is a long way.
			return holder.You || Next(w, pass) is { You: true } ? new(at, holder.You ? GiveWords : TakeWords) { Lead = pass == 1 ? 0.6f : null } : null;
		});

		static bool? WingNorth(StratWorld w, float since) => w.Began(27942, since) || w.Began(27943, since) ? true : w.Began(27939, since) || w.Began(27940, since) ? false : null;

		static bool HeadDown(StratWorld w, float since) => w.Began(27942, since) || w.Began(27939, since);

		// AsuMech's party doesn't go by the tanks' jobs.
		static int WingPlace(StratWorld w, bool second) => !w.You.Tank ? 2
			: (w.Practice ? w.Position == (second ? OT : MT) : TankBy(w, MiddleTanks) is { You: true }) ? 0 : 1;

		static StratLive WaitFor(string mechanic, float from, float to) => new(mechanic, "Wait", Phase, from, to, w =>
			WingNorth(w, from - 1f) is { } north ? new(Off(0f, north ? WingWait : -WingWait), WingWaitWords) : null);

		// Where a dragon dives: seen when it flies to the wall, at the latest from its cast.
		static float? Dive(StratWorld w, uint dragon, uint cast, float since) => w.Clock < since ? null : w.Keep($"dive {cast} {since}", w =>
			w.Cast(cast) is { } dive ? dive.At.X - Center.X
			: w.Object(dragon) is { } thing && MathF.Abs(thing.At.Y - Center.Y) > 15f && MathF.Abs(thing.At.X - Center.X) < 14f ? thing.At.X - Center.X : (float?)null);

		static StratCue? InWings(StratWorld w)
		{
			if (WingNorth(w, 30f) is not { } north || Dive(w, NidhoggDragon, 27966, 32.6f) is not { } dive)
			{
				return null;
			}

			var (down, place) = (HeadDown(w, 30f), WingPlace(w, false));
			return new(WingSpot(down, dive < 0f, north ? 1f : -1f, place), WingWords(down, place));
		}

		static StratCue? InSecondWings(StratWorld w)
		{
			if (WingNorth(w, 98f) is not { } north || Which(w, 98f, 27949, 27947) is not { } tail)
			{
				return null;
			}

			var (down, place) = (HeadDown(w, 98f), WingPlace(w, true));
			return new(SecondWingSpot(down, tail, north ? 1f : -1f, place), WingWords(down, place));
		}

		// The first set of orbs is in the middle, so the first ones further out are the second set.
		static Vector2? Corner(StratWorld w) => w.Keep("flames corner", w =>
		{
			var orb = w.Objects.FindIndex(static o => o.Id == ScarletPrice && MathF.Abs(o.At.Y - Center.Y) > 6.6f);
			_ = orb < 0 ? null : w.Keep("second orbs", w => (float?)(w.Objects[orb].At.Y - Center.Y));
			return w.Keep("second orbs", static _ => (float?)null) is { } second && Dive(w, HraesvelgrDragon, 27967, 57.8f) is { } dive
				? FlameCorner(dive < -5f ? -1 : dive > 5f ? 1 : 0, second) : (Vector2?)null;
		});

		// The side each of you takes: by the party's markers, else by rank while together in the middle, then by where you walk.
		static StratCue? Line(StratWorld w)
		{
			if (Which(w, 70f, 27949, 27947) is not { } tail)
			{
				return null;
			}

			var kind = w.Has(EntangledFlames) ? 0 : w.Has(EntangledPyre) ? 1 : 2;
			// AsuMech's party always lines up in the south for Hot Tail.
			var row = FlameRow(w.Practice ? new Vector2(-1f, -1f) : Corner(w) ?? new Vector2(-1f, w.You.At.Y > Center.Y ? -1f : 1f), tail);
			if (w.Clock > 77.6f && w.Shared("flames") is { } last)
			{
				return new(FlameSpot(last + (w.Keep("flames kind", _ => (int?)kind) == 0 ? 0 : 4), row), FlameWords(w.Keep("flames kind", _ => (int?)kind) ?? kind));
			}

			_ = w.Keep("flames kind", _ => (int?)kind);
			var group = w.Party.FindAll(p => (p.Statuses.ContainsKey(EntangledFlames) ? 0 : p.Statuses.ContainsKey(EntangledPyre) ? 1 : 2) == kind);
			group.Sort((a, b) => FlameRank(w.PositionOf(a)).CompareTo(FlameRank(w.PositionOf(b))));
			var place = w.Keep("flames", w => (int?)group.FindIndex(static p => p.You)) ?? 0;
			if (kind == 0 && group.Count == 4 && Signed(group, 0, 3))
			{
				place = w.You.Sign;
			}
			else if (w.Clock > 75f)
			{
				place = (kind == 0 ? w.Share("flames", group, true, place, FlameSpot(0, row), FlameSpot(1, row), FlameSpot(2, row), FlameSpot(3, row))
					: w.Share("flames", group, true, place, FlameSpot(4, row), FlameSpot(5, row))) ?? place;
			}

			return new(FlameSpot(place + (kind == 0 ? 0 : 4), row), FlameWords(kind));
		}

		static bool Signed(List<StratPlayer> group, int from, int to)
		{
			for (var sign = from; sign <= to; sign++)
			{
				if (!group.Exists(p => p.Sign == sign))
				{
					return false;
				}
			}

			return true;
		}

		StratLive Flames(string key, float from, float to, int hit, string words) => new(Wroth, key, Phase, from, to, w =>
			Corner(w) is { } corner ? new(FlamePath(corner, hit), words) : null);

		// LPDU: the regen healer goes south. With two of a kind it's the first one.
		static PartyPosition South(StratWorld w)
		{
			var regen = w.Party.FindAll(static p => p.Healer && RegenHealers.Contains(p.Job));
			return regen.Count == 1 ? w.PositionOf(regen[0]) : H1;
		}

		StratCue? SecondBreaths(StratWorld w)
		{
			if (IsTank(w.Position))
			{
				return Glow(w, 119f) is { } glow ? new(SecondBreathTank(na, w.Position == (w.Practice && !na ? OT : MT), glow), SecondTankWords(glow)) : null;
			}

			// NAUR's spots don't need the tethers.
			var fires = Fires(w, 119.5f);
			if (na && w.Practice && w.Position is M1 or M2)
			{
				// AsuMech's melee stand the other way round.
				var other = w.Position == M1 ? M2 : M1;
				return new(SecondBreath(true, static _ => false, H1)[other], SecondBreathWords(true, false));
			}

			return fires is { } known ? new(SecondBreath(na, Burning(known), South(w))[w.Position], SecondBreathWords(na, Burning(known)(w.Position)))
				: na ? new(SecondBreath(true, static _ => false, H1)[w.Position], SecondBreathWords(true, false)) : null;
		}

		static StratCue? Lanes(StratWorld w)
		{
			if (w.You.Tank)
			{
				return new(LaneTank(w.Position), "First in the lane");
			}

			if (w.Keep("burns", static w => w.Has(Boiling) ? true : w.Has(Freezing) ? false : (bool?)null) is not { } fire
				|| Dive(w, NidhoggDragon, 27966, 133.8f) is not { } nidhogg)
			{
				return null;
			}

			return new(Lane(nidhogg < 0f == fire ? 1f : -1f), LaneWords(fire));
		}

		return
		[
			// Both dragons are only up when a run starts at the first or the second half. AsuMech's party waits closer to the middle at first.
			new(First, "Pairs", string.Empty, 0.3f, 16f, w => w.Practice && w.Object(NidhoggDragon) != null ? Waiting(w) : null),
			new(Afah, "Before", string.Empty, 90f, 110f, static w => w.Practice && w.Object(NidhoggDragon) != null ? new(Near(Center, w.Position), "In the middle") : null),
			new(First, "Breath", Phase, 0f, 7.4f, Breath),
			new(First, "Pairs", Phase, 0f, 7.4f, Pairs),
			new(First, "Vow", Phase, 7.6f, 14.6f, static w => new(VowSpread(w.Position), VowWords(w.Position))),
			new(Afah, "Stack", Phase, 16.5f, 26.4f, static w => new(AfahSpot(w.Position), AfahWords(w.Position))),
			new(Wings, "Wings", Phase, 31.2f, 39.8f, InWings),
			WaitFor(Wings, 31.2f, 36f),
			Pass(Wings, 0, 40.2f, 48.8f),
			// Its corner comes from where Hraesvelgr is, who flies off later in AsuMech.
			Flames("Start", 57.6f, 65.75f, 0, FlameStartWords) with { WrongInPractice = Scripts + "P6_Wroth_Flames" },
			Flames("Walk", 65.75f, 67.3f, 2, FlameWalkWords),
			Flames("Walk", 67.3f, 68.9f, 3, FlameWalkWords),
			// The last orbs explode at 73, between the middle and the line.
			Flames("Middle", 68.9f, 72.6f, 4, "Middle, wait for the last orbs"),
			new(Wroth, "Line", Phase, 72.6f, 78.3f, Line),
			Pass(Wroth, 1, 78f, 83f),
			new(Afah, "Stack", Phase, 85f, 95.6f, static w => new(AfahSpot(w.Position), AfahWords(w.Position))),
			new(SecondWings, "Wings", Phase, 99.3f, 107.9f, InSecondWings),
			WaitFor(SecondWings, 99.3f, 103f),
			Pass(SecondWings, 2, 108.2f, 117f),
			// The script for the first one takes this for it when a run starts in the second half.
			new(Second, "Breath", Phase, 120.1f, 127.6f, SecondBreaths) { WrongInPractice = Scripts + "P6_Wyrmsbreath_First" },
			new(Second, "Wait", Phase, 127.7f, 134f, static w => IsTank(w.Position) ? new(Off(w.Position == MT ? -4f : 4f, -14f), "North, in front") : new(Off(0f, -8f), "Together in the north")),
			new(Second, "Lanes", Phase, 134f, 140.3f, Lanes),
			new(Second, "North", Phase, 140.6f, 147.2f, static _ => new(NorthWall, "North wall")),
			Pass(Second, 3, 147.2f, 151f),
			// Everyone was just called to the north wall, where it is passed on.
			new(Second, "Pass", Phase, 147.2f, 151f, static w => new(Near(Off(0f, -5f), w.Position), "Away from the vow")),
			StratLive.Idle(Second, "After", Phase, 151f, 160f, static w => Near(Off(0f, -5f), w.Position), "In the middle"),
			StratLive.Idle(First, "Before", Phase, 14.6f, 16.5f, static w => Near(Center, w.Position), "In the middle"),
			StratLive.Idle(Afah, "After", Phase, 26.4f, 31.2f, static w => Near(Center, w.Position), "In the middle"),
			StratLive.Idle(Wings, "Pass", Phase, 40.2f, 48.8f, static w => Near(Off(0f, 10f), w.Position), "Away from the vow"),
			StratLive.Idle(Wroth, "Before", Phase, 48.8f, 58.5f, static w => Near(Center, w.Position), "In the middle"),
			StratLive.Idle(Wroth, "Pass", Phase, 78.3f, 82.6f, static w => Near(Off(-2f, 6f), w.Position), "Away from the vow"),
			StratLive.Idle(Afah, "Before", Phase, 82.6f, 85f, static w => Near(Center, w.Position), "In the middle"),
			StratLive.Idle(Afah, "After", Phase, 95.6f, 99.3f, static w => Near(Center, w.Position), "In the middle"),
			StratLive.Idle(SecondWings, "Pass", Phase, 108.2f, 116.7f, static w => Near(Off(0f, 10f), w.Position), "Away from the vow"),
			StratLive.Idle(Second, "Before", Phase, 116.7f, 120.6f, static w => Near(Off(0f, -3f), w.Position), "In the middle"),
		];
	}

	private static List<StratLive> LiveP7(DsrStratPicks picks)
	{
		const string Phase = "P8";
		const string Exa = "P7 Exaflare's Edge";
		const string Trinity = "P7 Trinity";
		const string Morn = "P7 Akh Morn's Edge";
		const string Giga = "P7 Gigaflare's Edge";
		const string Afah = "P7 Morn Afah's Edge";
		const uint IceGlow = 299;
		var na = picks.Region == StratRegion.NA;

		// He doesn't turn during these casts, and everything is laid out for the way he looks.
		static float? Faces(StratWorld w, uint cast, float since) => w.Clock < since ? null : w.Keep($"faces {cast} {since}", w => w.Cast(cast) is { } c ? c.Bearing : (float?)null);

		static bool? Ice(StratWorld w, uint cast, float since) => w.Keep($"ice {cast} {since}", w => w.Object(DragonKing) is { State: not 0 } king ? king.State == IceGlow : (bool?)null);

		static float Side(StratWorld w, float faces) => Vector2.Dot(w.You.At - Center, At(faces + 90f, 1f) - Center);

		static List<StratLive> Exaflare(float start) =>
		[
			new(Exa, "Start", Phase, start, start + 6.4f, w =>
			{
				if (Faces(w, 28059, start) is not { } faces || Ice(w, 28059, start) is not { } ice)
				{
					return null;
				}

				// Both sides are the same, so the one you're closer to.
				var right = w.Keep($"side {start}", w => (bool?)(Side(w, faces) > -1f)) ?? true;
				return new(ExaStart(faces, right, ice), ExaStartWords(ice));
			}),
			// They hit at 6.9, 8.8 and 10.7 after the cast began: each step shows half a second before.
			new(Exa, "In", Phase, start + 6.4f, start + 8.3f, w => Faces(w, 28059, start) is { } faces ? new(Turned(faces, 180f, 8f), ExaInWords) : null),
			new(Exa, "Back", Phase, start + 8.3f, start + 12.6f, w => Faces(w, 28059, start) is { } faces ? new(Turned(faces, 180f, 13.5f), ExaOutWords) : null),
		];

		// Which two are next: melees, ranged, healers, and again. From: when the mechanic before it is done.
		// Exa: when the exaflares before it began. They turn him while they dodge, so then it counts how he looked at the start, and those with
		// a place to be can go once the third ones have hit. Last: the cast before it otherwise, and when it began.
		static List<StratLive> Two(int turn, float from, float first, float second, float? exa = null, (uint Cast, float Since)? last = null) =>
		[
			new(Trinity, "First", Phase, from, first + 0.15f, w => w.Clock < exa + 12.6f && !w.You.Tank && w.Position != Baits[turn % 3][0] ? null : Swing(w, turn, 0, exa, last)),
			new(Trinity, "Second", Phase, first + 0.15f, second + 0.15f, w => Swing(w, turn, 1, exa, last)),
		];

		static StratCue? Swing(StratWorld w, int turn, int time, float? exa, (uint Cast, float Since)? last)
		{
			if (w.Position == Baits[turn % 3][time])
			{
				return new(Center, BaitWords);
			}

			// He looks at whoever holds him, always north or south. The tanks turn him around in between, and real parties follow.
			// AsuMech's stays where it was behind him during the last cast, so there the tanks go back to where he looked then.
			var now = w.Object(DragonKing)?.Bearing;
			var then = exa is { } start ? Faces(w, 28059, start) : null;
			var looks = then ?? (w.Practice && last is var (cast, since) ? Faces(w, cast, since) ?? now : now) ?? 0f;
			var faces = MathF.Abs(Apart(looks, 0f)) > 90f ? 180f : 0f;
			if (w.You.Tank)
			{
				var front = w.Holds(DragonKing);
				// In AsuMech the off tank is always on the right.
				return new(TrinityTank(faces, front, w.Practice ? w.Position == OT : Side(w, faces) > -1f), TrinityWords(front));
			}

			// Anywhere behind him or beside him will do.
			var at = Turned(faces, 180f, 10.5f);
			foreach (var turned in (float[])[125f, -125f])
			{
				at = Vector2.Distance(w.You.At, Turned(faces, turned, 10.5f)) + 2f < Vector2.Distance(w.You.At, at) ? Turned(faces, turned, 10.5f) : at;
			}

			return new(at, BehindWords);
		}

		StratLive Towers(int time, float start, float hit, float end) => new(Morn, time > 0 && picks.AkhMorn == DsrAkhMorn.Six ? "Next towers" : "Towers", Phase, start, end, w =>
		{
			if (Faces(w, 28051, start) is not { } faces || Ice(w, 28051, start) is not { } ice)
			{
				return null;
			}

			// The main tank goes behind him first in AsuMech, the off tank in kills.
			var tower = MornTower(picks.AkhMorn, w.Practice && time > 0 ? 3 - time : time, w.Position);
			return new(Turned(faces, TowerTurn(tower), w.Clock > hit + 0.4f ? 7.5f : ice ? 7f : 9.3f), TowerWords(tower));
		});

		static StratLive Blast(int blast, uint cast, float start, float from, float to) => new(Giga, Blasts[blast], Phase, from, to, w =>
		{
			_ = Faces(w, 28057, start);
			if (w.Keep($"giga {blast} {start}", w => w.Cast(cast) is { } c ? Bearing(Center, c.At) : (float?)null) is not { } way)
			{
				return null;
			}

			var ice = Ice(w, 28057, start);
			return blast == 0 && ice == null ? null : new(At(way + 180f, blast == 0 && ice == true ? 7f : 10f), GigaWords(blast));
		});

		static List<StratLive> Gigaflare(float start) =>
		[
			Blast(0, 28058, start, start, start + 9.2f),
			Blast(1, 28114, start, start + 9.2f, start + 13.2f),
			Blast(2, 28115, start, start + 13.2f, start + 17.2f),
		];

		StratLive LastTowers(bool second, float from, float to) => new(Afah, second ? "Second" : "First", Phase, from, to, w =>
			Faces(w, 28206, 205f) is { } faces && !(second && w.Position is MT or H1 or H2)
				? AfahTower(na, second, w.Position) is { } tower ? new(Turned(faces, TowerTurn(tower), 8f), TowerWords(tower)) : new(Center, "Out of the towers") : null);

		return
		[
			new(Exa, "Start", string.Empty, 30f, 45f, static w => w.Practice && w.Object(DragonKing) != null
				? new(w.Position == MT ? Off(0f, -6f) : Near(Off(0f, 10.5f), w.Position), w.Position == MT ? "Turn him north" : "Behind him") : null),
			.. Two(0, 10.9f, 15.2f, 19.25f, 0f),
			.. Exaflare(0f),
			Towers(0, 21.1f, 27.9f, 33.7f),
			.. Two(1, 33.7f, 39.65f, 43.7f, last: (28051, 21.1f)),
			.. Gigaflare(45.5f),
			.. Two(2, 62.8f, 72.9f, 76.9f, last: (28057, 45.5f)),
			.. Two(3, 89.7f, 94.1f, 98.1f, 78.8f),
			.. Exaflare(78.8f),
			Towers(1, 100f, 106.8f, 113.7f),
			.. Two(4, 113.7f, 119.6f, 123.65f, last: (28051, 100f)),
			.. Gigaflare(125.5f),
			.. Two(5, 142.8f, 152.8f, 156.9f, last: (28057, 125.5f)),
			.. Two(6, 169.6f, 174.05f, 178.05f, 158.7f),
			.. Exaflare(158.7f),
			Towers(2, 179.9f, 186.7f, 194.6f),
			.. Two(7, 194.6f, 200.7f, 204.75f, last: (28051, 179.9f)),
			LastTowers(false, 206.6f, 217.6f),
			LastTowers(true, 217.6f, 222f),
		];
	}

	#endregion
}
