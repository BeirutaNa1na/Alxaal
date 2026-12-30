// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P3: Bahamut Prime, from Heavensfall on.
internal static partial class UcobStrats
{
	private const uint TwinDiveCast = 9906;
	private const uint TowerCast = 9951;
	private const uint HatchHit = 9903;

	private const string NaelMark = "m0196_nael_dive";

	// Where the three bosses are at the wall, once all of them are there.
	private static (float Bahamut, float Nael, float Twintania)? ThreeWays(StratWorld w, string name) => w.Keep<(float, float, float)>(name, static w =>
		WallWay(w, Bahamut, 20f) is { } him && WallWay(w, Nael, 20f) is { } nael && WallWay(w, Twintania, 20f) is { } her ? (him, nael, her) : null);

	// Whether a spot is out of the lines the bosses are about to dive along.
	private static bool OffDives(StratWorld w, Vector2 at)
	{
		foreach (var cast in w.Casts)
		{
			if (cast.Action is DiveCast or TwinDiveCast)
			{
				var ahead = StratMap.At(cast.Bearing, 1f) - Center;
				var d = at - cast.At;
				if ((d.X * ahead.X) + (d.Y * ahead.Y) > 0f && MathF.Abs((d.X * ahead.Y) - (d.Y * ahead.X)) < (cast.Action == DiveCast ? 7.5f : 5.5f))
					return false;
			}
		}

		return true;
	}

	// --- Heavensfall

