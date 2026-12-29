// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P4: Twintania and Nael together. P5: Golden Bahamut Prime.
internal static partial class UcobStrats
{
	private const uint ExaflareFirst = 9968;

	// --- Places

	// Where the tanks hold both bosses: clockwise from north. In NA that's between the markers 1 and 3.
	private static float AddsNorth(bool na) => na ? 69.4f : 0f;

	private static Vector2 AddsSpot(float x, float ahead) => Turn(Off(x, -ahead), AddsNorth(true));

	// Where you attack them from. The main tank has Twintania.
	private static Vector2 AddsBoss(bool na, PartyPosition p) => p switch
	{
		MT => na ? AddsSpot(-2f, 17f) : Off(-3.5f, -15f),
		OT => na ? AddsSpot(5f, 17f) : Off(3.5f, -15f),
		H1 => na ? AddsSpot(-6f, 3f) : Off(-2f, -5f),
		H2 => na ? AddsSpot(7f, 3f) : Off(2f, -5f),
		M1 => na ? AddsSpot(-3f, 8f) : Off(-1.5f, -7f),
		M2 => na ? AddsSpot(4f, 8.5f) : Off(1.5f, -7f),
		R1 => na ? AddsSpot(0f, -5f) : Off(6f, 3f),
		_ => na ? AddsSpot(0f, 2f) : Off(0f, -6f),
	};

	// Out of the way of the orbs: NA all on one side of the bosses, EU at the walls.
	private static Vector2 AddsEdge(bool na, PartyPosition p) => p switch
	{
		MT or OT => AddsBoss(na, p),
		H1 => na ? AddsSpot(-8.5f, 17f) : Off(-16.5f, -11f),
		H2 => na ? AddsSpot(-13.5f, 14f) : Off(16.5f, -11f),
		_ when na => AddsSpot(-17.5f, 9.5f),
		M1 => Off(-11f, -17f),
		M2 => Off(11f, -17f),
		R1 => Off(-13f, 11f),
		_ => Off(0f, -19.5f),
	};

	// Where the five Liquid Hells go, and where to stand after the last one.
	private static Vector2[] HellPath(bool na) => na
		? [.. Array.ConvertAll((float[])[230f, 210f, 190f, 170f, 150f], static d => At(AddsNorth(true) + d, 19f)), AddsSpot(5f, -9f)]
		: [.. Array.ConvertAll((float[])[120f, 140f, 160f, 180f, 200f], static d => At(d, 19.5f)), Off(-5f, 10f)];

	// The neurolinks of the first melee, the second melee and the physical ranged. The last one is the far one.
	private static Vector2[] AddsRings(bool na)
	{
		var links = Links(na);
		return na ? [links[0], links[2], links[1]] : [links[0], links[1], links[2]];
	}

	// In an arc on the middle's side of Nael.
	private static float QuoteArc(bool na, PartyPosition p) => na
		? p switch { M1 => 80f, H1 => 57f, R2 => 34f, MT => 11f, OT => -11f, R1 => -34f, H2 => -57f, _ => -80f }
		: p switch { MT => 80f, M1 => 57f, H1 => 34f, R1 => 11f, R2 => -11f, H2 => -34f, M2 => -57f, _ => -80f };

	// EU: spread around the middle.
	private static float QuoteClock(PartyPosition p) => p switch
	{
		MT => -22.5f, OT => 22.5f, M1 => -67.5f, M2 => 67.5f, H1 => -112.5f, H2 => 112.5f, R1 => -157.5f, _ => 157.5f,
	};

	// --- P4

