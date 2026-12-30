// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P2: Nael deus Darnus. The party stands on her side to the middle and goes a quarter clockwise around her with each white circle.
internal static partial class UcobStrats
{
	// The rows of Nael's quotes in the game's list of what enemies say.
	public const uint FirstQuote = 6492;
	public const uint LastQuote = 6507;

	private const uint HeavensfallHit = 9912;
	private const uint BurstCast = 9913;
	private const uint WingsCast = 9930;
	private const uint CleanseCircle = 2003412;
	private const uint HypernovaPuddle = 2003393;
	private const uint FireTie = 5;
	private const string DiveMark = "bahamut_wyvn_glider_target";
	private const uint Firehorn = 8163;

	// When the dragons take aim, on the phase's clock.
	private static readonly float[] DiveLocks = [126.95f, 131f, 134.95f];

	private const float GroupFar = 4.6f;

	// Bahamut's Favor's three rounds on the phase's clock.
	private static int FavorRound(StratWorld w) => w.Clock < 50f ? 0 : w.Clock < 80f ? 1 : 2;

	// From Nael to the middle. While she stands on it, and from a round's first white circle on: as it was. A tank who drags her a little then doesn't turn the group (AsuMech, 2026-12-29).
	private static float Homeward(StratWorld w, Vector2 nael)
	{
		if (WhiteCircles(w).Count > 0)
			return w.Keep<float>($"homeward {FavorRound(w)}", static w => w.Recall<float?>("homeward") ?? 0f) ?? 0f;

		if (Vector2.Distance(nael, Center) > 2.5f)
			w.Remember("homeward", Bearing(nael, Center));

		return w.Recall<float?>("homeward") ?? 0f;
	}

	// The white circles of this round so far.
	private static List<(Vector2 On, float Start)> WhiteCircles(StratWorld w)
	{
		var since = FavorRound(w) switch { 0 => 20f, 1 => 52f, _ => 91f };
		return w.Aimed(WingsCast).FindAll(c => c.Start > since);
	}

