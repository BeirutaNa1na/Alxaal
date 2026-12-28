// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

/// <summary>What a shape in the strats preview stands for, which picks its colour.</summary>
internal enum StratTone : byte
{
	Danger,
	Stack,
	Spread,
	Cone,
	Tower,
	Fire,
	Ice,
	Lightning,
	Tether,
	Boss,
	Object,

	/// <summary>A safe area, or something to look at.</summary>
	Safe,

	/// <summary>The white and black halves of the arena in Dancing Mad.</summary>
	White,
	Black,

	/// <summary>What the game shows while it's a lie, or what comes next: drawn faint.</summary>
	Shown,
}

internal enum StratShapeKind : byte
{
	Circle,
	Donut,
	Cone,

	/// <summary>From At to To, Radius to each side (0: a thin line).</summary>
	Line,

	/// <summary>A thin line from At to To with a head: a knockback, a turn, a way to walk.</summary>
	Arrow,

	/// <summary>A small disc with a letter: a boss, an add.</summary>
	Marker,

	/// <summary>A gaze: Safe to look at, Danger to look away from.</summary>
	Eye,
}

/// <summary>Within a step: until everyone has moved, or from then on.</summary>
internal enum StratWhen : byte
{
	Always,
	Before,
	After,
}

/// <summary>One thing drawn on the preview's map, in world coordinates (x, z).</summary>
internal readonly record struct StratShape(StratShapeKind Kind, StratTone Tone, Vector2 At, float Radius = 0f)
{
	/// <summary>A donut's safe middle.</summary>
	public float Inner { get; init; }

	/// <summary>A cone's direction, clockwise from north, and its whole width, in degrees.</summary>
	public float Bearing { get; init; }

	public float Width { get; init; }

	public Vector2 To { get; init; }

	public string Label { get; init; } = string.Empty;

	/// <summary>The player it's on (a circle, an eye) or goes to (a line): it moves along.</summary>
	public PartyPosition? On { get; init; }

	public StratWhen When { get; init; }
}

/// <summary>A debuff as the game shows it. Seconds: 0 for one without a countdown worth showing.</summary>
internal readonly record struct StratStatus(uint Id, int Seconds = 0);

internal enum StratMarkKind : byte
{
	/// <summary>A circle; without a radius only its line and words.</summary>
	Circle,
	Donut,
	Cone,

	/// <summary>From At to To, Radius to each side.</summary>
	Line,

	/// <summary>A line of Splatoon's attention window, at the top of the screen.</summary>
	Banner,

	/// <summary>What it writes in the chat.</summary>
	Chat,
}

/// <summary>One thing Splatoon draws or writes, in its own color (0xRRGGBB, or one of the changing ones) and words.</summary>
internal sealed record StratMark(StratMarkKind Kind, uint Color)
{
	/// <summary>Splatoon's attention color, which goes through the rainbow.</summary>
	public const uint Attention = 0x1000000;

	/// <summary>Magenta to cyan and back: the bait color of the Futures Rewritten scripts.</summary>
	public const uint Bait = 0x2000000;

	/// <summary>Green to red and back.</summary>
	public const uint GreenRed = 0x3000000;

	/// <summary>Red, on and off twice a second.</summary>
	public const uint Blink = 0x4000000;

	/// <summary>How strong Splatoon's own fill is.</summary>
	public const float Filled = 0.35f;

	public Vector2 At { get; init; }

	/// <summary>The player it's on: it moves along.</summary>
	public PartyPosition? On { get; init; }

	public float Radius { get; init; }

	public StratWhen When { get; init; }

	/// <summary>A donut's hole.</summary>
	public float Inner { get; init; }

	/// <summary>A cone's direction, clockwise from north, and its whole width, in degrees.</summary>
	public float Bearing { get; init; }

	public float Width { get; init; }

	/// <summary>A line's end, or the player it ends at.</summary>
	public Vector2 To { get; init; }

	public PartyPosition? Toward { get; init; }

	/// <summary>A line whose ends are offsets from the player it's on.</summary>
	public bool Beside { get; init; }

	/// <summary>0: only the outline.</summary>
	public float Fill { get; init; }

	/// <summary>How thick Splatoon draws its edge.</summary>
	public float Thick { get; init; } = 2f;

	/// <summary>Where to go after this step, shown next to the spot for now.</summary>
	public bool Next { get; init; }

	/// <summary>With a line to you. Past: how far it goes on behind you, as a knockback does.</summary>
	public bool Tether { get; init; }

	public float Past { get; init; }

	/// <summary>An arrow at the mark, or at the other end of its line.</summary>
	public bool HeadAt { get; init; }

	public bool HeadTo { get; init; }

	/// <summary>On and off twice a second.</summary>
	public bool Flash { get; init; }

	/// <summary>The exact words, their color, what's behind them and how big they are.</summary>
	public string Text { get; init; } = string.Empty;

	public uint Ink { get; init; } = 0xFFFFFF;

