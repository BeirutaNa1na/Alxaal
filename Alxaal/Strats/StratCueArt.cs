// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;

namespace Alxaal.UI;

// Alxaal's own mark for a spot, the same in the fight and in the strats preview, so it can't be taken for one of Splatoon's: a turning reticle, the one of the Gold Saucer's Air Force One, a dashed line
// that runs to it, and the words on a dark plate that starts with Alxaal's name. Gold on the way, green once you are there, blue for a teammate's spot, red while you look the wrong way or move when you mustn't. A knockback is a row
// of the game's own arrows that run from where you stand now to where it would take you, with a ring where you land.
internal static class StratCueArt
{
	private const int Sides = 40;

	private static readonly Vector4 Gold = new(1f, 0.84f, 0.25f, 1f);
	private static readonly Vector4 Core = new(1f, 0.98f, 0.8f, 1f);
	private static readonly Vector4 Dark = new(0.09f, 0.06f, 0.02f, 1f);

	private static readonly Vector4 Green = new(0.3f, 1f, 0.45f, 1f);
	private static readonly Vector4 Blue = new(0.35f, 0.65f, 1f, 1f);
	private static readonly Vector4 Red = new(1f, 0.16f, 0.12f, 1f);

	public static Vector4 Color => Gold;

	private static Vector4 ColorOf(StratCueState state) => state switch
	{
		StratCueState.Good => Green,
		StratCueState.Wrong => Red,
		_ => Gold,
	};

	// Where you must not stand: red areas on the floor. areas: Their outlines, without dents.
	public static void DrawDanger(ImDrawListPtr dl, List<Vector2[]> areas, Func<Vector2, Vector2?> screen) => DrawAreas(dl, areas, screen, Red);

	// What you have to touch: the same in gold.
	public static void DrawTouch(ImDrawListPtr dl, List<Vector2[]> areas, Func<Vector2, Vector2?> screen) => DrawAreas(dl, areas, screen, Gold);

	private static void DrawAreas(ImDrawListPtr dl, List<Vector2[]> areas, Func<Vector2, Vector2?> screen, Vector4 color)
	{
		var scale = ImGuiHelpers.GlobalScale;
		foreach (var area in areas)
		{
			var points = Array.ConvertAll(area, at => screen(at));
			if (Array.TrueForAll(points, static p => p != null))
			{
				foreach (var point in points)
					dl.PathLineTo(point!.Value);

				dl.PathFillConvex(Ui.U32(color, 0.3f));
			}

			for (var i = 0; i < points.Length; i++)
				Stroke(dl, points[i], points[(i + 1) % points.Length], Ui.U32(color, 0.95f), 3f * scale);
		}
	}

