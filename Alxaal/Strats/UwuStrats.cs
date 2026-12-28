// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Text.RegularExpressions;

namespace Alxaal.Strats;

/// <summary>How many share each of the four Aetheroplasm orbs of P5 Ultimate Annihilation.</summary>
public enum UwuOrbs : byte
{
	/// <summary>Both tanks for the first two, one tank alone for the last two. NA.</summary>
	TwoTwoOneOne,

	/// <summary>Both tanks and a melee for the first two, one tank alone for the last two. EU.</summary>
	ThreeThreeOneOne,

	/// <summary>Both tanks for all four.</summary>
	TwoEach,
}

/// <summary>Where the party goes for P5 Aetheric Boom, looking at the map. The tanks take the other side.</summary>
public enum UwuBoom : byte
{
	Right,
	Left,
}

/// <summary>The strats an Ultima Weapon party runs, as picked in the Strats window. Saved with the settings.</summary>
public sealed class UwuStratPicks : StratPicks
{
	public UwuOrbs Orbs { get; set; } = UwuOrbs.ThreeThreeOneOne;

	public UwuBoom Boom { get; set; } = UwuBoom.Right;

	/// <summary>What PF runs in a region when it says nothing else.</summary>
	public static UwuStratPicks For(StratRegion region) => region == StratRegion.NA
		? new() { Region = region, Orbs = UwuOrbs.TwoTwoOneOne }
		: new() { Region = region };

	public override bool Same(StratPicks other) => other is UwuStratPicks uwu
		&& Region == uwu.Region && Orbs == uwu.Orbs && Boom == uwu.Boom;
}

/// <summary>
/// The Weapon's Refrain (Ultimate) strats per region and Party Finder text. Both regions run the same ones, from NAUR's guide
/// (naurffxiv.com/ultimate/uwu), except for who shares the Annihilation orbs: that is from 24 kills on FFLogs, 12 per region,
/// December 2026. Splatoon has nothing to set for this fight, only layouts and a script that work as they are.
/// </summary>
internal static partial class UwuStrats
{
	public const uint Territory = 777;

	private const string Scripts = "SplatoonScriptsOfficial.Duties.Stormblood@";

	#region Party Finder text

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

	/// <summary>The strats a Party Finder text names. What it leaves out is what its region usually runs.</summary>
	/// <param name="home">The region to go by when the text doesn't tell.</param>
	/// <param name="found">The words it went by, for the player to check; empty when it names no strat.</param>
	public static UwuStratPicks Read(string text, StratRegion home, out List<string> found)
	{
		found = [];
		var naur = NaurText().IsMatch(text);
		var lpdu = LpduText().IsMatch(text);
		var picks = UwuStratPicks.For(naur ? StratRegion.NA : lpdu ? StratRegion.EU : home);
		if (naur || lpdu)
		{
			found.Add(naur ? "NAUR (NA)" : "LPDU (EU)");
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

	#endregion

	public static string OrbNames(UwuOrbs orbs) => orbs switch
	{
		UwuOrbs.TwoTwoOneOne => "2-2-1-1",
		UwuOrbs.ThreeThreeOneOne => "3-3-1-1",
		_ => "2-2-2-2",
	};

	/// <summary>Who goes where, a line per mechanic.</summary>
	public static string Lineups(UwuStratPicks picks) =>
		"P1 Thermal Low: off tank first, then the two melee" +
		"\nP1 sisters: main tank the first one clockwise from north, off tank the first one counterclockwise" +
		"\nP2 Eruptions: R1 and R2" +
		"\nP4 limit breaks: caster, healer, melee, tank" +
		$"\nP5 Annihilation orbs: {OrbNames(picks.Orbs)}" +
		$"\nP5 Aetheric Boom: party {(picks.Boom == UwuBoom.Right ? "right" : "left")}, tanks {(picks.Boom == UwuBoom.Right ? "left" : "right")}";
}
