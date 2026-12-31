// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

// When real melee stand in reach of the boss: seconds on the phase's clock in which at least 85% of them did, in the EU kills and in the NA ones. Only then the auto-walk keeps a melee at the boss, or
// takes it back there while no spot is marked: AsuMech forgives more than the game. Written by Tools/StratSim/melee.py write.
internal static class StratMelee
{
	private static readonly Dictionary<(uint Territory, string Phase), (int From, int To)[]> Windows = new()
	{
		// <windows>
		[(DmuStrats.Territory, "P1")] = [(13, 26), (27, 35), (36, 45), (47, 87), (88, 157), (165, 177), (181, 195)],
		[(DmuStrats.Territory, "P2")] = [(20, 50), (53, 59), (63, 72), (74, 81), (84, 93), (94, 115), (116, 123), (126, 171), (176, 193)],
		[(DmuStrats.Territory, "P3")] = [(3, 9), (48, 76), (108, 135), (139, 144), (162, 174), (176, 183), (191, 249), (253, 307), (313, 319), (326, 332), (338, 348)],
		[(DmuStrats.Territory, "P4")] = [(12, 77), (82, 104), (106, 133)],
		[(DmuStrats.Territory, "P5")] = [(0, 71), (77, 111), (113, 151), (154, 163), (171, 239)],
		// </windows>
	};

	// The same for a player who leaves when the countdown next to the mark is over: written by melee.py tune --hint. A step that isn't in it was never measured and gets no countdown.
	private static readonly Dictionary<string, float> Hints = new()
	{
		// <hints>
		["P1 Graven Image 1 / Cannon 37.8"] = 12f,
		["P1 Graven Image 1 / Dodge 49.8"] = 12f,
		["P1 Graven Image 1 / Knockback 28.6"] = 12f,
		["P1 Graven Image 1 / Trap 46.1"] = 12f,
		["P1 Graven Image 2 / Gravitas 75.7"] = 12f,
		["P1 Graven Image 2 / Ruin 91.7"] = 12f,
		["P1 Graven Image 3 / End 181.2"] = 5f,
		["P1 Tankbusters / Hyperdrive 131.5"] = 12f,
		["P1 Tankbusters / Hyperdrive 62.0"] = 12f,
		["P1 Tankbusters / Ruin 8.0"] = 12f,
		["P1 Tankbusters / Wait 19.4"] = 12f,
		["P2 Trines and wings / Middle 162.6"] = 12f,
		["P2 Trines and wings / Wings 158.3"] = 12f,
		["P2 Ultimate Embrace / Aero 180.4"] = 12f,
		["P2 towers / Bait 3 61.9"] = 12f,
		["P2 towers / Bait 5 82.9"] = 12f,
		["P2 towers / Bait 7 104.0"] = 12f,
		["P2 towers / Last bait 125.1"] = 12f,
		["P2 towers / Last dodge 129.7"] = 12f,
		["P2 towers / Tower 1 40.9"] = 12f,
		["P2 towers / Tower 2 51.9"] = 12f,
		["P2 towers / Tower 3 67.1"] = 12f,
		["P2 towers / Tower 4 72.9"] = 12f,
		["P2 towers / Tower 5 88.2"] = 12f,
		["P2 towers / Tower 6 93.9"] = 12f,
		["P2 towers / Tower 7 109.2"] = 12f,
		["P2 towers / Tower 8 115.0"] = 12f,
		["P2 towers / Wait 135.2"] = 12f,
		["P2 towers / Wait 22.9"] = 12f,
		["P3 Black hole / Middle 167.9"] = 12f,
		["P3 Black hole / Middle 211.2"] = 12f,
		["P3 Black hole / Tether 268.8"] = 12f,
		["P3 Bowels of Agony / Cyclones 133.6"] = 12f,
		["P3 Bowels of Agony / Element 112.9"] = 12f,
		["P3 Bowels of Agony / Element 69.5"] = 12f,
		["P3 Bowels of Agony / Implosion 105.0"] = 12f,
		["P3 Bowels of Agony / Umbra 116.4"] = 12f,
		["P3 Bowels of Agony / Vacuum 125.4"] = 5.8f,
		["P3 Decisive Battle / Boss 49.4"] = 12f,
		["P3 Slap Happy / Implosion 285.3"] = 12f,
		["P3 Slap Happy / Slap 188.3"] = 12f,
		["P3 Slap Happy / Slap 221.9"] = 12f,
		["P3 Stomp-a-Mole / Stomps 309.8"] = 12f,
		["P3 Stomp-a-Mole / Stomps 325.2"] = 12f,
		["P3 Ultima Blaster / Number 138.2"] = 12f,
		["P4 First debuffs / Bait 89.0"] = 12f,
		["P4 First debuffs / Chaos 95.4"] = 12f,
		["P4 First debuffs / Elements 72.0"] = 12f,
		["P4 First debuffs / Eyes 86.2"] = 12f,
		["P4 First debuffs / Magic 82.4"] = 12f,
		["P4 Flood of Naught / Flood 65.0"] = 12f,
		["P4 Grand Cross / Dodge 19.0"] = 12f,
		["P4 Grand Cross / Dodge 33.9"] = 12f,
		["P4 Grand Cross / Dodge 49.1"] = 12f,
		["P4 Second debuffs / Bait 113.0"] = 6.5f,
		["P4 Second debuffs / Chaos 118.2"] = 2.5f,
		["P4 Second debuffs / Elements 100.6"] = 3.8f,
		["P4 Second debuffs / Eyes 105.9"] = 12f,
		["P4 Second debuffs / Eyes 110.3"] = 12f,
		["P5 Celestriad / Wait 85.5"] = 12f,
		["P5 Chaotic Flood / Waves 49.9"] = 4.8f,
		["P5 Stray Apocalypse / Entropy 149.7"] = 12f,
		// </hints>
	};

	private static string Id(StratLive live) => FormattableString.Invariant($"{live.Mechanic} / {live.Key} {live.From:0.0}");

	public static float HintOf(StratLive live) => Hints.GetValueOrDefault(Id(live));

	// Seconds until real melee leave the boss. 0: they aren't there now.
	public static float Until(uint territory, string phase, float clock) => Windows.TryGetValue((territory, phase), out var windows)
		&& Array.Find(windows, w => clock >= w.From && clock < w.To) is { To: > 0 } now ? now.To - clock : 0f;

	public static bool AtBoss(uint territory, string phase, float clock) =>
		Windows.TryGetValue((territory, phase), out var windows) && Array.Exists(windows, w => clock >= w.From && clock < w.To);
}
