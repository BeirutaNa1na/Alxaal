// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P3: Bahamut Prime, up to Fellruin.
internal static partial class UcobStrats
{
	private const uint Bahamut = 8168;

	private const uint UmbralEraHit = 9937;
	private const uint DiveCast = 9953;
	private const uint PuddleCast = 9949;

	private const string StackMark = "m0117_share";
	private const string ShakerMark = "m0117_earth_shake";
	private const string BahamutMark = "m0117_bh_dive";

	private static float LeftOrRight(PartyPosition p) => IsFirst(p) ? -1f : 1f;

	// Where a boss is at the wall, in steps of 45 degrees. Null: not there, or not at the wall.
	private static float? WallWay(StratWorld w, uint boss, float least = 15f) =>
		Boss(w, boss) is { } it && Vector2.Distance(it.At, Center) > least ? MathF.Round(Bearing(Center, it.At) / 45f) * 45f : null;

	private static List<StratLive> LiveBahamut(bool na)
	{
		const string Phase = "P3";
		const string March = "P3 Quickmarch Trio";
		return
		[
			new(Era, "Throw", string.Empty, 0.2f, 12f, EraStart),
			new(Era, "Throw", "P2", 117.2f, 124f, EraStart),
			Rest(March, "Beside", string.Empty, 2.5f, 40f, w => Boss(w, Bahamut) is null || Adds(w) || w.WasHit(9940, 60f, false) ? null : w.Clock < 12f ? EraSpot(w) : BeforeMarch(w), "Your place at Bahamut"),
			new(March, "Beside", Phase, 24.5f, 31.2f, w => MarchWay(w) is { } way && w.Clock < 30.5f
				? new(Turn(Off(LeftOrRight(w.Position) * MarchFar(w), MarchAhead(w)), way), "Beside the dives") : null),
			new(March, "Off", Phase, 30.5f, 34f, w => MarchWay(w) is { } way && w.Started(PuddleCast).Count == 0
				? Past(w, new(At(way + (LeftOrRight(w.Position) * MarchRow(w, 25f, 60f, 100f, 140f)), 14f), "Off your Twister, drop the Megaflare here") { Lead = 0.1f }) : null),
			new(March, "Inside", Phase, 32.5f, 35.7f, w => MarchWay(w) is { } way && w.Started(PuddleCast).Count > 0
				? Past(w, new(At(way + (LeftOrRight(w.Position) * MarchRow(w, 37f, 70f, 110f, 150f)), 5f), "Run inside the Megaflare") { Lead = 0.3f }) : null),
			new(March, "Shakers", Phase, 35.4f, 42.3f, w => MarchWay(w) is { } way ? MarchLast(w, way) : null),
			Rest(March, "Shakers", Phase, 42.3f, 58f, w => w.Keep<float>("march", static _ => null) is { } way
				? w.You.Tank && w.Position == MT ? At(way, 4.5f) : Tight(At(way + 180f, 4.8f), w.Position) : BeforeMarch(w), "Behind Bahamut"),
			Rest(March, "Beside", Phase, 0.2f, 24.5f, static w => BeforeTrio(w) ? AroundBahamut(w) : BeforeMarch(w), "Behind Bahamut"),
			.. LiveBlackfire(na),
			.. LiveFellruin(na),
			.. LiveHeavensfall(na),
			.. LiveTenstrike(na),
			.. LiveOctet(),
		];

		static Vector2? BeforeMarch(StratWorld w) => w.Position == MT ? Off(0f, -3f) : w.Position == OT ? Off(0f, 2.5f) : Tight(Off(0f, 4.5f), w.Position);

		Vector2 EraSpot(StratWorld w) => Tight(EraStack(na || w.Practice), w.Position);

		StratCue? EraStart(StratWorld w) => (w.Phase.Length == 0 && Adds(w)) || w.WasHit(UmbralEraHit, 30f, false) || (w.Phase.Length == 0 && w.Clock > 1.7f && !w.Objects.Exists(static o => o.Id == Bahamut)) || !NaelLeft(w) || Boss(w, Twintania) is not null
			? null : new(EraSpot(w), "Seventh Umbral Era: it throws you back from here") { Lead = w.Practice ? 0.2f : null, Throw = PushFrom(Center, 11f, 21f) };

		// She flickers back into view for a second after she left (AsuMech, 2026-12-29).
		static bool NaelLeft(StratWorld w) => w.Phase.Length == 0 ? Boss(w, Nael) is null : w.Keep<bool>("nael left", static w => Boss(w, Nael) is null ? true : null) is true;

		static float? MarchWay(StratWorld w) => w.Keep<float>("march", static w => w.Clock < 34f ? WallWay(w, Bahamut) : null);

		// From the side of the dives: tank, healer, melee, ranged. AsuMech's party in NA has the last two the other way round.
		int Row(StratWorld w)
		{
			var row = (int)w.Position / 2;
			return w.Practice && na && row > 1 ? 5 - row : row;
		}

		float MarchRow(StratWorld w, params ReadOnlySpan<float> rows) => rows[Row(w)];
		float MarchFar(StratWorld w) => MarchRow(w, 16.5f, 19f, 20f, 18.5f);
		float MarchAhead(StratWorld w) => MarchRow(w, -10f, -4f, 1.5f, 7f);

		StratCue? MarchLast(StratWorld w, float way)
		{
			var side = LeftOrRight(w.Position);
			if (w.You.Tank)
				return Past(w, na ? new(Turn(Off(side * 3.5f, -3.5f), way), "Tether: your side of Bahamut") : new(At(way + (side * 90f), 7f), "Tether: in front of your healer"));

			if (w.You.Healer)
				return Past(w, new(At(way + (side * (na ? 45f : w.Clock > 40.6f ? 125f : 90f)), na || w.Clock > 40.6f ? 14f : 15f), "Earth Shaker: away from the others"));

			var marked = w.MarkedOnes(ShakerMark, 33f);
			return marked.Count == 0 ? null : Past(w, marked.Exists(static p => p.You)
				? new(At(way + (na ? 135f : 0f), 14f), "Earth Shaker: away from the others")
				: new(Tight(At(way + (na ? 225f : 180f), 8f), w.Position), "Stack: Megaflare"));
		}
	}