	/// <summary>A banner in several colors.</summary>
	public (string Text, uint Ink)[] Parts { get; init; } = [];

	public uint Paper { get; init; }

	public float Size { get; init; } = 1f;

	/// <summary>How strong the paper is.</summary>
	public float Dim { get; init; } = 0.44f;
}

/// <summary>How much of the way Splatoon shows a player in a step.</summary>
internal enum StratCover : byte
{
	Nothing,

	/// <summary>AoEs or tethers, and nothing about where to go.</summary>
	Areas,

	/// <summary>Words, a side or several spots to pick from.</summary>
	Hints,

	/// <summary>A mark on your own spot.</summary>
	Spot,
}

/// <summary>How the player does at one of Alxaal's marks, which picks its colour.</summary>
internal enum StratCueState : byte
{
	/// <summary>Not there yet.</summary>
	Go,

	/// <summary>There, and doing what it says.</summary>
	Good,

	/// <summary>Looking the wrong way, moving instead of standing still or the other way round.</summary>
	Wrong,
}

/// <summary>Alxaal's own mark: a spot and a few words. Look: the way to face there, clockwise from north in degrees.</summary>
internal readonly record struct StratCue(Vector2 At, string Text)
{
	public float? Look { get; init; }

	/// <summary>Whether facing a little off is already wrong, as with the arrow dives.</summary>
	public bool Exact { get; init; }

	/// <summary>A round hole in the middle of the arena to walk around, this far out.</summary>
	public float Around { get; init; }

	/// <summary>Things on the floor to walk around, as the arrows of Tele-trouncing: whoever touches one is sent along.</summary>
	public List<Vector2>? Avoid { get; init; }

	/// <summary>Larger things to walk around, with how far from their middle.</summary>
	public List<(Vector2 At, float Radius)>? Pools { get; init; }

	/// <summary>Players nobody may touch on the way.</summary>
	public List<Vector2>? People { get; init; }

	/// <summary>Shown next to Splatoon's spot too: it is a better place than the one Splatoon marks.</summary>
	public bool Always { get; init; }

	/// <summary>Seconds after it shows up until it is time to go, for a place that isn't safe yet. Null: go as soon as you have seen it.</summary>
	public float? Lead { get; init; }

	/// <summary>Keep moving there: this far to either side of the spot, until the mark says otherwise.</summary>
	public Vector2? Pace { get; init; }

	/// <summary>One of two spots that are announced together: you go on to the second one without stopping to think.</summary>
	public bool Flows { get; init; }

	/// <summary>On ice: one step takes you all the way, so there is no small correction after it.</summary>
	public bool Slides { get; init; }

	/// <summary>Stand still wherever you are.</summary>
	public bool Still { get; init; }

	/// <summary>Where the knockback at this spot takes you.</summary>
	public Vector2? Throw { get; init; }

	/// <summary>Up to this many degrees off still counts as facing the right way.</summary>
	public float LookWithin => Exact ? 8f : 30f;

	/// <summary>How the player does at this mark.</summary>
	/// <param name="reach">How close to the spot is there.</param>
	/// <param name="facing">Clockwise from north in degrees. Null: not known, taken as right.</param>
	/// <param name="moving">Null: not known, taken as right.</param>
	public StratCueState State(Vector2 me, float reach, float? facing = null, bool? moving = null)
	{
		// These two count wherever you are.
		if (Still)
		{
			return moving == true ? StratCueState.Wrong : StratCueState.Good;
		}

		if (Pace != null && moving == false)
		{
			return StratCueState.Wrong;
		}

		return !IsThere(me, reach) ? StratCueState.Go
			: Look is { } look && facing is { } now && MathF.Abs(StratMap.Apart(look, now)) > LookWithin ? StratCueState.Wrong
			: StratCueState.Good;
	}

	// Pacing: anywhere along the way to both sides.
	private bool IsThere(Vector2 me, float reach)
	{
		var along = Pace is { } pace && pace.LengthSquared() > 0.01f ? pace * Math.Clamp(Vector2.Dot(me - At, pace) / pace.LengthSquared(), -1f, 1f) : Vector2.Zero;
		return Vector2.Distance(me, At + along) <= reach;
	}

	/// <summary>What stays when Splatoon marks the spot: the way to face there, if that matters.</summary>
	public StratCue? Facing(Vector2 spot) => Look != null && Vector2.Distance(spot, At) <= 3.5f ? this with { At = spot } : null;

	/// <summary>
	/// What is left of the mark next to Splatoon's, which come first. One spot of the player's own there: only the facing. Several: the
	/// one of them that is meant, on the same place.
	/// </summary>
	/// <param name="yours">Where Splatoon has a circle with a line to the player.</param>
	/// <param name="others">Its other small circles on the floor.</param>
	public StratCue? Beside(List<Vector2> yours, List<Vector2> others)
	{
		const float Same = 1.5f;
		if (yours.Count == 1)
		{
			return Facing(yours[0]);
		}

		var own = yours.Count > 0;
		var (spot, nearest, next) = (At, float.MaxValue, float.MaxValue);
		foreach (var at in own ? yours : others)
		{
			var away = Vector2.Distance(at, At);
			if (away < nearest)
			{
				(spot, nearest, next) = (at, away, nearest);
			}
			else
			{
				next = MathF.Min(next, away);
			}
		}

		return own ? nearest <= StratSpots.Near ? this with { At = spot } : null
			: nearest <= Same && next - nearest >= 1f ? this with { At = spot } : this;
	}
}