	private static List<StratLive> LiveNael(bool na)
	{
		const string Phase = "P2";
		const string Fall = "P2 Heavensfall";
		const string Quote = "P2 Nael's quotes";
		const string Thunder = "P2 Thunderstruck";
		const string Fire = "P2 Fireballs";
		const string Doomed = "P2 Doom";
		const string Dives = "P2 Dragon dives";
		return
		[
			new(Fall, "Together", string.Empty, 0.2f, 14f, Together),
			new(Fall, "Together", "P1", 127f, 137f, Together),
			new(Fall, "First", string.Empty, 5f, 22f, w => Streams(w, 0)),
			new(Fall, "First", "P1", 130f, 150f, w => Streams(w, 0)),
			new(Fall, "Second", string.Empty, 5f, 26f, w => Streams(w, 1)),
			new(Fall, "Second", "P1", 130f, 152f, w => Streams(w, 1)),
			new(Dives, "First", Phase, 119.5f, 137f, w => Divebombs(w, 0)),
			new(Dives, "Second", Phase, 119.5f, 137f, w => Divebombs(w, 1)),
			new(Dives, "Third", Phase, 119.5f, 139.1f, w => Divebombs(w, 2)),
			new(Quote, "First", Phase, 130.5f, 134.6f, w => Fleeting(w, true)),
			new(Quote, "Second", Phase, 134.6f, 138f, w => Fleeting(w, false)),
			new(Dives, "Back", Phase, 119.5f, 139.1f, w => w.MarkedOnes(DiveMark, 118f).Count > 0 ? OffPools(w, new(Tight(Center, w.Position), "Middle: out of the dives") { Lead = 0.2f }) : null),
			new(Doomed, "Cleanse", Phase, 28f, 115f, Cleanse),
			new(Thunder, "Apart", Phase, 18f, 97f, Struck),
			new(Fire, "Second", Phase, 40.1f, 45.6f, Alone),
			new(Fire, "Third", Phase, 66.4f, 71.8f, Alone),
			new(Quote, "First", Phase, 76.3f, 86.3f, Raven),
			new(Quote, "Second", Phase, 86.3f, 92.8f, AfterRaven),
			new(Quote, "Second", Phase, 24.6f, 27.8f, SecondMove),
			new(Quote, "Second", Phase, 53f, 56.1f, SecondMove),
			new(Doomed, "Turn", Phase, 28f, 115f, Turn),
			new(Quote, "First", Phase, 19f, 24.6f, w => FirstMove(w, "In: close to Nael")),
			new(Quote, "First", Phase, 47f, 53f, w => FirstMove(w, "Stack in front of Nael")),
			new(Fire, "First", Phase, 27.8f, 30.4f, Shared),
			new(Fire, "Second", Phase, 40.1f, 45.6f, Shared),
			new(Fire, "Third", Phase, 66.4f, 71.8f, Shared),
			new(Fire, "Fourth", Phase, 89.4f, 92.9f, Shared),
			Rest(Quote, "First", Phase, 0.3f, 130f, w => Boss(w, Nael) is { } her ? Place(w, Group(w, her.At)) : null, "Your place at Nael"),
		];

		static bool Falling(StratWorld w) => Boss(w, Twintania) is null && w.Objects.Exists(static o => o.Id == Nael);

		static StratCue? Together(StratWorld w) => !Falling(w) || (w.Phase.Length == 0 && Adds(w)) || w.WasHit(HeavensfallHit, 30f, false) || w.Started(BurstCast).Count > 0 ? null
			: new(Tight(Off(0f, 4.5f), w.Position), "Heavensfall: it throws you south") { Throw = PushFrom(Center, 11f, 21f) };

		// Between the slices of the first Thermionic Burst, then a slice further for the second.
		StratCue? Streams(StratWorld w, int set)
		{
			var bursts = w.Started(BurstCast);
			var over = bursts.Count > 0 && w.Clock > bursts[0].Start + 3.05f;
			if (!Falling(w) || over != (set == 1) || (bursts.Count == 0 && !w.WasHit(HeavensfallHit, 30f, false)))
				return null;

			// Whoever takes Nael stands where she's to land.
			var p = w.Practice || !w.You.Tank ? w.Position : w.Position == MT ? OT : MT;
			return set == 1 && p == MT ? new(na ? NaelSpot(true) : Off(0f, -3.1f), "Dalamud Dive: alone where Nael should land")
				: new(StreamSpot(na, p, set == 1), set == 0 ? "Spread out: Meteor Stream" : "One slice over: Meteor Stream");
		}

		// Kept in this order everywhere: who holds Nael turns her away from the others, but comes to the group for what is shared.
		static Vector2 Place(StratWorld w, Vector2 group) => Tight(group, w.Position);

		// How far around Nael the group is, clockwise from her side to the middle.
		static float Turned(StratWorld w)
		{
			var circles = WhiteCircles(w);
			if (circles.Count == 0)
				return 0f;

			// Then back to the front. AsuMech's party stays after the second round.
			var round = FavorRound(w);
			var back = w.Clock > circles[^1].Start + 5.4f && !(w.Practice && round > 0);
			return back ? 0f : circles.Count * 90f;
		}

		static Vector2 Group(StratWorld w, Vector2 nael)
		{
			var home = Homeward(w, nael);
			if (w.Clock > 86.4f && w.Practice)
			{
				if (WhiteCircles(w).Count == 0 && After(w, nael) is { } stand)
					return stand;

				// From the quarter that is nearest to where it stood.
				home += w.Keep<float>("last dance", w =>
				{
					var from = After(w, nael) ?? From(nael, home, GroupFar);
					var best = 0f;
					for (var turn = 90f; turn < 360f; turn += 90f)
					{
						if (Vector2.Distance(From(nael, home + turn, 4.8f), from) < Vector2.Distance(From(nael, home + best, 4.8f), from) - 0.05f)
							best = turn;
					}

					return best;
				}) ?? 0f;
			}

			return From(nael, home + Turned(w), GroupFar);
		}

		StratCue? Turn(StratWorld w) => WhiteCircles(w) is { Count: > 0 } circles && w.Clock < circles[^1].Start + 3.1f && Boss(w, Nael) is { } her
			? Around(w, new(Place(w, Group(w, her.At)), "A quarter clockwise, out of the white circle")) : null;

		// Everyone who isn't in the group goes around the white circle that is coming.
		static StratCue Around(StratWorld w, StratCue cue) => cue with { Pools = [.. w.Casts.FindAll(static c => c.Action == WingsCast).ConvertAll(static c => (c.On, 4.3f))] };

		static Vector2 Clear(StratWorld w, Vector2 at, Vector2? group = null) => w.Casts.Exists(c => c.Action == WingsCast && Vector2.Distance(c.On, at) < 4.7f)
			? Nearest(at, spot => !w.Casts.Exists(c => c.Action == WingsCast && Vector2.Distance(c.On, spot) < 4.9f) && (group is not { } others || Vector2.Distance(others, spot) > 6.4f), 20f)
			: at;

		// The shortest Doom goes first.
		static StratCue? Cleanse(StratWorld w)
		{
			if (!w.You.Statuses.TryGetValue(Doom, out var left) || Boss(w, Nael) is not { } her)
				return null;

			var round = FavorRound(w);
			var dooms = w.Party.FindAll(static p => p.Statuses.ContainsKey(Doom));
			var turn = (round == 0 ? 2 : 3) - dooms.Count + dooms.FindAll(p => !p.You && p.Statuses[Doom] < left).Count;
			var circles = WhiteCircles(w);
			if (turn >= circles.Count)
				return null;

			var circle = circles[turn];
			var there = Floor(w, CleanseCircle).FindAll(at => Vector2.Distance(at, circle.On) < 3f);
			return w.Clock < circle.Start + 3.05f ? null : new(there.Count > 0 ? there[0] : circle.On, "Doom: into the small circle") { Exact = true };
		}

		// Both away from the group, one left and one right.
		StratCue? Struck(StratWorld w)
		{
			var both = w.Party.FindAll(static p => p.Statuses.ContainsKey(Thunderstruck));
			if (!both.Exists(static p => p.You) || Boss(w, Nael) is not { } her)
				return null;

			// The last ones share the Fireball first.
			var round = w.Clock < 30f ? 0 : w.Clock < 55f ? 1 : w.Clock < 75f ? 2 : 3;
			if (round == 3 && w.Clock < 92.7f)
				return null;

			both.Sort(static (a, b) => Nullable.Compare(a.Position, b.Position));
			var other = both.Find(static p => !p.You);
			var home = Homeward(w, her.At);
			var group = Group(w, her.At);
			var mine = w.Keep<Vector2>($"thunder {round}", w =>
			{
				Vector2[] spots;
				if (round == 0)
				{
					var side = w.Practice && na ? 90f : 118f;
					spots = [From(her.At, home + side, 5.2f), From(her.At, home - side, 5.2f)];
				}
				else if (round == 3 && w.Said(0f)?.Row == 6496)
				{
					// From 10 yalms out only the sides are near enough.
					spots = [From(her.At, home + 62f, 11f), From(her.At, home - 62f, 11f)];
				}
				else
				{
					var far = Bearing(group, her.At);
					spots = [From(her.At, far - 35f, round == 3 ? 8.5f : 11f), From(her.At, far + 35f, round == 3 ? 8.5f : 11f)];
				}

				// AsuMech's party has its own order: the side the other one isn't going to.
				if (w.Practice && other != null)
				{
					float Side(Vector2 at) => ((her.At.X - group.X) * (at.Y - group.Y)) - ((her.At.Y - group.Y) * (at.X - group.X));
					if (MathF.Abs(Side(other.At)) < 8f)
						return w.Clock < (round == 3 ? 93.4f : (w.Got(w.You, Thunderstruck) ?? 0f) + 1.9f) ? null : spots[both[0].You ? 0 : 1];

					return Side(other.At) * Side(spots[0]) > 0f ? spots[1] : spots[0];
				}

				return spots[both[0].You ? 0 : 1];
			});
			return mine is { } at ? Around(w, new(Clear(w, at, group), "Thunderstruck: away from everyone") { Lead = round == 3 ? 0.4f : null }) : null;
		}

		// The second Fireball: only one takes it, who then stays out of the third.
		static StratCue? Alone(StratWorld w)
		{
			var one = w.Keep<ulong>("alone", static w => w.Clock is > 40.1f and < 45f && w.Ties.Find(static t => t.Id == FireTie) is { To: > 0 } tie ? tie.To : null);
			if (one != w.You.Id || Boss(w, Nael) is not { } her)
				return null;

			var group = Group(w, her.At);
			return Around(w, new(Clear(w, From(her.At, Bearing(group, her.At), 11f), group), w.Clock < 50f ? "Fireball: take it alone" : "You burn: stay out of the Fireball"));
		}

		static StratCue? Shared(StratWorld w) => Boss(w, Nael) is { } her && w.Ties.Exists(static t => t.Id == FireTie)
			? new(Place(w, Group(w, her.At)), w.Clock is > 40f and < 46f ? "Stay here: one takes the Fireball alone" : "Fireball: share it") : null;

		static StratCue? FirstMove(StratWorld w, string text) => Boss(w, Nael) is { } her && w.Said(w.Clock - 9f) is not null
			? new(Place(w, Group(w, her.At)), text) : null;

		// Iron Chariot: 10 yalms out. The other two are where the group is.
		static StratCue? SecondMove(StratWorld w) => Boss(w, Nael) is not { } her || w.Said(w.Clock - 12f) is not { } said ? null
			: said.Row is 6492 or 6494 ? new(Place(w, From(her.At, Homeward(w, her.At), 11f)), "Out: away from Nael") { Flows = true }
			: new(Place(w, Group(w, her.At)), said.Row == 6493 ? "Stack in front of Nael" : "In: close to Nael") { Flows = true };

		StratCue? Raven(StratWorld w)
		{
			if (Boss(w, Nael) is not { } her || (!w.Practice && w.Said(w.Clock - 9f) is null))
				return null;

			var home = Homeward(w, her.At);
			if (w.Clock < 86f)
				w.Remember("before the dive", her.At);

			return new(RavenSpot(w, na, her.At, home), "Raven Dive: spread around Nael");
		}

		// She's now where the one stood she dived on.
		static Vector2? After(StratWorld w, Vector2 nael) => w.Said(w.Clock - 35f) is not { } said || said.Row is not (6496 or 6497) ? null
			: From(nael, w.Practice && w.Recall<Vector2?>("before the dive") is { } before && Vector2.Distance(before, nael) > 0.5f ? Bearing(nael, before) : Homeward(w, nael), said.Row == 6496 ? 11.5f : 2f);

		// AsuMech's newer versions go back in for the last Fireball, older ones share it outside: to where most of them are.
		static StratCue? AfterRaven(StratWorld w) => w.Practice && w.Clock > 89.4f && w.Clock < 92.8f && Gathered(w) is { } others && Boss(w, Nael) is { } boss
			&& After(w, boss.At) is { } outside && Vector2.Distance(others, outside) > 3f ? new(Place(w, others), "Fireball: share it") { Lead = 0.3f } : StayAfterRaven(w);

		static Vector2? Gathered(StratWorld w)
		{
			var others = w.Party.FindAll(static p => !p.You && !p.Dead);
			foreach (var one in others)
			{
				var near = others.FindAll(p => Vector2.Distance(p.At, one.At) < 3f);
				if (near.Count < 5)
					continue;

				var sum = Vector2.Zero;
				foreach (var p in near)
					sum += p.At;

				return sum / near.Count;
			}

			return null;
		}

		static StratCue? StayAfterRaven(StratWorld w) => Boss(w, Nael) is { } her && w.Clock < (w.Practice ? 92.8f : 89.4f) && After(w, her.At) is { } at
			? new(Place(w, at), w.Clock > 89.4f ? "Fireball: share it" : w.Said(0f)?.Row == 6496 ? "Out: away from Nael" : "In: close to Nael") { Flows = true } : null;
	}