	// The ring, the way there and the way to look. A new ring grows while it spins fast, then keeps turning slowly. screen: From yalms on the floor to the screen; null for what is behind the camera.
	// radius: The ring's, in yalms. age: For how many seconds the spot has been up.
	public static void DrawSpot(ImDrawListPtr dl, StratCue cue, StratCueState state, Vector2 me, Func<Vector2, Vector2?> screen, float radius, float age, float alpha = 1f)
	{
		const float Entrance = 0.8f;
		const float EntranceTurn = 360f;
		const float TurnPerSecond = 45f;

		// What is left of the entrance, from 1 to 0, slowing down at the end.
		var left = 1f - Math.Clamp(age / Entrance, 0f, 1f);
		left *= left;
		var grown = radius * (1f - left);
		var spin = (age * TurnPerSecond % 360f) - (EntranceTurn * left);

		var scale = ImGuiHelpers.GlobalScale;
		var main = ColorOf(state);

		if (cue.Other is { } other)
			DrawOther(dl, other.At, other.Text, me, screen, radius, scale, alpha);

		// No way there while you must stand still.
		if (!cue.Still && Vector2.Distance(me, cue.At) > radius)
			DrawWay(dl, StratWalk.Way(me, cue), screen, radius, scale, main, alpha);

		// What isn't the ring itself doesn't get smaller with it.
		var wide = MathF.Max(radius, 1f);
		if (cue.Throw is { } throws)
			DrawThrow(dl, me, throws(me), screen, wide, scale, main, alpha * (1f - left));

		var ring = new Vector2?[Sides];
		for (var i = 0; i < Sides; i++)
			ring[i] = screen(Around(cue.At, 360f * i / Sides, grown));

		if (Array.TrueForAll(ring, static p => p != null))
		{
			foreach (var point in ring)
				dl.PathLineTo(point!.Value);

			dl.PathFillConvex(Ui.U32(main, (state == StratCueState.Go ? 0.15f : 0.3f) * alpha));
		}

		var reticle = StratCueTextures.Blades is { } blades && StratCueTextures.Ring is { } inner ? (Blades: blades, Ring: inner) : ((IDalamudTextureWrap Blades, IDalamudTextureWrap Ring)?)null;
		if (reticle is { } parts)
		{
			// The dark one below makes it stand out on bright floors. The ring turns against the blades.
			foreach (var (color, larger) in ((uint, float)[])[(Ui.U32(Dark, 0.8f * alpha), 1.07f), (Ui.U32(main, alpha), 1f)])
			{
				var size = grown * BladesSize * larger;
				DrawFlat(dl, parts.Blades, cue.At, Around(Vector2.Zero, spin + 90f, size * parts.Blades.Width / parts.Blades.Height), Around(Vector2.Zero, spin + 180f, size), screen, color, 6);
				size = grown * BladesSize * larger * parts.Ring.Height / parts.Blades.Height;
				DrawFlat(dl, parts.Ring, cue.At, Around(Vector2.Zero, 90f - (spin * 2f), size), Around(Vector2.Zero, 180f - (spin * 2f), size), screen, color, 4);
			}
		}

		foreach (var (color, thick) in RingStrokes(scale, main, alpha))
		{
			// Until the game's reticle is loaded, or without it.
			if (reticle == null)
			{
				for (var i = 0; i < Sides; i++)
					Stroke(dl, ring[i], ring[(i + 1) % Sides], color, thick);

				for (var turn = 45f; turn < 360f; turn += 90f)
					Stroke(dl, screen(Around(cue.At, turn + spin, grown)), screen(Around(cue.At, turn + spin, grown * 0.5f)), color, thick);
			}

			// The way to look doesn't turn with the ring.
			if (cue.Look is { } look)
			{
				var tip = Around(cue.At, look, wide * 2.6f);
				Stroke(dl, screen(Around(cue.At, look, radius * 1.2f)), screen(tip), color, thick);
				Stroke(dl, screen(tip), screen(Around(tip, look + 150f, wide * 0.7f)), color, thick);
				Stroke(dl, screen(tip), screen(Around(tip, look - 150f, wide * 0.7f)), color, thick);
			}
		}
	}

	// A teammate's spot: a plain ring without a way there, green too once you stand in it.
	private static void DrawOther(ImDrawListPtr dl, Vector2 at, string text, Vector2 me, Func<Vector2, Vector2?> screen, float radius, float scale, float alpha)
	{
		var main = Vector2.Distance(me, at) <= radius ? Green : Blue;
		var ring = new Vector2?[Sides];
		for (var i = 0; i < Sides; i++)
			ring[i] = screen(Around(at, 360f * i / Sides, radius));

		if (Array.TrueForAll(ring, static p => p != null))
		{
			foreach (var point in ring)
				dl.PathLineTo(point!.Value);

			dl.PathFillConvex(Ui.U32(main, 0.2f * alpha));
		}

		foreach (var (color, thick) in Strokes(scale, main, alpha))
		{
			for (var i = 0; i < Sides; i++)
				Stroke(dl, ring[i], ring[(i + 1) % Sides], color, thick);
		}

		if (Lowest(at, screen, radius) is not { } under)
			return;

		var size = ImGui.CalcTextSize(text);
		var pad = new Vector2(6f, 3f) * scale;
		var from = under + new Vector2(size.X * -0.5f, pad.Y * 3f);
		dl.AddRectFilled(from - pad, from + size + pad, Ui.U32(Dark, 0.8f * alpha), 4f * scale);
		dl.AddText(from, Ui.U32(main, alpha), text);
	}

	// The reticle is a bit larger than the spot, and doesn't fill its picture to the edge.
	private const float BladesSize = 1.4f;