	private static List<StratLive> LiveHeavensfall(bool na)
	{
		const string Phase = "P3";
		const string Fall = "P3 Heavensfall Trio";
		return
		[
			new(Fall, "Dives", Phase, 170.5f, 175.5f, w => ThreeWays(w, "heavensfall") is { } ways && w.Started(DiveCast).Exists(static s => s.Start > 169f)
				&& w.Hold("dive spot", at => OffDives(w, at), () => Clear(Beside(w, ways), 19f, at => OffDives(w, at))) is { } spot
				? new(spot, "Out of the two dives") { Lead = 0.1f } : null),
			new(Fall, "Twisters", Phase, 175.5f, 177.7f, w => ThreeWays(w, "heavensfall") is { } ways
				? new(Clear(Bearing(Center, w.Recall<Vector2?>("dive spot") ?? At(Beside(w, ways), 19f)), 13f, at => OffTwisters(w, at, 2.8f)), "Inward, off your Twister") { Lead = 0.05f } : null),
			new(Fall, "Count", Phase, 177.5f, 180.6f, w => Tower(w) is { } tower && Puddles(w) is { Count: > 0 } puddles
				? Past(w, new(Clear(tower, 5f, at => OffTwisters(w, at, 2.8f) && puddles.TrueForAll(p => Vector2.Distance(p, at) > 7f)), "Inside the Megaflare circles") { Lead = 0.1f }) : null),
			new(Fall, "Throw", Phase, 180.6f, 182.25f, w => Tower(w) is { } tower
				? Past(w, new(At(tower, 9f), "In line with your tower") { Lead = 0.1f, Throw = PushFrom(Center, 11f, 21f) }) : null),
			new(Fall, "Tower", Phase, 182.25f, 184.7f, w => Tower(w) is { } tower ? Past(w, new(At(tower, 21f), "Your tower")) : null),
			new(Fall, "Slices", Phase, 184.7f, 194.6f, Slices),
			new(Fall, "Stack", Phase, 194.6f, 202.2f, w => new(Tight(Center, w.Position), w.Clock < 197.2f ? "Share the Fireball" : "Gigaflare: everyone together") { Lead = 0.1f, Pools = [.. Floor(w, HypernovaPuddle).ConvertAll(static at => (at, 5.6f))] }),
			Rest(Fall, "Dives", Phase, 162f, 170.5f, static w => Tight(Center, w.Position), "Middle"),
			Rest(Fall, "Stack", Phase, 202.2f, 218.5f, static w => w.Position == MT ? Off(0f, -3f) : Tight(Off(0f, 3f), w.Position), "Behind Bahamut"),
		];

		// The boss in the middle of the three.
		static float Middle((float Bahamut, float Nael, float Twintania) ways)
		{
			var (him, her) = (Apart(ways.Bahamut, ways.Nael), Apart(ways.Twintania, ways.Nael));
			return ways.Nael + ((him + her) / 3f);
		}

		// Tanks at Nael, two on each side of the three, two across.
		float Beside(StratWorld w, (float Bahamut, float Nael, float Twintania) ways)
		{
			var p = w.Position;
			if (w.Practice && !na && !IsSupport(p))
				p = p switch { M1 => R1, M2 => R2, R1 => M1, _ => M2 };

			return p switch
			{
				MT => ways.Nael - 10f,
				OT => ways.Nael + 10f,
				H1 => Middle(ways) - 80f,
				H2 => Middle(ways) + 80f,
				M1 => ways.Nael + 190f,
				M2 => ways.Nael + 170f,
				R1 => Middle(ways) - 100f,
				_ => Middle(ways) + 100f,
			};
		}

		static bool OffTwisters(StratWorld w, Vector2 at, float far) => Floor(w, TwisterCloud).TrueForAll(t => Vector2.Distance(t, at) > far);

		static List<Vector2> Puddles(StratWorld w) => w.Aimed(PuddleCast).FindAll(static p => p.Start > 176f).ConvertAll(static p => p.On);

		// The nearest place to this one that will do, along the circle first.
		static Vector2 Clear(float bearing, float far, Func<Vector2, bool> safe)
		{
			for (var step = 0; step <= 36; step++)
			{
				foreach (var more in (ReadOnlySpan<float>)[0f, -2f, 2f, -4f])
				{
					foreach (var side in (ReadOnlySpan<float>)[1f, -1f])
					{
						var at = At(bearing + (side * step * 5f), MathF.Min(far + more, 21f));
						if (safe(at))
							return at;
					}
				}
			}

			return At(bearing, far);
		}

		// Counted clockwise from Nael, his own tower first.
		static float? Tower(StratWorld w) => w.Keep<float>("fall tower", static w =>
		{
			if (ThreeWays(w, "heavensfall") is not { } ways)
				return null;

			var towers = w.Started(TowerCast).FindAll(static t => t.Start is > 175f and < 184f).ConvertAll(static t => t.At);
			if (towers.Count != 8)
				return null;

			var bearings = towers.ConvertAll(at => (Bearing(Center, at) - ways.Nael + 725f) % 360f);
			bearings.Sort();
			return bearings[Array.IndexOf(TowerOrder, w.Position)] - 5f + ways.Nael;
		});

		// The first slice is next to you, whichever way they go round: beside it, then in it once it's gone.
		static StratCue? Slices(StratWorld w)
		{
			if (Tower(w) is not { } tower)
				return null;

			var first = w.Keep<float>("first slice", static w =>
			{
				var slices = w.Casts.FindAll(static c => c.Action == BurstCast);
				if (slices.Count == 0)
					return null;

				var mine = Bearing(Center, w.You.At);
				return MathF.Abs(Apart(slices[0].Bearing, mine)) <= 90f ? slices[0].Bearing : slices[0].Bearing + 180f;
			});
			if (first is not { } slice)
				return w.Clock > 187f ? null : new(At(tower, 11f), "Inward: slices come from the middle");

			if (w.Clock < 189.35f)
			{
				var side = w.Keep<float>("slice side", w => Apart(Bearing(Center, w.You.At), slice) >= 0f ? 1f : -1f) ?? 1f;
				return new(Free(w, slice + (side * 21f)), "Beside the first slice");
			}

			return new(Free(w, slice), "Where the first slice was") { Lead = 0f };
		}

		static Vector2 Free(StratWorld w, float bearing)
		{
			var pools = Floor(w, HypernovaPuddle);
			foreach (var far in (ReadOnlySpan<float>)[9f, 10.5f, 7.5f, 12f, 14f, 16f, 18f])
			{
				if (pools.TrueForAll(p => Vector2.Distance(p, At(bearing, far)) > 5.6f))
					return At(bearing, far);
			}

			return At(bearing, 9f);
		}
	}

	// --- Tenstrike

