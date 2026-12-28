// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// The mechanics of Dragonsong's Reprise for the Strats window and its preview, in fight order. Spots come from the Splatoon scripts
// of DsrStrats.Wants with those settings, from NAUR's guide, and from the AsuMech simulator, which plays NAUR and LPDU (December 2026).
internal static partial class DsrStrats
{
	private const string Presets = "https://github.com/PunishXIV/Splatoon/blob/main/Presets/Endwalker/Duties/Ultimate%20-%20Dragonsong's%20Reprise/";

	private const string Page1 = "Phase%201%20-%20Vault%20Knights.md";
	private const string Page2 = "Phase%202%20-%20Thordan.md";
	private const string Page3 = "Phase%203%20-%20Nidhogg.md";
	private const string Page4 = "Phase%204%20-%20Eyes.md";
	private const string Page5 = "Phase%205%20-%20Alternative%20timeline%20Thordan.md";
	private const string Page6 = "Phase%206%20-%20Nidhogg%20and%20Hraesvelgr.md";
	private const string Page7 = "Phase%207%20-%20Dragon-king%20Thordan.md";

	// Both regions put the waymarks of the first phase on the spots for Hyperdimensional Slash.
	private static readonly StratArena Vault = StratArena.Of(true, 22f, -6.7f, 3.2f, -3.2f, 6.7f, 3.2f, 6.7f, 6.6f, 3.2f, -6.9f, -3.6f, -3.2f, -6.7f, 3.4f, -6.9f, 6.7f, -3.6f);

	private static readonly float[] NaMarks = [0f, -9.5f, 13.1f, -13.5f, 9.5f, 0f, 12.8f, 12.5f, 0f, 9.5f, -12.9f, 12.9f, -9.5f, 0f, -12.8f, -12.9f];
	private static readonly float[] EuMarks = [0f, -19.1f, 13.5f, -13.6f, 19f, -0.2f, 13.8f, 13.7f, -0.1f, 19.5f, -13.6f, 13.3f, -19f, 0f, -13.5f, -13.2f];

	/// <summary>Every mechanic, played with these strats. Titles that Alxaal sets up in Splatoon are the ones in Wants.</summary>
	public static List<StratMechanic> Mechanics(DsrStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;

		// Nidhogg's phases and the two dragons are on a square floor, the Thordans on a round one, which has its own map.
		var square = StratArena.Of(true, 22f, na ? NaMarks : EuMarks);
		var round = square with { Square = false, Radius = 21.5f, Map = "r1fz/02" };
		return
		[
			At(1, "P1 Empty / Full Dimension", DimensionScene, Page1, "DSR P1 Empty/Full Dimension Ring"),
			At(1, "P1 Hyperdimensional Slash", SlashScene, Page1, "DSR P1 Slash Safespots"),
			At(1, "P1 Shining Blade", BladeScene, Page1, "DSR P1 Knockback Tether"),
			At(1, "P1 Holy Chains", ChainScene, Page1, "DSR P1 Grinnaux Knockback"),
			At(1, "P1 Pure of Heart", _ => PrisonScene("P1 Pure of Heart"), Page1, "DSR P1 Prison Cone"),
			At(2, "P2 Ascalon's Mercy Concealed", MercyScene, Page2, "DSRv2 P2 Ascalon's Mercy Concealed"),
			At(2, "P2 Strength of the Ward 1", random => StrengthScene(na, random), Page2, "DSRv2 P2 Strength Divebombs"),
			At(2, "P2 Strength of the Ward 2", LeapScene, Page2, "DSR P2 Strength Positions"),
			At(2, "P2 Sanctity of the Ward 1", PlungeScene),
			At(2, "P2 Sanctity of the Ward 2", MeteorScene),
			At(2, "P2 Broad Swing", SwingScene, Page2, "◆絶竜詩【P2】ULTIMATE-END-PIZZA"),
			At(3, "P3 Dive from Grace", random => DiveScene(picks.Hogg, random)),
			At(3, "P3 Four towers", random => FourTowersScene(na, random), Page3, "DSR P3 Geirskogul Lines"),
			At(4, "P4 Orbs", OrbScene, Page4, "◆絶竜詩【P4】Yellow ball/邪眼-黄色"),
			At(4, "P4 Mirage Dive", random => MirageScene(na, random), Page4, na ? null : "DSR P4 Mirage Dives"),
			At(4, "P4 Pure of Heart", _ => PrisonScene("P4 Pure of Heart")),
			At(5, "P5 Wrath of the Heavens", WrathScene, Page5, script: "P5_Wrath_of_the_Heavens"),
			At(5, "P5 Death of the Heavens", random => DeathScene(na, random)),
			At(6, "P6 Wyrmsbreath 1", random => BreathScene(na, random)),
			At(6, "P6 Akh Afah", AfahScene, Page6, "DSR P6 Akh Afah spots / アク・アファー"),
			At(6, "P6 Hallowed Wings 1", WingsScene, Page6, "DSR P6 Hallowed Wings (main)"),
			At(6, "P6 Wroth Flames", WrothScene),
			At(6, "P6 Hallowed Wings 2", SecondWingsScene, Page6, "DSR P6 Hallowed Wings (main)"),
			At(6, "P6 Wyrmsbreath 2", random => SecondBreathScene(na, random)),
			At(7, "P7 Exaflare's Edge", ExaflareScene, Page7, "DSR P7 Exaflare's Edge (start)"),
			At(7, "P7 Trinity", TrinityScene),
			At(7, "P7 Akh Morn's Edge", random => MornScene(picks.AkhMorn, random), Page7, "DSR P7 Highlight DPS towers"),
			At(7, "P7 Gigaflare's Edge", GigaflareScene, Page7, "DSR P7 IN/OUT universal"),
			At(7, "P7 Morn Afah's Edge", _ => AfahEdgeScene(na)),
		];

		StratMechanic At(int phase, string title, Func<Random, StratScene> make, string? page = null, string? layout = null, string? script = null) => new($"P{phase}", title, make)
		{
			Arena = title.EndsWith("Pure of Heart", StringComparison.Ordinal) || phase == 1 ? Vault : phase is 3 or 4 or 6 ? square : round,
			Layout = layout,
			Script = script is null ? null : Scripts + script,
			Url = layout is null && script is null ? null : Presets + page,
		};
	}

	#region What several phases share

	private static readonly string[] Points = ["North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];

	private static string Point(float bearing) => Points[(int)MathF.Round((((bearing % 360f) + 360f) % 360f) / 45f) % 8];

	/// <summary>One number per position.</summary>
	private static float Place(PartyPosition p, params ReadOnlySpan<float> each) => each[(int)p];

	/// <summary>Everyone in one spot, a little apart so nobody is hidden.</summary>
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.5f, p < M1 ? -0.4f : 0.4f);

	/// <summary>The same, closer together.</summary>
	private static Vector2 Tight(Vector2 spot, PartyPosition p) => spot + ((Near(Center, p) - Center) * 0.4f);

	/// <summary>Everyone looks away from two gazes at once.</summary>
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

	#endregion
}
