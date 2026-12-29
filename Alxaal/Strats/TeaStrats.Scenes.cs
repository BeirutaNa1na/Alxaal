// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// The mechanics of The Epic of Alexander for the Strats window and its preview, in fight order. NA spots come from NAUR's guide and its boards, EU ones from the AsuMech simulator's LPDU strats
// (December 2026).
internal static partial class TeaStrats
{
	private const uint CompressedWater = 2142;
	private const uint CompressedLightning = 2143;
	private const uint WaterDown = 2144;
	private const uint LightningDown = 2145;
	private const uint AggravatedAssault = 1121;
	private const uint SharedSentence = 1122;
	private const uint HouseArrest = 1123;
	private const uint RestrainingOrder = 1124;

	private static readonly float[] Marks = [0f, -13.75f, 13.75f, -8.25f, 0f, 13.75f, -13.75f, 0f, 8f, 0f, 13.75f, 0f, 0f, 8f, 8f, 8f];

	// Every mechanic, played with these strats.
	public static List<StratMechanic> Mechanics(TeaStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		var floor = StratArena.Of(false, 20f, Marks);
		return
		[
			At(1, "P1 Cascade", random => CascadeScene(picks, random)),
			At(1, "P1 Jagd Dolls", random => DollScene(picks, random)),
			At(1, "P1 Protean Wave 1", FirstProteanScene),
			At(1, "P1 Throttle", ThrottleScene),
			At(1, "P1 Protean Wave 2", SecondProteanScene),
			At(1, "P1 Hand of Prayer / Parting", HandScene),
			At(2, "P2 Limit Cut", LimitCutScene),
			At(2, "P2 Hawk Blasters", BlasterScene),
			At(2, "P2 Nisi", NisiScene),
			At(2, "P2 Water and Lightning 1", FirstWaterScene),
			At(2, "P2 Enumerations", EnumerationScene),
			At(2, "P2 Water and Lightning 2", SecondWaterScene),
			At(2, "P2 Verdict", VerdictScene),
			At(2, "P2 Water and Lightning 3", ThirdWaterScene),
			At(2, "P2 Gavel", GavelScene),
			At(2, "P2 Super Jump", JumpScene),
			At(3, "P3 Temporal Stasis", random => StasisScene(picks, random)),
			At(3, "P3 Inception orbs", OrbScene),
			At(3, "P3 Flarethrowers", random => FlameScene(picks, random)),
			At(3, "P3 Sacrament", random => SacramentScene(picks, random)),
			At(3, "P3 Alpha Sword", random => SwordScene(na, random)),
			At(3, "P3 Wormhole", WormholeScene),
			At(3, "P3 Enumerations", LastEnumerationScene),
			At(3, "P3 Divine Judgment", JudgmentScene),
			At(4, "P4 Final Word", FinalWordScene),
			At(4, "P4 Optical Sight", random => OpticalScene(na, random)),
			At(4, "P4 Fate Calibration α", AlphaScene),
			At(4, "P4 Ordained Punishment", PunishmentScene),
			At(4, "P4 Fate Calibration β", BetaScene),
			At(4, "P4 Almighty Judgment", TrineScene),
			At(4, "P4 Temporal Prison", _ => PrisonScene(na)),
		];

		StratMechanic At(int phase, string title, Func<Random, StratScene> make) => new($"P{phase}", title, make)
		{
			Arena = floor,
		};
	}

	// --- What several phases share

	private static readonly string[] Points = ["North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];

	private static string Point(float bearing) => Points[(int)MathF.Round((((bearing % 360f) + 360f) % 360f) / 45f) % 8];

	// Everyone in one spot, a little apart so nobody is hidden.
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.7f, p < M1 ? -0.6f : 0.6f);

	// A step from x and z from the middle for MT, OT, H1, H2, M1, M2, R1, R2, turned with the arena.
	private static StratStep Turned(string title, float turn, params float[] spots) => new(title, p => Turn(Center + Of(p, spots), turn));

	private static StratStep Step(string title, params float[] spots) => new(title, p => Center + Of(p, spots));

	// A 30-degree wave from a point through whoever it's aimed at.
	private static StratShape Wave(Vector2 from, StratStep step, PartyPosition p, StratWhen when = StratWhen.Always, StratTone tone = StratTone.Cone) =>
		Cone(tone, from, step.Spots[p], 30f) with { When = when };
}