/// <summary>What makes a circle of Splatoon's a spot to stand on.</summary>
internal static class StratSpots
{
	/// <summary>Up to this radius a circle with a line to the player is a spot.</summary>
	public const float Small = 5f;

	/// <summary>The same without a line: bigger ones can be puddles.</summary>
	public const float Plain = 2f;

	/// <summary>Spots this close together are the same one.</summary>
	public const float Near = 2.6f;

	/// <summary>Farther from the middle there is no floor: a line there shows a gaze or a clone.</summary>
	private const float Floor = 30f;

	public static bool OnFloor(Vector2 at) => Vector2.Distance(at, StratMap.Center) <= Floor;

	/// <summary>Adds a spot unless there is one this close already.</summary>
	public static void AddApart(this List<Vector2> spots, Vector2 at, float apart)
	{
		if (!spots.Exists(s => Vector2.Distance(s, at) <= apart))
		{
			spots.Add(at);
		}
	}
}

/// <summary>What one layout or script draws in a step. Full: the script's whole name; null for a layout.</summary>
internal sealed record StratOverlay(string Name, string? Full, List<StratMark> Marks);

/// <summary>A moment of a mechanic: where everyone goes, what they have, what is on the floor and what Splatoon draws.</summary>
internal sealed class StratStep(string title)
{
	private readonly List<(string Name, string? Full, Action<PartyPosition, List<StratMark>> Draw)> _sources = [];
	private readonly Dictionary<PartyPosition, List<StratOverlay>> _overlays = [];
	private readonly Dictionary<PartyPosition, string> _guides = [];

	public StratStep(string title, Func<PartyPosition, Vector2> spot) : this(title)
	{
		foreach (var p in StratMap.Everyone)
		{
			Spots[p] = spot(p);
		}
	}

	public string Title { get; } = title;

	public Dictionary<PartyPosition, Vector2> Spots { get; } = [];

	/// <summary>The debuff or job a position has in this example.</summary>
	public Dictionary<PartyPosition, string> Has { get; } = [];

	/// <summary>The debuffs a position has, shown with the game's icons.</summary>
	public Dictionary<PartyPosition, List<StratStatus>> Statuses { get; } = [];

	/// <summary>Where a position looks, clockwise from north in degrees.</summary>
	public Dictionary<PartyPosition, float> Looks { get; } = [];

	/// <summary>What the game shows: AoEs, towers, bosses.</summary>
	public List<StratShape> Shapes { get; } = [];

	public StratStep Draw(params ReadOnlySpan<StratShape> shapes)
	{
		foreach (var shape in shapes)
		{
			Shapes.Add(shape);
		}

		return this;
	}

	/// <summary>What a Splatoon layout draws for each position; add nothing for one it stays silent for.</summary>
	public StratStep Layout(string name, Action<PartyPosition, List<StratMark>> draw)
	{
		_sources.Add((name, null, draw));
		return this;
	}

	/// <summary>The same for a script. Full: with its namespace.</summary>
	public StratStep Script(string full, Action<PartyPosition, List<StratMark>> draw)
	{
		_sources.Add((full[(full.IndexOf('@') + 1)..], full, draw));
		return this;
	}

	/// <summary>The layouts (Full: null) and scripts that draw something here for some position.</summary>
	public List<(string Name, string? Full)> Sources => _sources.ConvertAll(static s => (s.Name, s.Full));

	/// <summary>Everything Splatoon draws for a position, one overlay per layout or script. Worked out the first time it's asked for.</summary>
	public List<StratOverlay> Overlays(PartyPosition me)
	{
		if (!_overlays.TryGetValue(me, out var overlays))
		{
			_overlays[me] = overlays = [];
			foreach (var (name, full, draw) in _sources)
			{
				var marks = overlays.Find(o => o.Name == name)?.Marks;
				if (marks != null)
				{
					draw(me, marks);
					continue;
				}

				marks = [];
				draw(me, marks);
				if (marks.Count > 0)
				{
					overlays.Add(new StratOverlay(name, full, marks));
				}
			}
		}

		return overlays;
	}

	/// <summary>The step's name for Alxaal's marks: the same one in the fight. Null without any.</summary>
	public string? Key { get; private set; }

	private readonly HashSet<PartyPosition> _idle = [];

	/// <summary>A hole in the middle, as <see cref="StratCue.Around"/>.</summary>
	private float _around;

