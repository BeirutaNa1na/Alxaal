// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's own marks in The Weapon's Refrain, for the steps of the scenes with the same mechanic and key. The times are the timeline's phase clock. Checked against 12 EU and 12 NA kills (December 2026)
// and AsuMech's party. This part: what all phases share.
internal static partial class UwuStrats
{
	private const uint Garuda = 8722;
	private const uint Sister = 8723;
	private const uint Titan = 8727;
	private const uint Boulder = 8728;
	private const uint Ifrit = 8730;
	private const uint InfernalNail = 8731;
	private const uint UltimaWeapon = 8734;
	private const uint Orb = 8735;

	private const uint FeatherRainCast = 11085;
	private const uint LandslideCast = 11120;
	private const uint AwakeLandslideCast = 11121;

	// The tether Mesohigh goes along, and the mark of a sister's song.
	private const uint MesohighTie = 4;
	private const string SongMark = "d1014trg_a0h";

	// The steps Alxaal marks in the fight, in the order they're asked: the first one with a spot is shown.
	public static List<StratLive> Live(UwuStratPicks picks)
	{
		List<StratLive> all = [.. LiveGaruda(picks), .. LiveIfrit(picks), .. LiveTitan(), .. LiveBits(), .. LivePredation(), .. LiveAnnihilation(picks), .. LiveSuppression(), .. LiveRoulette(picks)];
		return StratLive.InOrder(all);
	}

	private static Vector2 Ahead(Vector2 from, float bearing, float distance) => from + (At(bearing, distance) - Center);

	// Something that hits in so many seconds. Half: a line with half this width, from there to where it looks. Inner: a ring that is safe up to there.
	private readonly record struct Hit(Vector2 At, float Radius, float Left)
	{
		public float Bearing { get; init; }

		public float Half { get; init; }

		public float Inner { get; init; }

		public bool Reaches(Vector2 at, float margin)
		{
			if (Half > 0f)
			{
				var way = StratMap.At(Bearing, 1f) - Center;
				var to = at - At;
				var along = Vector2.Dot(to, way);
				return along > -margin && along < Radius + margin && MathF.Abs((way.X * to.Y) - (way.Y * to.X)) < Half + margin;
			}

			var far = Vector2.Distance(at, At);
			return far < Radius + margin && (Inner <= 0f || far > Inner - margin);
		}
	}

	private static float RadiusOf(uint action) => action switch
	{
		// Feather Rain; Weight of the Land; Eruption and Radiant Plume; a boulder's Burst.
		FeatherRainCast => 3f,
		11109 => 6f,
		11098 or 11105 => 8f,
		11114 => 5f,
		// Great Whirlwind, Gigastorm and the sisters' wheels.
		11073 => 8f,
		11078 => 6.5f,
		11084 => 8.7f,
		11086 => 8.7f,
		// Light Pillar.
		11139 => 3f,
		_ => 0f,
	};