	private static List<StratLive> LiveTenstrike(bool na)
	{
		const string Phase = "P3";
		const string Ten = "P3 Tenstrike Trio";

		// The neurolinks, and where the others wait: the ones who step in next (by neurolink) among them.
		Vector2[] usual = na ? [Links(true)[0], Links(true)[1], Links(true)[2]] : [Links(false)[0], Links(false)[2], Links(false)[1]];
		float[] edges = na ? [50f, 85f, 177f, 290f, 320f] : [265f, 225f, 150f, 115f, 95f];
		int[] cuts = na ? [4, 2, 1] : [0, 1, 4];
		PartyPosition[] row = [R1, H1, M1, MT, OT, M2, H2, R2];
		return
		[
			new(Ten, "First", Phase, 231.7f, 238.35f, w => Hatch(w) is { } mine
				? new(mine.Link ? Link(w, mine.At) : At(edges[mine.At], na ? 17f : 18.5f), mine.Link ? "Hatch: into your neurolink" : "To the wall, beside the neurolinks") { Exact = mine.Link } : null),
			new(Ten, "Second", Phase, 238.35f, 243.7f, w => Hatch(w) is { } mine
				? mine.Link ? new(At(Bearing(Center, Link(w, mine.At)), na ? 17.5f : 18.5f), "Straight back to the wall") { Lead = 0.1f }
				: Array.IndexOf(cuts, mine.At) is >= 0 and var link ? new(Link(w, link), "Step in: the second orbs are yours") { Exact = true, Lead = 0.3f } : null : null),
			new(Ten, "Early", Phase, 243.7f, 248.98f, w => Shaker(w, true)),
			new(Ten, "Late", Phase, 248.98f, 253.98f, w => Shaker(w, false)),
			new(Ten, "Together", Phase, 253.98f, 256.4f, w => new(Tight(Camp(w), w.Position), "Gigaflare: everyone together") { Lead = 0f }),
			Rest(Ten, "First", Phase, 218.5f, 231.7f, w => w.Practice ? Home(w.Position) : null, "Your place in the spread"),
			Rest(Ten, "Together", Phase, 256.4f, 275.5f, static w => w.Position == MT ? Off(0f, -3f) : Tight(Off(0f, 3f), w.Position), "Behind Bahamut"),
		];

		// The real one, which is never quite in the same place.
		Vector2 Link(StratWorld w, int index)
		{
			var at = usual[index];
			return Floor(w, Neurolink).Find(real => Vector2.Distance(real, at) < 4f) is var found && found != default ? found : at;
		}

		Vector2 Home(PartyPosition p) => na ? At(HomeWay(p), 12f) : Off((Array.IndexOf(row, p) - 3.5f) * 3.25f, 0f);

		static float HomeWay(PartyPosition p) => p switch { MT => 0f, OT => 180f, H1 => 270f, H2 => 90f, M1 => 225f, M2 => 135f, R1 => 45f, _ => 315f };

		// Whose orbs they are: a neurolink each. The others share the places at the wall.
		(bool Link, int At)? Hatch(StratWorld w)
		{
			var marked = w.MarkedOnes(HatchMark, 229f);
			if (marked.Count < 3)
				return null;

			marked = marked[..3];
			var link = marked.Exists(static p => p.You);
			var group = link ? marked : w.Party.FindAll(p => !marked.Contains(p));
			if (!w.Practice)
				return w.Keep<int>("ten spot", w => w.Share("ten", group, link ? usual : Array.ConvertAll(edges, e => At(e, 17f)))) is { } spot ? (link, spot) : null;

			if (na)
				return (link, Closest(w, group, link ? Array.ConvertAll(usual, static l => Bearing(Center, l)) : edges, HomeWay));

			return (link, group.FindAll(p => Array.IndexOf(row, w.PositionOf(p)) < Array.IndexOf(row, w.Position)).Count);
		}

		Vector2 Camp(StratWorld w) => w.Practice && !na ? Links(false)[2] : Off(0f, -7.5f);

		StratCue? Shaker(StratWorld w, bool early)
		{
			var marked = w.MarkedOnes(ShakerMark, 240f);
			if (marked.Count < 4)
				return null;

			var first = marked[..4];
			var set = early ? first : w.Party.FindAll(p => !first.Contains(p));
			if (!set.Exists(static p => p.You))
				return new(Tight(Camp(w), w.Position), early ? "Wait: your Earth Shaker is next" : "Back to the others") { Lead = early ? null : 0.05f };

			var south = w.Practice && !na;
			float[] ways = south ? [255f, 325f, 35f, 105f] : [67f, 140f, 220f, 293f];
			var far = south ? early ? 18f : 11.5f : early ? 13f : 8.5f;
			var name = early ? "shaker 1" : "shaker 2";
			var mine = w.Practice ? Closest(w, set, ways, na ? HomeWay : p => ShakerFrom(w, p)) : w.Keep<int>(name, w => w.Share(name, set, Array.ConvertAll(ways, way => At(way, far)))) ?? 0;
			return new(At(ways[mine], far), early ? "Earth Shaker: away from the others" : "Earth Shaker: out, inside the circles") { Lead = early ? null : 0.05f };
		}

		// AsuMech's EU party goes from where it stood for the Hatches.
		float ShakerFrom(StratWorld w, PartyPosition p)
		{
			var marked = w.MarkedOnes(HatchMark, 229f);
			marked = marked.Count > 3 ? marked[..3] : marked;
			var link = marked.Exists(m => w.PositionOf(m) == p);
			var index = w.Party.FindAll(x => marked.Contains(x) == link && Array.IndexOf(row, w.PositionOf(x)) < Array.IndexOf(row, p)).Count;
			return link ? Bearing(Center, usual[index]) : Array.IndexOf(cuts, index) is >= 0 and var cut ? Bearing(Center, usual[cut]) : edges[index];
		}

		// AsuMech's party: the least way round for the one who has the longest, then for all together.
		static int Closest(StratWorld w, List<StratPlayer> group, float[] ways, Func<PartyPosition, float> from)
		{
			var order = group.ConvertAll(p => w.PositionOf(p));
			order.Sort();
			var you = order.IndexOf(w.Position);
			var pick = new int[order.Count];
			var (most, sum, mine) = (float.MaxValue, float.MaxValue, 0);
			Try(0, 0f, 0f);
			return mine;

			void Try(int at, float far, float all)
			{
				if (at == ways.Length || at == order.Count)
				{
					if (far < most - 0.01f || (far < most + 0.01f && all < sum - 0.01f))
						(most, sum, mine) = (far, all, pick[you]);

					return;
				}

				for (var i = 0; i < ways.Length; i++)
				{
					if (Array.IndexOf(pick, i, 0, at) < 0)
					{
						pick[at] = i;
						var way = MathF.Abs(Apart(from(order[at]), ways[i]));
						Try(at + 1, MathF.Max(far, way), all + way);
					}
				}
			}
		}
	}

