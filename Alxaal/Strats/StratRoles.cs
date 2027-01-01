// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using Newtonsoft.Json.Linq;
using static Alxaal.Strats.PartyPosition;

namespace Alxaal.Strats;

// What the strats of several fights ask about a position, and Splatoon's way to write positions down.
internal static class StratRoles
{
	public static bool IsTank(PartyPosition p) => p is MT or OT;

	public static bool IsHealer(PartyPosition p) => p is H1 or H2;

	// Tanks and healers, as mechanics that pick supports or DPS see them.
	public static bool IsSupport(PartyPosition p) => p <= H2;

	// Light party 1: MT, H1, M1 and R1.
	public static bool IsFirst(PartyPosition p) => p is MT or H1 or M1 or R1;

	// The same role in the other light party.
	public static PartyPosition Partner(PartyPosition p) => (PartyPosition)((int)p ^ 1);

	// Bard, Machinist and Dancer, by the row of the job in the game's list.
	public static bool IsPhysicalRanged(uint job) => job is 23 or 31 or 38;

	public static string Names(params PartyPosition[] order) => string.Join(" ", order);

	// A Splatoon priority list by role, in this order.
	public static JObject Priority(params PartyPosition[] order)
	{
		var list = new JArray();
		foreach (var p in order)
			list.Add(new JObject { ["Name"] = "", ["Jobs"] = new JArray(), ["Role"] = Role(p) });

		return new JObject { ["PriorityLists"] = new JArray { new JObject { ["List"] = list, ["IsRole"] = true } } };
	}

	// Splatoon's own numbers: 1 is the physical ranged, 2 the caster.
	private static int Role(PartyPosition p) => p switch
	{
		MT => 1000,
		OT => 1001,
		H1 => 2000,
		H2 => 2001,
		M1 => 3000,
		M2 => 3001,
		R1 => 3002,
		_ => 3003,
	};
}