	// What the enemies are casting on the floor.
	private static List<Hit> Hits(StratWorld w)
	{
		var hits = new List<Hit>();
		var awake = w.Cast(AwakeLandslideCast);
		foreach (var cast in w.Casts)
		{
			if (RadiusOf(cast.Action) is > 0f and var radius)
			{
				hits.Add(new Hit(cast.At, radius, cast.Left));
				continue;
			}

			switch (cast.Action)
			{
				// Eye of the Storm.
				case 11090:
					hits.Add(new Hit(cast.At, 25f, cast.Left) { Inner = 12f });
					break;
				case LandslideCast or 11298 or 11135:
					hits.Add(new Hit(cast.At, 40f, cast.Left) { Bearing = cast.Bearing, Half = 3f });
					break;
				case 11103:
					hits.Add(new Hit(cast.At, 45f, cast.Left) { Bearing = cast.Bearing, Half = 9f });
					break;
				case 11104:
					hits.Add(new Hit(cast.At, 45f, cast.Left) { Bearing = cast.Bearing, Half = 5f });
					break;
			}
		}

		// Once he is awake a second Landslide goes through the gaps two seconds later, without a word.
		if (awake is { } titan)
			w.Remember("second lines", (titan.At, titan.Bearing, w.Clock + titan.Left + 2.1f));

		if (w.Recall<(Vector2 At, float Bearing, float Clock)?>("second lines") is { } next && w.Clock < next.Clock && !w.Casts.Exists(static c => c.Action == 11298))
		{
			foreach (var line in SecondLines)
				hits.Add(new Hit(next.At, 40f, next.Clock - w.Clock) { Bearing = next.Bearing + line, Half = 3f });
		}

		// A line or a weight still hits for a moment after its cast bar is gone.
		var now = hits.ConvertAll(h => (h, w.Clock + h.Left + 0.35f));
		foreach (var (old, end) in w.Recall<(Hit Hit, float End)[]>("just cast") ?? [])
		{
			if (end > w.Clock && end < w.Clock + 0.4f && !now.Exists(n => n.h.At == old.At && n.h.Bearing == old.Bearing && n.h.Radius == old.Radius))
			{
				hits.Add(old with { Left = end - w.Clock });
				now.Add((old, end));
			}
		}

		w.Remember("just cast", now.ToArray());
		return hits;
	}

	private static bool Clear(List<Hit> hits, Vector2 at, float margin) => !hits.Exists(h => h.Reaches(at, margin));

	// Whether you get there without being hit on the way, when you leave in a moment.
	private static bool InTime(List<Hit> hits, Vector2 from, Vector2 to, float think = 0.5f)
	{
		const float Speed = 6f;
		var far = Vector2.Distance(from, to);
		return hits.TrueForAll(h => !h.Reaches(far < 0.1f ? to : from + ((to - from) / far * MathF.Min(far, Speed * MathF.Max(0f, h.Left - think))), 0.1f));
	}

	// The place out of everything that is being cast, close to you and to where you should be. It stays the same until something new comes there. When there's no time to get out of everything: out of
	// what hits first, and on from there.
	private static Vector2? Dodge(StratWorld w, string name, List<Hit> hits, Vector2 near, float reach, float margin = 0.8f, float stay = 0.3f)
	{
		if (hits.Count == 0)
			return null;

		// The spot of before, and how long it is out of everything. A new one has to be good for longer.
		var kept = w.Recall<Vector2?>(name) is { } known && Vector2.Distance(known, Center) <= reach ? known : (Vector2?)null;
		var good = -1f;
		if (kept is { } old)
		{
			good = float.MaxValue;
			foreach (var hit in hits)
			{
				if (hit.Reaches(old, 0f))
					good = MathF.Min(good, hit.Left);
			}

			if (good == float.MaxValue)
				return old;
		}

		var left = hits.ConvertAll(static h => h.Left);
		left.Sort();

		// Nobody leaves a good place just as the next one hits.
		if (kept != null && left[0] < 0.9f && good > left[0] + 1.8f)
			return kept;

		for (var i = left.Count - 1; i >= 0; i--)
		{
			if (i < left.Count - 1 && left[i + 1] - left[i] < 0.1f)
				continue;

			if (left[i] < good - 0.05f)
				return kept;

			var these = hits.FindAll(h => h.Left <= left[i]);
			// Out of a circle you go right away; lines come twice, and the second time there is time for.
			if ((Find(these, margin, 0.9f) ?? Find(these, margin * 0.4f, 0.9f) ?? (these.Exists(static h => h.Half > 0f) ? null : Find(these, margin * 0.4f, 0.35f))) is { } at)
				return Pick(at);
		}

		var first = hits.FindAll(h => h.Left <= left[0] + 0.1f);
		return (Find(first, margin * 0.4f, 0.7f) ?? Find(first, 0f, 0.3f)) is { } late ? Pick(late) : null;

		Vector2 Pick(Vector2 at)
		{
			w.Remember(name, at);
			return at;
		}

		Vector2? Find(List<Hit> of, float wide, float think)
		{
			Vector2? best = null;
			var least = float.MaxValue;
			for (var x = -reach; x <= reach; x += 0.5f)
			{
				for (var z = -reach; z <= reach; z += 0.5f)
				{
					var at = Off(x, z);
					var cost = Vector2.Distance(at, w.You.At) + (stay * Vector2.Distance(at, near));
					if (cost < least && Vector2.Distance(at, Center) <= reach && Clear(of, at, wide) && InTime(of, w.You.At, at, think) && (think < 0.8f || (InTime(of, w.You.At, at, think + 0.25f) && InTime(of, w.You.At, at, think - 0.3f))))
						(best, least) = (at, cost);
				}
			}

			return best;
		}
	}

