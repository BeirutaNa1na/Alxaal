// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Alxaal.Strats;
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

/// <summary>Where everyone with an arrow looks for P3 Dive from Grace.</summary>
public enum DsrHogg : byte
{
	/// <summary>"Westhogg", NA: up arrow in the east, down arrow in the west.</summary>
	West,

	/// <summary>"Easthogg", EU: up arrow in the west, down arrow in the east.</summary>
	East,
}

/// <summary>How the party shares P7 Akh Morn's Edge.</summary>
public enum DsrAkhMorn : byte
{
	/// <summary>NA: 3 / 3 / 2 for the first one, then six in one tower and a tank in each of the others.</summary>
	Six,

	/// <summary>EU: light parties left and right, tanks in the back, every time.</summary>
	Three,
}

/// <summary>The strats a Dragonsong's Reprise party runs, as picked in the Strats window. Saved with the settings.</summary>
public sealed class DsrStratPicks : StratPicks
{
	public DsrHogg Hogg { get; set; } = DsrHogg.East;

	public DsrAkhMorn AkhMorn { get; set; } = DsrAkhMorn.Three;

	/// <summary>What PF runs in a region when it says nothing else: NAUR in NA, LPDU in EU.</summary>
	public static DsrStratPicks For(StratRegion region) => region == StratRegion.NA
		? new() { Region = region, Hogg = DsrHogg.West, AkhMorn = DsrAkhMorn.Six }
		: new() { Region = region };

	public override bool Same(StratPicks other) => other is DsrStratPicks dsr
		&& Region == dsr.Region && Hogg == dsr.Hogg && AkhMorn == dsr.AkhMorn;
}

/// <summary>
/// The Dragonsong's Reprise (Ultimate) strats per region and Party Finder text, as settings for Splatoon's scripts: NA from
/// NAUR's guide (naurffxiv.com/ultimate/dsr), EU from LPDU's strats as the AsuMech simulator plays them, December 2026.
/// </summary>
internal static partial class DsrStrats
{
	public const uint Territory = 968;

	private const string Files = "https://github.com/PunishXIV/Splatoon/raw/main/SplatoonScripts/Duties/Endwalker/Dragonsong's%20Reprise/";
	private const string Scripts = "SplatoonScriptsOfficial.Duties.Endwalker.Dragonsong_s_Reprise@";

	#region Party Finder text