	/// <summary>Alxaal marks everyone's spot in this step, in the fight too, with these words. Null: a position that has nowhere to go.</summary>
	public StratStep Guide(string key, Func<PartyPosition, string?> text, float around = 0f)
	{
		Key = key;
		_around = around;
		foreach (var p in StratMap.Everyone)
		{
			if (text(p) is { } words)
			{
				_guides[p] = words;
			}
		}

		return this;
	}

	public StratStep Guide(string key, string text, float around = 0f) => Guide(key, _ => text, around);

	private Func<PartyPosition, Vector2?>? _throw;

	/// <summary>Where a knockback takes each position from their spot in this step. Null: nowhere.</summary>
	public StratStep Throw(Func<PartyPosition, Vector2?> to)
	{
		_throw = to;
		return this;
	}

	/// <summary>Nowhere to go in this step for these positions (none given: for anyone), so it doesn't count for what is covered.</summary>
	public StratStep Rest(Predicate<PartyPosition>? who = null)
	{
		_idle.UnionWith(who == null ? StratMap.Everyone : Array.FindAll(StratMap.Everyone, who));
		return this;
	}

	public bool Idle(PartyPosition me) => _idle.Contains(me);

	/// <summary>Alxaal's mark for a position, or null.</summary>
	public StratCue? Cue(PartyPosition me) => _guides.TryGetValue(me, out var text)
		? new StratCue(Spots[me], text) { Look = Looks.TryGetValue(me, out var look) ? look : null, Around = _around, Throw = _throw?.Invoke(me) }
		: null;

	private readonly List<(string Name, Predicate<PartyPosition>? Who)> _asides = [];

	/// <summary>
	/// The spot this layout or script (with its namespace) marks here isn't the one for this step: only a side, or where to go
	/// afterwards. So it's no more than a hint, and Alxaal's mark stays next to it.
	/// </summary>
	public StratStep Aside(string source, Predicate<PartyPosition>? who = null)
	{
		_asides.Add((source[(source.IndexOf('@') + 1)..], who));
		return this;
	}

	private readonly List<(string Name, string? Full)> _hidden = [];

	/// <summary>
	/// Alxaal hides the spot this script (with its namespace) marks here, as it's a wrong one. It isn't in the preview, and until it's
	/// applied in Splatoon Alxaal's mark stays next to it.
	/// </summary>
	public StratStep Hidden(string script)
	{
		_hidden.Add((script[(script.IndexOf('@') + 1)..], script));
		return this;
	}

	private bool IsAside(string name, PartyPosition me) => _asides.Exists(a => a.Name == name && a.Who?.Invoke(me) != false);

	/// <summary>Whether something that is on marks such a spot for a position.</summary>
	public bool HasAside(PartyPosition me, Func<string, string?, bool> on) =>
		_hidden.Exists(h => on(h.Name, h.Full)) || (_asides.Count > 0 && Overlays(me).Exists(o => IsAside(o.Name, me) && on(o.Name, o.Full)));

	/// <summary>How much of this step Splatoon shows a position, with the layouts and scripts that are on.</summary>
	public StratCover Cover(PartyPosition me, Func<string, string?, bool> on)
	{
		foreach (var part in (ReadOnlySpan<StratWhen>)[StratWhen.Before, StratWhen.After])
		{
			bool Now(StratWhen when) => when == StratWhen.Always || when == part;
			var (yours, _) = Marked(me, on, Now);
			if (yours.Count == 1 || (yours.Count == 0 && Overlays(me).Exists(o => on(o.Name, o.Full) && OnlySpot(o, me, Now))))
			{
				return StratCover.Spot;
			}
		}

		var best = StratCover.Nothing;
		foreach (var overlay in Overlays(me))
		{
			if (!on(overlay.Name, overlay.Full))
			{
				continue;
			}

			foreach (var mark in overlay.Marks)
			{
				var cover = mark.Kind is StratMarkKind.Banner or StratMarkKind.Chat || mark.Tether || mark.Text.Length > 0 || mark.HeadTo || mark.HeadAt
					|| (IsSpot(mark, StratSpots.Small) && Vector2.Distance(mark.At, Spots[me]) <= StratSpots.Near) ? StratCover.Hints : StratCover.Areas;
				best = cover > best ? cover : best;
			}
		}

		return best;
	}

	/// <summary>Splatoon's spots for a position: circles with a line to the player, and the other small ones.</summary>
	/// <param name="now">Whether marks of this part of the step are up.</param>
	public (List<Vector2> Yours, List<Vector2> Others) Marked(PartyPosition me, Func<string, string?, bool> on, Func<StratWhen, bool> now)
	{
		var (yours, others) = (new List<Vector2>(), new List<Vector2>());
		foreach (var overlay in Overlays(me))
		{
			if (IsAside(overlay.Name, me) || !on(overlay.Name, overlay.Full))
			{
				continue;
			}

			foreach (var mark in overlay.Marks)
			{
				// Past: a knockback's line goes on behind the player, and starts where it comes from.
				if (now(mark.When) && mark.Past == 0f && IsSpot(mark, mark.Tether ? StratSpots.Small : StratSpots.Plain))
				{
					(mark.Tether ? yours : others).AddApart(mark.At, mark.Tether ? StratSpots.Near : 0.1f);
				}
			}
		}

		return (yours, others);
	}

