// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P1: Twintania. How fast she is pushed decides what comes when, so most of this goes by what she does and not by the clock.
internal static partial class UcobStrats
{
	// In each set of Liquid Hell; the fourth set follows one player, the others go to who is furthest away.
	private const int HellDrops = 5;

	// Where Liquid Hell is baited: along the wall, on the side she isn't dragged to.
	private static Vector2[] HellPath(bool na, int set) => (na, set) switch
	{
		(true, 0) => [Off(14.1f, 12.7f), Off(17.1f, 8.3f), Off(18.7f, 3.3f), Off(18.9f, -2f), Off(17.6f, -7.1f), Off(12.7f, -14.1f)],
		(true, 1) => [Off(12.7f, -14.1f), Off(7.7f, -17.4f), Off(2f, -18.9f), Off(-4f, -18.6f), Off(-9.5f, -16.5f), Off(-15f, -11f)],
		(true, _) => [Off(-16.5f, -9.5f), Off(-18.7f, -3.3f), Off(-18.7f, 3.3f), Off(-16.5f, 9.5f), Off(-12.2f, 14.6f), Off(-6.5f, 17.9f)],
		(false, 0) => [Off(1.1f, 19.3f), Off(-4.5f, 18.8f), Off(-10f, 16.5f), Off(-14.5f, 12.8f), Off(-17.6f, 8f), Off(-19.2f, 2f)],
		(false, 1) => [Off(-19f, -1f), Off(-17.9f, -6.5f), Off(-14.7f, -12f), Off(-10f, -16.2f), Off(-4.5f, -18.5f), Off(1f, -18f)],
		(false, _) => [Off(-19f, -2f), Off(-17f, -8.5f), Off(-13f, -14f), Off(-7.5f, -17.5f), Off(-1.5f, -19f), Off(5f, -18f)],
	};

	// The other region's spot: its neurolinks lie the other way round.
	private static Vector2 Mirrored(Vector2 at)
	{
		var axis = At(150f, 1f) - Center;
		var from = at - Center;
		return Center + (axis * (2f * Vector2.Dot(from, axis))) - from;
	}

