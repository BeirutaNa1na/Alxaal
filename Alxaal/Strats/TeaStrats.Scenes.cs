// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// The mechanics of The Epic of Alexander for the Strats window and its preview, in fight order. NA spots come from NAUR's guide and
// its boards, EU ones from the AsuMech simulator's LPDU strats (December 2026).
internal static partial class TeaStrats
{
	private const string Page = "https://github.com/PunishXIV/Splatoon/blob/main/Presets/Shadowbringers/Duties/Ultimate%20-%20The%20Epic%20of%20Alexander.md";

	private const uint CompressedWater = 2142;
	private const uint CompressedLightning = 2143;
	private const uint WaterDown = 2144;
	private const uint LightningDown = 2145;
	private const uint AggravatedAssault = 1121;
	private const uint SharedSentence = 1122;
	private const uint HouseArrest = 1123;
	private const uint RestrainingOrder = 1124;

	private static readonly float[] Marks = [0f, -13.75f, 13.75f, -8.25f, 0f, 13.75f, -13.75f, 0f, 8f, 0f, 13.75f, 0f, 0f, 8f, 8f, 8f];

	/// <summary>Every mechanic, played with these strats.</summary>
	public static List<StratMechanic> Mechanics(TeaStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		var floor = StratArena.Of(false, 20f, Marks);
		return
		[
			At(1, "P1 Cascade", random => CascadeScene(picks, random)),
			At(1, "P1 Jagd Dolls", random => DollScene(picks, random), script: "TEA_P1_Untarget_Doll", file: "TEA%20P1%20Untarget%20Doll.cs"),
			At(1, "P1 Protean Wave 1", FirstProteanScene),
			At(1, "P1 Throttle", ThrottleScene),
			At(1, "P1 Protean Wave 2", SecondProteanScene),
			At(1, "P1 Hand of Prayer / Parting", HandScene),
			At(2, "P2 Limit Cut", LimitCutScene, "P2 Transition LC Numbers", LimitCutScript, "TEA_P2_Transition.cs"),
			At(2, "P2 Hawk Blasters", BlasterScene, "P2/P3 Chakram Line AOE"),
			At(2, "P2 Nisi", NisiScene, NisiLetters, NisiScript, "TEA%20P2%20Nisi.cs"),
			At(2, "P2 Water and Lightning 1", FirstWaterScene, StackRings),
			At(2, "P2 Enumerations", EnumerationScene),
			At(2, "P2 Water and Lightning 2", SecondWaterScene, StackRings),
			At(2, "P2 Verdict", VerdictScene, NisiLetters, NisiScript, "TEA%20P2%20Nisi.cs"),
			At(2, "P2 Water and Lightning 3", ThirdWaterScene, StackRings),
			At(2, "P2 Gavel", GavelScene, "P2 BPOG Positions"),
			At(2, "P2 Super Jump", JumpScene),
			At(3, "P3 Temporal Stasis", random => StasisScene(picks, random), StasisWords, StasisScript, "TEA%20P2%20Temporal%20Stasis.cs"),
			At(3, "P3 Inception orbs", OrbScene, "P3 Inception Initial Baits"),
			At(3, "P3 Flarethrowers", random => FlameScene(picks, random)),
			At(3, "P3 Sacrament", random => SacramentScene(picks, random), "P3 - Heart Line AOE"),
			At(3, "P3 Alpha Sword", random => SwordScene(na, random)),
			At(3, "P3 Wormhole", WormholeScene, "P2/P3 Chakram Line AOE", WormholeScript, "TEA_P3_Wormhole_Formation_Neo.cs"),
			At(3, "P3 Enumerations", LastEnumerationScene),
			At(3, "P3 Divine Judgment", JudgmentScene),
			At(4, "P4 Final Word", FinalWordScene),
			At(4, "P4 Optical Sight", random => OpticalScene(na, random)),
			At(4, "P4 Fate Calibration α", AlphaScene, null, AlphaScript, "TEA%20P4%20Fate%20Projection%20α.cs"),
			At(4, "P4 Ordained Punishment", PunishmentScene),
			At(4, "P4 Fate Calibration β", BetaScene, null, BetaScript, "TEA%20P4%20Fate%20Projection%20β.cs"),
			At(4, "P4 Almighty Judgment", TrineScene, "P4 Trines 1", TrineScript, "TEA%20P4%20Exatrines.cs"),
			At(4, "P4 Temporal Prison", _ => PrisonScene(na)),
		];

		StratMechanic At(int phase, string title, Func<Random, StratScene> make, string? layout = null, string? script = null, string? file = null) => new($"P{phase}", title, make)
		{
			Arena = floor,
			Layout = layout,
			Script = script is null ? null : script.Contains('@') ? script : Scripts + script,

			// A script's own file; layouts are all on one page.
			Url = file is not null ? Files + file : layout is null ? null : Page,
		};
	}

	#region What several phases share

	private static readonly string[] Points = ["North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];

	private static string Point(float bearing) => Points[(int)MathF.Round((((bearing % 360f) + 360f) % 360f) / 45f) % 8];

	/// <summary>Everyone in one spot, a little apart so nobody is hidden.</summary>
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.7f, p < M1 ? -0.6f : 0.6f);

	/// <summary>A step from x and z from the middle for MT, OT, H1, H2, M1, M2, R1, R2, turned with the arena.</summary>
	private static StratStep Turned(string title, float turn, params float[] spots) => new(title, p => Turn(Center + Of(p, spots), turn));

	private static StratStep Step(string title, params float[] spots) => new(title, p => Center + Of(p, spots));

	/// <summary>A 30-degree wave from a point through whoever it's aimed at.</summary>
	private static StratShape Wave(Vector2 from, StratStep step, PartyPosition p, StratWhen when = StratWhen.Always, StratTone tone = StratTone.Cone) =>
		Cone(tone, from, step.Spots[p], 30f) with { When = when };

	#endregion
}
