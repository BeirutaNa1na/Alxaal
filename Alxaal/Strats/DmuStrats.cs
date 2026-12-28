// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Text.RegularExpressions;
using Alxaal.Strats;

namespace Alxaal.Strats;

/// <summary>How a party does P2 Forsaken: the first tower, and who moves when two stacks land on one side.</summary>
public enum DmuTowers : byte
{
	/// <summary>Support stack left, DPS stack right (NA Kefkabin, EU LPDU).</summary>
	Fixed,

	/// <summary>NA only: as Fixed, with the south players swapping sides.</summary>
	SouthAdjust,

	/// <summary>EU only: whoever has the stack goes with their partner on the first tower.</summary>
	Buddy,
}

/// <summary>Who takes which side in P3 Stomp-a-Mole, looking at Kefka. Supports and DPS always start apart.</summary>
public enum DmuStomps : byte
{
	/// <summary>Light party 1 left, light party 2 right (NA, EU G1 / G2).</summary>
	ByGroup,

	/// <summary>Tanks and melee left, healers and ranged right (EU LPDU).</summary>
	ByRole,
}

public enum DmuBlackHole : byte
{
	/// <summary>D > S > A, "Old BH": what PF runs in both regions.</summary>
	Old,

	/// <summary>D > S > A with double tethers.</summary>
	DoubleTether,

	/// <summary>S > D > A.</summary>
	SupportsFirst,
}

/// <summary>The strats a Dancing Mad party runs, as picked in the Strats window. Saved with the settings.</summary>
public sealed class DmuStratPicks : StratPicks
{
	public DmuTowers Towers { get; set; }

	public DmuStomps Stomps { get; set; } = DmuStomps.ByRole;

	public DmuBlackHole BlackHole { get; set; }

	/// <summary>What PF runs in a region when it says nothing else: Kefkabin in NA, full LPDU in EU.</summary>
	public static DmuStratPicks For(StratRegion region) => new()
	{
		Region = region,
		Stomps = region == StratRegion.NA ? DmuStomps.ByGroup : DmuStomps.ByRole,
	};

	public override bool Same(StratPicks other) => other is DmuStratPicks dmu
		&& Region == dmu.Region && Towers == dmu.Towers && Stomps == dmu.Stomps && BlackHole == dmu.BlackHole;
}

/// <summary>
/// Dancing Mad (Ultimate) strats per region and Party Finder text, and the Splatoon configurations that show them.
/// From 5 NA pulls, the EU recordings and the Kefkabin / LPDU guides (December 2026).
/// </summary>
internal static partial class DmuStrats
{
	public const uint Territory = 1363;

	private const string Pages = "https://github.com/PunishXIV/Splatoon/blob/main/Presets/Dawntrail/Raids/Ultimate%20-%20Dancing%20Mad/";
	private const string Scripts = "SplatoonScriptsOfficial.Duties.Dawntrail.Dancing_Mad@";

	// Some of the scripts on the same page are by another author, under their own namespace.
	private const string SplaSim = "SplaSim.SplatoonScripts.Duties.Dawntrail.DancingMadUltimate@";
	private const string BowelsNA = "Dmad P3 Chesse NA";
	private const string BowelsEU = "Dmad P3 Chesse EU boss south";

	#region Party Finder text

	// Kefkabin and the other names NAUR's page (naurffxiv.com/ultimate/kefka) lists for its P1 and P2. A mit sheet's name
	// (ikuya, "LPDU mits") says nothing about the region.
	[GeneratedRegex(@"kefka\s?bin|kroxy|rinon|\bnaur\b|merry\W*go\W*round|fae\s*doc|aaabbbba|\b3-?4-?1\b|melee\s*flex", RegexOptions.IgnoreCase)]
	private static partial Regex KefkabinText();

