// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// The mechanics of Dragonsong's Reprise for the Strats window and its preview, in fight order. Spots come from the Splatoon scripts of DsrStrats.Wants with those settings, from NAUR's guide, and from
// the AsuMech simulator, which plays NAUR and LPDU (December 2026).
internal static partial class DsrStrats
{
	// Both regions put the waymarks of the first phase on the spots for Hyperdimensional Slash.
	private static readonly StratArena Vault = StratArena.Of(true, 22f, -6.7f, 3.2f, -3.2f, 6.7f, 3.2f, 6.7f, 6.6f, 3.2f, -6.9f, -3.6f, -3.2f, -6.7f, 3.4f, -6.9f, 6.7f, -3.6f);

	private static readonly float[] NaMarks = [0f, -9.5f, 13.1f, -13.5f, 9.5f, 0f, 12.8f, 12.5f, 0f, 9.5f, -12.9f, 12.9f, -9.5f, 0f, -12.8f, -12.9f];
	private static readonly float[] EuMarks = [0f, -19.1f, 13.5f, -13.6f, 19f, -0.2f, 13.8f, 13.7f, -0.1f, 19.5f, -13.6f, 13.3f, -19f, 0f, -13.5f, -13.2f];

	// Every mechanic, played with these strats. Titles that Alxaal sets up in Splatoon are the ones in Wants.
	public static List<StratMechanic> Mechanics(DsrStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;

		// Nidhogg's phases and the two dragons are on a square floor, the Thordans on a round one, which has its own map.
		var square = StratArena.Of(true, 22f, na ? NaMarks : EuMarks);
		var round = square with { Square = false, Radius = 21.5f, Map = "r1fz/02" };
		return
		[
			At(1, "P1 Empty / Full Dimension", DimensionScene),
			At(1, "P1 Hyperdimensional Slash", SlashScene),
			At(1, "P1 Shining Blade", BladeScene),
			At(1, "P1 Holy Chains", ChainScene),
			At(1, "P1 Pure of Heart", _ => PrisonScene("P1 Pure of Heart")),
			At(2, "P2 Ascalon's Mercy Concealed", MercyScene),
			At(2, "P2 Strength of the Ward 1", random => StrengthScene(na, random)),
			At(2, "P2 Strength of the Ward 2", LeapScene),
			At(2, "P2 Sanctity of the Ward 1", PlungeScene),
			At(2, "P2 Sanctity of the Ward 2", MeteorScene),
			At(2, "P2 Broad Swing", SwingScene),
			At(3, "P3 Dive from Grace", random => DiveScene(picks.Hogg, random)),
			At(3, "P3 Four towers", random => FourTowersScene(na, random)),
			At(4, "P4 Orbs", OrbScene),
			At(4, "P4 Mirage Dive", random => MirageScene(na, random)),
			At(4, "P4 Pure of Heart", _ => PrisonScene("P4 Pure of Heart")),
			At(5, "P5 Wrath of the Heavens", WrathScene),
			At(5, "P5 Death of the Heavens", random => DeathScene(na, random)),
			At(6, "P6 Wyrmsbreath 1", random => BreathScene(na, random)),
			At(6, "P6 Akh Afah", AfahScene),
			At(6, "P6 Hallowed Wings 1", WingsScene),
			At(6, "P6 Wroth Flames", WrothScene),
			At(6, "P6 Hallowed Wings 2", SecondWingsScene),
			At(6, "P6 Wyrmsbreath 2", random => SecondBreathScene(na, random)),
			At(7, "P7 Exaflare's Edge", ExaflareScene),
			At(7, "P7 Trinity", TrinityScene),
			At(7, "P7 Akh Morn's Edge", random => MornScene(picks.AkhMorn, random)),
			At(7, "P7 Gigaflare's Edge", GigaflareScene),
			At(7, "P7 Morn Afah's Edge", _ => AfahEdgeScene(na)),
		];

		StratMechanic At(int phase, string title, Func<Random, StratScene> make) => new($"P{phase}", title, make)
		{
			Arena = title.EndsWith("Pure of Heart", StringComparison.Ordinal) || phase == 1 ? Vault : phase is 3 or 4 or 6 ? square : round,
		};
	}

	// --- What several phases share

	private static readonly string[] Points = ["North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];

	private static string Point(float bearing) => Points[(int)MathF.Round((((bearing % 360f) + 360f) % 360f) / 45f) % 8];

	// One number per position.
	private static float Place(PartyPosition p, params ReadOnlySpan<float> each) => each[(int)p];

	// Everyone in one spot, a little apart so nobody is hidden.
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.5f, p < M1 ? -0.4f : 0.4f);

	// The same, closer together.
	private static Vector2 Tight(Vector2 spot, PartyPosition p) => spot + ((Near(Center, p) - Center) * 0.4f);

	// Everyone looks away from two gazes at once.
	private static void LookAway(this StratStep step, Vector2 first, Vector2 second)
	{
		step.Draw(new StratShape(StratShapeKind.Eye, StratTone.Danger, first), new StratShape(StratShapeKind.Eye, StratTone.Danger, second));
		foreach (var p in Everyone)
		{
			// Away from the middle of the smaller angle between them.
			var one = Bearing(step.Spots[p], first);
			var turn = ((((Bearing(step.Spots[p], second) - one) % 360f) + 540f) % 360f) - 180f;
			step.Looks[p] = (one + (turn / 2f) + 180f) % 360f;
		}
	}
}