	// A small circle on the floor for now, not one that is on a player.
	private static bool IsSpot(StratMark mark, float radius) => !mark.Next && mark.Kind is StratMarkKind.Circle or StratMarkKind.Donut
		&& mark.On == null && mark.Radius > 0f && mark.Radius <= radius && StratSpots.OnFloor(mark.At);

	// A small circle without a line, where the player goes. Of several it has to be the only one with its words, such as "Healer":
	// else nothing says which is meant.
	private bool OnlySpot(StratOverlay overlay, PartyPosition me, Func<StratWhen, bool> now)
	{
		if (IsAside(overlay.Name, me))
		{
			return false;
		}

		var spots = overlay.Marks.FindAll(m => now(m.When) && !m.Tether && IsSpot(m, StratSpots.Small));
		return spots.Exists(m => Vector2.Distance(m.At, Spots[me]) <= StratSpots.Near
			&& !spots.Exists(o => Vector2.Distance(o.At, m.At) > 0.1f && (m.Text.Length == 0 || o.Text == m.Text)));
	}

	/// <summary>What each position has; null for nothing.</summary>
	public StratStep Hold(Func<PartyPosition, string?> has)
	{
		foreach (var p in StratMap.Everyone)
		{
			if (has(p) is { } text)
			{
				Has[p] = text;
			}
		}

		return this;
	}

	public StratStep Give(PartyPosition p, uint status, int seconds = 0)
	{
		if (!Statuses.TryGetValue(p, out var list))
		{
			Statuses[p] = list = [];
		}

		list.Add(new StratStatus(status, seconds));
		return this;
	}

	/// <summary>A circle on a player, where they stand in this step.</summary>
	public void AddOn(StratTone tone, PartyPosition p, float radius) =>
		Shapes.Add(new StratShape(StratShapeKind.Circle, tone, Spots[p], radius) { On = p });

	/// <summary>A tether to a player, who takes it along.</summary>
	public void Tether(Vector2 from, PartyPosition p, StratTone tone = StratTone.Tether, StratWhen when = StratWhen.Always) =>
		Shapes.Add(new StratShape(StratShapeKind.Line, tone, from) { To = Spots.GetValueOrDefault(p, from), On = p, When = when });

	/// <summary>Who is farthest from a point.</summary>
	public PartyPosition Farthest(Vector2 from)
	{
		var farthest = default(PartyPosition);
		foreach (var p in StratMap.Everyone)
		{
			if (Vector2.Distance(from, Spots[p]) > Vector2.Distance(from, Spots[farthest]))
			{
				farthest = p;
			}
		}

		return farthest;
	}

	/// <summary>A gaze everyone else turns away from, or to.</summary>
	public void Gaze(Vector2 from, bool away, PartyPosition? on = null)
	{
		Shapes.Add(new StratShape(StratShapeKind.Eye, away ? StratTone.Danger : StratTone.Safe, from) { On = on });
		foreach (var p in StratMap.Everyone)
		{
			if (p != on)
			{
				Looks[p] = (StratMap.Bearing(Spots[p], from) + (away ? 180f : 0f)) % 360f;
			}
		}
	}
}

/// <summary>Splatoon's shapes, with its usual look where nothing else is set.</summary>
internal static class StratMarks
{
	public static StratMark Ring(uint color, Vector2 at, float radius, string text = "") =>
		new(StratMarkKind.Circle, color) { At = at, Radius = radius, Text = text };

	public static StratMark Ring(uint color, PartyPosition on, float radius, string text = "") =>
		new(StratMarkKind.Circle, color) { On = on, Radius = radius, Text = text };

	public static StratMark Band(uint color, Vector2 at, float inner, float outer, string text = "") =>
		new(StratMarkKind.Donut, color) { At = at, Inner = inner, Radius = outer, Text = text };

	public static StratMark Band(uint color, PartyPosition on, float inner, float outer, string text = "") =>
		new(StratMarkKind.Donut, color) { On = on, Inner = inner, Radius = outer, Text = text };

	/// <summary>Words over a player and nothing else.</summary>
	public static StratMark Words(PartyPosition on, string text, uint ink = 0xFFFFFF, float size = 1f) =>
		new(StratMarkKind.Circle, ink) { On = on, Text = text, Ink = ink, Size = size };

	public static StratMark Words(Vector2 at, string text, uint ink = 0xFFFFFF, float size = 1f) =>
		new(StratMarkKind.Circle, ink) { At = at, Text = text, Ink = ink, Size = size };

	public static StratMark Wedge(uint color, Vector2 at, float bearing, float width, float length, float fill = StratMark.Filled) =>
		new(StratMarkKind.Cone, color) { At = at, Bearing = bearing, Width = width, Radius = length, Fill = fill };

