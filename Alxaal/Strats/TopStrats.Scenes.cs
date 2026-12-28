// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// The mechanics of The Omega Protocol for the Strats window and its preview, in fight order. Spots come from the Splatoon scripts
// of TopStrats.Wants with those settings, from NAUR's slides and LPDU's strats, and from the AsuMech simulator (December 2026).
internal static partial class TopStrats
{
	private const string Presets = "https://github.com/PunishXIV/Splatoon/blob/main/Presets/Endwalker/Duties/Ultimate%20-%20The%20Omega%20Protocol/";

	private const string Page1 = "Phase%201%20-%20Omega.md";
	private const string Page2 = "Phase%202%20-%20Omega%20M%20and%20F.md";
	private const string Page3 = "Phase%203%20-%20Final%20omega.md";
	private const string Page4 = "Phase%204%20-%20Restarted%20Omega.md";
	private const string PageDelta = "Phase%205%20-%20Dynamis%20Omega%20-%201.%20Delta.md";
	private const string Page6 = "Phase%206%20-%20Alpha%20Omega.md";

	// The waymarks both regions use: letters 13 yalms out, 1 northeast and then clockwise.
	private static readonly StratArena Floor = StratArena.Of(false, 20f, 0f, -13f, 13f, 0f, 0f, 13f, -13f, 0f, 9.2f, -9.2f, 9.2f, 9.2f, -9.2f, 9.2f, -9.2f, -9.2f);

	/// <summary>Every mechanic, played with these strats. Titles that Alxaal sets up in Splatoon are the ones in Wants.</summary>
	public static List<StratMechanic> Mechanics(TopStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		return
		[
			At(1, "P1 Program Loop", random => LoopScene(na, random)),
			At(1, "P1 Pantokrator", random => PantokratorScene(na, random), Page1, script: "Pantokrator"),
			At(1, "P1 Wave Cannon", random => BeamScene(na, random), Page1, "P1 Basic Mulipreset"),
			At(2, "P2 Firewall", random => FirewallScene(na, random), Page2, script: "MF_Target_Enforcer"),
			At(2, "P2 Party Synergy", random => SynergyScene(na, random)),
			At(2, "P2 Limitless Synergy", random => LimitlessScene(na, random), Page2, script: "Limitless_Synergy"),
			At(3, "P3 Transition", random => TransitionScene(na, random)),
			At(3, "P3 Hello, World", random => HelloWorldScene(na, random), Page3, "P3 Hello World highlights", "Hello_World"),
			At(3, "P3 Oversampled Wave Cannon", random => MonitorsScene(na, random)),
			At(4, "P4 Blue Screen", random => ScreenScene(na, random)),
			At(5, "P5 Dynamis Delta", random => DeltaScene(na, random), PageDelta, script: "Dynamis_Delta"),
			At(5, "P5 Dynamis Sigma", random => SigmaScene(na, random)),
			At(5, "P5 Sigma: Hello, World", SigmaWorldScene),
			At(5, "P5 Dynamis Omega", OmegaScene),
			At(5, "P5 Omega: Hello, World", OmegaWorldScene),
			At(6, "P6 Cosmo Arrow", random => ArrowScene(na, random), Page6, script: "Exasquares"),
			At(6, "P6 Cosmo Dive", random => DiveScene(na, random), Page6, script: "P6_MultiScript"),
			At(6, "P6 Unlimited Wave Cannon", random => FlareScene(na, random), Page6, "P6 Exaflares 1"),
			At(6, "P6 Wave Cannon", random => CannonScene(na, random)),
			At(6, "P6 Cosmo Meteor", random => MeteorScene(na, random)),
			At(6, "P6 Magic Number", NumberScene, Page6, script: "P6_MultiScript"),
		];

		static StratMechanic At(int phase, string title, Func<Random, StratScene> make, string? page = null, string? layout = null, string? script = null) => new($"P{phase}", title, make)
		{
			Arena = Floor,
			Layout = layout,
			Script = script is null ? null : Scripts + script,
			Url = layout is null && script is null ? null : Presets + page,
		};
	}

	#region What several phases share

	private static readonly uint[] InLine = [3004, 3005, 3006, 3451];

	private static readonly string[] Places = ["1st", "2nd", "3rd", "4th"];

	/// <summary>The numbers over everyone with an "in line" debuff.</summary>
	private static void LineNumbers(List<StratMark> m, Func<PartyPosition, int> number)
	{
		foreach (var p in Everyone)
		{
			var i = number(p);
			m.Add(Words(p, Places[i], i == 0 ? 0u : 0xFFFFFFu) with { Paper = i switch { 0 => 0x00F9FFu, 1 => 0xFF008Eu, 2 => 0x0008FFu, _ => 0xFF0038u }, Dim = 0.78f });
		}
	}

	#endregion
}
