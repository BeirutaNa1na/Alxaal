// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Alxaal.Strats;
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

/// <summary>The strats an Omega Protocol party runs, as picked in the Strats window. Saved with the settings.</summary>
public sealed class TopStratPicks : StratPicks
{
	/// <summary>What PF runs in a region: NAUR in NA, LPDU in EU.</summary>
	public static TopStratPicks For(StratRegion region) => new() { Region = region };

	public override bool Same(StratPicks other) => other is TopStratPicks top && Region == top.Region;
}

/// <summary>
/// The Omega Protocol (Ultimate) strats per region and Party Finder text, as settings for Splatoon's scripts: NA from NAUR's
/// slides (naurffxiv.com/ultimate/top), EU from LPDU's strats on Thaliak and Splatoon's own LPDU configurations, December 2026.
/// NAUR calls the caster R1; here R1 is always the physical ranged and R2 the caster.
/// </summary>
internal static partial class TopStrats
{
	public const uint Territory = 1122;

	private const string Files = "https://github.com/PunishXIV/Splatoon/raw/main/SplatoonScripts/Duties/Endwalker/The%20Omega%20Protocol/";
	private const string Scripts = "SplatoonScriptsOfficial.Duties.Endwalker.The_Omega_Protocol@";

	#region Party Finder text

	// A mit sheet's name says nothing about the strats.
	[GeneratedRegex(@"\bnaur\b(?!\s*mit)|\bh?rmttmrh?\b", RegexOptions.IgnoreCase)]
	private static partial Regex NaurText();

	[GeneratedRegex(@"lpdu(?!\s*mit)", RegexOptions.IgnoreCase)]
	private static partial Regex LpduText();

	/// <summary>The strats a Party Finder text names. What it leaves out is what its region usually runs.</summary>
	/// <param name="home">The region to go by when the text doesn't tell.</param>
	/// <param name="found">The words it went by, for the player to check; empty when it names no strat.</param>
	public static TopStratPicks Read(string text, StratRegion home, out List<string> found)
	{
		found = [];
		if (NaurText().IsMatch(text))
		{
			found.Add("NAUR (NA)");
			return TopStratPicks.For(StratRegion.NA);
		}

		if (LpduText().IsMatch(text))
		{
			found.Add("LPDU (EU)");
			return TopStratPicks.For(StratRegion.EU);
		}

		return TopStratPicks.For(home);
	}

	#endregion

	/// <summary>Who goes where, a line per mechanic.</summary>
	public static string Lineups(TopStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		var screen = ScreenOrder(na);
		return $"P1 Program Loop, north clockwise: {Names(LoopOrder(na))}\nP2 Party Synergy, west to east: {Names(SynergyOrder(na))}" +
			$"\nP3 transition, west to east: {Names(TransitionOrder(na))}\nP3 monitors, north to south: {Names(MonitorOrder(na))}" +
			$"\nP4 stacks, north to south: west {Names(screen[..4])}, east {Names(screen[7], screen[6], screen[5], screen[4])}" +
			$"\nP6 spread, north clockwise: {Names(ProteanOrder(na))}";
	}

	#region Splatoon

	private static ScriptValuesWant Want(string title, string script, string file, string shown, JObject values, string? note = null) =>
		new(title, Scripts + script, values, shown, note, Files + file);

	// Who goes first from the north clockwise when two players have the same number.
	private static PartyPosition[] LoopOrder(bool na) => na ? [H2, R1, M2, OT, MT, M1, R2, H1] : [M1, M2, MT, OT, R1, R2, H1, H2];

	// LPDU's Pantokrator groups, north then south: of two players with the same number in one group, the one closer to the
	// middle of this list goes over.
	private static readonly PartyPosition[] PantokratorOrder = [H1, R1, M1, MT, OT, M2, R2, H2];

	// West to east for Party Synergy.
	private static PartyPosition[] SynergyOrder(bool na) => na ? [H1, R2, M1, MT, OT, M2, R1, H2] : [MT, H1, M1, R1, R2, M2, H2, OT];

	// West to east for the P3 transition.
	private static PartyPosition[] TransitionOrder(bool na) => na ? [H1, R2, M1, MT, OT, M2, R1, H2] : [R1, M1, MT, H1, H2, OT, M2, R2];

	// North to south for the monitors.
	private static PartyPosition[] MonitorOrder(bool na) => na ? [H1, R2, M1, MT, OT, M2, R1, H2] : [H1, H2, MT, OT, M1, M2, R1, R2];