	private static List<StratLive> LiveTwintania(bool na)
	{
		const string Phase = "P1";
		const string Twist = "P1 Twisters";
		const string Fire = "P1 Fireball";
		const string Hell = "P1 Liquid Hell";
		const string Hatch = "P1 Hatch";
		return
		[
			new(Hell, "Chased", Phase, 80f, 130f, Chased),
			new(Hatch, "Inside", Phase, 41f, 140f, Hatched),
			new(Hell, "Bait", Phase, 27f, 130f, Baits),
			new(Twist, "Move", Phase, 12.3f, 130f, w => Twisters(w, true)),
			new(Twist, "Wait", Phase, 8.5f, 130f, w => Twisters(w, false)),
			new(Fire, "Stack", Phase, 10.5f, 95f, Fireball),
			Rest(Twist, "Wait", string.Empty, 0.5f, 12f, w => Boss(w, Twintania) is null || Adds(w) ? null : w.Clock > 8f && !w.You.Tank ? Ring(w) : Camp(w), "Behind Twintania"),
			Rest(Twist, "Wait", Phase, 0.5f, 140f, w => BehindOrbs(w) ? null : Camp(w), "Behind Twintania"),
		];

		// The orbs fly from her to the neurolinks and burst there: nobody else stands in between or next to one.
		static bool OffOrbs(StratWorld w, Vector2 her, Vector2 at, float wide) => Floor(w, Neurolink).TrueForAll(link =>
		{
			var way = link - her;
			var far = way.Length();
			if (far < 3f)
				return true;

			var along = Math.Clamp(Vector2.Dot(at - her, way) / far, 0f, far + 1f);
			return Vector2.Distance(at, her + (way / far * along)) > wide && Vector2.Distance(at, link - (way / far * 3f)) > wide + 5.2f;
		});

		// On the wrong side of the orbs: wait until they are gone.
		bool BehindOrbs(StratWorld w) => Floor(w, Oviform).Count > 0 && Boss(w, Twintania) is { } boss && OffOrbs(w, boss.At, w.You.At, 2.5f) && Boss(w, Twintania) is { } her && Floor(w, Neurolink).Exists(link =>
			Vector2.Distance(link, her.At) > 3f && Camp(w) is { } to && Cross(link - her.At, w.You.At - her.At) * Cross(link - her.At, to - her.At) < 0f
			&& Cross(to - w.You.At, her.At - w.You.At) * Cross(to - w.You.At, link - w.You.At) < 0f);

		static float Cross(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

		// Where the group stands. While she turns or walks it stays where it was for as long as that will do.
		Vector2? Behind(StratWorld w)
		{
			if (Boss(w, Twintania) is not { } her)
				return null;

			if (w.Practice)
				return AtCamp(w, her.At, Off(0.1f, -4f), Off(-4f, 1.5f), Off(-3.5f, 7.5f), Floor(w, Oviform).Count > 0 ? Off(5.3f, 9.5f) : Off(5.3f, 5.7f));

			return w.Hold("behind her", at => Vector2.Distance(at, her.At) is > 3.2f and < 7f && MathF.Abs(Apart(Bearing(her.At, at), her.Bearing + 180f)) < 95f && OffOrbs(w, her.At, at, 2.6f), () =>
			{
				foreach (var far in (float[])[4.7f, 6f])
				{
					foreach (var turn in (float[])[0f, 20f, -20f, 40f, -40f, 60f, -60f, 80f, -80f])
					{
						if (From(her.At, her.Bearing + 180f + turn, far) is var at && OffOrbs(w, her.At, at, 3.2f))
							return at;
					}
				}

				return From(her.At, her.Bearing + 180f, 4.7f);
			});
		}

		// AsuMech drags her to the same four places every time. The first three it names for the markers in NA.
		Vector2 AtCamp(StratWorld w, Vector2 her, Vector2 north, Vector2 firstWest, Vector2 west, Vector2 east)
		{
			var at = na ? her : Mirrored(her);
			var spot = w.Clock < 25f ? north : at.X > 103.5f ? east : at.X > 96.5f ? north : at.Y > 101.5f || !na ? west : firstWest;
			return na ? spot : Mirrored(spot);
		}

		// The tanks: at her front, and at her side.
		Vector2? Camp(StratWorld w)
		{
			if (Boss(w, Twintania) is not { } her || Behind(w) is not { } back)
				return null;

			return !w.You.Tank ? Tight(back, w.Position)
				: Faced(w, her) ? AtCamp(w, her.At, Off(0.1f, -13f), Off(-11.2f, -3.5f), Off(-12.2f, 5.9f), Off(13.3f, 5.7f))
				: AtCamp(w, her.At, Off(-4.5f, -6.5f), Off(-7.5f, 1f), Off(-8.5f, 10.4f), Off(11.2f, 9.2f));
		}

		// In AsuMech she has no target, but she looks at the tank who has her.
		static bool Faced(StratWorld w, StratObject her)
		{
			float Off(StratPlayer p) => MathF.Abs(Apart(her.Bearing, Bearing(her.At, p.At)));
			return !w.Practice ? w.Holds(Twintania) : w.Party.Find(static p => p.Tank && !p.You && !p.Dead) is not { } other || Off(w.You) <= Off(other);
		}

		// Around the place behind her. Those with a Hatch have their own place.
		Vector2? Ring(StratWorld w)
		{
			if (Boss(w, Twintania) is not { } her || Behind(w) is not { } back)
				return null;

			var way = Bearing(her.At, back) + ((na ? 1f : -1f) * 90f);
			var step = na ? -36f : 36f;
			var usual = From(back, way + (((int)w.Position - 2) * step), 6.3f);
			return OffOrbs(w, her.At, usual, 2.6f) ? usual : Nearest(usual, at => OffOrbs(w, her.At, at, 2.8f) && Vector2.Distance(at, her.At) > 4f);
		}

		// Everyone's Twister drops where they stood, so back in there.
		StratCue? Twisters(StratWorld w, bool move)
		{
			var since = w.Started(TwisterCast) is { Count: > 0 } began ? w.Clock - began[^1].Start : w.Clock < 11.5f ? 0f : 99f;
			if (since > (move ? 7.6f : 1.45f) || (move && since < 1.45f) || Camp(w) is not { } mine || Behind(w) is not { } back || Boss(w, Twintania) is not { } her)
				return null;

			if (w.You.Tank)
				return move ? Past(w, new(From(mine, Bearing(her.At, mine) + (na ? 80f : -80f), 3f), "A step aside, off your Twister")) : null;

			return !move ? Ring(w) is { } spot ? new(spot, "Spread behind Twintania") : null
				: Past(w, Outs(w) == w.Position ? Out(w, back) : new(Tight(back, w.Position), "Back in, off your Twister"));
		}

		// The first one goes to four damage dealers and one healer. AsuMech's party leaves someone else out.
		PartyPosition? Outs(StratWorld w) => w.Clock > 40f || w.MarkedOnes(FireballMark, 0f) is not { Count: > 0 } marked ? null
			: w.Practice ? Array.Find(na ? (PartyPosition[])[H2, H1] : [R1, R2], p => w.Who(p) is { } one && one.Id != marked[0].Id)
			: marked[0].Healer && w.PositionOf(marked[0]) == H2 ? H1 : H2;

		StratCue Out(StratWorld w, Vector2 back) => new(Ring(w) is { } ring ? From(back, Bearing(back, ring), 9f) : back, "Stay out of the Fireball");

		StratCue? Fireball(StratWorld w)
		{
			var marked = w.MarkedOnes(FireballMark, w.Clock - 9f);
			if (marked.Count == 0 || w.WasHit(FireballHit, 9f, false) || w.You.Tank || Behind(w) is not { } back)
				return null;

			return Past(w, w.Position == Outs(w) ? Out(w, back) : new(Tight(w.Practice ? Group(w, back) : back, w.Position), "Share the Fireball"));
		}

		// AsuMech's party always stands in the same place, wherever she looks.
		static Vector2 Group(StratWorld w, Vector2 back)
		{
			var near = w.Party.FindAll(p => !p.You && !p.Tank && !p.Dead && Vector2.Distance(p.At, back) < 6f);
			var sum = Vector2.Zero;
			near.ForEach(p => sum += p.At);
			return near.Count > 2 ? sum / near.Count : back;
		}

		// Whose Hatch it is: one per neurolink, by position.
		StratCue? Hatched(StratWorld w)
		{
			var start = w.Started(GenerateCast) is { Count: > 0 } began ? began[^1].Start : -99f;
			if (w.Clock > start + 12f)
				return null;

			var marked = w.MarkedOnes(HatchMark, start - 1.5f);
			var links = Floor(w, Neurolink);
			var orbs = w.Objects.FindAll(static o => o.Id == Oviform && !o.Hidden);
			if (!marked.Exists(static p => p.You) || links.Count == 0 || Boss(w, Twintania) is not { } her || (w.Clock > start + 4.5f && orbs.Count == 0))
				return null;

			var spots = links.ConvertAll(l => From(l, Bearing(l, her.At), 0.3f));
			var mine = marked.Count > spots.Count ? 0 : w.Share($"links {start:0}", marked, [.. spots]) ?? 0;

			// A Twister may still come on top: next to it until that is on the floor.
			var twists = w.Started(TwisterCast);
			var since = w.Clock - start;
			var twist = twists.Count > 0 && twists[^1].Start > start ? w.Clock - twists[^1].Start : -1f;
			var wait = start > 60f && (start < 75f || start > 105f) && (twist < 0f ? since < 4.8f : twist < 1.45f);
			return Past(w, wait ? new(From(spots[mine], Bearing(her.At, spots[mine]), 2.4f), "Hatch: wait next to the neurolink")
				: new(spots[mine], "Hatch: into the neurolink") { Flows = start > 60f });
		}

		// How many drops of Liquid Hell so far. After a late second push the clock goes back at the second Fireball, and what was before is forgotten.
		static int Drops(StratWorld w) => w.HitsFrom(LiquidHellHit, 0f).Count + (w.Start > 85f ? 4 * HellDrops : 0);

		StratCue? Baits(StratWorld w)
		{
			var drops = Drops(w);
			var (set, gone) = (drops / HellDrops, drops % HellDrops);

			// One more step after the last one.
			if (gone == 0 && drops > 0 && w.WasHit(LiquidHellHit, 1.8f, false))
				(set, gone) = (set - 1, HellDrops);

			// The next one steps in for a ranged with a Hatch.
			PartyPosition[] order = !w.Practice ? [R1, R2] : na ? [R1, R2, M2] : [R1, H2];
			if (set is 3 or > 4 || Array.Find(order, p => w.Who(p) is { } one && !Hatching(w, one, set)) != w.Position)
				return null;

			var links = Floor(w, Neurolink).Count;
			var generates = w.Started(GenerateCast);
			var due = set switch
			{
				0 => links > 0,
				1 => generates.Count > 0,
				2 => links > 1,
				_ => w.Clock > 107f && w.Started(TwisterCast) is { Count: > 0 } twists && w.Clock > twists[^1].Start + 1.45f && Floor(w, Oviform).Count == 0,
			};
			if (!due && gone == 0)
				return null;

			var path = w.Practice && !na && set > 1 ? Array.ConvertAll(HellPath(true, set), Mirrored) : HellPath(na, set);
			return Past(w, new(path[gone], gone == 0 ? "Liquid Hell: bait it at the wall" : "Keep running along the wall") { Flows = gone > 0 });
		}

		// AsuMech's party goes by who had the last Hatch, also when it is over.
		static bool Hatching(StratWorld w, StratPlayer who, int set) => (!w.Practice || set is 1 or 4) && w.Started(GenerateCast) is { Count: > 0 } began
			&& w.Clock < began[^1].Start + (w.Practice ? 18f : 7f) && w.MarkedOnes(HatchMark, began[^1].Start - 1.5f).Exists(p => p.Id == who.Id);

		// The fourth set follows whoever got the first one.
		StratCue? Chased(StratWorld w)
		{
			var drops = Drops(w);
			var gone = drops - (3 * HellDrops);
			if (gone is < 1 or > HellDrops || !w.ThrownAtYou(LiquidHellHit, w.Clock - 1.6f))
				return null;

			// Along the wall, the way that is free of the last pools and the neurolinks.
			if (w.Keep<(float From, float Turn)>("chased", w =>
			{
				var from = Bearing(Center, w.You.At);
				var full = Floor(w, HellPuddle);
				full.AddRange(Floor(w, Neurolink));
				float Bad(float turn)
				{
					var bad = 0f;
					for (var i = 1; i <= HellDrops; i++)
						bad += full.FindAll(at => Vector2.Distance(at, Run(from, turn, i)) < 8f).Count;

					return bad;
				}

				return (from, Bad(1f) <= Bad(-1f) ? 1f : -1f);
			}) is not { } way)
				return null;

			return Past(w, new(Run(way.From, way.Turn, gone), "It follows you: keep running along the wall") { Flows = gone > 1 });

			static Vector2 Run(float from, float turn, int step) => At(from + (turn * (6f + (step * 24f))), 18.5f);
		}
	}
}
