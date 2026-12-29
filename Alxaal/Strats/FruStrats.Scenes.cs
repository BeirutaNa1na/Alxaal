// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;

namespace Alxaal.Strats;

// The mechanics of Futures Rewritten for the Strats window and its preview, in fight order. Spots come from the Splatoon scripts of FruStrats.Wants with those settings (December 2026), the rest from
// Splatoon's layouts and the fight's own shapes.
internal static partial class FruStrats
{
	// A place of your own next to a spot everyone shares.
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.6f, p < M1 ? -0.5f : 0.5f);

	private static readonly PartyPosition[] Supports = [MT, OT, H1, H2];
	private static readonly PartyPosition[] Damage = [M1, M2, R1, R2];

	// Every mechanic, played with these strats. Titles that Alxaal sets up in Splatoon are the ones in Wants. faithSides: Whether Splatoon has the Fall of Faith script that only shows the sides.
	public static List<StratMechanic> Mechanics(FruStratPicks picks, bool faithSides)
	{
		var na = picks.Region == StratRegion.NA;
		return
		[
			At(1, "P1 Cyclonic Break", BreakScene),
			At(1, "P1 Powder Mark Trail", PowderScene),
			At(1, "P1 Utopian Sky", random => UtopianScene(na, random)),
			At(1, "P1 Fall of Faith", random => FaithScene(na, faithSides, random)),
			At(1, "P1 Towers", random => TowersScene(na, random)),
			At(2, "P2 Quadruple Slap", SlapScene),
			At(2, "P2 Diamond Dust", random => DiamondScene(na, random)),
			At(2, "P2 Hallowed Ray", RayScene),
			At(2, "P2 Mirror, Mirror", random => MirrorScene(na, random)),
			At(2, "P2 Light Rampant", random => RampantScene(na, random)),
			At(2, "P2 Crystals", random => ZeroScene(na, random)),
			At(3, "P3 Ultimate Relativity", random => RelativityScene(na, random)),
			At(3, "P3 Black Halo", HaloScene),
			At(3, "P3 Apocalypse", random => ApocalypseScene(na, picks.Apocalypse, random)),
			At(4, "P4 Akh Rhai", random => RhaiScene(na, random)),
			At(4, "P4 Darklit Dragonsong", random => DarklitScene(na, random)),
			At(4, "P4 Akh Morn and Morn Afah", MornScene),
			At(4, "P4 Crystallize Time", CrystallizeScene),
			At(5, "P5 Fulgent Blade", FulgentScene),
			At(5, "P5 Paradise Regained", ParadiseScene),
			At(5, "P5 Polarizing Strikes", StrikesScene),
		];

		static StratMechanic At(int phase, string title, Func<Random, StratScene> make) => new($"P{phase}", title, make);
	}
}