	// The five dragons clockwise from north.
	private static List<Vector2> Dragons(StratWorld w)
	{
		var all = w.Objects.FindAll(static o => o.Id is >= Firehorn and < Firehorn + 5 && Vector2.Distance(o.At, Center) > 15f).ConvertAll(static o => o.At);
		all.Sort(static (a, b) => ((Bearing(Center, a) + 10f) % 360f).CompareTo((Bearing(Center, b) + 10f) % 360f));
		return all;
	}

	// Where the three marked ones pull the dives: between the first two dragons, beside the third, between the last two. Side: which way from the second one's spot there is room for the pools that
	// fall on them before that.
	private static (Vector2 First, Vector2 Second, Vector2 Third, float Side)? DiveSpots(StratWorld w) => w.Keep<(Vector2, Vector2, Vector2, float)>("dives", static w =>
	{
		var dragons = Dragons(w);
		if (dragons.Count != 5)
			return null;

		var ways = dragons.ConvertAll(static at => (Bearing(Center, at) + 10f) % 360f - 10f);
		var first = At((ways[0] + ways[1]) / 2f, 21f);
		var third = At((ways[3] + ways[4]) / 2f, 21f);
		bool Free(Vector2 at) => !Hits(at, dragons[0], first, 11.5f) && !Hits(at, dragons[1], first, 11.5f) && Vector2.Distance(at, first) > 6f;
		foreach (var beside in (float[])[35f, -35f, 25f, -25f, 45f, -45f, 55f, -55f, 65f, -65f, 75f, -75f])
		{
			var at = ways[2] + beside;
			foreach (var side in (float[])[1f, -1f])
			{
				if (Free(At(at, 21f)) && Free(At(at + (side * 24f), 20f)) && !Hits(Center, dragons[2], At(at, 21f), 12f) && !Hits(third, dragons[2], At(at, 21f), 11f))
					return (first, At(at, 21f), third, side);
			}
		}

		return (first, At(ways[2] + 35f, 21f), third, 1f);
	});

