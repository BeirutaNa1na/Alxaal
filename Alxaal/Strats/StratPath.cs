// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Numerics;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// A hit that comes at this time on the phase's clock, and whether it reaches a place.
internal readonly record struct StratDanger(float Clock, Func<Vector2, bool> Reaches);

// Where to be at every moment between hits that follow each other closely: the least walking that none of them touches. Known: how many of them it was made with.
internal sealed record StratPath(int Known, float Start, List<Vector2> Way)
{
	// Yalms between two places and seconds between two moments: a run gets you from one to the next in that time.
	private const float Grid = 1f;
	private const float Beat = 0.375f;
	// Shorter waits after a hit are for when there is no way otherwise.
	private static readonly float[] Shorter = [0f, 0.3f, 0.6f];
	// Your walk shows this long before it has to begin.
	private const float Ahead = 0.35f;
	private const int Side = 20;
	private const int Reach = 2;
	private const int Row = (2 * Side) + 1;
	private const int Beats = 50;
	private const float Widest = 17.5f;

	// Worked out once: the places on the floor, which end well inside the grid, and the steps from one to another.
	private static readonly (int Cell, Vector2 At, float Far)[] Places = FloorPlaces();
	private static readonly (int Offset, float Cost)[] Steps = AllSteps();

	private float Linger { get; init; }

	private float End => Start + ((Way.Count - 1) * Beat);

	private int Index(float clock) => Math.Clamp((int)MathF.Floor((clock - Start) / Beat), 0, Way.Count - 1);

	private Vector2 At(float clock) => Way[Index(clock)];

	// The end of the walk that is on at that time, or the place to stay at.
	private Vector2 Goal(float clock)
	{
		var i = Index(clock);
		while (i + 1 < Way.Count && Way[i + 1] != Way[i])
			i++;

		return Way[i];
	}

	private static bool Due(StratDanger fire, float now, float linger) => now - fire.Clock > -Beat - 0.1f && now - fire.Clock < linger;

	// Where to go now. The way is kept under this name, and made anew when another hit gets in it. Known: how many hits there have been so far. Floor: how far out there is any. Linger: how long after
	// its time a hit still counts, with room for setting off early.
	public static Vector2 Goal(StratWorld w, string name, int known, List<StratDanger> fires, float floor, float linger)
	{
		var path = w.Recall<StratPath>(name);
		if (path != null && path.Known != known && path.Holds(w.Clock, fires))
		{
			path = path with { Known = known };
			w.Remember(name, path);
		}

		if (path == null || path.Known != known || w.Clock > path.End || Vector2.Distance(path.At(w.Clock), w.You.At) > 4f)
		{
			path = Find(w.You.At, w.Clock, known, fires, floor, linger);
			w.Remember(name, path);
		}

		return path.Goal(w.Clock + Ahead);
	}

	// Whether what is left of the way is still free of all of these.
	private bool Holds(float clock, List<StratDanger> fires)
	{
		for (var i = Index(clock) + 1; i < Way.Count; i++)
		{
			if (fires.Exists(f => Due(f, Start + (i * Beat), Linger) && f.Reaches(Way[i])))
				return false;
		}

		return Way.Count > Beats;
	}

	// The way with the most room, or the one that lasts longest when none gets through.
	private static StratPath Find(Vector2 you, float clock, int known, List<StratDanger> fires, float floor, float linger)
	{
		StratPath? best = null;
		foreach (var less in Shorter)
		{
			var plan = Search(you, clock, known, fires, floor, MathF.Max(linger - less, 0.35f));
			if (best == null || plan.Way.Count > best.Way.Count)
				best = plan;

			if (best.Way.Count > Beats)
				break;
		}

		return best!;
	}

	private static Vector2 Place(int cell) => Center + new Vector2(((cell % Row) - Side) * Grid, ((cell / Row) - Side) * Grid);

	private static (int, Vector2, float)[] FloorPlaces()
	{
		List<(int, Vector2, float)> places = [];
		for (var cell = 0; cell < Row * Row; cell++)
		{
			var far = Vector2.Distance(Place(cell), Center);
			if (far <= Widest)
				places.Add((cell, Place(cell), far));
		}

		return [.. places];
	}

	private static (int, float)[] AllSteps()
	{
		List<(int, float)> steps = [];
		for (var x = -Reach; x <= Reach; x++)
		{
			for (var y = -Reach; y <= Reach; y++)
			{
				if ((x * x) + (y * y) <= 5)
				{
					// Setting off costs a little too.
					steps.Add(((y * Row) + x, x == 0 && y == 0 ? 0f : (MathF.Sqrt((x * x) + (y * y)) / 1.5f) + 0.1f));
				}
			}
		}

		return [.. steps];
	}

	private static StratPath Search(Vector2 you, float clock, int known, List<StratDanger> fires, float floor, float linger)
	{
		// The first moments pass before you're on your way.
		var start = clock + 0.2f;
		var cost = new float[Row * Row];
		Array.Fill(cost, float.MaxValue);
		var (first, closest) = (0, float.MaxValue);
		foreach (var (cell, at, far) in Places)
		{
			if (far <= floor && Vector2.DistanceSquared(at, you) is var off && off < closest)
				(first, closest) = (cell, off);
		}

		cost[first] = 0f;
		List<int[]> from = [];
		for (var beat = 1; beat <= Beats; beat++)
		{
			var now = start + (beat * Beat);
			var near = fires.FindAll(f => Due(f, now, linger));
			var next = new float[cost.Length];
			var back = new int[cost.Length];
			Array.Fill(next, float.MaxValue);
			var any = false;
			foreach (var (cell, at, far) in Places)
			{
				var burns = far > floor;
				foreach (var fire in near)
					burns = burns || fire.Reaches(at);

				if (burns)
					continue;

				// Every moment far from the boss costs a little.
				var (least, source) = (float.MaxValue, 0);
				foreach (var (offset, walk) in Steps)
				{
					if (cost[cell + offset] + walk < least)
						(least, source) = (cost[cell + offset] + walk, cell + offset);
				}

				if (least < float.MaxValue)
					(next[cell], back[cell], any) = (least + (far * 0.004f), source, true);
			}

			if (!any)
				break;

			cost = next;
			from.Add(back);
		}

		var last = 0;
		for (var cell = 1; cell < cost.Length; cell++)
			last = cost[cell] < cost[last] ? cell : last;

		List<Vector2> way = [Place(last)];
		for (var beat = from.Count - 1; beat >= 0; beat--)
		{
			last = from[beat][last];
			way.Insert(0, Place(last));
		}

		return new(known, start, way) { Linger = linger };
	}
}