	// Blue Screen: the west side north to south, then the east side south to north.
	private static PartyPosition[] ScreenOrder(bool na) => na ? [MT, R2, H1, M1, M2, H2, R1, OT] : [MT, R1, H1, M1, M2, H2, R2, OT];

	// P6: the spot everyone spreads to, from the north clockwise.
	private static PartyPosition[] ProteanOrder(bool na) => na ? [MT, R1, H2, M2, OT, M1, H1, R2] : [MT, R2, OT, M2, H2, M1, H1, R1];

	// P6 Cosmo Meteor: the physical ranged takes the north for the limit break.
	private static PartyPosition[] MeteorOrder(bool na) => na ? [R1, MT, H2, M2, OT, M1, H1, R2] : [R1, R2, H2, M2, OT, M1, H1, MT];

	/// <summary>The Splatoon settings for these strats on this position.</summary>
	public static List<SplatoonWant> Wants(TopStratPicks picks, PartyPosition position)
	{
		var na = picks.Region == StratRegion.NA;
		var wants = new List<SplatoonWant> { ProgramLoop(na) };

		// Its beams are LPDU's: NAUR has two of them the other way round. In Pantokrator Alxaal takes its spot down.
		if (!na)
		{
			wants.Add(WaveCannon(position));
		}

		wants.Add(PartySynergy(na));
		wants.Add(Transition(na));
		wants.Add(Monitors(na));
		wants.Add(BlueScreen(na));
		wants.Add(Sigma(na));
		wants.Add(SigmaWorld());
		wants.Add(OmegaDodges());
		wants.Add(OmegaWorld());
		wants.Add(Alpha(na, position));
		wants.Add(CosmoMeteor(na));
		return wants;
	}

	private static ScriptValuesWant ProgramLoop(bool na) =>
		Want("P1 Program Loop", "Program_Loop_Priority", "Program%20Loop%20Priority.cs", $"North clockwise: {Names(LoopOrder(na))}", new JObject
		{
			["PriorityData"] = Priority(LoopOrder(na)),

			// Northwest, so the northern spots count first.
			["Towers"] = 4,
		});

	// The script's own numbers: north, then the five spreads in the south from the east to the west.
	private static ScriptValuesWant WaveCannon(PartyPosition p) =>
		Want("P1 Wave Cannon", "P1_Pantokrator_Priority", "P1_Pantokrator_Priority.cs",
			$"{(IsTank(p) ? "Tanks north" : "Beams west to east H1 M1 R1 R2 M2 H2")}", new JObject
			{
				["PriorityData"] = Priority(PantokratorOrder),
				["WaveCannonSpreadIsTank"] = IsTank(p),
				["WaveCannonSpreadDirection"] = p switch { H2 => 1, M2 => 2, R2 => 3, R1 => 4, M1 => 5, H1 => 6, _ => 0 },
			});

	#region Party Synergy

	private static readonly string[] Shapes = ["Circle", "Cross", "Triangle", "Square"];

	private const int CrossShape = 1;
	private const int TriangleShape = 2;
	private const int SquareShape = 3;

	/// <summary>A shape's spot looking from the Optical Unit: yalms to the left, and away from it. Its own is 45 from the middle.</summary>
	private static (float Left, float Front) SynergySpot(bool na, bool far, bool left, int shape)
	{
		// From the eye: cross, square, circle, triangle.
		var row = shape switch { CrossShape => 0, SquareShape => 1, 0 => 2, _ => 3 };
		if (!far)
		{
			return (left ? 11f : -11f, 30f + (row * 10f));
		}

		// The right side turns around: all of it in EU, only the two ends in NA.
		if (!left && (!na || row is 0 or 3))
		{
			row = 3 - row;
		}

		var wide = row is 0 or 3 ? 12f : 18.5f;
		return (left ? wide : -wide, 30f + (row * 10f));
	}

	private static ScriptValuesWant PartySynergy(bool na)
	{
		var moves = new List<SplatoonMove>();
		foreach (var far in (bool[])[false, true])
		{
			foreach (var left in (bool[])[true, false])
			{
				for (var shape = 0; shape < Shapes.Length; shape++)
				{
					var (x, y) = SynergySpot(na, far, left, shape);
					moves.Add(new($"{(far ? "Far" : "Close")}{(left ? "Left" : "Right")}{Shapes[shape]}", new JObject { ["offX"] = (double)x, ["offY"] = (double)y }));
				}
			}
		}

		return Want("P2 Party Synergy", "Party_Synergy", "Party%20Synergy.cs",
			$"West to east: {Names(SynergyOrder(na))}; {(na ? "north" : "south")}most pair swaps", new JObject
			{
				["PriorityData"] = Priority(SynergyOrder(na)),
				["DecideLeftRight"] = true,
				["ExplicitTether"] = true,

				// The left stack stays west, the right one goes south (mid) or east (far).
				["IsRightAdjustKnokback"] = true,

				// On: with both stacks on one side the pair closest to the eye swaps.
				["ReverseAdjust"] = na,
			}) with
		{ Moves = [.. moves] };
	}