	private static StratCue? Divebombs(StratWorld w, int turn)
	{
		var marked = w.MarkedOnes(DiveMark, 118f);
		if (marked.Count <= turn || !marked[turn].You || w.Clock > DiveLocks[turn] + 0.1f || DiveSpots(w) is not { } spots)
			return null;

		switch (turn)
		{
			case 0:
				// A pool falls on this one first.
				return w.Clock < 125.1f ? new(At(Bearing(Center, spots.First) + 25f, 14f), "First dive: drop the pool here")
					: new(spots.First, "First dive: to the wall between the first two dragons") { Lead = 0.2f };
			case 2:
				return w.Clock < 129.9f ? null : OffPools(w, new(spots.Third, "Third dive: to the wall between the last two dragons"));
		}

		// Three pools fall on this one first, and burn 3s later.
		var way = Bearing(Center, spots.Second);
		return w.Clock < 126.6f ? new(At(way + (spots.Side * 55f), 15f), "Second dive: drop the first pool here") { Lead = 0.3f }
			: w.Clock < 129.8f ? new(At(way + (spots.Side * 24f), 20f), "Drop the next two pools here") { Lead = 0.2f }
			: OffPools(w, new(spots.Second, "Second dive: to the wall beside the third dragon") { Lead = 0.1f });
	}