	// Arrows that run from you to where the knockback takes you, as those of the game: they fade in at the start and out at the end. The ring there is where you land.
	private static void DrawThrow(ImDrawListPtr dl, Vector2 from, Vector2 to, Func<Vector2, Vector2?> screen, float radius, float scale, Vector4 main, float alpha)
	{
		const float Speed = 6f;
		const float Landing = 0.5f;
		if (Vector2.Distance(from, to) <= 1f)
			return;

		foreach (var (color, thick) in Strokes(scale, main, alpha))
		{
			for (var i = 0; i < Sides; i++)
				Stroke(dl, screen(Around(to, 360f * i / Sides, radius * Landing)), screen(Around(to, 360f * (i + 1) / Sides, radius * Landing)), color, thick);
		}

		var length = Vector2.Distance(from, to);
		var start = radius * BladesSize;
		if (!(length - start > 1f) || StratCueTextures.Chevron is not { } chevron)
			return;

		var way = (to - from) / length;
		var half = radius * 1.1f;
		var gap = radius * 2f;
		var room = length - start;
		for (var at = (float)(ImGui.GetTime() * Speed % gap); at < room; at += gap)
		{
			var seen = Math.Clamp(MathF.Min(at, room - at) / gap, 0f, 1f) * alpha;
			foreach (var (color, larger) in ((uint, float)[])[(Ui.U32(Dark, 0.6f * seen), 1.12f), (Ui.U32(main, seen), 1f)])
				DrawFlat(dl, chevron, from + (way * (start + at)), way * half * larger, new Vector2(-way.Y, way.X) * half * larger, screen, color, 2);
		}
	}

	// A picture flat on the floor. In parts, as a single one bends wrongly when seen at an angle. right: From its middle to its right edge. down: From its middle to its lower edge.
	private static void DrawFlat(ImDrawListPtr dl, IDalamudTextureWrap picture, Vector2 middle, Vector2 right, Vector2 down, Func<Vector2, Vector2?> screen, uint color, int parts)
	{
		var points = new Vector2?[(parts + 1) * (parts + 1)];
		Vector2 Uv(int x, int y) => new Vector2(x, y) / parts;
		for (var y = 0; y <= parts; y++)
		{
			for (var x = 0; x <= parts; x++)
			{
				var uv = (Uv(x, y) * 2f) - Vector2.One;
				points[(y * (parts + 1)) + x] = screen(middle + (right * uv.X) + (down * uv.Y));
			}
		}

		for (var y = 0; y < parts; y++)
		{
			for (var x = 0; x < parts; x++)
			{
				var i = (y * (parts + 1)) + x;
				if (points[i] is { } a && points[i + 1] is { } b && points[i + parts + 2] is { } c && points[i + parts + 1] is { } d)
					dl.AddImageQuad(picture.Handle, a, b, c, d, Uv(x, y), Uv(x + 1, y), Uv(x + 1, y + 1), Uv(x, y + 1), color);
			}
		}
	}

	// The words, under the ring; inside the view when the spot is out of it.
	public static void DrawWords(ImDrawListPtr dl, StratCue cue, StratCueState state, Vector2 me, Func<Vector2, Vector2?> screen, float radius, Vector2 min, Vector2 max, float alpha = 1f)
	{
		// The ring's lowest point on the screen, or yours when the ring is behind the camera.
		var under = Lowest(cue.At, screen, radius) ?? Lowest(me, screen, radius);
		if (under is not { } anchor)
			return;

		const string Name = "Alxaal";
		var main = ColorOf(state);
		var pad = new Vector2(6f, 3f) * ImGuiHelpers.GlobalScale;
		var name = ImGui.CalcTextSize(Name);
		var words = ImGui.CalcTextSize(cue.Text);
		var size = new Vector2(name.X + words.X + (pad.X * 4f), MathF.Max(name.Y, words.Y) + (pad.Y * 2f));
		var at = Vector2.Max(min, Vector2.Min(anchor + new Vector2(size.X * -0.5f, pad.Y * 2f), max - size));
		var split = name.X + (pad.X * 2f);
		var round = 4f * ImGuiHelpers.GlobalScale;
		dl.AddRectFilled(at, at + size, Ui.U32(Dark, 0.88f * alpha), round);
		dl.AddRectFilled(at, at + new Vector2(split, size.Y), Ui.U32(main, alpha), round, ImDrawFlags.RoundCornersLeft);
		dl.AddRect(at, at + size, Ui.U32(main, alpha), round, ImDrawFlags.None, 1.5f * ImGuiHelpers.GlobalScale);
		dl.AddText(at + pad, Ui.U32(Dark, alpha), Name);
		dl.AddText(at + new Vector2(split + pad.X, pad.Y), Ui.U32(Vector4.One, alpha), cue.Text);
	}

