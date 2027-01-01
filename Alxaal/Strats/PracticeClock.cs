// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Engine;

// Finds the place in a timeline from the casts and abilities seen so far, for a run that starts anywhere in the fight. Nothing in here knows the game.
internal sealed class PracticeClock
{
	// A timeline row an enemy action can match. Ability: as it goes off, else as its cast begins. Start: a run begins with this one, and none with the action's other rows.
	internal readonly record struct Row(int Index, string Phase, float Time, bool Ability, uint Oid, HashSet<uint> Actions, bool Start = false);

	// Something an enemy did. At: seconds on any clock that keeps running.
	internal readonly record struct Seen(bool Ability, uint Oid, uint Action, double At);

	// How far off a row an action may come and still belong to it, and how far the clock may be off before it's moved.
	private const double Fits = 2;
	private const double Close = 3;

	// Runs leave out what lies between two mechanics: how far the clock skips ahead for a single action.
	private const double Skip = 20;

	// The hits of one volley count once.
	private const double Volley = 3;

	private readonly List<Row> _rows = [];
	private readonly List<Seen> _seen = [];
	private readonly Dictionary<(bool Ability, uint Oid, uint Action), double> _last = [];

	// How many actions came when the clock expected them in this phase. It counts for the place the clock is in: small corrections on the way move the phase's start, and the earlier actions wouldn't
	// fit that one anymore.
	private int _expected;
	private string? _in;

	public void Load(IEnumerable<Row> rows)
	{
		_rows.Clear();
		_rows.AddRange(rows);
		Clear();
	}

	// A new run.
	public void Clear()
	{
		_seen.Clear();
		_last.Clear();
		(_expected, _in) = (0, null);
	}

	// Takes in what an enemy did. Returns the row it belongs to when the clock should move there; null when it's right already, or when the action says nothing. Bosses also do things the timeline has
	// no row for, so a place that fits is only left for a better one. phase: The phase the clock is in, or null while the place isn't known. start: When that phase began, on the same clock as the
	// action. last: The row the clock was last set by, or -1.
	public Row? Add(Seen seen, string? phase, double start, int last)
	{
		var key = (seen.Ability, seen.Oid, seen.Action);
		var again = _last.TryGetValue(key, out var before) && seen.At - before < Volley;
		_last[key] = seen.At;
		if (again || !_rows.Exists(r => Matches(r, seen)))
			return null;

		_seen.Add(seen);
		if (_in != phase)
			(_expected, _in) = (0, phase);

		if (phase != null && _rows.Exists(r => r.Phase == phase && Matches(r, seen) && Math.Abs(seen.At - start - r.Time) < Close))
			_expected++;

		Row? best = null;
		var most = 0f;
		var next = true;
		foreach (var row in _rows)
		{
			if (!Matches(row, seen))
				continue;

			// The row the clock is at wins a draw, then the next one: a run that is slowed down doesn't fit any row's times. Else the first of the fight.
			float fit = Fit(row.Phase, seen.At - row.Time);
			if (phase == null ? row.Start : row.Phase == phase && Math.Abs(seen.At - start - row.Time) < Close)
				fit += 0.5f;
			else if (next && row.Phase == phase && row.Index > last)
			{
				fit += 0.25f;
				next = false;
			}

			if (fit > most)
				(best, most) = (row, fit);
		}

		if (best is not { } found || phase == null)
			return best;

		var ahead = found.Phase == phase ? found.Time - (seen.At - start) : double.NaN;
		if (Math.Abs(ahead) < Close)
			return null;

		var fits = Fit(found.Phase, seen.At - found.Time);
		if ((ahead > 0 && ahead < Skip && found.Index > last) || fits > Math.Max(Fit(phase, start), _expected))
		{
			(_expected, _in) = (fits, found.Phase);
			return found;
		}

		return null;
	}

	// The row this action has right about now, if the phase began at start: it shows that a place known beforehand is right.
	public Row? Near(Seen seen, string phase, double start)
	{
		foreach (var row in _rows)
		{
			if (row.Phase == phase && Matches(row, seen) && Math.Abs(seen.At - start - row.Time) < Close)
				return row;
		}

		return null;
	}

	// How many of the actions seen have a row at their time, if the phase began then.
	private int Fit(string phase, double start)
	{
		var count = 0;
		foreach (var seen in _seen)
		{
			if (_rows.Exists(r => r.Phase == phase && Matches(r, seen) && Math.Abs(seen.At - start - r.Time) < Fits))
				count++;
		}

		return count;
	}

	private static bool Matches(Row row, Seen seen) =>
		row.Ability == seen.Ability && (row.Oid == 0 || row.Oid == seen.Oid) && row.Actions.Contains(seen.Action);
}