	private static StratCue OffPools(StratWorld w, StratCue cue) => cue with { Pools = [.. Floor(w, HypernovaPuddle).ConvertAll(static at => (at, 5.6f))] };

	// The quote during the dives: spread and the tank away, or the tank away and stack.
	private static StratCue? Fleeting(StratWorld w, bool first)
	{
		if (w.Said(118f) is not { } said || said.Row is not (6500 or 6501) || DiveSpots(w) is not { } spots)
			return null;

		var spread = said.Row == 6500;
		if (w.Position == OT && spread != first)
			return new(Nearest(At(Bearing(Center, spots.Second) + 180f, 12f), at => Unhit(at) && Vector2.Distance(at, Center) > 11f, 20f), "Dalamud Dive: alone") { Lead = 0.3f };

		return !spread || !first ? null
			: new(Nearest(At((int)w.Position * 45f, 7f), at => Unhit(at) && Vector2.Distance(at, Center) > 5f && w.Party.TrueForAll(p => p.You || p.Dead || Vector2.Distance(p.At, at) > 4.6f), 14f), "Meteor Stream: spread");

		bool Unhit(Vector2 at)
		{
			var dragons = Dragons(w);
			return w.Clock > 135f || dragons.Count != 5 || (!Hits(at, dragons[2], spots.Second, 11f) && !Hits(at, dragons[3], spots.Third, 11f) && !Hits(at, dragons[4], spots.Third, 11f));
		}
	}

