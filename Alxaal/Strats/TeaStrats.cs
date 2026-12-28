// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Alxaal.Strats;
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

/// <summary>A side of the map, or of a boss for whoever looks at it.</summary>
public enum TeaSide : byte
{
	Left,
	Right,
}

/// <summary>The strats an Epic of Alexander party runs, as picked in the Strats window. Saved with the settings.</summary>
public sealed class TeaStratPicks : StratPicks
{
	/// <summary>H2 waits with the bosses during the P1 Jagd Dolls, not alone in the southeast.</summary>
	public bool DollHealerWithBosses { get; set; }

	/// <summary>Which boss the House Arrest pair takes in P3 Temporal Stasis ("Christmas"). The pair without a debuff takes the other.</summary>
	public TeaSide Christmas { get; set; } = TeaSide.Right;

	/// <summary>The off tank takes the first and far Flarethrower of P3 Inception, not the main tank.</summary>
	public bool OffTankFirst { get; set; } = true;

	/// <summary>Where the tanks stand for the P3 Sacrament, looking at the True Heart from the middle.</summary>
	public TeaSide Tanks { get; set; } = TeaSide.Right;

	/// <summary>What PF runs in a region when it says nothing else: NAUR in NA, LPDU in EU.</summary>
	public static TeaStratPicks For(StratRegion region) => region == StratRegion.NA
		? new() { Region = region, OffTankFirst = false, Tanks = TeaSide.Left }
		: new() { Region = region };

	public override bool Same(StratPicks other) => other is TeaStratPicks tea
		&& Region == tea.Region && Christmas == tea.Christmas && OffTankFirst == tea.OffTankFirst && Tanks == tea.Tanks
		&& DollHealerWithBosses == tea.DollHealerWithBosses;
}

/// <summary>
/// The Epic of Alexander (Ultimate) strats per region and Party Finder text. NA from NAUR's guide (naurffxiv.com/ultimate/tea), EU
/// from LPDU's strats as the AsuMech simulator plays them; Limit Cut (1256) and Temporal Stasis checked in 24 kills on FFLogs, 12
/// per region, December 2026. Phases are the ones PF and Splatoon count: P3 is Alexander Prime, P4 Perfect Alexander.
/// </summary>
internal static partial class TeaStrats
{
	public const uint Territory = 887;

	private const string Files = "https://github.com/PunishXIV/Splatoon/raw/main/SplatoonScripts/Duties/Shadowbringers/The%20Epic%20Of%20Alexander/";
	private const string Scripts = "SplatoonScriptsOfficial.Duties.Shadowbringers.The_Epic_Of_Alexander@";

	#region Party Finder text

