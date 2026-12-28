// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;

namespace Alxaal.Strats;

// The mechanics of Futures Rewritten for the Strats window and its preview, in fight order. Spots come from the Splatoon scripts
// of FruStrats.Wants with those settings (December 2026), the rest from Splatoon's layouts and the fight's own shapes.
internal static partial class FruStrats
{
	private const string Presets = "https://github.com/PunishXIV/Splatoon/blob/main/Presets/Dawntrail/Raids/Ultimate%20-%20The%20Futures%20Rewritten/";

	private static readonly string[] Pages =
	[
		"Phase%201%20-%20Fatebreaker.md",
		"Phase%202%20-%20Usurper%20of%20Frost.md",
		"Phase%203%20-%20Oracle%20of%20Darkness.md",
		"Phase%204%20-%20Usurper%20of%20Frost%20and%20Oracle%20of%20Darkness.md",
		"Phase%205%20-%20Pandora.md",
	];

	/// <summary>A place of your own next to a spot everyone shares.</summary>
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.6f, p < M1 ? -0.5f : 0.5f);

	private static readonly PartyPosition[] Supports = [MT, OT, H1, H2];
	private static readonly PartyPosition[] Damage = [M1, M2, R1, R2];

	/// <summary>Every mechanic, played with these strats. Titles that Alxaal sets up in Splatoon are the ones in Wants.</summary>
	/// <param name="faithSides">Whether Splatoon has the Fall of Faith script that only shows the sides.</param>
	public static List<StratMechanic> Mechanics(FruStratPicks picks, bool faithSides)
	{
		var na = picks.Region == StratRegion.NA;
		return
		[
			At(1, "P1 Cyclonic Break", BreakScene, "P1 - Cyclonic Break Spread", "P1_Cyclonic_Break"),
			At(1, "P1 Powder Mark Trail", PowderScene, "P1 - Tankbuster Explosion", "P1_Powder_Mark_Trail"),
			At(1, "P1 Utopian Sky", random => UtopianScene(na, random)),
			At(1, "P1 Fall of Faith", random => FaithScene(na, faithSides, random)),
			At(1, "P1 Towers", random => TowersScene(na, random)),
			At(2, "P2 Quadruple Slap", SlapScene),
			At(2, "P2 Diamond Dust", random => DiamondScene(na, random)),
			At(2, "P2 Hallowed Ray", RayScene),
			At(2, "P2 Mirror, Mirror", random => MirrorScene(na, random)),
			At(2, "P2 Light Rampant", random => RampantScene(na, random)),
			At(2, "P2 Crystals", random => ZeroScene(na, random), null, "P2_AutoTargetCrystal"),
			At(3, "P3 Ultimate Relativity", random => RelativityScene(na, random)),
			At(3, "P3 Black Halo", HaloScene),
			At(3, "P3 Apocalypse", random => ApocalypseScene(na, picks.Apocalypse, random)),
			At(4, "P4 Akh Rhai", random => RhaiScene(na, random)),
			At(4, "P4 Darklit Dragonsong", random => DarklitScene(na, random)),
			At(4, "P4 Akh Morn and Morn Afah", MornScene, null, "P4_AutoTargetSwitcher"),
			At(4, "P4 Crystallize Time", CrystallizeScene),
			At(5, "P5 Fulgent Blade", FulgentScene, "Fulgent Blade 1", "P5_Fulgent_Blade_Dodge"),
			At(5, "P5 Paradise Regained", ParadiseScene),
			At(5, "P5 Polarizing Strikes", StrikesScene),
		];

		static StratMechanic At(int phase, string title, Func<Random, StratScene> make, string? layout = null, string? script = null) => new($"P{phase}", title, make)
		{
			Layout = layout,
			Script = script is null ? null : Scripts + script,
			Url = layout is null && script is null ? null : Presets + Pages[phase - 1],
		};
	}
}