	private const string Era = "P2 Seventh Umbral Era";

	// Where the party waits for the knockback, and where it takes them.
	private static Vector2 EraStack(bool na) => na ? Off(0f, 8.8f) : Links(false)[0];

	private static Vector2 EraThrow(bool na) => na ? At(180f, 19.7f) : At(241f, 19.2f);

	// --- Blackfire

	private static List<StratLive> LiveBlackfire(bool na)
	{
		const string Phase = "P3";
		const string Fire = "P3 Blackfire Trio";
		return
		[
			new(Fire, "Run", Phase, 67.6f, 70.5f, w => NaelWay(w) is { } way ? new(Run(w, way), "To Nael at the wall, Liquid Hell behind you") { Lead = 0.1f } : null),
			new(Fire, "Split", Phase, 70.5f, 74.4f, w => NaelWay(w) is not { } way ? null
				: Baited(w) && w.Clock < 71.62f ? new(Run(w, way), "To Nael at the wall, Liquid Hell behind you") { Lead = 0.1f }
				: new(Near(At(way + (Side(w, w.Position) * 40f), 16f), w.Position), Side(w, w.Position) > 0f ? "Along the wall clockwise" : "Along the wall counterclockwise") { Lead = Baited(w) ? 0f : 0.2f }),
			new(Fire, "Wait", Phase, 73.8f, 78.8f, Wait),
			new(Fire, "Towers", Phase, 73.8f, 80.9f, Towers),
			new(Fire, "Together", Phase, 80.9f, 91.3f, w => NaelWay(w) is { } way ? Burns(w, new(w.Position == MT ? At(way, 2.5f) : Tight(At(way + 180f, 3f), w.Position), "Gigaflare: everyone together")) : null),
			Rest(Fire, "Run", Phase, 58f, 67.6f, w => w.Position == MT ? Off(0f, -1.5f) : Tight(Center, w.Position), "Under Bahamut"),
			Rest(Fire, "Together", Phase, 91.3f, 115f, w => w.Position == MT ? Off(0f, -3f) : Tight(Off(0f, 3f), w.Position), "Behind Bahamut"),
		];

		static float? NaelWay(StratWorld w) => w.Keep<float>("blackfire", static w => w.Clock < 74f ? WallWay(w, Nael) : null);

		static bool Baited(StratWorld w) => w.MarkedOnes(BahamutMark, 65f) is { Count: > 0 } marked && marked[0].You;

		static Vector2 Run(StratWorld w, float way) => Baited(w) ? At(way, 21.5f) : Tight(At(way, 19.5f), w.Position);

		// Tanks and healers clockwise from Nael. AsuMech's EU party goes the other way round, the kills don't.
		float Side(StratWorld w, PartyPosition p) => (IsSupport(p) ? 1f : -1f) * (w.Practice && !na ? -1f : 1f);

		// Of the two without a mark on each side, the tank or the melee takes the one at Nael.
		float? Tower(StratWorld w)
		{
			var marked = w.MarkedOnes(StackMark, 72f);
			if (marked.Count < 4 || marked.Exists(static p => p.You))
				return null;

			var first = !w.Party.Exists(p => !p.You && p.Position is { } at && at < w.Position && IsSupport(at) == IsSupport(w.Position) && !marked.Exists(m => m.Id == p.Id));
			return Side(w, w.Position) * (first ? 45f : 135f);
		}

		static StratCue Burns(StratWorld w, StratCue cue) => cue with { Pools = [.. Floor(w, HellPuddle).ConvertAll(static at => (at, 6.4f)), .. Floor(w, HypernovaPuddle).ConvertAll(static at => (at, 5.6f))] };

		StratCue? Wait(StratWorld w) => NaelWay(w) is not { } way || w.MarkedOnes(StackMark, 72f).Count < 4 ? null
			: Tower(w) is { } tower ? Burns(w, new(At(way + tower, 19.5f), "Beside your tower until two pools are down")) : null;

		StratCue? Towers(StratWorld w) => NaelWay(w) is not { } way || w.MarkedOnes(StackMark, 72f).Count < 4 ? null
			: Tower(w) is not { } tower ? Burns(w, new(Tight(At(way + 180f, 9f), w.Position), "Stack across from Nael") { Lead = 0.4f })
			: w.Clock < 78.8f ? null : Burns(w, new(At(way + tower, 14f), "Into your tower") { Lead = 0.2f });
	}

