// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

// The mechanics of Dancing Mad for the Strats window and its preview, in fight order. What it draws, writes and
// where come from Splatoon's own layouts and scripts (December 2026), set up as in DmuStrats.Wants; players' other spots from
// recorded pulls. What the game picks is an example.
internal static partial class DmuStrats
{
	/// <summary>Every mechanic, played with these strats. Titles that Alxaal sets up in Splatoon are the ones in Wants.</summary>
	public static List<StratMechanic> Mechanics(DmuStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		static StratMechanic At(int phase, string title, Func<Random, StratScene> make, string? layout = null, string? script = null) => new($"P{phase}", title, make)
		{
			Layout = layout,
			Script = script is null ? null : script.Contains('@') ? script : Scripts + script,
			Url = layout is null && script is null ? null : $"{Pages}Phase%20{phase}.md",
		};

		return
		[
			At(1, "P1 Tankbusters", BusterScene),
			At(1, "P1 Graven Image 1", GravenOneScene, "Dmad P1 - Stack/Spread", SplaSim + "P1_Wave_Cannon_Tower_Priority"),
			At(1, "P1 Graven Image 2", random => GravenTwoScene(na, random), "Dmad P1 - Graven 2 Aoe/Puddle"),
			At(1, "P1 Tele-trouncing", ArrowScene, null, "P1_Arrows"),
			At(1, "P1 Graven Image 3", random => GravenThreeScene(na, random), "Dmad P1 - Eye", "P1_Graven3_FinalSpread"),
			At(2, "P2 Ultimate Embrace", EmbraceScene),
			At(2, "P2 towers", random => TowerScene(picks, random)) with { Also = "P2 Forsaken" },
			At(2, "P2 Trines and wings", TrineScene, "Dmad P2 Wings of Destruction", SplaSim + "P2_Trine_Beta"),
			At(3, "P3 Decisive Battle", random => DecisiveScene(na, random), "Dmad P3 Decisive battle", "P3_Target_Enforcer"),
			At(3, "P3 Bowels of Agony", random => BowelsScene(na, random)),
			At(3, "P3 Ultima Blaster", CutScene, null, SplaSim + "P3_Limit_Cut"),
			At(3, "P3 Slap Happy", SlapScene, "Dmad P3 Gigakefka"),
			At(3, "P3 Black hole", random => HoleScene(picks.BlackHole, random)),
			At(3, "P3 Stomp-a-Mole", random => StompScene(picks.Stomps, random)),
			At(4, "P4 Grand Cross", CrossScene, null, "P4_Debuff_Reminder"),
			At(4, "P4 Flood of Naught", AntilightScene, null, "P4_Debuff_Reminder"),
			At(4, "P4 First debuffs", static random => CrossResolveScene(false, random), "Dmad P4 - Entropy/fluid in/out", "P4_Debuff_Reminder"),
			At(4, "P4 Second debuffs", static random => CrossResolveScene(true, random), "Dmad P4 - Entropy/fluid in/out", "P4_Debuff_Reminder"),
			At(5, "P5 Fell Forces", FellScene),
			At(5, "P5 Chaotic Flood", random => FloodScene(na, random), "Dmad P5 - Exalines 1", "P5_Chaotic_Flood_Guide"),
			At(5, "P5 Maddening Orchestra", random => OrchestraScene(na, random), "Dmad P5 - Maddening"),
			At(5, "P5 Celestriad", CelestriadScene, "Dmad P5 - Celestriad Towers in/out", "P5_Celestriad"),
			At(5, "P5 Stray Apocalypse", random => StrayScene(na, random), "Dmad P5 - Exaflares v2"),
			At(5, "P5 Forsaken", HoleyScene, "Dmad P5 - Forsaken enrage move"),
		];
	}
}
