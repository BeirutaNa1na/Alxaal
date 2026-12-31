// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Text.RegularExpressions;

namespace Alxaal.Strats;

// How many share each of the four Aetheroplasm orbs of P5 Ultimate Annihilation.
public enum UwuOrbs : byte
{
	// Both tanks for the first two, one tank alone for the last two. NA.
	TwoTwoOneOne,

	// Both tanks and a melee for the first two, one tank alone for the last two. EU.
	ThreeThreeOneOne,

	// Both tanks for all four.
	TwoEach,
}

// Where the party goes for P5 Aetheric Boom, looking at the map. The tanks take the other side.
public enum UwuBoom : byte
{
	Right,
	Left,
}

// Which way R1 takes the P2 Eruptions, looking from the two close nails across the middle. R2 takes the other way.
public enum UwuNails : byte
{
	Left,
	Right,
}

// The strats an Ultima Weapon party runs, as picked in the Strats window. Saved with the settings.
public sealed class UwuStratPicks : StratPicks
{
	public UwuNails Nails { get; set; } = UwuNails.Left;

	public UwuOrbs Orbs { get; set; } = UwuOrbs.ThreeThreeOneOne;

	public UwuBoom Boom { get; set; } = UwuBoom.Right;

	// What PF runs in a region when it says nothing else.
	public static UwuStratPicks For(StratRegion region) => region == StratRegion.NA
		? new() { Region = region, Orbs = UwuOrbs.TwoTwoOneOne }
		: new() { Region = region };

	public override bool Same(StratPicks other) => other is UwuStratPicks uwu
		&& Region == uwu.Region && Nails == uwu.Nails && Orbs == uwu.Orbs && Boom == uwu.Boom;
}

// The Weapon's Refrain (Ultimate) strats per region and Party Finder text. Both regions run the same ones, from NAUR's guide (naurffxiv.com/ultimate/uwu), except for who shares the Annihilation orbs:
// that is from 24 kills on FFLogs, 12 per region, December 2026. Splatoon has nothing to set for this fight, only layouts and a script that work as they are.
internal static partial class UwuStrats
{
	public const uint Territory = 777;

	private const string Scripts = "SplatoonScriptsOfficial.Duties.Stormblood@";

	// --- Party Finder text

	// A mit sheet's name says nothing about the strats.
	[GeneratedRegex(@"\bnaur\b(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex NaurText();

	[GeneratedRegex(@"lpdu(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex LpduText();

	[GeneratedRegex(@"\b2\s*[-/]?\s*2\s*[-/]?\s*1\s*[-/]?\s*1\b", RegexOptions.IgnoreCase)]
	private static partial Regex TwoTwoOneOneText();

	[GeneratedRegex(@"\b3\s*[-/]?\s*3\s*[-/]?\s*1\s*[-/]?\s*1\b", RegexOptions.IgnoreCase)]
	private static partial Regex ThreeThreeOneOneText();

	[GeneratedRegex(@"\b2\s*[-/]?\s*2\s*[-/]?\s*2\s*[-/]?\s*2\b", RegexOptions.IgnoreCase)]
	private static partial Regex TwoEachText();

	[GeneratedRegex(@"party\s*(?:goes\s*)?right|right\s*party|tanks?\s*left|boom\s*right", RegexOptions.IgnoreCase)]
	private static partial Regex RightText();

	[GeneratedRegex(@"party\s*(?:goes\s*)?left|left\s*party|tanks?\s*right|boom\s*left", RegexOptions.IgnoreCase)]
	private static partial Regex LeftText();

	[GeneratedRegex(@"\br1\s*(?:goes\s*)?left\b|\br2\s*(?:goes\s*)?right\b", RegexOptions.IgnoreCase)]
	private static partial Regex NailsLeftText();

	[GeneratedRegex(@"\br1\s*(?:goes\s*)?right\b|\br2\s*(?:goes\s*)?left\b", RegexOptions.IgnoreCase)]
	private static partial Regex NailsRightText();

	// The strats a Party Finder text names. What it leaves out is what its region usually runs. home: The region to go by when the text doesn't tell. found: The words it went by, for the player to
	// check; empty when it names no strat.
	public static UwuStratPicks Read(string text, StratRegion home, out List<string> found)
	{
		found = [];
		var naur = NaurText().IsMatch(text);
		var lpdu = LpduText().IsMatch(text);
		var picks = UwuStratPicks.For(naur ? StratRegion.NA : lpdu ? StratRegion.EU : home);
		if (naur || lpdu)
			found.Add(naur ? "NAUR (NA)" : "LPDU (EU)");

		if (NailsRightText().IsMatch(text))
		{
			picks.Nails = UwuNails.Right;
			found.Add("R1 right at the nails");
		}
		else if (NailsLeftText().IsMatch(text))
		{
			picks.Nails = UwuNails.Left;
			found.Add("R1 left at the nails");
		}

		UwuOrbs? orbs = TwoTwoOneOneText().IsMatch(text) ? UwuOrbs.TwoTwoOneOne
			: ThreeThreeOneOneText().IsMatch(text) ? UwuOrbs.ThreeThreeOneOne
			: TwoEachText().IsMatch(text) ? UwuOrbs.TwoEach
			: null;
		if (orbs is { } split)
		{
			picks.Orbs = split;
			found.Add($"{OrbNames(split)} orbs");
		}

		if (LeftText().IsMatch(text))
		{
			picks.Boom = UwuBoom.Left;
			found.Add("party left");
		}
		else if (RightText().IsMatch(text))
		{
			picks.Boom = UwuBoom.Right;
			found.Add("party right");
		}

		return picks;
	}

	public static string OrbNames(UwuOrbs orbs) => orbs switch
	{
		UwuOrbs.TwoTwoOneOne => "2-2-1-1",
		UwuOrbs.ThreeThreeOneOne => "3-3-1-1",
		_ => "2-2-2-2",
	};

	// Who goes where, a line per mechanic.
	public static string Lineups(UwuStratPicks picks) =>
		"P1 Thermal Low: off tank first, then the two melee" +
		"\nP1 sisters: main tank the first one clockwise from north, off tank the first one counterclockwise" +
		$"\nP2 nail Eruptions, from the two close nails: R1 {(picks.Nails == UwuNails.Left ? "left, R2 right" : "right, R2 left")}" +
		"\nP4 limit breaks: caster, healer, melee, tank" +
		$"\nP5 Annihilation orbs: {OrbNames(picks.Orbs)}" +
		$"\nP5 Aetheric Boom: party {(picks.Boom == UwuBoom.Right ? "right" : "left")}, tanks {(picks.Boom == UwuBoom.Right ? "left" : "right")}";
}
