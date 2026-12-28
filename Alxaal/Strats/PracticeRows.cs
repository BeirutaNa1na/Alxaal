// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Engine;

/// <summary>The rows of a timeline that <see cref="PracticeClock"/> goes by. Nothing in here needs the game.</summary>
internal static class PracticeRows
{
	/// <summary>A sync row of the timeline.</summary>
	internal readonly record struct Sync(string Phase, float Time, string Watch, uint Oid, HashSet<uint> Actions);

	// Casts that parts start with, where the timeline has no row for them or has several. Boss: whose timeline it is.
	private static readonly (uint Boss, string Phase, float Time, uint[] Actions)[] PracticeStarts =
	[
		// FRU P1 Turn of the Heavens: the image's Cyclonic Break.
		(0x459B, "P1", 49.6f, [40329, 40330]),

		// DSR P6, second half: the second Akh Afah.
		(0x3145, "P7", 86.7f, [27969, 27971]),

		// TOP P1 Program Loop and P3 monitors: AsuMech has them cast under other numbers. The intermission begins with what Omega also
		// casts in Limitless Synergy, and P6's second half with the second Cosmo Arrow.
		(0x3D5C, "P1", 11.2f, [31640]),
		(0x3D60, "P2", 132.6f, [31557]),
		(0x3D65, "P3", 129.1f, [31638, 31639]),
		(0x3D6D, "P6", 98.5f, [31650]),
	];

	/// <param name="sync">All sync rows, in fight order.</param>
	public static List<PracticeClock.Row> From(List<Sync> sync)
	{
		var rows = new List<PracticeClock.Row>();
		for (var i = 0; i < sync.Count; i++)
		{
			var row = sync[i];
			if (row.Watch is "CastStart" or FightClock.AbilityWatch && row.Actions.Count > 0)
			{
				rows.Add(new PracticeClock.Row(i, row.Phase, row.Time, row.Watch == FightClock.AbilityWatch, row.Oid, row.Actions));
			}
		}

		foreach (var (boss, phase, time, actions) in PracticeStarts)
		{
			if (!sync.Exists(r => r.Oid == boss))
			{
				continue;
			}

			if (rows.FindIndex(r => r.Phase == phase && MathF.Abs(r.Time - time) < 0.1f && Array.Exists(actions, r.Actions.Contains)) is var same and >= 0)
			{
				rows[same] = rows[same] with { Start = true };
				continue;
			}

			// It counts as the last cast before it: the boss leaving in between is still to come for the normal sync, so that it doesn't
			// take a boss that is there for one that came back. The first cast of a phase counts as the phase's own start.
			var before = rows.FindLastIndex(r => r.Phase == phase && r.Time < time);
			var index = before >= 0 ? rows[before].Index : Math.Max(sync.FindIndex(r => r.Phase == phase), 0);
			rows.Add(new PracticeClock.Row(index, phase, time, false, 0, [.. actions], true));
		}

		return rows;
	}
}