	private static List<StratLive> LiveAdds(bool na)
	{
		const string Phase = "P4";
		const string Hatches = "P4 Hatch and Twisters";
		const string Quotes = "P4 Nael's quotes";
		var rings = AddsRings(na);
		var path = HellPath(na);
		return
		[
			// Generate, the end of its Twister, Nael's line, her three moves, the end of the next Twister.
			.. Set(12.86f, 18.7f, 25.83f, 27.44f, 33.67f, 36.75f, 39.92f, 42.95f),
			.. Set(75.41f, 81.34f, 88.47f, 90.44f, 96.41f, 99.54f, 102.79f, 105.6f),
			Rest(Hatches, "Bait", string.Empty, 0.2f, 20f, w => Adds(w) ? AtBoss(w) : null, "Behind them"),
			Rest(Hatches, "Bait", Phase, 0.2f, 18.7f, AtBoss, "Behind them"),
			Rest(Hatches, "Bait", Phase, 48.6f, 81.34f, AtBoss, "Behind them"),
			Rest(Hatches, "Bait", Phase, 111.3f, 125f, AtBoss, "Behind them"),
		];

		// After Ravensbeak and Death Sentence the tanks have swapped.
		Vector2? AtBoss(StratWorld w) => AddsBoss(na, w.You.Tank && w.Clock > 62.9f ? w.Position == MT ? OT : MT : w.Position);

		List<StratLive> Set(float hell, float hatch, float twister, float quote, float one, float two, float three, float last) =>
		[
			new(Hatches, "Bait", Phase, hell - 3f, hell + 5.8f, w => w.Position == R1 ? new(path[Math.Clamp((int)MathF.Floor((w.Clock - hell) / 1.16f) + 1, 0, 5)], w.Clock < hell + 4.6f ? "Liquid Hell: along the wall" : "Off the last Liquid Hell") { Lead = 0f, Flows = true } : null),
			new(Hatches, "Hatch", Phase, hatch, twister + 0.05f, w => Ring(w, hatch) is { } ring
				? Past(w, ring == 2 ? new(From(rings[2], na ? AddsNorth(true) + 180f : 270f, na ? 2f : 2.4f), "Hatch: beside your neurolink until the Twister")
					: ring >= 0 ? new(Link(w, rings[ring]), "Hatch: into your neurolink") { Exact = true }
					: new(Edge(w), "Out of the way of the orbs")) : null),
			new(Hatches, "Twister", Phase, twister + 0.05f, quote + 0.05f, w => Ring(w, hatch) is { } ring
				? ring == 2 && !Hatched(w, hatch) ? Past(w, new(Link(w, rings[2]), "Hatch: into your neurolink") { Lead = 0f, Exact = true }) : Aside(w, twister) : null),
			new(Quotes, "First", Phase, quote + 0.05f, one + 0.05f, w => Ring(w, hatch) == 2 && !Hatched(w, hatch) && w.Clock < quote + 3f
				? Past(w, new(Link(w, rings[2]), "Hatch: into your neurolink") { Lead = 0f, Exact = true }) : Quote(w, quote, 0)),
			new(Quotes, "Second", Phase, one + 0.05f, two + 0.05f, w => Quote(w, quote, 1)),
			new(Quotes, "Third", Phase, two + 0.05f, last, w => Quote(w, quote, 2)),
			new(Quotes, "Third", Phase, last, last + 5.6f, w => Aside(w, last)),
		];

		static bool Hatched(StratWorld w, float since) => w.ThrownAtYou(HatchHit, since);

		static Vector2 Link(StratWorld w, Vector2 at) => Floor(w, Neurolink).Find(real => Vector2.Distance(real, at) < 4f) is var found && found != default ? found : at;

		// Whose neurolink is which: 0 to 2, or -1 without a Hatch. The melee and the physical ranged have their own, the others take what is left.
		int? Ring(StratWorld w, float since)
		{
			var marked = w.MarkedOnes(HatchMark, since - 1f);
			marked = marked.FindAll(p => w.LastMark(p, since - 1f, HatchMark) != null);
			if (marked.Count < 3)
				return null;

			if (!marked.Exists(static p => p.You))
				return -1;

			int Own(PartyPosition p) => p is M1 or M2 or R1 ? (int)p - (int)M1 : -1;
			if (Own(w.Position) >= 0)
				return Own(w.Position);

			List<int> free = [0, 1, 2];
			marked.ForEach(p => free.Remove(Own(w.PositionOf(p))));
			var before = marked.FindAll(p => Own(w.PositionOf(p)) < 0 && w.PositionOf(p) < w.Position).Count;
			return free[Math.Min(before, free.Count - 1)];
		}

		Vector2 Edge(StratWorld w) => w.You.Tank ? AtBoss(w)!.Value : AddsEdge(na, w.Position);

		// A step toward the middle from where the Twister caught you.
		StratCue? Aside(StratWorld w, float since)
		{
			var from = w.Keep<Vector2>("p4 twister " + since, static w => w.You.At) ?? w.You.At;
			var to = na ? AddsNorth(true) + 180f : 180f;
			bool Off(Vector2 at) => Floor(w, TwisterCloud).TrueForAll(t => Vector2.Distance(t, at) > 2.6f) && Floor(w, HellPuddle).TrueForAll(t => Vector2.Distance(t, at) > 6.5f);
			return w.Hold("p4 aside " + since, Off, () => Nearest(From(from, to, 3.6f), Off, 21f)) is { } spot
				? Past(w, new(spot, "A step aside, off your Twister") { Lead = 0f }) : null;
		}

		StratCue? Quote(StratWorld w, float since, int index)
		{
			if (w.Said(since - 1f) is not { } said || said.Row is < 6504 or > 6507 || Boss(w, Nael) is not { } her)
				return null;

			var moves = said.Row switch
			{
				6504 => (NaelMove[])[NaelMove.Out, NaelMove.Stack, NaelMove.Spread],
				6505 => [NaelMove.Out, NaelMove.Spread, NaelMove.Stack],
				6506 => [NaelMove.In, NaelMove.Spread, NaelMove.Stack],
				_ => [NaelMove.In, NaelMove.Out, NaelMove.Spread],
			};
			var move = moves[index];

			// She turns and shifts a little all the time: the spots only follow when she really moves.
			var at = w.Hold("p4 nael", old => Vector2.Distance(old, her.At) < 1.2f, () => her.At) ?? her.At;
			var home = Bearing(at, Center);
			Vector2 Arc(float far)
			{
				var spot = From(at, home + QuoteArc(na, w.Position), far);
				return Vector2.Distance(spot, Center) > 21f ? At(Bearing(Center, spot), 21f) : spot;
			}

			return Past(w, move switch
			{
				NaelMove.In => new(Arc(3.5f), "In: close to Nael"),
				NaelMove.Out => new(Arc(10f), "Out: away from Nael"),
				NaelMove.Stack => new(Tight(Center, w.Position), "Stack in the middle"),
				_ => new(na ? Arc(10f) : At(QuoteClock(w.Position), 9.2f), "Spread"),
			}) with { Lead = index == 0 ? null : 0.05f };
		}
	}

