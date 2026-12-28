using ECommons.ExcelServices;

namespace Alxaal.Strats;

public enum PartyPosition : byte
{
	MT,
	OT,
	H1,
	H2,
	M1,
	M2,
	R1,
	R2,
}

/// <summary>The positions a job can play, and the one picked for it.</summary>
internal static class PartyPositions
{
	private static readonly PartyPosition[] Tank = [PartyPosition.MT, PartyPosition.OT];
	private static readonly PartyPosition[] Healer = [PartyPosition.H1, PartyPosition.H2];
	private static readonly PartyPosition[] Melee = [PartyPosition.M1, PartyPosition.M2];
	private static readonly PartyPosition[] Ranged = [PartyPosition.R1];
	private static readonly PartyPosition[] Caster = [PartyPosition.R2, PartyPosition.M1, PartyPosition.M2];

	/// <summary>Empty for jobs without one.</summary>
	public static PartyPosition[] Options(Job job) => job switch
	{
		Job.WAR or Job.DRK or Job.PLD or Job.GNB => Tank,
		Job.AST or Job.WHM or Job.SCH or Job.SGE => Healer,
		Job.MNK or Job.DRG or Job.NIN or Job.SAM or Job.RPR or Job.VPR => Melee,
		Job.BRD or Job.MCH or Job.DNC => Ranged,
		Job.BLM or Job.SMN or Job.RDM or Job.PCT => Caster,
		_ => [],
	};

	public static PartyPosition? Default(Job job) => job switch
	{
		Job.PLD or Job.GNB => PartyPosition.OT,
		Job.SCH or Job.SGE => PartyPosition.H2,
		_ => Options(job) is { Length: > 0 } options ? options[0] : null,
	};

	public static PartyPosition? Get(Job job) =>
		Plugin.Config.Positions.TryGetValue(job, out var position) && Array.IndexOf(Options(job), position) >= 0 ? position : Default(job);

	public static void Set(Job job, PartyPosition position)
	{
		Plugin.Config.Positions[job] = position;
		Plugin.Config.Save();
		TeamRoles.Moved(position);
	}

	/// <summary>A caster who plays a melee's position.</summary>
	public static bool IsFakeMelee(Job job, PartyPosition position) => Options(job) == Caster && position != PartyPosition.R2;
}