	[GeneratedRegex(@"lpdu(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex LpduText();

	[GeneratedRegex(@"\bbudd(y|ies)\b|\bmeow\b", RegexOptions.IgnoreCase)]
	private static partial Regex BuddyText();

	[GeneratedRegex(@"\bg1\s*[/&+\-,]?\s*g2\b", RegexOptions.IgnoreCase)]
	private static partial Regex GroupStompText();

	[GeneratedRegex(@"\brole\s*stomp", RegexOptions.IgnoreCase)]
	private static partial Regex RoleStompText();

	// "Split role stompies" in the Kefkabin guide: supports and DPS start apart, then light party 1 left and 2 right.
	[GeneratedRegex(@"\b(new|split)\s*(role\s*)?stomp", RegexOptions.IgnoreCase)]
	private static partial Regex NewStompText();

	[GeneratedRegex(@"\bsouth\s*(adjust|swap|flex)", RegexOptions.IgnoreCase)]
	private static partial Regex SouthAdjustText();

	[GeneratedRegex(@"\bold\s*(bh|black\s*hole)", RegexOptions.IgnoreCase)]
	private static partial Regex OldHoleText();

	[GeneratedRegex(@"double\s*(tether|dsa)|dsa\s*double", RegexOptions.IgnoreCase)]
	private static partial Regex DoubleTetherText();

	[GeneratedRegex(@"\bs\s*>?\s*d\s*>?\s*a\b", RegexOptions.IgnoreCase)]
	private static partial Regex SupportsFirstText();

	/// <summary>The strats a Party Finder text names. What it leaves out is what its region usually runs.</summary>
	/// <param name="home">The region to go by when the text doesn't tell.</param>
	/// <param name="found">The words it went by, for the player to check; empty when it names no strat.</param>
	public static DmuStratPicks Read(string text, StratRegion home, out List<string> found)
	{
		found = [];
		var kefkabin = KefkabinText().IsMatch(text);
		var lpdu = LpduText().IsMatch(text);
		var buddy = BuddyText().IsMatch(text);
		var groups = GroupStompText().IsMatch(text);
		var picks = DmuStratPicks.For(kefkabin ? StratRegion.NA : lpdu || buddy ? StratRegion.EU : home);

		if (picks.Region == StratRegion.NA)
		{
			if (kefkabin)
			{
				found.Add("Kefkabin (NA)");
			}

			if (SouthAdjustText().IsMatch(text))
			{
				picks.Towers = DmuTowers.SouthAdjust;
				found.Add("South adjust");
			}

			if (NewStompText().IsMatch(text))
			{
				found.Add("New Stomps");
			}
		}
		else
		{
			// Buddy towers and G1 / G2 stomps go together (5 of 7 such groups), so one of them alone means both, unless the
			// text says LPDU for the rest.
			if (lpdu)
			{
				found.Add("LPDU (EU)");
			}

			if (buddy || (groups && !lpdu))
			{
				picks.Towers = DmuTowers.Buddy;
				found.Add(buddy ? "Buddy towers" : "Buddy towers (usual with G1 / G2 stomps)");
			}

			if (groups || (buddy && !lpdu && !RoleStompText().IsMatch(text)))
			{
				picks.Stomps = DmuStomps.ByGroup;
				found.Add(groups ? "G1 / G2 stomps" : "G1 / G2 stomps (usual with buddy towers)");
			}
			else if (RoleStompText().IsMatch(text))
			{
				found.Add("Role stomps");
			}
		}

		if (DoubleTetherText().IsMatch(text))
		{
			picks.BlackHole = DmuBlackHole.DoubleTether;
			found.Add("Double tether black hole");
		}
		else if (SupportsFirstText().IsMatch(text))
		{
			picks.BlackHole = DmuBlackHole.SupportsFirst;
			found.Add("S > D > A black hole");
		}
		else if (OldHoleText().IsMatch(text))
		{
			found.Add("Old BH");
		}

		return picks;
	}

	#endregion

	#region Splatoon

	private static bool IsSupport(PartyPosition p) => p is PartyPosition.MT or PartyPosition.OT or PartyPosition.H1 or PartyPosition.H2;

	private static bool IsHealer(PartyPosition p) => p is PartyPosition.H1 or PartyPosition.H2;

	private static bool IsRanged(PartyPosition p) => p is PartyPosition.R1 or PartyPosition.R2;

	private static bool IsMelee(PartyPosition p) => p is PartyPosition.M1 or PartyPosition.M2;

	/// <summary>Whether a position stands left in Stomp-a-Mole, looking at Kefka.</summary>
	public static bool StompsLeft(DmuStomps stomps, PartyPosition p) => stomps == DmuStomps.ByRole
		? !IsHealer(p) && !IsRanged(p)
		: p is PartyPosition.MT or PartyPosition.H1 or PartyPosition.M1 or PartyPosition.R1;

	/// <summary>The Splatoon settings for these strats on this position.</summary>
	public static List<SplatoonWant> Wants(DmuStratPicks picks, PartyPosition position, SplatoonHas has)
	{
		var na = picks.Region == StratRegion.NA;

		// The Kroxy / Rinon configurations call the tanks T1 and T2.
		var slot = !na ? position.ToString() : position switch
		{
			PartyPosition.MT => "T1",
			PartyPosition.OT => "T2",
			_ => position.ToString(),
		};
		var partner = na ? $"{slot} - Kroxy/Rinon - NEW positions, baiter on waymark corner" : $"NEW POSITIONS Meow / {slot}";

		var side = IsSupport(position);
		var hole = picks.BlackHole switch
		{
			DmuBlackHole.DoubleTether => $"Modified D>S>A (double tether kefkabin) {(side ? "SUPPORT" : "DPS")}",
			// Two spaces in Splatoon's own name for the supports.
			DmuBlackHole.SupportsFirst => side ? "New Kefkabin S>D>A Support  v1" : "New Kefkabin S>D>A DPS v1",
			_ => $"Kefkabin D>S>A Old BH {(side ? "Support" : "DPS")} v1",
		};

		// Always the "Role stomps" one: "Regular" starts everyone in the middle, which no NA pull or EU recording did.
		var stomp = $"Role stomps strat - Group {(StompsLeft(picks.Stomps, position) ? "1/Left" : "2/Right")} looking into Kefka's face";

		// The melee spots are the same in both cheese layouts, so NA melee do without the NA one.
		var pair = IsHealer(position) ? "H1/H2" : IsRanged(position) ? "R1/R2" : IsMelee(position) ? "M1/M2" : "T1/T2";
		var naLayout = na && (!IsMelee(position) || has.Layout(BowelsNA));
		var bowels = IsMelee(position) ? "M1/M2"
			: position is PartyPosition.MT or PartyPosition.OT ? "MT/OT"
			: naLayout && IsHealer(position) ? "H1/H2"
			: position.ToString();

		return
		[
			new ScriptWant("P2 Forsaken", Scripts + "P2_Forsaken", "Declutter", [], Pages + "Phase%202.md"),
			new ScriptWant("P2 towers", Scripts + "P2_Forsaken_Fixed_Partner", partner,
			[
				new("FirstTowerFollowsPartner", "Follow partner for first tower", picks.Towers == DmuTowers.Buddy),
				new("SouthAdjusts", "South adjust mode", picks.Towers == DmuTowers.SouthAdjust),

				// After the eighth tower EU goes north and NA in between the last two towers. Without either the script would
				// send you by the kind of bait, as for the others.
				new("LastBaitAlwaysFixed", "Last bait: at fixed position", !na),
				new("LastBaitAlwaysBetweenTowers", "Last bait: always between towers", na),
			], Pages + "Phase%202/1.%20Forsaken%20Fixed%20Partner%20script.md"),

			// NA stacks all 8 for Vacuum Wave: the pair's knockback dots would send the player elsewhere.
			new LayoutWant("P3 Bowels of Agony", naLayout ? BowelsNA : BowelsEU, bowels, naLayout ? BowelsEU : BowelsNA,
				new("Knockback:", pair, !na), Pages + "Phase%203/1.%20Bowels%20of%20Agony.md"),
			new ScriptWant("P3 Black hole", Scripts + "P3_Blackhole_Lite", hole, [], Pages + "Phase%203/2.%20Black%20Hole%20Lite%20script.md"),

			// Two layouts, one for DPS and one for supports: each shows only on its own jobs.
			new LayoutWant("P3 Stomp-a-Mole", "Dmad P3 Stomp a mole", stomp, null, null, Pages + "Phase%203.md"),
		];
	}

	#endregion
}