	// --- P5

	private static List<StratLive> LiveGolden(bool na)
	{
		const string Phase = "P5";
		const string Morn = "P5 Morn Afah";
		const string Akh = "P5 Akh Morn";
		const string Exa = "P5 Exaflare";
		return
		[
			.. Exaflare(65.5f), .. Exaflare(114.4f), .. Exaflare(164.2f), .. Exaflare(215.1f),
			.. Afah(41f, 52.15f), .. Afah(96f, 107.25f), .. Afah(134f, 140.7f), .. Afah(183.4f, 190.4f), .. Afah(234.7f, 245f),
			.. Hits(52.3f, 61.5f, 0), .. Hits(85.1f, 94.2f, 1), .. Hits(147.8f, 158.4f, 2), .. Hits(197.6f, 209.2f, 3),
			Rest(Exa, "Dodge", Phase, 28f, 240f, w => w.You.Tank ? w.Position == MT ? Off(0f, -3f) : Off(0f, 3f) : Tight(Off(0f, 3f), w.Position), "Behind Bahamut"),
		];

		static List<StratLive> Afah(float from, float to) => [new(Morn, "Stack", Phase, from, to, static w => new(Tight(Center, w.Position), "Morn Afah: everyone together") { Lead = 0.2f })];

		// The first and the last are for both tanks, the two between for the one he looks at.
		List<StratLive> Hits(float from, float to, int number) =>
		[
			new(Akh, "Hits", Phase, from, to, w =>
			{
				var both = number is 0 or 3;
				var tanks = w.Practice && !na ? number == 0 ? Links(false)[2] : Off(0f, 4f) : Off(0f, -5f);
				var party = w.Practice && !na ? number == 0 ? Off(0f, -4f) : Off(0f, -12f) : Off(0f, 4.4f);
				var yours = w.You.Tank && (both || (w.Keep<bool>("akh " + number, w => w.Clock > from + 0.3f ? w.Holds(Bahamut) : null) ?? w.Holds(Bahamut)));
				return new(Tight(yours ? tanks : party, w.Position), yours ? both ? "Akh Morn: both tanks share it" : "Akh Morn: alone, with your invulnerability" : "Akh Morn: away from the tanks");
			}),
		];

		static List<StratLive> Exaflare(float cast) => [new(Exa, "Dodge", Phase, cast + 1.9f, cast + 19.7f, static w => Dodge(w))];

		// Every explosion that is known by now, with when it comes: the first one at the arrow, then five more, 8 yalms apart.
		static List<StratDanger> Fires(StratWorld w)
		{
			var lanes = w.Recall<List<(Vector2 At, float Bearing, float Clock)>>("lanes") ?? [];
			lanes.RemoveAll(l => l.Clock < w.Clock - 9f);
			foreach (var cast in w.Casts)
			{
				if (cast.Action == ExaflareFirst && !lanes.Exists(l => Vector2.Distance(l.At, cast.At) < 1f))
					lanes.Add((cast.At, cast.Bearing, w.Clock + cast.Left));
			}

			w.Remember("lanes", lanes);
			List<StratDanger> fires = [];
			foreach (var lane in lanes)
			{
				for (var i = 0; i < 6; i++)
				{
					var clock = lane.Clock + (i == 0 ? 0f : 1.61f + ((i - 1) * 1.476f));
					if (clock > w.Clock - 0.8f)
					{
						var at = From(lane.At, lane.Bearing, i * 8f);
						fires.Add(new(clock, spot => Vector2.DistanceSquared(at, spot) < 49f));
					}
				}
			}

			return fires;
		}

		// A way through all of them, planned anew when a new arrow gets in its way. The mark is where the walk you're on ends.
		static StratCue? Dodge(StratWorld w)
		{
			var fires = Fires(w);
			var lanes = w.Recall<List<(Vector2 At, float Bearing, float Clock)>>("lanes")?.Count ?? 0;
			if (lanes == 0)
				return null;

			return new(StratPath.Goal(w, "exaflare", lanes, fires, 17.5f, 1.1f), "Exaflare: here is free") { Lead = 0f };
		}
	}
}
