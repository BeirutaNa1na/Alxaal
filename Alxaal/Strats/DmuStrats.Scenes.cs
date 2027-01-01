// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

// The mechanics of Dancing Mad for the Strats window and its preview, in fight order. What it draws, writes and where come from Splatoon's own layouts and scripts (December 2026), set up as in
// DmuStrats.Wants; players' other spots from recorded pulls. What the game picks is an example.
internal static partial class DmuStrats
{
	// Every mechanic, played with these strats. Titles that Alxaal sets up in Splatoon are the ones in Wants.
	public static List<StratMechanic> Mechanics(DmuStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		static StratMechanic At(int phase, string title, Func<Random, StratScene> make) => new($"P{phase}", title, make);

		return
		[
			At(1, "P1 Tankbusters", BusterScene),
			At(1, "P1 Graven Image 1", GravenOneScene),
			At(1, "P1 Graven Image 2", random => GravenTwoScene(na, random)),
			At(1, "P1 Tele-trouncing", ArrowScene),
			At(1, "P1 Graven Image 3", random => GravenThreeScene(na, random)),
			At(2, "P2 Ultimate Embrace", EmbraceScene),
			At(2, "P2 towers", random => TowerScene(picks, random)) with { Also = "P2 Forsaken" },
			At(2, "P2 Trines and wings", TrineScene),
			At(3, "P3 Decisive Battle", random => DecisiveScene(picks, random)),
			At(3, "P3 Bowels of Agony", random => BowelsScene(na, random)),
			At(3, "P3 Ultima Blaster", CutScene),
			At(3, "P3 Slap Happy", SlapScene),
			At(3, "P3 Black hole", random => HoleScene(picks.BlackHole, random)),
			At(3, "P3 Stomp-a-Mole", random => StompScene(picks.Stomps, random)),
			At(4, "P4 Grand Cross", CrossScene),
			At(4, "P4 Flood of Naught", AntilightScene),
			At(4, "P4 First debuffs", static random => CrossResolveScene(false, random)),
			At(4, "P4 Second debuffs", static random => CrossResolveScene(true, random)),
			At(5, "P5 Fell Forces", FellScene),
			At(5, "P5 Chaotic Flood", random => FloodScene(na, random)),
			At(5, "P5 Maddening Orchestra", random => OrchestraScene(na, random)),
			At(5, "P5 Celestriad", CelestriadScene),
			At(5, "P5 Stray Apocalypse", random => StrayScene(na, random)),
			At(5, "P5 Forsaken", HoleyScene),
		];
	}
}
