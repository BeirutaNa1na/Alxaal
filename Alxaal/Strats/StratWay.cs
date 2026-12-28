// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

/// <summary>The way from you to a mark, around what lies on the floor.</summary>
internal static class StratWalk
{
	// This close to a thing on the floor touches it.
	private const float Touch = 2.6f;

	/// <summary>The way to a mark: straight, around the hole in the middle on the shorter side, or around what lies on the floor.</summary>
	public static List<Vector2> Way(Vector2 me, StratCue cue)
	{
		if (cue.People is { Count: > 0 } people)
		{
			return Between(me, cue.At, people, cue.Pools ?? []);
		}

		const float Clear = 1.5f;
		var way = new List<Vector2> { me };
		var line = cue.At - me;
		var along = Math.Clamp(Vector2.Dot(StratMap.Center - me, line) / line.LengthSquared(), 0f, 1f);
		if (cue.Around > 0f && Vector2.Distance(me + (line * along), StratMap.Center) < cue.Around + (Clear * 0.5f))
		{
			var from = StratMap.Bearing(StratMap.Center, me);
			var turn = MathF.IEEERemainder(StratMap.Bearing(StratMap.Center, cue.At) - from, 360f);
			var steps = (int)MathF.Ceiling(MathF.Abs(turn) / 10f);
			for (var i = 1; i < steps; i++)
			{
				way.Add(StratMap.At(from + (turn * i / steps), cue.Around + Clear));
			}
		}

		way.Add(cue.At);
		var avoid = cue.Pools is { } pools ? new List<(Vector2 At, float Radius)>(pools) : [];
		foreach (var thing in cue.Avoid ?? [])
		{
			avoid.Add((thing, Touch));
		}

		if (avoid.Count > 0)
		{
			GoAround(way, avoid);
		}

		return way;
	}

	/// <summary>
	/// The way between people: the cheapest one over a grid, where being near someone costs more the closer it is. That way it also
	/// works out of the middle of a group, and through a gap only when going around would be much longer.
	/// </summary>
	private static List<Vector2> Between(Vector2 me, Vector2 to, List<Vector2> people, List<(Vector2 At, float Radius)> pools)
	{
		const float Cell = 0.7f;
		const int Half = 28;
		const int Size = (Half * 2) + 1;
		const float Near = 2.6f;

		float Cost(Vector2 at)
		{
			var cost = 1f;
			foreach (var one in people)
			{
				var away = Vector2.Distance(at, one);
				cost += away >= Near ? 0f : away >= 2f ? 3f * (Near - away) : 6f + (40f * (2f - away));
			}

			foreach (var (thing, radius) in pools)
			{
				if (Vector2.Distance(at, thing) < radius && Vector2.Distance(to, thing) >= radius)
				{
					cost += 30f;
				}
			}

			return cost;
		}

		// Nobody close to the straight line: no need to look further.
		var line = to - me;
		var free = true;
		for (var i = 0; free && i <= 40; i++)
		{
			free = Cost(me + (line * (i / 40f))) <= 1f;
		}

		if (free || line.Length() < Cell * 1.5f)
		{
			return [me, to];
		}

		static Vector2 At(int cell) => StratMap.Center + new Vector2((cell % Size) - Half, (cell / Size) - Half) * Cell;
		static int Of(Vector2 at)
		{
			var x = Math.Clamp((int)MathF.Round((at.X - StratMap.Center.X) / Cell) + Half, 0, Size - 1);
			var y = Math.Clamp((int)MathF.Round((at.Y - StratMap.Center.Y) / Cell) + Half, 0, Size - 1);
			return (y * Size) + x;
		}

		var (start, end) = (Of(me), Of(to));
		var best = new float[Size * Size];
		var from = new int[Size * Size];
		Array.Fill(best, float.MaxValue);
		var open = new PriorityQueue<int, float>();
		best[start] = 0f;
		from[start] = start;
		open.Enqueue(start, 0f);
		while (open.TryDequeue(out var cell, out _) && cell != end)
		{
			var (cx, cy) = (cell % Size, cell / Size);
			for (var dx = -1; dx <= 1; dx++)
			{
				for (var dy = -1; dy <= 1; dy++)
				{
					var (x, y) = (cx + dx, cy + dy);
					var next = (y * Size) + x;
					if ((dx == 0 && dy == 0) || x < 0 || y < 0 || x >= Size || y >= Size || Vector2.Distance(At(next), StratMap.Center) > 19.2f)
					{
						continue;
					}

					var spent = best[cell] + (Cost(At(next)) * (dx != 0 && dy != 0 ? 1.414f : 1f));
					if (spent < best[next])
					{
						best[next] = spent;
						from[next] = cell;
						open.Enqueue(next, spent + (Vector2.Distance(At(next), to) / Cell));
					}
				}
			}
		}

		var way = new List<Vector2> { to };
		if (best[end] < float.MaxValue)
		{
			for (var cell = from[end]; cell != start; cell = from[cell])
			{
				way.Add(At(cell));
			}
		}

		// The first corner lies a little ahead, not in the next cell: otherwise the walk wobbles.
		way.Reverse();
		while (way.Count > 1 && Vector2.Distance(way[0], me) < Cell * 1.6f)
		{
			way.RemoveAt(0);
		}

		way.Insert(0, me);
		return way;
	}

	// A corner next to each thing in the way. One you stand on or go to doesn't count.
	private static void GoAround(List<Vector2> way, List<(Vector2 At, float Radius)> avoid)
	{
		const float Beside = 0.4f;
		for (var i = 0; i < way.Count - 1 && way.Count < 12; i++)
		{
			var (from, to) = (way[i], way[i + 1]);
			var line = to - from;
			if (line.LengthSquared() < 0.01f)
			{
				continue;
			}

			var ahead = Vector2.Normalize(line);
			var (first, nearest) = (((Vector2 At, float Radius)?)null, float.MaxValue);
			foreach (var (thing, radius) in avoid)
			{
				var along = Vector2.Dot(thing - from, ahead);
				if (along > 0f && along < line.Length() && along < nearest && Vector2.Distance(from + (ahead * along), thing) < radius
					&& Vector2.Distance(from, thing) >= radius && Vector2.Distance(to, thing) >= radius)
				{
					(first, nearest) = ((thing, radius), along);
				}
			}

			if (first is { } block)
			{
				var off = from + (ahead * nearest) - block.At;
				var side = off.Length() > 0.05f ? Vector2.Normalize(off) : new Vector2(-ahead.Y, ahead.X);
				way.Insert(i + 1, block.At + (side * (block.Radius + Beside)));
			}
		}
	}
}