	// --- Grand Octet

	private static List<StratLive> LiveOctet()
	{
		const string Phase = "P3";
		const string Octet = "P3 Grand Octet";
		return
		[
			new(Octet, "Across", Phase, 292.75f, 298.6f, w => Start(w) is { } start ? new(Tight(At(start.Way, 19f), w.Position), start.Turn > 0f ? "Across from Bahamut, then clockwise" : "Across from Bahamut, then counterclockwise") : null),
			new(Octet, "Run", Phase, 298.6f, 311.7f, w => Start(w) is { } start ? new(At(start.Way + (start.Turn * Ran(w, start)), 19f), start.Turn > 0f ? "Along the wall, clockwise" : "Along the wall, counterclockwise") { Lead = 0f, Flows = true } : null),
			new(Octet, "Back", Phase, 311.7f, 318.85f, w => Ways(w) is { } ways && Baits(w) ? new(At(ways.Twintania - 20f, 19f), "Twintania dives at you") : null),
			new(Octet, "Back", Phase, 311.7f, 317.6f, w => Marked(w).Count >= 4 && (w.Clock > 317.5f || !Stacked(w)) ? null : new(Tight(Center, w.Position), "Back to the middle") { Lead = 0.2f }),
			new(Octet, "Towers", Phase, 321.6f, 327f, OffTwister),
			new(Octet, "Towers", Phase, 316.7f, 324.6f, Last),
			Rest(Octet, "Across", Phase, 275.5f, 292.75f, static w => Tight(Center, w.Position), "Middle"),
			Rest(Octet, "Towers", Phase, 329f, 340f, static w => w.Position == MT ? Off(0f, -3f) : Tight(Off(0f, 3f), w.Position), "Middle"),
		];

		static (float Bahamut, float Nael, float Twintania)? Ways(StratWorld w) => w.Clock < 287f ? null : ThreeWays(w, "octet");

		// Bahamut north, east, south or west: counterclockwise. In between: clockwise. With Nael across from him one further.
		static (float Way, float Turn, float Bahamut)? Start(StratWorld w)
		{
			if (Ways(w) is not { } ways)
				return null;

			var turn = (int)MathF.Round(ways.Bahamut / 45f) % 2 == 0 ? -1f : 1f;
			var way = ways.Bahamut + 180f;
			return (MathF.Abs(Apart(way, ways.Nael)) < 20f ? way + (turn * 45f) : way, turn, ways.Bahamut);
		}

		// How far round everyone is by now. The kills go in two runs, AsuMech's party at one pace.
		static float Ran(StratWorld w, (float Way, float Turn, float Bahamut) start)
		{
			if (w.Practice)
				return Math.Clamp((w.Clock + 0.6f - 298.9f) / 2.08f, 0f, 6f) * 45f;

			ReadOnlySpan<(float Clock, float Far)> pace = [(298.6f, 45f), (300.5f, 105f), (304.5f, 125f), (307f, 160f), (309f, 190f), (311f, 230f)];
			var far = pace[^1].Far;
			for (var i = 1; i < pace.Length; i++)
			{
				if (w.Clock < pace[i].Clock)
				{
					far = float.Lerp(pace[i - 1].Far, pace[i].Far, Math.Clamp((w.Clock - pace[i - 1].Clock) / (pace[i].Clock - pace[i - 1].Clock), 0f, 1f));
					break;
				}
			}

			return MathF.Max(0f, far - (Apart(start.Way, start.Bahamut + 180f) == 0f ? 0f : 45f));
		}

		// Everyone gets one of the eight dives: who had none of the seven before gets hers.
		static bool Baits(StratWorld w)
		{
			var had = w.MarkedOnes(NaelMark, 291f);
			had.AddRange(w.MarkedOnes(DiveMark, 291f));
			had.AddRange(w.MarkedOnes(BahamutMark, 291f));
			return had.Count > 6 && !had.Exists(static p => p.You);
		}

		static List<StratPlayer> Marked(StratWorld w) => w.MarkedOnes(StackMark, 314f);

		static bool Stacked(StratWorld w) => Marked(w).Exists(static p => p.You);

		static bool Baiter(StratWorld w, StratPlayer player) => !w.MarkedOnes(NaelMark, 291f).Exists(p => p.Id == player.Id)
			&& !w.MarkedOnes(DiveMark, 291f).Exists(p => p.Id == player.Id) && !w.MarkedOnes(BahamutMark, 291f).Exists(p => p.Id == player.Id);

		static Vector2? Tower(StratWorld w, (float Bahamut, float Nael, float Twintania) ways)
		{
			var marked = Marked(w);
			var soak = w.Party.FindAll(p => !marked.Contains(p));
			if (soak.Count != 4)
				return null;

			// Whoever baits Twintania takes the one nearest to her.
			Vector2[] towers = [Off(0f, -11f), Off(11f, 0f), Off(-7.78f, 7.78f), Off(-7.78f, -7.78f)];
			var her = At(ways.Twintania, 24f);
			Array.Sort(towers, (a, b) => Vector2.Distance(b, her).CompareTo(Vector2.Distance(a, her)));
			if (Baiter(w, w.You))
				return towers[3];

			var rest = soak.FindAll(p => !Baiter(w, p));
			return w.Share("octet tower", rest, rest.Count == 4 ? towers : towers[..3]) is { } mine ? towers[mine] : null;
		}

		static StratCue? Last(StratWorld w)
		{
			if (Ways(w) is not { } ways || Marked(w).Count < 4)
				return null;

			if (!Stacked(w))
				return Tower(w, ways) is { } tower ? Past(w, new(tower, "Your tower") { Exact = true }) : null;

			if (w.Clock < 317.5f)
				return null;

			// Under a tank's limit break nobody has to share.
			var index = Index(w);
			if (w.Has(196, 863, 864, 1931))
				return Past(w, new(At(((ReadOnlySpan<float>)[45f, 135f, 180f, 270f])[index], 6f), "Limit break: spread between the towers"));

			var huddle = At(ways.Twintania + 25f, 7f);
			if (w.Clock < 321.9f)
				return Past(w, new(Tight(huddle, w.Position), "Stack: Megaflare"));

			return null;
		}

		static int Index(StratWorld w) => Marked(w).FindAll(p => w.PositionOf(p) < w.Position).Count;

		// Twisters under four of the eight: a step aside, in a tower without leaving it too early.
		static StratCue? OffTwister(StratWorld w)
		{
			if (Ways(w) is not { } ways || Marked(w).Count < 4)
				return null;

			var clouds = Floor(w, TwisterCloud);
			if (clouds.Count == 0)
			{
				return Stacked(w) && !w.Has(196, 863, 864, 1931) && w.Clock is > 321.9f and < 324f
					? new(From(At(ways.Twintania + 25f, 7f), 45f + (Index(w) * 90f), 3f), "Apart: Twisters") { Lead = 0f } : null;
			}

			if (!Stacked(w) && w.Clock < 323.55f)
				return null;

			bool Off(Vector2 at) => clouds.TrueForAll(c => Vector2.Distance(c, at) > 2.8f);
			return w.Hold("off twister", Off, () => Off(w.You.At) ? null : Nearest(w.You.At, Off, 20f)) is { } spot ? new(spot, "Off your Twister") { Lead = 0f } : null;
		}
	}
}
