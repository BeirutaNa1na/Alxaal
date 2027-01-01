// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Engine;

// The rows of a timeline that PracticeClock goes by. Nothing in here needs the game.
internal static class PracticeRows
{
	// A sync row of the timeline.
	internal readonly record struct Sync(string Phase, float Time, string Watch, uint Oid, HashSet<uint> Actions);

	// Casts that parts start with, where the timeline has no row for them or has several. Boss: whose timeline it is.
	private static readonly (uint Boss, string Phase, float Time, uint[] Actions)[] PracticeStarts =
	[
		// FRU P1 Turn of the Heavens: the image's Cyclonic Break.
		(0x459B, "P1", 49.6f, [40329, 40330]),

		// DSR P6, second half: the second Akh Afah.
		(0x3145, "P7", 86.7f, [27969, 27971]),

		// TOP P1 Program Loop and P3 monitors: AsuMech has them cast under other numbers. The intermission begins with what Omega also casts in Limitless Synergy, and P6's second half with the second
		// Cosmo Arrow.
		(0x3D5C, "P1", 11.2f, [31640]),
		(0x3D60, "P2", 132.6f, [31557]),
		(0x3D65, "P3", 129.1f, [31638, 31639]),
		(0x3D6D, "P6", 98.5f, [31650]),

		// UWU P3's gaols on their own: Titan's first jump, which he does twice.
		(0x2217, "P3", 24.7f, [11110]),

		// UWU P5 in AsuMech's "Run to end": the next part leaves out the Ultima Weapon's cast that names it, and begins with Titan's weights (Annihilation) or Ifrit's eruptions (Suppression).
		(0x2217, "P5", 110.9f, [11108]),
		(0x221A, "P5", 168.8f, [11097]),
	];

	// The same for parts that start with something that isn't cast.
	private static readonly (uint Boss, string Phase, float Time, uint[] Actions)[] PracticeAbilities =
	[
		// UCOB P4: Bahamut's Favor on Twintania and Nael.
		(0x1FDF, "P4", 0f, [9960]),
	];

	// Whether the parts of this phase follow each other without a gap in AsuMech's "Run to end", so the clock can run on: UWU's last phase. Elsewhere the next part is often another phase, or later in
	// the same one.
	public static bool GoesOn(uint boss, string phase) => boss == 0x221E && phase == "P5";

	// The row the clock counts as set by at this time: the last cast before it, or the phase's own start. The boss leaving in between is still to come for the normal sync, so that it doesn't take a
	// boss that is there for one that came back. -1: the timeline doesn't have this phase.
	public static int Before(List<Sync> sync, string phase, float time)
	{
		var before = sync.FindLastIndex(r => r.Phase == phase && r.Time < time && r.Actions.Count > 0 && (r.Watch is "CastStart" or FightClock.AbilityWatch));
		return before >= 0 ? before : sync.FindIndex(r => r.Phase == phase);
	}

	// sync: All sync rows, in fight order.
	public static List<PracticeClock.Row> From(List<Sync> sync)
	{
		var rows = new List<PracticeClock.Row>();
		for (var i = 0; i < sync.Count; i++)
		{
			var row = sync[i];
			if (row.Watch is "CastStart" or FightClock.AbilityWatch && row.Actions.Count > 0)
				rows.Add(new PracticeClock.Row(i, row.Phase, row.Time, row.Watch == FightClock.AbilityWatch, row.Oid, row.Actions));
		}

		foreach (var start in PracticeStarts)
			Add(start.Boss, start.Phase, start.Time, start.Actions, false);

		foreach (var start in PracticeAbilities)
			Add(start.Boss, start.Phase, start.Time, start.Actions, true);

		return rows;

		void Add(uint boss, string phase, float time, uint[] actions, bool ability)
		{
			if (!sync.Exists(r => r.Oid == boss))
				return;

			if (rows.FindIndex(r => r.Phase == phase && MathF.Abs(r.Time - time) < 0.1f && Array.Exists(actions, r.Actions.Contains)) is var same and >= 0)
			{
				rows[same] = rows[same] with { Start = true };
				return;
			}

			// It counts as the last cast before it: the boss leaving in between is still to come for the normal sync, so that it doesn't take a boss that is there for one that came back. The first
			// cast of a phase counts as the phase's own start.
			var before = rows.FindLastIndex(r => r.Phase == phase && r.Time < time);
			var index = before >= 0 ? rows[before].Index : Math.Max(sync.FindIndex(r => r.Phase == phase), 0);
			rows.Add(new PracticeClock.Row(index, phase, time, ability, 0, [.. actions], true));
		}
	}
}