	public static StratMark Wedge(uint color, PartyPosition on, float bearing, float width, float length, float fill = StratMark.Filled) =>
		new(StratMarkKind.Cone, color) { On = on, Bearing = bearing, Width = width, Radius = length, Fill = fill };

	/// <summary>Half: how far it goes to each side; 0 for a thin line.</summary>
	public static StratMark Strip(uint color, Vector2 from, Vector2 to, float half = 0f, float fill = StratMark.Filled) =>
		new(StratMarkKind.Line, color) { At = from, To = to, Radius = half, Fill = half > 0f ? fill : 0f };

	/// <summary>A thin line next to a player, from one offset to another.</summary>
	public static StratMark Around(uint color, PartyPosition on, Vector2 from, Vector2 to) =>
		new(StratMarkKind.Line, color) { On = on, At = from, To = to, Beside = true };

	public static StratMark Banner(string text) => new(StratMarkKind.Banner, 0xFFFFFF) { Text = text };

	public static StratMark Banner(params (string Text, uint Ink)[] parts) =>
		new(StratMarkKind.Banner, 0xFFFFFF) { Text = string.Concat(Array.ConvertAll(parts, static p => p.Text)), Parts = parts };

	public static StratMark Chat(string text, uint ink = 0xFFFFFF) => new(StratMarkKind.Chat, ink) { Text = text, Ink = ink };

	/// <summary>With a line to you.</summary>
	public static StratMark Led(this StratMark mark) => mark with { Tether = true };

	/// <summary>A script's own spot in Splatoon's attention color, with a line to you.</summary>
	public static StratMark Goal(Vector2 at, float radius, string text = "") =>
		Ring(StratMark.Attention, at, radius, text).Led() with { Fill = StratMark.Filled, Thick = 5f };

	/// <summary>Words over you on a colored paper.</summary>
	public static StratMark Call(PartyPosition me, string text, uint paper, float size = 2f, uint ink = 0xFFFFFF) =>
		Words(me, text, ink, size) with { Paper = paper, Dim = 0.8f };

	/// <summary>Words over you on black.</summary>
	public static StratMark Note(PartyPosition me, string text, uint ink, float size = 2f) => Words(me, text, ink, size) with { Dim = 0.78f };

	/// <summary>One around every player but you.</summary>
	public static void Others(this List<StratMark> marks, PartyPosition me, Func<PartyPosition, StratMark> mark)
	{
		foreach (var p in StratMap.Everyone)
		{
			if (p != me)
			{
				marks.Add(mark(p));
			}
		}
	}
}

/// <summary>Something that differs from pull to pull, with its value here. By position: it's the player's own debuff or place.</summary>
internal sealed record StratCase(string Name, Func<PartyPosition, string> Value);

/// <summary>A mechanic played through once, with one set of debuffs and directions.</summary>
internal sealed record StratScene(string Title, List<StratStep> Steps)
{
	/// <summary>What the player can pick between in the preview.</summary>
	public List<StratCase> Cases { get; } = [];

	public StratScene Case(string name, string value) => Case(name, _ => value);

	public StratScene Case(string name, Func<PartyPosition, string> value)
	{
		Cases.Add(new StratCase(name, value));
		return this;
	}
}

/// <summary>The floor of a phase, around (100, 100). Radius: from the middle to the wall. Waymarks: the game's icons.</summary>
internal sealed record StratArena(bool Square, float Radius, (uint Icon, Vector2 At)[] Waymarks)
{
	private static readonly uint[] Icons = [60474, 60475, 60476, 60936, 60931, 60932, 60933, 63904];

	/// <summary>A round floor of 20 yalms, with the letters north, east, south and west and the numbers from the northwest.</summary>
	public static readonly StratArena Round = Of(false, 20f, 0f, -12f, 12f, 0f, 0f, 12f, -12f, 0f, -6f, -6f, 6f, -6f, 6f, 6f, -6f, 6f);

	/// <summary>The game's map for this floor, where the duty has several. Null: the duty's first.</summary>
	public string? Map { get; init; }

	/// <summary>Spots: x and z from the middle for A, B, C, D, 1, 2, 3, 4.</summary>
	public static StratArena Of(bool square, float radius, params float[] spots)
	{
		var waymarks = new (uint, Vector2)[Icons.Length];
		for (var i = 0; i < waymarks.Length; i++)
		{
			waymarks[i] = (Icons[i], StratMap.Center + new Vector2(spots[i * 2], spots[(i * 2) + 1]));
		}

		return new StratArena(square, radius, waymarks);
	}

	/// <summary>Whether a spot is on the floor, this far from the wall.</summary>
	public bool Holds(Vector2 at, float margin = 0f)
	{
		var off = at - StratMap.Center;
		return (Square ? MathF.Max(MathF.Abs(off.X), MathF.Abs(off.Y)) : off.Length()) <= Radius - margin;
	}
}