	#endregion

	// The script counts northeast, east, southeast, southwest, west, northwest. Stacks and spreads are filled west to east.
	private static readonly (string Name, int Naur, int Lpdu)[] TransitionSpots =
	[
		("Stack1", 3, 5), ("Stack2", 2, 0), ("Spread1", 4, 4), ("Spread2", 5, 3), ("Spread3", 0, 2), ("Spread4", 1, 1),
	];

	private static ScriptValuesWant Transition(bool na)
	{
		var spots = new JObject();
		foreach (var (name, naur, lpdu) in TransitionSpots)
		{
			spots[name] = na ? naur : lpdu;
		}

		return Want("P3 Transition", "P3_Transition", "P3_Transition.cs",
			$"Stacks {(na ? "southwest / southeast" : "northwest / northeast")}, west to east: {Names(TransitionOrder(na))}", new JObject
			{
				["PriorityData"] = Priority(TransitionOrder(na)),
				["GroupDirection"] = spots,
			});
	}

	#region Monitors

	// Where the three monitors (north to south) and the other five stand when Omega cleaves the east; the west is a mirror, except
	// for LPDU's own numbers. NA are the script's own spots, EU the LPDU configuration on Splatoon's page.
	private static (Vector2 Spot, string Text, int From, int To) Monitor(bool na, bool east, int place)
	{
		if (na)
		{
			var x = place == 2 ? -9.62f : 10.1f;
			var text = place switch { 0 => "1 Inner edge", 1 => "2 Inner edge", _ => "3 IN MARKER" };
			var (from, to) = place switch { 0 => (90, 270), 1 => (-90, 90), _ => east ? (0, 180) : (-180, 0) };
			return (new(east ? 100f + x : 100f - x, place switch { 0 => 90.99f, 1 => 108.96f, _ => 109.86f }), text, from, to);
		}

		return (place, east) switch
		{
			(0, true) => (new(90f, 88f), "1 outer edge", 0, 180),
			(1, true) => (new(110f, 92f), "2 Inner edge", 90, 270),
			(2, true) => (new(110f, 108f), "3 inner edge", -90, 90),
			(0, false) => (new(110f, 88f), "1 outer edge", 180, 360),
			(1, false) => (new(90f, 92f), "2 Inner edge", 90, 270),
			_ => (new(90f, 109f), "3 inner edge", -90, 90),
		};
	}

	// The words on the side a monitor faces: without the number in the script's own version, the same as the spot's in LPDU's.
	private static string MonitorPoint(bool na, string text) => na ? text[2..] : text;

	private static Vector2 MonitorFree(bool na, bool east, int place) => (na, east, place) switch
	{
		(_, true, 0) => new(97.27f, 81.45f),
		(_, false, 0) => new(101.77f, 81.5f),
		(true, true, 1) => new(92.6f, 90.96f),
		(true, true, 2) => new(82.72f, 94.53f),
		(true, true, 3) => new(83.29f, 105.83f),
		(true, true, _) => new(98.28f, 116.53f),
		(true, false, 1) => new(108.22f, 89.81f),
		(true, false, 2) => new(118.01f, 93.73f),
		(true, false, 3) => new(117.58f, 106.06f),
		(true, false, _) => new(101.53f, 115.85f),
		(false, true, 1) => new(87f, 95f),
		// The page has 87, 106 here, less than the 7 yalms of the hits away from the next one.
		(false, true, 2) => new(86.5f, 105.5f),
		(false, true, 3) => new(92f, 110f),
		(false, true, _) => new(98f, 118f),
		(false, false, 1) => new(112f, 95f),
		(false, false, 2) => new(112f, 105f),
		(false, false, 3) => new(107f, 110f),
		_ => new(101.5f, 118.1f),
	};

