// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Alxaal.Strats;
using static Alxaal.Strats.PartyPosition;

namespace Alxaal.Strats;

/// <summary>The strats an Unending Coil party runs, as picked in the Strats window. Saved with the settings.</summary>
public sealed class UcobStratPicks : StratPicks
{
	/// <summary>What PF runs in a region when it says nothing else.</summary>
	public static UcobStratPicks For(StratRegion region) => new() { Region = region };

	public override bool Same(StratPicks other) => other is UcobStratPicks ucob && Region == ucob.Region;
}

/// <summary>
/// The Unending Coil of Bahamut (Ultimate) strats per region and Party Finder text. NA is NAUR's guide (naurffxiv.com/ultimate/ucob), EU
/// the one the AsuMech simulator plays with the Elemental markers. Where the bosses stand, the P3 sides and the safe spots were checked
/// on 24 kills on FFLogs, 12 per region, December 2026; the logs won where the two disagreed.
/// </summary>
internal static partial class UcobStrats
{
	public const uint Territory = 733;

	private const string Scripts = "SplatoonScriptsOfficial.Duties.Stormblood@";

	#region Party Finder text

	// A mit sheet's name says nothing about the strats.
	[GeneratedRegex(@"\bnaur\b(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex NaurText();

	[GeneratedRegex(@"lpdu(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex LpduText();

	[GeneratedRegex(@"tuu?f+less|elemental\s*(?:way)?mark", RegexOptions.IgnoreCase)]
	private static partial Regex TuuflessText();

	[GeneratedRegex(@"aether\s*(?:way)?mark", RegexOptions.IgnoreCase)]
	private static partial Regex AetherText();

	/// <summary>The strats a Party Finder text names. What it leaves out is what its region usually runs.</summary>
	/// <param name="home">The region to go by when the text doesn't tell.</param>
	/// <param name="found">The words it went by, for the player to check; empty when it names no strat.</param>
	public static UcobStratPicks Read(string text, StratRegion home, out List<string> found)
	{
		found = [];
		var na = NaurText().IsMatch(text) ? "NAUR (NA)" : AetherText().IsMatch(text) ? "Aether markers (NA)" : null;
		var eu = LpduText().IsMatch(text) ? "LPDU (EU)" : TuuflessText().IsMatch(text) ? "Elemental markers (EU)" : null;
		if ((na ?? eu) is { } name)
		{
			found.Add(name);
		}

		return UcobStratPicks.For(na != null ? StratRegion.NA : eu != null ? StratRegion.EU : home);
	}

	#endregion

	/// <summary>Who takes the P3 Heavensfall towers, clockwise from the one at Nael.</summary>
	private static readonly PartyPosition[] TowerOrder = [OT, H2, M2, R2, R1, M1, H1, MT];

	/// <summary>Who goes where, a line per mechanic.</summary>
	public static string Lineups(UcobStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		return $"P1 neurolinks: {(na ? "north, southwest, southeast" : "northwest, northeast, south")}" +
			"\nP1 first Fireball: the four DPS and one healer" +
			$"\nP2 Nael: {(na ? "south" : "north")}" +
			$"\nP3 Quickmarch Earth Shakers: healers {(na ? "left and right of the dives, DPS behind on the right" : "on both sides, DPS at the dives")}" +
			"\nP3 Blackfire towers: tanks and healers clockwise from Nael, DPS counterclockwise" +
			"\nP3 Heavensfall towers, clockwise from Nael: OT H2 M2 R2, R1 M1 H1 MT" +
			$"\nP4 hatches: M1 {(na ? "north, M2 southeast, R1 southwest" : "northwest, M2 northeast, R1 south")}, R2 takes the free one" +
			"\nP5 Akh Morn: both tanks, then one alone twice, then both";
	}

	/// <summary>What Splatoon should be set to, for this position.</summary>
	public static List<SplatoonWant> Wants(UcobStratPicks picks, PartyPosition position)
	{
		var tower = Array.IndexOf(TowerOrder, position);
		return
		[
			new ScriptValuesWant("P3 Heavensfall Trio", Scripts + "UCOB_Heavensfall_Trio_Towers", new JObject
				{
					["TowerNum"] = tower,
					["NaelTowerPos"] = 1,
				},
				$"{TowerNames[tower]}, counting clockwise from the tower at Nael",
				null,
				TowerPage),
		];
	}
}