/// <summary>A mechanic in the Strats window and its preview. Title: also the Splatoon setting's, where Alxaal sets one up.</summary>
internal sealed record StratMechanic(string Phase, string Title, Func<Random, StratScene> Make)
{
	/// <summary>Splatoon's own layout or script for it, when Alxaal has nothing to set there.</summary>
	public string? Layout { get; init; }

	public string? Script { get; init; }

	/// <summary>The page to get that from.</summary>
	public string? Url { get; init; }

	/// <summary>Another Splatoon setting Alxaal sets for the same mechanic.</summary>
	public string? Also { get; init; }

	public StratArena Arena { get; init; } = StratArena.Round;

	public StratScene Play(int seed) => Make(new Random(seed));

	/// <summary>
	/// How much Splatoon shows a position in each step, and which steps Alxaal marks itself. Debuffs and directions differ from
	/// pull to pull, so the least of several examples counts.
	/// </summary>
	/// <param name="on">Whether a layout or script is on and set as Alxaal wants it.</param>
	/// <param name="runs">Whether it's on at all, so that it can show a wrong spot. As the other one when not given.</param>
	public StratCoverage Cover(PartyPosition me, Func<string, string?, bool> on, Func<string, string?, bool>? runs = null)
	{
		const int Examples = 24;
		var steps = new List<StratCoverStep>();
		var keys = new Dictionary<string, StratCover>();
		var asides = new HashSet<string>();
		for (var seed = 0; seed < Examples; seed++)
		{
			var scene = Play(seed);
			for (var i = 0; i < scene.Steps.Count; i++)
			{
				var step = scene.Steps[i];
				var cover = step.Cover(me, on);
				var marked = step.Cue(me) != null;
				if (marked && step.Key is { } key)
				{
					if (step.HasAside(me, runs ?? on))
					{
						_ = asides.Add(key);
					}

					keys[key] = cover < keys.GetValueOrDefault(key, StratCover.Spot) ? cover : keys.GetValueOrDefault(key, StratCover.Spot);
				}

				var now = new StratCoverStep(step.Title, cover, marked || cover == StratCover.Spot, step.Idle(me));
				if (i >= steps.Count)
				{
					steps.Add(now);
					continue;
				}

				var last = steps[i];
				steps[i] = now.Idle ? last : last.Idle ? now with { Title = last.Title } : last with
				{
					Splatoon = cover < last.Splatoon ? cover : last.Splatoon,
					Marked = last.Marked && now.Marked,
				};
			}
		}

		return new StratCoverage(steps, keys, asides);
	}
}

/// <summary>A step of a mechanic: what Splatoon shows, and whether Splatoon or Alxaal marks the spot. Idle: nowhere to go.</summary>
internal readonly record struct StratCoverStep(string Title, StratCover Splatoon, bool Marked, bool Idle);

/// <summary>
/// What Splatoon and Alxaal show in a mechanic. Keys: Splatoon's part in the steps Alxaal can mark in the fight. Asides: those where
/// Splatoon has a spot too that isn't the one for the step.
/// </summary>
internal sealed record StratCoverage(List<StratCoverStep> Steps, Dictionary<string, StratCover> Keys, HashSet<string> Asides)
{
	/// <summary>The steps with somewhere to go.</summary>
	public int Count => Steps.FindAll(static s => !s.Idle).Count;

	/// <summary>Those where Splatoon marks your spot.</summary>
	public int Exact => Steps.FindAll(static s => !s.Idle && s.Splatoon == StratCover.Spot).Count;

	/// <summary>Those that Alxaal marks because Splatoon doesn't.</summary>
	public int Added => Steps.FindAll(static s => !s.Idle && s.Splatoon != StratCover.Spot && s.Marked).Count;

	/// <summary>The most Splatoon shows in any step.</summary>
	public StratCover Best
	{
		get
		{
			var best = StratCover.Nothing;
			foreach (var step in Steps)
			{
				best = !step.Idle && step.Splatoon > best ? step.Splatoon : best;
			}

			return best;
		}
	}
}

/// <summary>Directions and turns on an arena around (100, 100), north up.</summary>
internal static class StratMap
{
	public static readonly Vector2 Center = new(100f, 100f);

	public static readonly PartyPosition[] Everyone = Enum.GetValues<PartyPosition>();

	/// <summary>Yalms from the middle: x to the east, z to the south.</summary>
	public static Vector2 Off(float x, float z) => Center + new Vector2(x, z);

	/// <summary>The point this far from the middle, clockwise from north in degrees.</summary>
	public static Vector2 At(float bearing, float distance)
	{
		var (sin, cos) = MathF.SinCos(bearing * MathF.PI / 180f);
		return Center + (new Vector2(sin, -cos) * distance);
	}

	public static float Bearing(Vector2 from, Vector2 to)
	{
		var d = to - from;
		return ((MathF.Atan2(d.X, -d.Y) * 180f / MathF.PI) + 360f) % 360f;
	}

	/// <summary>The closest of north, east, south and west.</summary>
	public static float Quarter(float bearing) => ((MathF.Round(bearing / 90f) * 90f) + 360f) % 360f;