	// A mit sheet's name says nothing about the strats.
	[GeneratedRegex(@"\bnaur\b(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex NaurText();

	[GeneratedRegex(@"lpdu(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex LpduText();

	[GeneratedRegex(@"(?:christmas|xmas|house\s*arrest)\s*:?\s*left|left\s*(?:christmas|xmas|house\s*arrest)|nothings?\s*:?\s*right", RegexOptions.IgnoreCase)]
	private static partial Regex ChristmasLeftText();

	[GeneratedRegex(@"(?:christmas|xmas|house\s*arrest)\s*:?\s*right|right\s*(?:christmas|xmas|house\s*arrest)|nothings?\s*:?\s*left", RegexOptions.IgnoreCase)]
	private static partial Regex ChristmasRightText();

	[GeneratedRegex(@"\b(?:MT\s*(?:far|first|1st)|OT\s*(?:mid|middle|second|2nd))\b", RegexOptions.IgnoreCase)]
	private static partial Regex MainTankText();

	[GeneratedRegex(@"\b(?:OT\s*(?:far|first|1st)|MT\s*(?:mid|middle|second|2nd))\b", RegexOptions.IgnoreCase)]
	private static partial Regex OffTankText();

	[GeneratedRegex(@"tanks?\s*left|left\s*tanks?|party\s*right", RegexOptions.IgnoreCase)]
	private static partial Regex TanksLeftText();

	[GeneratedRegex(@"tanks?\s*right|right\s*tanks?|party\s*left", RegexOptions.IgnoreCase)]
	private static partial Regex TanksRightText();

	/// <summary>The strats a Party Finder text names. What it leaves out is what its region usually runs.</summary>
	/// <param name="home">The region to go by when the text doesn't tell.</param>
	/// <param name="found">The words it went by, for the player to check; empty when it names no strat.</param>
	public static TeaStratPicks Read(string text, StratRegion home, out List<string> found)
	{
		found = [];
		var naur = NaurText().IsMatch(text);
		var lpdu = LpduText().IsMatch(text);
		var picks = TeaStratPicks.For(naur ? StratRegion.NA : lpdu ? StratRegion.EU : home);
		if (naur || lpdu)
		{
			found.Add(naur ? "NAUR (NA)" : "LPDU (EU)");
		}

		if (ChristmasLeftText().IsMatch(text))
		{
			picks.Christmas = TeaSide.Left;
			found.Add("Christmas left");
		}
		else if (ChristmasRightText().IsMatch(text))
		{
			picks.Christmas = TeaSide.Right;
			found.Add("Christmas right");
		}

		if (OffTankText().IsMatch(text))
		{
			picks.OffTankFirst = true;
			found.Add("OT takes the first Flarethrower");
		}
		else if (MainTankText().IsMatch(text))
		{
			picks.OffTankFirst = false;
			found.Add("MT takes the first Flarethrower");
		}

		if (TanksLeftText().IsMatch(text))
		{
			picks.Tanks = TeaSide.Left;
			found.Add("tanks left of the True Heart");
		}
		else if (TanksRightText().IsMatch(text))
		{
			picks.Tanks = TeaSide.Right;
			found.Add("tanks right of the True Heart");
		}

		return picks;
	}

	#endregion

	/// <summary>Who goes where, a line per mechanic.</summary>
	public static string Lineups(TeaStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		var (first, second) = Flames(picks);
		var right = picks.Christmas == TeaSide.Right;
		return $"P1 Jagd Dolls: H1 north, H2 {(picks.DollHealerWithBosses ? "southwest with the bosses" : "southeast")}, with the side without a tornado as north" +
			"\nP2 Limit Cut: 1 2 5 6 follow the explosion between west and northeast, 3 4 7 8 the one between east and southwest" +
			"\nP2 clock: MT north, OT south, H1 west, H2 east, M1 northeast, M2 northwest, R1 southwest, R2 southeast" +
			"\nP2 Nisi: M1 and MT, M2 and H1, R1 and OT, R2 and H2" +
			"\nP2 Enumerations: M1 M2 H1 west, R1 R2 H2 east, M1 and R1 swap" +
			$"\nP3 Temporal Stasis: House Arrest {(right ? "right" : "left")}, no debuff {(right ? "left" : "right")}, healers and tanks north, DPS south; " +
			(na ? "Restraining Order to the closer side" : "Restraining Order DPS west, healers and tanks east") +
			$"\nP3 Flarethrowers: {first}, then {second}, then the party" +
			$"\nP3 Sacrament: tanks and Shared Sentence {(picks.Tanks == TeaSide.Left ? "left" : "right")} of the True Heart, the others across" +
			$"\nP3 Alpha Sword: {(na ? "H1 north, H2 south" : "H2 north, H1 south")}, Restraining Order DPS west" +
			"\nP3 Wormhole: 1 3 5 7 west, 2 4 6 8 east with Alexander in the south" +
			$"\nP4 Temporal Prison: {Names(Prisoners(na))}";
	}

	/// <summary>Who takes the first and the second Flarethrower.</summary>
	private static (PartyPosition First, PartyPosition Second) Flames(TeaStratPicks picks) => picks.OffTankFirst ? (OT, MT) : (MT, OT);

	// The last one is still free when the fight ends.
	private static PartyPosition[] Prisoners(bool na) => na ? [H1, H2, MT, OT, R1, R2, M1] : [H2, H1, MT, OT, R1, M2, R2];

	#region Splatoon

	/// <summary>The Splatoon settings for these strats on this position.</summary>
	public static List<SplatoonWant> Wants(TeaStratPicks picks, PartyPosition position) => [Stasis(picks, position)];

	// The script's spots: west 0, east 1, left boss north 2 and south 3, right boss north 4 and south 5, Brute Justice's wall 6.
	private static ScriptValuesWant Stasis(TeaStratPicks picks, PartyPosition p)
	{
		var na = picks.Region == StratRegion.NA;
		var south = IsSupport(p) ? 0 : 1;
		var right = picks.Christmas == TeaSide.Right;
		var west = FarWest(na, p);
		return new ScriptValuesWant("P3 Temporal Stasis", Scripts + "TEA_P2_Temporal_Stasis", new JObject
			{
				["RedTetherBaitPosition"] = (right ? 4 : 2) + south,
				["NothingBaitPosition"] = (right ? 2 : 4) + south,
				["LightningBaitPosition"] = 6,
				["BlueTetherBaitPosition"] = west ? 0 : 1,
			},
			$"House Arrest {Boss(right)}, no debuff {Boss(!right)}, Restraining Order {(west ? "west" : "east")}",
			na ? "Restraining Order goes to the closer side in NA. Splatoon only knows one side: if the other player is closer to it, take the other one." : null,
			Files + "TEA%20P2%20Temporal%20Stasis.cs");

		string Boss(bool east) => $"{(east ? "right" : "left")} boss {(south == 0 ? "north" : "south")}";
	}

	// EU sends the DPS west. NA goes by who is closer; without that, healers and tanks go west as on NAUR's board.
	private static bool FarWest(bool na, PartyPosition p) => na == IsSupport(p);

	#endregion
}
