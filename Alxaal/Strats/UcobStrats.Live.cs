// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Alxaal's own marks in The Unending Coil of Bahamut, from kills on FFLogs (December 2026) and tried with AsuMech's party.
internal static partial class UcobStrats
{
	private const uint Twintania = 8159;
	private const uint Oviform = 8160;
	private const uint Nael = 8161;

	// On the floor.
	private const uint HellPuddle = 2001150;
	private const uint Neurolink = 2001151;
	private const uint TwisterCloud = 2001168;

	private const uint TwisterCast = 9898;
	private const uint FireballHit = 9900;
	private const uint LiquidHellHit = 9901;
	private const uint GenerateCast = 9902;

	private const string FireballMark = "bahamut_kakyu_target";
	private const string HatchMark = "bahamut_maryokukyu_target";

	// The steps Alxaal marks in the fight, in the order they're asked: the first one with a spot is shown.
	public static List<StratLive> Live(UcobStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		List<StratLive> all = [.. LiveTwintania(na), .. LiveNael(na), .. LiveBahamut(na), .. LiveAdds(na), .. LiveGolden(na)];
		// Before a trio only that place counts, whoever else is there.
		all = all.ConvertAll(static l => l.Phase.Length > 0 ? l : l with { If = w => !BeforeTrio(w) && (l.If == null || l.If(w)) });
		all.Add(Rest("P3 Quickmarch Trio", "Beside", string.Empty, 0.2f, 40f, static w => BeforeTrio(w) ? AroundBahamut(w) : null, "Behind Bahamut"));
		return StratLive.InOrder(all);
	}

	// The start of a P3 part in AsuMech's "Run to end": Bahamut in the middle for up to 15 seconds, with Flare Breaths, before anything tells the phase, or with a Flatten taken for the first one of
	// P3. Nael or Twintania tell it from the start of P3 and from Golden Bahamut.
	private static bool BeforeTrio(StratWorld w) => w.Practice && (w.Phase.Length == 0 || (w.Phase == "P3" && w.Clock < 24.5f))
		&& w.Object(Bahamut) is { } him && Vector2.Distance(him.At, Center) < 10f
		&& (w.Phase.Length > 0 || w.Object(Nael) is not null || w.Object(Twintania) is not null);

	// Behind him wherever he looks. The tank he looks at stands across from everyone else.
	private static Vector2? AroundBahamut(StratWorld w)
	{
		if (w.Object(Bahamut) is not { } him)
			return null;

		if (w.You.Tank && w.Holds(Bahamut))
		{
			return w.Keep<Vector2>("in front of him", static w =>
			{
				var (sum, count) = (Vector2.Zero, 0);
				foreach (var player in w.Party)
				{
					if (!player.You && !player.Dead)
						(sum, count) = (sum + player.At, count + 1);
				}

				return count > 0 && Vector2.Distance(sum / count, Center) > 1f ? At(Bearing(sum / count, Center), 4f) : Off(0f, -4f);
			});
		}

		return w.Hold("behind him", at => MathF.Abs(MathF.IEEERemainder(Bearing(him.At, at) - him.Bearing - 180f, 360f)) < 25f,
			() => Tight(From(him.At, him.Bearing + 180f, 3.5f), w.Position));
	}

	private static StratLive Rest(string mechanic, string key, string phase, float from, float to, Func<StratWorld, Vector2?> spot, string text) =>
		new(mechanic, key, phase, from, to, w => w.Practice && spot(w) is { } place && Dry(w, place) is var at && Vector2.Distance(at, w.You.At) > 1f
			? Past(w, new(at, w.You.Tank ? "Your place at the boss" : text)) : null) { Walk = w => spot(w) is { } at ? Dry(w, at) : null, Waits = true };

	// The same spot, or the nearest one out of the pools.
	private static Vector2 Dry(StratWorld w, Vector2 at)
	{
		var pools = Floor(w, HellPuddle);
		return pools.Count == 0 ? at : Nearest(at, spot => pools.TrueForAll(pool => Vector2.Distance(pool, spot) > 6.6f), 20f);
	}

	// A boss who is there to be seen.
	private static StratObject? Boss(StratWorld w, uint id) => w.Objects.Find(o => o.Id == id && !o.Hidden) is { } boss && boss.Id == id ? boss : null;

	// AsuMech's P4 on its own: Twintania and Nael come together, seconds before anything tells the phase. In P3 Bahamut is there with them.
	private static bool Adds(StratWorld w) => w.Object(Twintania) is not null && w.Object(Nael) is not null && w.Object(Bahamut) is null;

	// The things of one kind on the floor.
	private static List<Vector2> Floor(StratWorld w, uint id) => w.Objects.FindAll(o => o.Id == id).ConvertAll(static o => o.At);

	// A mark that is walked to around the Twisters and the pools of Liquid Hell.
	private static StratCue Past(StratWorld w, StratCue cue) => cue with
	{
		Pools = [.. Floor(w, TwisterCloud).ConvertAll(static at => (at, 1.7f)), .. Floor(w, HellPuddle).ConvertAll(static at => (at, 6.4f))],
	};
}