	/// <summary>The same with the four in between.</summary>
	public static float Eighth(float bearing) => ((MathF.Round(bearing / 45f) * 45f) + 360f) % 360f;

	/// <summary>How far one bearing is from another one, -180 to 180: clockwise is more.</summary>
	public static float Apart(float to, float from) => MathF.IEEERemainder(to - from, 360f);

	/// <summary>Turned clockwise around the middle.</summary>
	public static Vector2 Turn(Vector2 point, float degrees)
	{
		var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180f);
		var d = point - Center;
		return Center + new Vector2((d.X * cos) - (d.Y * sin), (d.X * sin) + (d.Y * cos));
	}

	/// <summary>Splatoon's offsets from something facing a direction: left when looking at its face, and in front of it.</summary>
	public static Vector2 Facing(Vector2 of, float bearing, float left, float front)
	{
		var f = At(bearing, 1f) - Center;
		return of + (f * front) + (new Vector2(-f.Y, f.X) * left);
	}

	/// <summary>Where a knockback from a point takes a player, inside the arena.</summary>
	public static Vector2 Push(Vector2 from, Vector2 player, float distance, float edge = 19.5f)
	{
		var to = player + (Vector2.Normalize(player - from) * distance);
		var off = to - Center;
		return off.Length() > edge ? Center + (Vector2.Normalize(off) * edge) : to;
	}

	/// <summary>The closest spot in the arena that is safe; the point itself when there is none.</summary>
	public static Vector2 Nearest(Vector2 from, Func<Vector2, bool> safe, float edge = 18f)
	{
		for (var far = 0f; far < 30f; far += 0.5f)
		{
			for (var turn = 0f; turn < 360f; turn += 15f)
			{
				var at = from + (At(turn, far) - Center);
				if (Vector2.Distance(at, Center) < edge && safe(at))
				{
					return at;
				}
			}
		}

		return from;
	}

	/// <summary>The outline of a circle on the floor.</summary>
	public static Vector2[] Disc(Vector2 middle, float radius)
	{
		const int Sides = 48;
		var points = new Vector2[Sides];
		for (var i = 0; i < Sides; i++)
		{
			points[i] = middle + (At(360f * i / Sides, radius) - Center);
		}

		return points;
	}

	/// <summary>The outline of what two circles of the same size share. Null: nothing, or too little to matter.</summary>
	public static Vector2[]? Overlap(Vector2 one, Vector2 other, float radius)
	{
		const float Sliver = 0.3f;
		if (Vector2.Distance(one, other) > (radius * 2f) - Sliver)
		{
			return null;
		}

		Vector2[] points = [.. Array.FindAll(Disc(one, radius), p => Vector2.Distance(p, other) <= radius), .. Array.FindAll(Disc(other, radius), p => Vector2.Distance(p, one) <= radius)];
		var middle = (one + other) / 2f;
		Array.Sort(points, (a, b) => Bearing(middle, a).CompareTo(Bearing(middle, b)));
		return points.Length < 3 ? null : points;
	}

	/// <summary>A position's own spot out of x and z for MT, OT, H1, H2, M1, M2, R1, R2.</summary>
	public static Vector2 Of(PartyPosition p, params ReadOnlySpan<float> spots) => new(spots[(int)p * 2], spots[((int)p * 2) + 1]);

	public static bool Flip(this Random random) => random.Next(2) == 0;

	public static T[] Shuffled<T>(this Random random, params T[] items)
	{
		var copy = (T[])items.Clone();
		random.Shuffle(copy);
		return copy;
	}

	public static StratShape Circle(StratTone tone, Vector2 at, float radius, string label = "") =>
		new(StratShapeKind.Circle, tone, at, radius) { Label = label };

	public static StratShape Donut(StratTone tone, Vector2 at, float inner, float outer) =>
		new(StratShapeKind.Donut, tone, at, outer) { Inner = inner };

	public static StratShape Marker(StratTone tone, Vector2 at, string label) => new(StratShapeKind.Marker, tone, at) { Label = label };

	public static StratShape Line(StratTone tone, Vector2 from, Vector2 to, float half = 0f) =>
		new(StratShapeKind.Line, tone, from, half) { To = to };

	public static StratShape Arrow(StratTone tone, Vector2 from, Vector2 to) => new(StratShapeKind.Arrow, tone, from) { To = to };

	public static StratShape Cone(StratTone tone, Vector2 from, Vector2 toward, float width, float length = 40f) =>
		Fan(tone, from, Bearing(from, toward), width, length);

	public static StratShape Fan(StratTone tone, Vector2 from, float bearing, float width, float length = 40f) =>
		new(StratShapeKind.Cone, tone, from, length) { Bearing = bearing, Width = width };

	/// <summary>Half of the arena, on this side of a line through a point.</summary>
	public static StratShape Half(StratTone tone, Vector2 at, float bearing) => Fan(tone, at, bearing, 180f, 45f);
}