	private static ScriptValuesWant Monitors(bool na)
	{
		var moves = new List<SplatoonMove>();
		foreach (var east in (bool[])[true, false])
		{
			var side = east ? "East" : "West";
			for (var i = 0; i < 3; i++)
			{
				var (spot, text, from, to) = Monitor(na, east, i);
				moves.Add(new($"{side}M{i + 1}", new JObject { ["refX"] = Exact(spot.X), ["refY"] = Exact(spot.Y), ["overlayText"] = text }));
				moves.Add(new($"{side}M{i + 1}Point", new JObject { ["refX"] = Exact(spot.X), ["refY"] = Exact(spot.Y), ["coneAngleMin"] = from, ["coneAngleMax"] = to, ["overlayText"] = MonitorPoint(na, text) }));
			}

			for (var i = 0; i < 5; i++)
			{
				var spot = MonitorFree(na, east, i);
				moves.Add(new($"{side}{i + 1}", new JObject { ["refX"] = Exact(spot.X), ["refY"] = Exact(spot.Y) }));
			}
		}

		return Want("P3 Oversampled Wave Cannon", "Oversampled_Wave_Cannon", "Oversampled%20Wave%20Cannon.cs", $"North to south: {Names(MonitorOrder(na))}",
			new JObject { ["PriorityData"] = Priority(MonitorOrder(na)) }) with
		{ Moves = [.. moves] };

		// As the file has it: the number itself, not the closest float written out.
		static double Exact(float value) => Math.Round(value, 2);
	}

	#endregion

	private static ScriptValuesWant BlueScreen(bool na)
	{
		var order = ScreenOrder(na);
		return Want("P4 Blue Screen", "BSOD_Adjuster", "BSOD%20Adjuster.cs", $"North to south: west {Names(order[..4])}, east {Names(order[7], order[6], order[5], order[4])}",
			new JObject { ["PriorityData"] = Priority(order) });
	}

	// NAUR's Sigma is the script's own default: two columns, the first single north to south goes northwest / southeast.
	private static ScriptValuesWant Sigma(bool na)
	{
		// The script's numbers: front 0, bottom 1, left 2, right 3, front left 4, front right 5, bottom left 6, bottom right 7.
		// Left and Right are for columns, Up and Down for rows.
		var spots = new JObject
		{
			["DoubleMarkerFirstLeft"] = 0,
			["DoubleMarkerFirstRight"] = 1,
			["DoubleMarkerSecondLeft"] = 2,
			["DoubleMarkerSecondRight"] = 3,
			["DoubleMarkerFirstUp"] = 2,
			["DoubleMarkerFirstDown"] = 3,
			["DoubleMarkerSecondUp"] = 0,
			["DoubleMarkerSecondDown"] = 1,
			["SingleMarkerFirstUnmarked"] = na ? 4 : 5,
			["SingleMarkerFirstMarked"] = na ? 7 : 6,
			["SingleMarkerSecondUnmarked"] = na ? 5 : 4,
			["SingleMarkerSecondMarked"] = na ? 6 : 7,
		};
		return Want("P5 Dynamis Sigma", "Dynamis_Sigma", "Dynamis%20Sigma.cs", na ? "Columns, single markers northwest first" : "Rows, single markers northeast first",
			new JObject
			{
				["MarkerOrder"] = new JArray(0, 1, 2, 3),
				["AlignmentDirection"] = na ? 0 : 1,
				["DirectionsSpots"] = spots,
				["FarTowers"] = new JArray("1", "2", "D", "C", "4", "B", "3", "A"),
				["CloseTowers"] = new JArray("2", "D", "4", "C", "B", "A", "3", "1"),
			});
	}

	private static readonly string[] Around = ["north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest"];

	// The script's numbers: 0 for no spot, 1 for north, then clockwise. Its "Cosmo Dive" spot is the one for Cosmo Meteor.
	private static ScriptValuesWant Alpha(bool na, PartyPosition p)
	{
		var cannon = Array.IndexOf(ProteanOrder(na), p);
		var meteor = Array.IndexOf(MeteorOrder(na), p);
		return Want("P6 Wave Cannon", "P6_MultiScript", "P6%20MultiScript.cs",
			cannon == meteor ? $"Spread {Around[cannon]}" : $"Spread {Around[cannon]}, for Cosmo Meteor {Around[meteor]}", new JObject
			{
				["spreadMarker"] = cannon + 1,
				["cosmoSpreadMarker"] = meteor + 1,
			});
	}

	private static ScriptValuesWant CosmoMeteor(bool na) =>
		Want("P6 Cosmo Meteor", "Cosmo_Meteor_Adjuster", "Cosmo%20Meteor%20Adjuster.cs", $"North clockwise: {Names(MeteorOrder(na))}",
			new JObject { ["PriorityData"] = Priority(MeteorOrder(na)) });

	#endregion
}
