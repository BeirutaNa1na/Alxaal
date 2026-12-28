// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using Newtonsoft.Json.Linq;
using static Alxaal.Strats.PartyPosition;

namespace Alxaal.Strats;

/// <summary>What the strats of several fights ask about a position, and Splatoon's way to write positions down.</summary>
internal static class StratRoles
{
	public static bool IsTank(PartyPosition p) => p is MT or OT;

	public static bool IsHealer(PartyPosition p) => p is H1 or H2;

	/// <summary>Tanks and healers, as mechanics that pick supports or DPS see them.</summary>
	public static bool IsSupport(PartyPosition p) => p <= H2;

	/// <summary>Light party 1: MT, H1, M1 and R1.</summary>
	public static bool IsFirst(PartyPosition p) => p is MT or H1 or M1 or R1;

	/// <summary>The same role in the other light party.</summary>
	public static PartyPosition Partner(PartyPosition p) => (PartyPosition)((int)p ^ 1);

	public static string Names(params PartyPosition[] order) => string.Join(" ", order);

	/// <summary>A Splatoon priority list by role, in this order.</summary>
	public static JObject Priority(params PartyPosition[] order)
	{
		var list = new JArray();
		foreach (var p in order)
		{
			list.Add(new JObject { ["Name"] = "", ["Jobs"] = new JArray(), ["Role"] = Role(p) });
		}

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