	// --- Fellruin

	private static List<StratLive> LiveFellruin(bool na)
	{
		const string Phase = "P3";
		const string Ruin = "P3 Fellruin Trio";
		return
		[
			new(Ruin, "First", Phase, 116.9f, 123.3f, w => AtNael(w, true)),
			new(Ruin, "Second", Phase, 123.3f, 126.5f, w => AtNael(w, false)),
			new(Ruin, "Links", Phase, 126.5f, 130.3f, w => Links3(w) is { } links && Three(w) is { } three ? new(FellLink(na, w.Position, three.Bahamut, links), w.You.Tank ? "Tether: into your neurolink" : "Together into the neurolink") { Lead = 0.3f, Exact = w.You.Tank } : null),
			new(Ruin, "Rain", Phase, 130.3f, 133.8f, w => Links3(w) is { } links && Three(w) is { } three ? new(FellRain(na, w.Position, three.Bahamut, links), w.You.Tank ? "Stay in your neurolink" : "Meteor Stream: spread around the neurolink") { Lead = 0.3f } : null),
			new(Ruin, "Together", Phase, 133.8f, 142.4f, w => new(w.You.Tank ? Tight(BahamutAt(w), w.Position) : Tight(Center, w.Position), "Gigaflare: everyone together")),
			Rest(Ruin, "First", Phase, 115f, 118f, static w => Tight(Center, w.Position), "Middle"),
			Rest(Ruin, "Together", Phase, 142.4f, 162f, w => w.You.Tank ? Tight(BahamutAt(w), w.Position) : Tight(Center, w.Position), "Behind Bahamut"),
		];

		static Vector2 BahamutAt(StratWorld w) => w.Practice && Boss(w, Bahamut) is { } him && Vector2.Distance(him.At, Center) > 5f ? At(Bearing(Center, him.At), 7f) : Off(0f, -3f);

		// Bahamut, Nael and Twintania each at a third of a small ring.
		static (Vector2 Bahamut, Vector2 Nael, Vector2 Twintania)? Three(StratWorld w) => w.Keep<(Vector2, Vector2, Vector2)>("fellruin", static w =>
		{
			static bool Out(Vector2 at) => Vector2.Distance(at, Center) is > 8.5f and < 12f;
			return Boss(w, Bahamut) is { } him && Boss(w, Nael) is { } nael && Boss(w, Twintania) is { } her && Out(him.At) && Out(nael.At) && Out(her.At)
				&& Vector2.Distance(him.At, nael.At) > 14f && Vector2.Distance(him.At, her.At) > 14f && Vector2.Distance(nael.At, her.At) > 14f ? (him.At, nael.At, her.At) : null;
		});

		StratCue? AtNael(StratWorld w, bool first)
		{
			if (Three(w) is not { } three || w.Said(115f) is not { } said || said.Row is not (6502 or 6503))
				return null;

			var spread = (said.Row == 6502) == first;
			return new(spread ? FellSpread(na, w.Position, three) : FellStack(na, w.Position, three), spread ? "Raven Dive: spread around Nael" : "In: close to Nael") { Flows = !first };
		}

		// NA: tanks in the two next to Bahamut, the party across from him. EU: each under a boss.
		(Vector2 Main, Vector2 Off, Vector2 Party)? Links3(StratWorld w) =>
			Three(w) is { } three ? FellLinks(na, three, Floor(w, Neurolink) is { Count: 3 } real ? [.. real] : Links(na)) : null;
	}

