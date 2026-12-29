// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

// Whose strat AsuMech's bots play.
public enum BotStrat : byte
{
	// Can't be told from its name.
	Unknown,

	NA,

	EU,

	// One that Alxaal doesn't mark: JP, OCE or an older one.
	Other,
}

// An AsuMech run: the strat of its bots, whether there are strats for each region, and the seat you have.
internal readonly record struct PracticeRun(string Name, BotStrat Strat, bool HasNa, bool HasEu, PartyPosition? Seat);

// Whether an AsuMech run is played like Alxaal marks it. The marks are wrong next to bots with another strat, and in another seat.
internal static class PracticeStrat
{
	// Whose strat it is, from the name and group AsuMech lists it with.
	public static BotStrat Of(uint territory, string name, string? group)
	{
		if (name.Contains("[Old]"))
			return BotStrat.Other;

		// Players go by the signs over their heads there.
		if (name.Contains("automark"))
			return BotStrat.Unknown;

		var tuufless = name.Contains("Tuufless");
		var lpdu = name.Contains("LPDU");
		return territory switch
		{
			UwuStrats.Territory => BotStrat.NA,
			UcobStrats.Territory => tuufless ? BotStrat.EU : BotStrat.NA,
			TopStrats.Territory => tuufless ? BotStrat.Other : lpdu ? BotStrat.EU : BotStrat.NA,
			DsrStrats.Territory => name.Contains("OCE") ? BotStrat.Other : lpdu ? BotStrat.EU : BotStrat.NA,
			_ => group switch
			{
				"NA" => BotStrat.NA,
				"EU" => BotStrat.EU,
				null => BotStrat.Unknown,
				_ => BotStrat.Other,
			},
		};
	}

	// The seat by AsuMech's name for it.
	public static PartyPosition? Seat(string? role) => role switch
	{
		"MainTank" => PartyPosition.MT,
		"OffTank" => PartyPosition.OT,
		"RegenHealer" => PartyPosition.H1,
		"ShieldHealer" => PartyPosition.H2,
		"MeleeDpsA" => PartyPosition.M1,
		"MeleeDpsB" => PartyPosition.M2,
		"PhysRangedDps" => PartyPosition.R1,
		"CasterDps" => PartyPosition.R2,
		_ => null,
	};

	// What doesn't match, a line each.
	public static List<string> Mismatches(PracticeRun run, StratRegion region, PartyPosition position)
	{
		var lines = new List<string>();
		if (run.Strat == BotStrat.Other)
			lines.Add($"Alxaal doesn't mark the bots' strat ({run.Name}): pick an NA or EU one in AsuMech");

		// A strat without a counterpart for your region stands for both.
		else if (region == StratRegion.EU ? run is { Strat: BotStrat.NA, HasEu: true } : run is { Strat: BotStrat.EU, HasNa: true })
			lines.Add($"The bots play {run.Strat}, Alxaal is set to {region}: pick the same strat");

		if (run.Seat is { } seat && seat != position)
			lines.Add($"You are {seat} in AsuMech, {position} in Alxaal: pick the same position");

		return lines;
	}
}