	// A mit sheet's name says nothing about the strats.
	[GeneratedRegex(@"\bnaur\b(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex NaurText();

	[GeneratedRegex(@"lpdu(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex LpduText();

	[GeneratedRegex(@"west\s*-?\s*hogg|hogg\s*west|face\s*west", RegexOptions.IgnoreCase)]
	private static partial Regex WestText();

	[GeneratedRegex(@"east\s*-?\s*hogg|hogg\s*east|face\s*east", RegexOptions.IgnoreCase)]
	private static partial Regex EastText();

	[GeneratedRegex(@"\b6\s*[-/]?\s*1\s*[-/]?\s*1\b", RegexOptions.IgnoreCase)]
	private static partial Regex SixText();

	[GeneratedRegex(@"\b3\s*[-/]?\s*3\s*[-/]?\s*2\b", RegexOptions.IgnoreCase)]
	private static partial Regex ThreeText();

	/// <summary>The strats a Party Finder text names. What it leaves out is what its region usually runs.</summary>
	/// <param name="home">The region to go by when the text doesn't tell.</param>
	/// <param name="found">The words it went by, for the player to check; empty when it names no strat.</param>
	public static DsrStratPicks Read(string text, StratRegion home, out List<string> found)
	{
		found = [];
		var naur = NaurText().IsMatch(text);
		var lpdu = LpduText().IsMatch(text);
		var picks = DsrStratPicks.For(naur ? StratRegion.NA : lpdu ? StratRegion.EU : home);
		if (naur || lpdu)
		{
			found.Add(naur ? "NAUR (NA)" : "LPDU (EU)");
		}

		if (WestText().IsMatch(text))
		{
			picks.Hogg = DsrHogg.West;
			found.Add("Westhogg");
		}
		else if (EastText().IsMatch(text))
		{
			picks.Hogg = DsrHogg.East;
			found.Add("Easthogg");
		}

		if (SixText().IsMatch(text))
		{
			picks.AkhMorn = DsrAkhMorn.Six;
			found.Add("6/1/1 Akh Morn");
		}
		else if (ThreeText().IsMatch(text))
		{
			picks.AkhMorn = DsrAkhMorn.Three;
			found.Add("3/3/2 Akh Morn");
		}

		return picks;
	}

	#endregion

	/// <summary>Who goes where, a line per mechanic.</summary>
	public static string Lineups(DsrStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		return "P1 interrupts: tank, R1, tank\nP1 Pure of Heart cones: H1 H2, M1 M2, R1 R2, MT OT" +
			"\nP2 Sanctity pairs: MT R1 north, OT R2 south, H1 M1 west, H2 M2 east" +
			"\nP3 four towers: R1 MT northeast, H2 M2 southeast, R2 OT southwest, H1 M1 northwest" +
			$"\nP5 Death of the Heavens, left to right: {(na ? Names(DeathOrder) : "no fixed order, count your place in the row")}" +
			$"\nP6 Wyrmsbreath triangle: southwest {Names(BreathPair(na, 0))}, southeast {Names(BreathPair(na, 1))}, front {Names(BreathPair(na, 2))}" +
			"\nP7 Trinity: M1 M2, then R1 R2, then H1 H2";
	}

	#region Splatoon

	private static ScriptValuesWant Want(string title, string script, string file, string shown, JObject values, string? note = null) =>
		new(title, Scripts + script, values, shown, note, Files + file);

	/// <summary>The Splatoon settings for these strats on this position.</summary>
	public static List<SplatoonWant> Wants(DsrStratPicks picks, PartyPosition position)
	{
		var na = picks.Region == StratRegion.NA;
		var wants = new List<SplatoonWant>();

		wants.Add(Plunge(position));
		wants.Add(Meteors(position));
		wants.Add(Dives(picks.Hogg));

		// The script sends the first two divers clockwise from the north, LPDU counts from the northwest.
		if (na)
		{
			wants.Add(MirageDives(position));
		}


		// It goes by a fixed order in the row. LPDU has none, so its spots would be someone else's.
		if (na)
		{
			wants.Add(Death());
		}

		// Which of the two in the front trades depends on the other pair, and the script can't tell.
		if (position is not (M1 or M2))
		{
			wants.Add(Breath(na, position));
		}

		wants.Add(Wroth());
		return wants;
	}

	// 0: away from the Dark Knight, 1: next to him. The list is who to swap with.
	private static ScriptValuesWant Plunge(PartyPosition p) =>
		Want("P2 Sanctity of the Ward 1", "P2_Sanctity_Of_The_Ward_First", "P2%20Sanctity%20Of%20The%20Ward%20First.cs",
			$"{(IsFirst(p) ? "Away from" : "Next to")} the Dark Knight, swap with {Partner(p)}", new JObject
			{
				["ResolvePosition"] = IsFirst(p) ? 0 : 1,
				["PriorityData"] = Priority(Partner(p)),
				["UsePseudostaticGroups"] = false,

				// It would turn the character on its own.
				["LockFace"] = false,
			});

	// Splatoon's directions: north 0, south 1, west 2, east 3.
	private static ScriptValuesWant Meteors(PartyPosition p)
	{
		var home = HomeCardinal(p);
		var values = new JObject
		{
			// Only right for the north and the south, where the meteors go: someone in the east or west who stays would get a call too.
			["ResolveSwaps"] = home is 0f or 180f,
			["DefaultPosition"] = home switch { 0f => 0, 180f => 1, 270f => 2, _ => 3 },

			// Meteors move clockwise, so the west one takes the north and the east one the south.
			["SwapPriorityPosition"] = home switch { 0f => 2, 180f => 3, 270f => 0, _ => 1 },

			// Until the first towers it draws lines to those next to wherever you are, up to three. See-through hides them.
			["PredictBaitColor"] = new JObject { ["X"] = 0.0, ["Y"] = 0.0, ["Z"] = 0.0, ["W"] = 0.0 },
		};
		return Want("P2 Sanctity of the Ward 2", "P2_Sanctity_Of_The_Ward_Second", "P2%20Sanctity%20Of%20The%20Ward%20Second.cs",
			$"{Side(home)}, meteors north and south", values);
	}

	private static ScriptValuesWant Dives(DsrHogg hogg) =>
		Want("P3 Dive from Grace", "P3_Dive_from_Grace_Neo", "P3%20Dive%20from%20Grace%20Neo.cs",
			hogg == DsrHogg.West ? "Westhogg: up arrow east, down arrow west" : "Easthogg: up arrow west, down arrow east",
			new JObject { ["Invert"] = hogg == DsrHogg.East });

	// The script's corners: northwest 1, northeast 2, southeast 3, southwest 4; 0 for none.
	private static ScriptValuesWant MirageDives(PartyPosition p) =>
		Want("P4 Mirage Dive", "P4_Dives", "P4%20Dives.cs",
			p switch { R1 => "Northwest", H1 => "Northeast", H2 => "Southeast", R2 => "Southwest", _ => "In the eye, you swap in" }, new JObject
			{
				["Initial"] = p switch { R1 => 1, H1 => 2, H2 => 3, R2 => 4, _ => 0 },
				["AlwaysCw"] = false,
				["AlwaysCcw"] = false,
			});

	// Left to right, looking at Guerrique. NAUR: "most times it will be HRMTTMRH".
	private static readonly PartyPosition[] DeathOrder = [H1, R1, M1, MT, OT, M2, R2, H2];

	private static ScriptValuesWant Death() =>
		Want("P5 Death of the Heavens", "P5_Death_of_the_Heavens", "P5%20Death%20of%20the%20Heavens.cs",
			$"Left to right: {Names(DeathOrder)}, dooms north", new JObject
			{
				["PriorityData"] = Priority(DeathOrder),

				// The two inner dooms go north; the four line up in the south for the knockback.
				["OrientationBase"] = 0,
				["PrePlaystationSplit"] = 0,
				["LockFace"] = false,
			}, "Go by its spots only until the lightning. After that it sends the two outer players without doom to the sides, where they would get the circles that the outer dooms need.");

	/// <summary>The pairs of the P6 Wyrmsbreath triangle: southwest, southeast, front.</summary>
	private static PartyPosition[] BreathPair(bool na, int pair) => (na, pair) switch
	{
		(true, 0) => [H1, R1],
		(true, 1) => [H2, R2],
		(false, 0) => [H1, H2],
		(false, 1) => [R1, R2],
		_ => [M1, M2],
	};

	private static ScriptValuesWant Breath(bool na, PartyPosition p)
	{
		PartyPosition[] order = [.. BreathPair(na, 0), .. BreathPair(na, 1), .. BreathPair(na, 2), MT, OT];
		return Want("P6 Wyrmsbreath 1", "P6_Wyrmsbreath_First", "P6%20Wyrmsbreath%20First.cs",
			$"Southwest {Names(BreathPair(na, 0))}, southeast {Names(BreathPair(na, 1))}, front {Names(BreathPair(na, 2))}", new JObject
			{
				["PriorityData"] = Priority(order),

				// Triangle: lower left 1, lower right 2, upper 3. Tanks: left 4, right 5.
				["BaitPositions"] = new JArray(1, 1, 2, 2, 3, 3, 4, 5),

				// With it on, the script moves you to the other pair of one color: only right for whoever trades.
				["SwapIfNeeded"] = !IsTank(p) && (p == Trades(na, 0, 1) || p == Trades(na, 1, 0)),
			});
	}

	// Its own order puts the spreads in the east, where these strats stack. The spots by party markers are right.
	// With Hraesvelgr in the middle both corners are safe: the one next to Nidhogg, in the kills of both regions.
	private static ScriptValuesWant Wroth() =>
		Want("P6 Wroth Flames", "P6_Wroth_Flames", "P6%20Wroth%20Flames.cs", "Spreads west 1 to 4, stacks east", new JObject
		{
			["Priority"] = Priority(H1, H2, MT, OT, M1, M2, R1, R2),
			["UsingAMs"] = 0,
			["UseAMAssignments"] = true,
			["PrioritizeSecondRedBallDiagonal"] = false,
			["PrioritizeWest"] = true,
		}, "It goes by the party's markers: 1 to 4 on the spreads, ignore and bind on the two stacks. Its spot for the start is hidden: it's 6y outside the group and stays up while everyone walks. The layout that calls you to the middle is turned off, as it does so before the first orbs explode there. Alxaal marks both.")
			with { Hides = ["Bait"], LayoutOff = "DSR P6 WF Move Center" };

	private static string Side(float bearing) => bearing switch { 0f => "North", 180f => "South", 270f => "West", _ => "East" };

	// Sanctity of the Ward 2: tanks and ranged north and south, healers and melee west and east.
	private static float HomeCardinal(PartyPosition p) => p switch { MT or R1 => 0f, OT or R2 => 180f, H1 or M1 => 270f, _ => 90f };

	#endregion
}