	// Tanks on Bahamut's side, for the tethers. EU: on the side of the middle.
	private static Vector2 FellStack(bool na, PartyPosition p, (Vector2 Bahamut, Vector2 Nael, Vector2 Twintania) three)
	{
		var way = Bearing(three.Nael, na ? three.Bahamut : Center);
		return p switch
		{
			MT => Facing(three.Nael, way, MainSide(na, three, way) * 1.5f, na ? 4f : 2.5f),
			OT => Facing(three.Nael, way, MainSide(na, three, way) * -1.5f, na ? 4f : 2.5f),
			_ => Tight(From(three.Nael, way + 180f, na ? 1.5f : 0f), p),
		};
	}

	// EU: the main tank on Bahamut's side.
	private static float MainSide(bool na, (Vector2 Bahamut, Vector2 Nael, Vector2 Twintania) three, float way) =>
		na || Vector2.Distance(Facing(three.Nael, way, 5f, 0f), three.Bahamut) < Vector2.Distance(Facing(three.Nael, way, -5f, 0f), three.Bahamut) ? 1f : -1f;

	private static Vector2 FellSpread(bool na, PartyPosition p, (Vector2 Bahamut, Vector2 Nael, Vector2 Twintania) three)
	{
		var way = Bearing(three.Nael, na ? three.Bahamut : Center);
		if (na)
			return From(three.Nael, way + (p switch { MT => 22.5f, OT => -22.5f, H1 => 67.5f, H2 => -67.5f, M1 => 112.5f, M2 => -112.5f, R1 => 157.5f, _ => -157.5f }), 5.5f);

		var side = MainSide(na, three, way);
		return p switch
		{
			MT => Facing(three.Nael, way, side * 6.5f, 7.5f),
			OT => Facing(three.Nael, way, side * -6.5f, 7.5f),
			H1 => three.Nael,
			H2 => Facing(three.Nael, way, 0f, 7.5f),
			M1 => Facing(three.Nael, way, -7.5f, 1f),
			M2 => Facing(three.Nael, way, 7.5f, 1f),
			R1 => Facing(three.Nael, way, -4.5f, -6f),
			_ => Facing(three.Nael, way, 4.5f, -6f),
		};
	}

	private static (Vector2 Main, Vector2 Off, Vector2 Party) FellLinks(bool na, (Vector2 Bahamut, Vector2 Nael, Vector2 Twintania) three, Vector2[] links)
	{
		Vector2 Next(float bearing)
		{
			var at = At(bearing, 10f);
			var best = links[0];
			foreach (var link in links)
				best = Vector2.Distance(link, at) < Vector2.Distance(best, at) ? link : best;

			return best;
		}

		var way = Bearing(Center, three.Bahamut);
		return na ? (Next(way + 60f), Next(way - 60f), Next(way + 180f))
			: (Next(way), Next(Bearing(Center, three.Twintania)), Next(Bearing(Center, three.Nael)));
	}

	private static Vector2 FellLink(bool na, PartyPosition p, Vector2 bahamut, (Vector2 Main, Vector2 Off, Vector2 Party) links) => p switch
	{
		MT => links.Main,
		OT => na ? links.Off : From(links.Off, Bearing(links.Off, bahamut), 1f),
		_ => Tight(na ? links.Party : From(links.Party, Bearing(bahamut, links.Party), 0.8f), p),
	};

	private static Vector2 FellRain(bool na, PartyPosition p, Vector2 bahamut, (Vector2 Main, Vector2 Off, Vector2 Party) links)
	{
		var link = links.Party;
		var way = Bearing(Center, link);
		if (IsTank(p))
			return FellLink(na, p, bahamut, links);

		if (na)
			return From(link, way + 30f + (((int)p - 2) * 60f), 5f);

		return p switch
		{
			H1 => link,
			H2 => Facing(link, way + 180f, 0f, 8f),
			M1 => Facing(link, way + 180f, -8f, 3.5f),
			M2 => Facing(link, way + 180f, 8f, 3.5f),
			R1 => Facing(link, way + 180f, -7f, -5.5f),
			_ => Facing(link, way + 180f, 7f, -5.5f),
		};
	}
}