	// Lines in a red box in the upper middle of the screen.
	public static void DrawWarning(ImDrawListPtr dl, List<string> lines, Vector2 screen, Vector2 size)
	{
		var pad = new Vector2(12f, 6f) * ImGuiHelpers.GlobalScale;
		var words = Vector2.Zero;
		foreach (var line in lines)
		{
			var one = ImGui.CalcTextSize(line);
			words = new(MathF.Max(words.X, one.X), words.Y + one.Y);
		}

		var red = ColorOf(StratCueState.Wrong);
		var at = screen + new Vector2((size.X - words.X) * 0.5f, size.Y * 0.16f);
		var round = 4f * ImGuiHelpers.GlobalScale;
		dl.AddRectFilled(at - pad, at + words + pad, Ui.U32(Dark, 0.88f), round);
		dl.AddRect(at - pad, at + words + pad, Ui.U32(red, 1f), round, ImDrawFlags.None, 2f * ImGuiHelpers.GlobalScale);
		foreach (var line in lines)
		{
			var one = ImGui.CalcTextSize(line);
			dl.AddText(at + new Vector2((words.X - one.X) * 0.5f, 0f), Ui.U32(Vector4.One, 1f), line);
			at.Y += one.Y;
		}
	}

	private static (uint Color, float Thick)[] Strokes(float scale, Vector4 main, float alpha) =>
		[(Ui.U32(Dark, 0.75f * alpha), 6f * scale), (Ui.U32(main, alpha), 3f * scale)];

	// Thicker than the way there, with a light core so that it stands out on bright floors and effects.
	private static (uint Color, float Thick)[] RingStrokes(float scale, Vector4 main, float alpha) =>
		[(Ui.U32(Dark, 0.8f * alpha), 9f * scale), (Ui.U32(main, alpha), 6f * scale), (Ui.U32(Core, alpha), 2.5f * scale)];

	private static Vector2 Around(Vector2 middle, float bearing, float distance) => middle + (StratMap.At(bearing, distance) - StratMap.Center);

	private static Vector2? Lowest(Vector2 at, Func<Vector2, Vector2?> screen, float radius)
	{
		Vector2? lowest = null;
		for (var turn = 0f; turn < 360f; turn += 30f)
		{
			if (screen(Around(at, turn, radius)) is { } point && (lowest is not { } low || point.Y > low.Y))
				lowest = point;
		}

		return lowest is { } y && screen(at) is { } middle ? middle with { Y = y.Y } : lowest;
	}

	private static void Stroke(ImDrawListPtr dl, Vector2? from, Vector2? to, uint color, float thick)
	{
		if (from is { } a && to is { } b)
			dl.AddLine(a, b, color, thick);
	}

	// Dashes that run towards the ring and stop at its edge.
	private static void DrawWay(ImDrawListPtr dl, List<Vector2> way, Func<Vector2, Vector2?> screen, float radius, float scale, Vector4 main, float alpha)
	{
		var length = -radius;
		for (var i = 1; i < way.Count; i++)
			length += Vector2.Distance(way[i - 1], way[i]);

		// Longer dashes on a longer way, so there are never very many.
		var wide = MathF.Max(radius, 1f);
		var dash = MathF.Max(wide * 0.8f, length / 40f);
		var gap = dash * 0.6f;
		var start = ((float)(ImGui.GetTime() % 60d) * wide * 2f % (dash + gap)) - dash - gap;
		foreach (var (color, thick) in Strokes(scale, main, alpha))
		{
			for (var at = start; at < length; at += dash + gap)
			{
				var (from, to) = (MathF.Max(0f, at), MathF.Min(length, at + dash));
				if (to > from)
					Stroke(dl, screen(Along(way, from)), screen(Along(way, to)), color, thick);
			}
		}
	}

	private static Vector2 Along(List<Vector2> way, float distance)
	{
		for (var i = 1; i < way.Count; i++)
		{
			var part = Vector2.Distance(way[i - 1], way[i]);
			if (distance <= part)
				return Vector2.Lerp(way[i - 1], way[i], part > 0f ? distance / part : 0f);

			distance -= part;
		}

		return way[^1];
	}
}
