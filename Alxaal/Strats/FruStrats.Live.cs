// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's own marks in the fight, for the steps of the scenes with the same mechanic and key. The times are the timeline's phase
// clock, the spots the scenes' own, as measured in 8 EU and 8 NA kills; what the game picks is read from its real casts, tethers,
// debuffs and arena.
internal static partial class FruStrats
{
	private const uint ShivaP2 = 0x459F;
	private const uint GaiaP3 = 0x45A7;
	private const uint ApocalypseLight = 0x1EB0FF;

	private const uint FireTether = 249;
	private const uint LightningTether = 287;

	// The chains of Light Rampant, and the return that waits for the end of Ultimate Relativity.
	private static readonly uint[] LightChains = [4157, 4158];
	private const uint ReturnPlaced = 2452;
	private const uint DarkWater = 2461;

	// How the blue mirror and the towers of Paradise Regained come up.
	private const uint Appears = 0x00020001;

	#region Reading the fight

	/// <summary>Which of two casts it is this time: the first one. Null: neither has begun.</summary>
	private static bool? Which(StratWorld w, float since, uint yes, uint no) => w.Began(yes, since) ? true : w.Began(no, since) ? false : null;

	/// <summary>Your place on the arena at that time, kept from then on.</summary>
	private static Vector2? PlaceAt(StratWorld w, string name, float time) => w.Keep(name, w => w.Clock >= time ? w.You.At : (Vector2?)null);

	private static int Passed(StratWorld w, params ReadOnlySpan<float> times)
	{
		var passed = 0;
		foreach (var time in times)
		{
			passed += w.Clock >= time ? 1 : 0;
		}

		return passed;
	}

	#endregion

	/// <summary>The steps Alxaal marks in the fight, in the order they're asked: the first one with a spot is shown.</summary>
	public static List<StratLive> Live(FruStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		List<StratLive> all = [.. LiveP1(na), .. LiveP2(na), .. LiveP3(na, !na && picks.Apocalypse == FruApocalypse.ByGroup), .. LiveP4(na, picks.Dragon == FruDragon.Fast), .. LiveP5()];

		// Drawn next to Splatoon's spots too.
		return StratLive.InOrder(all);
	}
}
