// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Marks for P1: Garuda, and Ifrit's arrival at its end.
internal static partial class UwuStrats
{
	// Behind the off tank's whirlwind, for the adds.
	private static Vector2 West(PartyPosition p) => Center + Of(p, -6.3f, -3.3f, -8.2f, 1.5f, -6.6f, 3.8f, -7.4f, 3.3f, -8.6f, 2.4f, -8f, 4.2f, -7.1f, 2.4f, -5.8f, 3.2f);

	private static Vector2 InBubble(PartyPosition p) => Center + Of(p, -3.8f, 3.2f, -3.6f, 5.6f, -2.8f, 5.4f, -3f, 4.6f, -4.2f, 6.6f, -4.4f, 5.2f, -3.3f, 5.8f, -3f, 6.6f);

	private static Vector2 NextToBubble(PartyPosition p) => Near(Off(1.6f, 4.7f), p);

	private static readonly Vector2 SistersParty = Off(6.8f, 6.9f);

	private static List<StratLive> LiveGaruda(UwuStratPicks picks)
	{
		const string Phase = "P1";
		const string Song = "P1 Mistral Song";
		const string Thermal = "P1 Thermal Low";
		const string Rain = "P1 Feather Rain";
		const string Sisters = "P1 Garuda's sisters";
		const string Tethers = "P1 Mesohigh";

		static StratCue? Slip(StratWorld w) =>
			w.Position == MT && w.Cast(11091) is { } cone && w.Object(Garuda) is { } her && MathF.Abs(Apart(Bearing(her.At, w.You.At), cone.Bearing)) < 60f
				? new(Ahead(her.At, cone.Bearing - 86f, 3.4f), "Out of Slipstream") : null;

		static StratCue? InFrontOfHealer(StratWorld w)
		{
			if (w.MarkedOnes(SongMark, 0f) is not [var marked, ..] || w.Object(Garuda) is not { } her)
				return null;

			if (w.Position == OT)
			{
				var far = Vector2.Distance(her.At, marked.At);
				return new(her.At + ((marked.At - her.At) * (MathF.Max(2f, far - 3f) / MathF.Max(1f, far))), $"In front of {w.PositionOf(marked)}");
			}

			return marked.You ? new(w.Practice ? Off(6.5f, 0f) : w.Keep("song", static w => (Vector2?)w.You.At) ?? w.You.At, "Stay: the off tank takes it") : null;
		}

		// Both sisters stand at the wall before anyone sees them.
		static (Vector2 First, Vector2 Second)? Two(StratWorld w) => w.Keep<(Vector2, Vector2)>("sisters", static w =>
		{
			var two = w.Objects.FindAll(static o => o.Id == Sister && MathF.Abs(Vector2.Distance(o.At, Center) - 19.5f) < 1f);
			if (two.Count != 2 || Vector2.Distance(two[0].At, two[1].At) < 5f)
				return null;

			return Bearing(Center, two[0].At) < Bearing(Center, two[1].At) ? (two[0].At, two[1].At) : (two[1].At, two[0].At);
		});

		static StratCue? Songs(StratWorld w)
		{
			if (!IsTank(w.Position))
				return new(Tight(SistersParty, w.Position), "Between the wheel and the storm");

			return Two(w) is { } two ? new(InFront(w.Position == MT ? two.First : two.Second, SistersParty), "In front of your sister") : null;
		}

		// Whirlwinds come where the tanks stood, a moment after the feathers.
		static StratCue? AfterSongs(StratWorld w)
		{
			var hits = Hits(w);
			if (w.Keep<(Vector2[] At, float Clock)>("songs from", static w => (w.Party.FindAll(static p => !p.Dead).ConvertAll(static p => p.At).ToArray(), w.Clock)) is { } from && w.Clock < 104.5f)
				hits.AddRange(Array.ConvertAll(from.At, at => new Hit(at, 3f, MathF.Max(0.1f, 104.4f - w.Clock))));

			if (Two(w) is { } two)
			{
				hits.Add(new Hit(InFront(two.First, SistersParty), 8f, 4f));
				hits.Add(new Hit(InFront(two.Second, SistersParty), 8f, 4f));
			}

			return Dodge(w, "songs", hits, Off(0f, 1f), 17.5f) is { } at ? new(at, "Out of the whirlwinds and feathers") : null;
		}

		StratCue? Take(StratWorld w)
		{
			// In NA the off tank goes west, and AsuMech plays that. In EU it is the caster.
			var offWest = w.Practice || picks.Region == StratRegion.NA;
			if (w.Position is not (OT or R2))
				return null;

			var west = w.Position == OT == offWest;
			var hold = west ? Off(-6.2f, 1.2f) : Off(6.2f, 1.2f);
			var name = west ? "west" : "east";
			var link = w.Links.Find(l => l.Id == MesohighTie && l.From.X < 100f == west);
			if (link.Id == 0)
				return new(west ? Off(-6f, 1.5f) : Off(6f, 1.5f), $"The {name} tether is yours");

			if (link.To == w.You.Id || w.Party.Find(p => p.Id == link.To) is not { } holder)
				return new(hold, "Hold the tether");

			var way = holder.At - link.From;
			return new(link.From + (way / MathF.Max(1f, way.Length()) * MathF.Min(5.5f, way.Length() * 0.7f)), $"Through the {name} tether");
		}

		static Vector2 North(StratWorld w) => w.Object(Garuda) is { } her && Vector2.Distance(her.At, Center) < 12f ? her.At + new Vector2(0f, -2.6f) : Off(0f, -3.2f);

		static Vector2? Middle(StratWorld w) => w.Position == MT ? North(w) : Tight(Off(0f, w.Clock > 80f ? 4.2f : 2.8f), w.Position);

		// One player at a time: the second melee first, as AsuMech plays it. Who is inside comes back out in between.
		static bool Turns(StratWorld w, PartyPosition p) => p == M2 ? w.Clock is > 58f and < 61f : p == M1 && w.Clock is > 61f and < 64f;

		static StratCue? Bubbled(StratWorld w)
		{
			if (w.Clock < 47.4f)
				return new(InBubble(w.Position), "Into the bubble: cleanse");

			if (w.Clock < 52.9f)
			{
				return w.Position is OT or M1 or M2 ? new(w.Position == OT ? Off(1.4f, 4.4f) : w.Position == M1 ? Off(1.4f, 3.7f) : Off(1.8f, 5f), "Out: Friction together")
					: new(InBubble(w.Position), "Stay in the bubble");
			}

			if (w.Clock < 58f)
				return new(NextToBubble(w.Position), "Everyone out: Friction together");

			return Turns(w, w.Position) ? new(w.Position == M1 ? Off(-2.6f, 4.4f) : Off(-2.6f, 5.1f), "Your turn: into the bubble") : new(NextToBubble(w.Position), "Stay out of the bubble");
		}

		return
		[
			// AsuMech's first cast tells where a run is: until then nothing does.
			new(Song, "Slip", string.Empty, 0.3f, 12f, static w => w.Practice && w.Object(UltimaWeapon) is null && w.Object(Garuda) is { } her && Vector2.Distance(her.At, Center) < 4f ? new(Pull(w.Position), w.Position == MT ? "Turn Garuda north" : "Behind Garuda") : null),
			Rest(Song, "Slip", Phase, 0.5f, 11.8f, static w => Pull(w.Position), "Behind Garuda"),
			new(Song, "Slip", Phase, 5.5f, 9f, Slip),
			new(Song, "Song", Phase, 5.8f, 11.4f, InFrontOfHealer),
			new(Song, "West", Phase, 11.4f, 17.2f, static w => new(West(w.Position), "West: a whirlwind where the off tank stood")),
			Rest(Song, "West", Phase, 17.2f, 35.6f, static w => West(w.Position), "With the others"),
			// The storm around the Spiny Plume is cast three seconds later.
			new(Rain, "Move", Phase, 34.75f, 37.4f, static w => Feathers(w, "feathers 1", 34.7f, Off(1f, 2f), new Hit(Bubble, 7f, 6f))),
			new(Thermal, "Shriek", Phase, 38.2f, 43.2f, static w => w.Cast(11078) == null && w.Practice == false ? null
				: w.Position == MT ? Vector2.Distance(w.You.At, Bubble) < 8f ? new(Off(0f, -3.2f), "Out of the Spiny Plume's storm") : null
				: new(Near(Off(1.4f, 4.2f), w.Position), "Out of the Spiny Plume's storm")) { Walk = static w => w.Position == MT ? Off(0f, -3.2f) : null },
			new(Thermal, "First", Phase, 43.4f, 47.4f, Bubbled),
			new(Thermal, "Friction", Phase, 47.4f, 52.9f, Bubbled),
			new(Thermal, "Second", Phase, 52.9f, 58f, Bubbled),
			new(Thermal, "Cleanse", Phase, 58f, 61f, Bubbled),
			new(Thermal, "Last", Phase, 61f, 64f, Bubbled),
			Rest(Thermal, "Last", Phase, 64f, 70.2f, static w => w.Position == MT ? North(w) : NextToBubble(w.Position), "Next to the bubble"),
			new(Rain, "Move", Phase, 69.65f, 72.3f, static w => Feathers(w, "feathers 2", 69.6f, Off(0f, 2.6f), w.Clock < 70.4f ? [new Hit(Bubble, 6.3f, 2f)] : [])),
			Rest(Rain, "Move", Phase, 72.4f, 91.4f, Middle, "Behind Garuda"),
			new(Rain, "Move", Phase, 90.6f, 93.2f, static w => Feathers(w, "feathers 3", 90.5f, Off(0f, 2.6f))),
			new(Sisters, "Song", Phase, 93.1f, 102.05f, Songs),
			new(Sisters, "Feathers", Phase, 102.05f, 106.2f, AfterSongs),
			Rest(Sisters, "Feathers", Phase, 106.2f, 119.9f, Middle, "Behind Garuda"),
			new(Tethers, "Take", Phase, 119.6f, 125.6f, Take),
			// Back at once: a feather aimed at them on the way falls where the others dodge (AsuMech, 2026-12-29).
			new(Tethers, "Back", Phase, 125.6f, 127.5f, static w => w.Position is OT or R2 && Middle(w) is { } back ? new(back, "Back behind Garuda") { Lead = 0.1f } : null),
			Rest(Tethers, "Take", Phase, 119.4f, 127.6f, Middle, "Behind Garuda"),
			new(Rain, "Move", Phase, 127.5f, 130.2f, static w => Feathers(w, "feathers 4", 127.5f, Off(0f, 1f))),
			new("P2 Radiant Plume", "Opener", Phase, 134f, 140.3f, PlumeWall),
			Rest("P2 Radiant Plume", "Opener", Phase, 130.4f, 134.4f, static w => Near(Center, w.Position), "Back to the middle"),
			Rest("P2 Radiant Plume", "Middle", Phase, 140f, 160f, InMiddle, "North of Ifrit"),
		];
	}
}