	private static Vector2 StreamSpot(bool na, PartyPosition p, bool second)
	{
		if (na)
		{
			var way = p switch { MT => 180f, OT => 0f, H1 => 45f, H2 => 315f, M1 => 90f, M2 => 270f, R1 => 135f, _ => 225f };
			return At(way - (second ? 0f : 22.5f), 12f);
		}

		return (p, second) switch
		{
			(MT, _) => At(22.5f, 9.4f),
			(OT, false) => At(292.5f, 10f),
			(OT, true) => At(315f, 9.8f),
			(H1, false) => At(202.5f, 19f),
			(H1, true) => At(225f, 19f),
			(H2, false) => At(157.5f, 19f),
			(H2, true) => At(135f, 19f),
			(M1, false) => At(247.5f, 9.5f),
			(M1, true) => At(270f, 11f),
			(M2, false) => At(112.5f, 9.5f),
			(M2, true) => At(90f, 11f),
			(R1, false) => At(247.5f, 19f),
			(R1, true) => At(270f, 19.5f),
			(_, false) => At(112.5f, 19f),
			_ => At(90f, 19.5f),
		};
	}

	// Around Nael for Raven Dive, 3 yalms from everyone. Home: from her to the middle.
	private static Vector2 RavenSpot(StratWorld w, bool na, Vector2 nael, float home)
	{
		if (w.Practice && na)
			return From(nael, home + (w.Position switch { MT => 180f, OT => 0f, H1 => 45f, H2 => 315f, M1 => 90f, M2 => 270f, R1 => 135f, _ => 225f }), w.Position == MT ? 5f : 6.5f);

		if (w.Practice)
		{
			return nael + (w.Position switch
			{
				MT => new Vector2(-2.75f, -4f),
				OT => new Vector2(2.75f, -4f),
				M1 => new Vector2(-4.5f, 3f),
				M2 => new Vector2(4.5f, 3f),
				H1 => new Vector2(-7.7f, -0.5f),
				H2 => new Vector2(7.7f, -0.5f),
				R1 => new Vector2(-4f, 7.4f),
				_ => new Vector2(4f, 7.4f),
			});
		}

		// The kills: tanks behind, melee beside her, the others on the side of the middle.
		var (turn, far) = w.Position switch
		{
			MT => (215f, 4f),
			OT => (150f, 4f),
			M1 => (75f, 4f),
			M2 => (285f, 4f),
			H1 => (40f, 8f),
			H2 => (10f, 8f),
			R1 => (345f, 10f),
			_ => (322f, 8f),
		};
		return From(nael, home + turn, far);
	}
}