	// Out of Feather Rain and whatever else comes then. It goes where everyone stands as she jumps, a second and a half before the cast that shows it, and that cast only takes a second.
	private static StratCue? Feathers(StratWorld w, string name, float jump, Vector2 near, params List<Hit> also)
	{
		if (w.Keep<(Vector2[] At, float Clock)>(name + " from", static w => (w.Party.FindAll(static p => !p.Dead).ConvertAll(static p => p.At).ToArray(), w.Clock)) is not { } from
			|| w.Clock > jump + 2.6f)
			return null;

		var hits = Hits(w);
		if (w.Clock < jump + 1.4f || !w.Casts.Exists(static c => c.Action == FeatherRainCast))
			hits.AddRange(Array.ConvertAll(from.At, at => new Hit(at, 3f, MathF.Max(0.1f, jump + 2.5f - w.Clock))));

		hits.AddRange(also);
		return Dodge(w, name, hits, near, 17.5f) is { } at ? new(at, "Out of the feathers") : null;
	}

	// Who has a boss. AsuMech's are the main tank's from the start, also before they target anyone.
	private static bool HasBoss(StratWorld w, uint boss) => w.Practice ? w.Position == PartyPosition.MT : w.Holds(boss);

	// Back to a place between mechanics (StratLive.Idle), around what's still being cast on the way there.
	private static StratLive Rest(string mechanic, string key, string phase, float from, float to, Func<StratWorld, Vector2?> spot, string text)
	{
		return new StratLive(mechanic, key, phase, from, to, w =>
		{
			if (!w.Practice || spot(w) is not { } at)
				return null;

			var hits = Hits(w);
			if (hits.Count > 0 && (!Clear(hits, at, 0.4f) || !Clear(hits, w.You.At, 0.4f) || !InTime(hits, w.You.At, at)))
			{
				return Dodge(w, "rest", hits, at, 18f, stay: 0.5f) is { } safe
					// The way there may lead out of it just as fast.
					? OutAfter(hits, w.You.At, at) <= OutAfter(hits, w.You.At, safe) + 0.5f ? new(at, w.You.Tank ? "Your place at the boss" : text) : new(safe, "Out of it") : null;
			}

			return Vector2.Distance(at, w.You.At) > 1f ? new(at, w.You.Tank ? "Your place at the boss" : text) : null;
		}) { Walk = spot, Waits = true };
	}

	// How far you go on this way until nothing hits you any more, to its end.
	private static float OutAfter(List<Hit> hits, Vector2 from, Vector2 to)
	{
		var far = Vector2.Distance(from, to);
		if (!Clear(hits, to, 0.3f))
			return float.MaxValue;

		for (var gone = far; gone > 0f; gone -= 0.25f)
		{
			if (!Clear(hits, from + ((to - from) / far * gone), 0.1f))
				return gone;
		}

		return 0f;
	}

	// The middle of everyone else who is alive.
	private static Vector2 Others(StratWorld w)
	{
		var sum = Vector2.Zero;
		var count = 0;
		foreach (var player in w.Party)
		{
			if (!player.You && !player.Dead)
			{
				sum += player.At;
				count++;
			}
		}

		return count > 0 ? sum / count : w.You.At;
	}
}
