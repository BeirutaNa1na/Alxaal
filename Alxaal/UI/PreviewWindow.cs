using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using ECommons.DalamudServices;
using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>
/// A mechanic on a small map, like a fight replay: where everyone goes with the picked strats, and the mark for one position. The
/// fight's AoEs are faint underneath. The debuffs and directions are examples, and the player can pick between them.
/// </summary>
internal sealed class PreviewWindow : PluginWindow
{
	// Seconds: when everyone starts to move, when they're there, and when the next step comes.
	private const float MoveAt = 0.9f;
	private const float ThereAt = 1.9f;
	private const float NextAt = 4.8f;

	// Yalms on the map around the floor.
	private const float Margin = 3.5f;

	// Examples looked at for the drop-downs, and how many a frame.
	private const int Samples = 240;
	private const int SamplesAFrame = 8;

	private static readonly Dictionary<uint, (uint Icon, string Name)> StatusLooks = [];

	// The game only gets these names inside the duty.
	private static readonly Dictionary<uint, string> HiddenNames = new()
	{
		[4887] = "White Wound",
		[4888] = "Black Wound",
		[5078] = "Double-trouble Trap",
		[5350] = "Surprising Flare",
		[5351] = "Surprising Holy",
		[5464] = "Beyond Death",
	};

	// The values each of the scene's cases can have for the player.
	private readonly Dictionary<string, List<string>> _values = [];
	private StratMechanic? _mechanic;
	private StratScene _scene = new(string.Empty, []);
	private PartyPosition _me;
	private int _seed;
	private int _sampled;
	private int _step;
	private float _time;
	private float? _cueFrom;
	private bool _playing = true;
	private PartyPosition? _as;

	/// <summary>The fight whose mechanics can be picked.</summary>
	public Fight Fight { get; set; } = Fights.All[0];

	public PreviewWindow() : base("Alxaal preview", "alxaalPreview")
	{
		Size = new Vector2(540f, 860f);
		SizeCondition = ImGuiCond.FirstUseEver;
		SizeConstraints = new Dalamud.Interface.Windowing.WindowSizeConstraints { MinimumSize = new Vector2(340f, 460f), MaximumSize = new Vector2(1400f, 2000f) };
	}

	/// <summary>Whether it's open with this mechanic.</summary>
	public bool Shows(StratMechanic mechanic) => IsOpen && _mechanic?.Title == mechanic.Title;

	/// <summary>Plays a mechanic, or closes the window when it already does.</summary>
	public void Toggle(StratMechanic mechanic)
	{
		IsOpen = !Shows(mechanic);
		if (IsOpen)
		{
			Play(mechanic);
		}
	}

	private void Play(StratMechanic mechanic)
	{
		_mechanic = mechanic;
		_values.Clear();
		_sampled = 0;
		_playing = true;
		Go(0);
		_scene = mechanic.Play(_seed);
	}

	// Yours, unless another one is picked to look at.
	private PartyPosition Me => _as ?? Fight.MySeat ?? PartyPosition.MT;

	private string NameOf(PartyPosition seat) => Fight.Picks.NameOf(seat).ToString();

	public override void OnClose() => _as = null;

	public override void Draw()
	{
		DrawFrame();
		var me = Me;
		Update(me);
		DrawHeader(Fight.Name, $"{Fight.Summary}, as {NameOf(me)}");

		// Scrolls inside the frame, as in the main window.
		using var body = ImRaii.Child("##preview_body", new Vector2(0f, -Ui.Space1));
		if (!body)
		{
			return;
		}

		DrawPositions(me);
		DrawMechanics();
		DrawCases(me);
		Advance();
		var step = _scene.Steps[_step];
		var before = _step > 0 ? _scene.Steps[_step - 1] : step;
		DrawNow(step, me);
		DrawMap(step, before, me);
		DrawControls();
		if (CueFor(step, me) is { } cue)
		{
			ImGui.PushTextWrapPos(0f);
			ImGui.TextColored(StratCueArt.Color, cue.Text);
			ImGui.PopTextWrapPos();
		}
	}

	private void DrawPositions(PartyPosition me)
	{
		var segments = Array.ConvertAll(StratMap.Everyone, static p => new UiSegment(p.ToString()));
		var room = ImGui.GetContentRegionAvail().X;
		// In the strat's own names, which are their own way back.
		var before = (int)Fight.Picks.NameOf(me);
		var picked = before;
		if (UiWidgets.SegmentedWidth(segments) > room)
		{
			_ = UiWidgets.Combo("##preview_as", ref picked, Array.ConvertAll(segments, static s => s.Label), room);
		}
		else if (UiWidgets.SegmentedButtons("##preview_as", segments, picked) is >= 0 and var now)
		{
			picked = now;
		}

		if (picked >= 0 && picked != before)
		{
			var seat = Fight.Picks.NameOf((PartyPosition)picked);
			_as = seat == Fight.MySeat ? null : seat;
		}
	}

	// The mark for a step. Steps without words of their own still have a spot, unless there is nowhere to go.
	private StratCue? CueFor(StratStep step, PartyPosition me) => step.Key != null ? step.Cue(me)
		: _mechanic is { } mechanic && IdleSteps.Has(mechanic) ? null
		: new StratCue(step.Spots[me], "Your spot") { Look = step.Looks.TryGetValue(me, out var look) ? look : null };

	private void Go(int step)
	{
		_step = step;
		_time = 0f;
		_cueFrom = null;
	}

	// The mechanics are new objects after another pick or fight. Then the same one again, or the fight's first.
	private void Update(PartyPosition me)
	{
		var mechanics = Fight.Mechanics;
		if (_mechanic == null || !mechanics.Contains(_mechanic))
		{
			var step = _step;
			var same = mechanics.Find(m => m.Title == _mechanic?.Title);
			Play(same ?? mechanics[0]);
			Go(same != null ? Math.Min(step, _scene.Steps.Count - 1) : 0);
		}

		if (_me != me)
		{
			_me = me;
			_values.Clear();
			_sampled = 0;
		}

		// A few examples a frame, so opening a mechanic doesn't stutter.
		for (var i = 0; i < SamplesAFrame && _sampled < Samples; i++)
		{
			Learn(_mechanic!.Play(100_000 + _sampled++));
		}

		Learn(_scene);
	}

	private void Learn(StratScene scene)
	{
		foreach (var option in scene.Cases)
		{
			if (!_values.TryGetValue(option.Name, out var values))
			{
				_values[option.Name] = values = [];
			}

			var value = option.Value(_me);
			if (!values.Contains(value))
			{
				values.Add(value);
				values.Sort(StringComparer.Ordinal);
			}
		}
	}

	private void Advance()
	{
		_time += Math.Min(ImGui.GetIO().DeltaTime, 0.1f);
		if (_playing && _time >= NextAt)
		{
			Go((_step + 1) % _scene.Steps.Count);
		}
	}

	// Another example with this value, and as much of the rest as possible the way it is.
	private void Pick(string name, string value)
	{
		var now = _scene.Cases;
		StratScene? best = null;
		var bestSeed = _seed;
		var bestSame = -1;
		var until = Environment.TickCount64 + 40;
		for (var i = 1; i <= 4000 && bestSame < now.Count - 1 && Environment.TickCount64 < (best == null ? until + 200 : until); i++)
		{
			var scene = _mechanic!.Play(_seed + i);
			if (scene.Cases.Find(c => c.Name == name)?.Value(_me) != value)
			{
				continue;
			}

			var same = scene.Cases.FindAll(c => c.Name != name && now.Exists(o => o.Name == c.Name && o.Value(_me) == c.Value(_me))).Count;
			if (same > bestSame)
			{
				(best, bestSeed, bestSame) = (scene, _seed + i, same);
			}
		}

		if (best != null)
		{
			_scene = best;
			_seed = bestSeed;
			Go(Math.Min(_step, best.Steps.Count - 1));
		}
	}

	private void DrawMechanics()
	{
		var mechanics = Fight.Mechanics;
		var picked = mechanics.IndexOf(_mechanic!);
		if (UiWidgets.Combo("##preview_scene", ref picked, mechanics.ConvertAll(static m => m.Title), ImGui.GetContentRegionAvail().X) && picked >= 0)
		{
			Play(mechanics[picked]);
		}
	}

	// A drop-down for everything that can be different: the player's debuffs, sides, true or lie.
	private void DrawCases(PartyPosition me)
	{
		var options = _scene.Cases.FindAll(c => _values.TryGetValue(c.Name, out var values) && values.Count > 1);
		if (options.Count == 0)
		{
			return;
		}

		var room = ImGui.GetContentRegionAvail().X;
		var columns = Math.Clamp((int)((room + Ui.Space2) / ((150f * ImGuiHelpers.GlobalScale) + Ui.Space2)), 1, 4);
		columns = Math.Min(columns, options.Count);
		var width = (room - ((columns - 1) * Ui.Space2)) / columns;
		UiText.Draw("This pull is an example. Pick what you have:", UiTextStyle.Muted, wrap: true);
		var start = ImGui.GetCursorScreenPos();
		var line = ImGui.GetTextLineHeight();
		var height = line + UiWidgets.ComboHeight + Ui.Space1;
		var dl = ImGui.GetWindowDrawList();
		for (var i = 0; i < options.Count; i++)
		{
			var option = options[i];
			var at = start + new Vector2(i % columns * (width + Ui.Space2), i / columns * height);
			dl.AddText(at, Ui.U32(Ui.Scheme.OnSurfaceVariant), UiDraw.Truncate(option.Name, width));
			ImGui.SetCursorScreenPos(at + new Vector2(0f, line));
			var values = _values[option.Name];
			var picked = values.IndexOf(option.Value(me));
			if (UiWidgets.Combo($"##preview_case_{option.Name}", ref picked, values, width) && picked >= 0)
			{
				Pick(option.Name, values[picked]);
			}
		}

		ImGui.SetCursorScreenPos(start);
		ImGui.Dummy(new Vector2(room, ((options.Count + columns - 1) / columns * height) - Ui.Space1));
	}

	// The step, and what the player has in it with the game's icons. Always the same height, so the map stays where it is.
	private void DrawNow(StratStep step, PartyPosition me)
	{
		var width = ImGui.GetContentRegionAvail().X;
		var dl = ImGui.GetWindowDrawList();
		var start = ImGui.GetCursorScreenPos();
		var line = ImGui.GetTextLineHeightWithSpacing();
		dl.AddText(start, Ui.U32(Ui.Scheme.OnSurface), UiDraw.Truncate($"Step {_step + 1} of {_scene.Steps.Count}: {step.Title}", width));

		var x = 0f;
		var tall = line * 2f;
		var tip = $"{_scene.Title}: {step.Title}";
		if (step.Statuses.TryGetValue(me, out var statuses))
		{
			foreach (var status in statuses)
			{
				var size = DrawStatus(dl, start + new Vector2(x, line), tall, status);
				x += size + (2f * ImGuiHelpers.GlobalScale);
				tip += $"\n{StatusLook(status.Id).Name}{(status.Seconds > 0 ? $", {status.Seconds}s left" : "")}";
			}

			x += Ui.Space1;
		}

		var mine = step.Has.TryGetValue(me, out var has) ? $"You: {has}" : x > 0f ? "You" : string.Empty;
		tip += mine.Length > 0 ? $"\n{mine}" : "";

		ImGui.PushClipRect(start, start + new Vector2(width, line + tall), true);
		ImGui.SetCursorScreenPos(start + new Vector2(x, line));
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() - x + width);
		ImGui.TextColored(UiText.ColorOf(UiTextStyle.Accent), mine);
		ImGui.PopTextWrapPos();
		ImGui.PopClipRect();

		ImGui.SetCursorScreenPos(start);
		ImGui.Dummy(new Vector2(width, line + tall));
		if (ImGui.IsItemHovered())
		{
			UiTooltip.Show(tip);
		}
	}

	private static (uint Icon, string Name) StatusLook(uint id)
	{
		if (!StatusLooks.TryGetValue(id, out var look))
		{
			StatusLooks[id] = look = Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Status>().GetRowOrDefault(id) is { } row
				? (row.Icon, HiddenNames.GetValueOrDefault(id) ?? row.Name.ExtractText())
				: (0u, string.Empty);
		}

		return look;
	}

	// The game's icon (24 by 32) with the seconds on it. Returns its width.
	private static float DrawStatus(ImDrawListPtr dl, Vector2 at, float height, StratStatus status)
	{
		var look = StatusLook(status.Id);
		var width = height * 0.75f;
		if (look.Icon == 0)
		{
			return 0f;
		}

		if (Svc.Texture.GetFromGameIcon(new GameIconLookup(look.Icon)).GetWrapOrDefault() is not { } wrap)
		{
			return width;
		}

		dl.AddImage(wrap.Handle, at, at + new Vector2(width, height));
		if (status.Seconds > 0 && height > ImGui.GetTextLineHeight() * 1.5f)
		{
			var text = $"{status.Seconds}";
			var size = ImGui.CalcTextSize(text);
			Outlined(dl, at + new Vector2((width - size.X) * 0.5f, height - size.Y), text, Vector4.One, new Vector4(0f, 0f, 0f, 0.9f));
		}

		return width;
	}

	private static void Outlined(ImDrawListPtr dl, Vector2 at, string text, Vector4 color, Vector4 edge)
	{
		var outline = Ui.U32(edge);
		foreach (var d in (ReadOnlySpan<Vector2>)[new(1f, 0f), new(-1f, 0f), new(0f, 1f), new(0f, -1f)])
		{
			dl.AddText(at + d, outline, text);
		}

		dl.AddText(at, Ui.U32(color), text);
	}

	#region Map

	private void DrawMap(StratStep step, StratStep before, PartyPosition me)
	{
		// What's below the map: the buttons and the mark's words.
		var room = ImGui.GetContentRegionAvail();
		var below = UiWidgets.IconButtonSize + (ImGui.GetTextLineHeightWithSpacing() * 2f) + (Ui.Space2 * 2f);
		var size = MathF.Min(room.X, MathF.Max(260f * ImGuiHelpers.GlobalScale, room.Y - below));
		var start = ImGui.GetCursorScreenPos();
		var min = start + new Vector2(MathF.Max(0f, (room.X - size) * 0.5f), 0f);
		var max = min + new Vector2(size);
		var middle = (min + max) * 0.5f;
		var arena = _mechanic!.Arena;
		var yalm = size * 0.5f / (arena.Radius + Margin);
		var dl = ImGui.GetWindowDrawList();
		ImGui.Dummy(new Vector2(room.X, size));
		var hovered = ImGui.IsItemHovered();

		Vector2 Screen(Vector2 world) => middle + ((world - StratMap.Center) * yalm);

		dl.PushClipRect(min, max, true);
		DrawFloor(dl, arena, min, max, middle, yalm);
		foreach (var (icon, at) in arena.Waymarks)
		{
			var half = new Vector2(1.5f * yalm);
			if (Svc.Texture.GetFromGameIcon(new GameIconLookup(icon)).GetWrapOrDefault() is { } wrap)
			{
				dl.AddImage(wrap.Handle, Screen(at) - half, Screen(at) + half, Vector2.Zero, Vector2.One, Ui.U32(Vector4.One, 0.75f));
			}
		}

		// Players go from the last step's spots to this one's; the new shapes are up from the start, as in the fight.
		var move = Math.Clamp((_time - MoveAt) / (ThereAt - MoveAt), 0f, 1f);
		move = move * move * (3f - (2f * move));
		var token = Math.Clamp(1.25f * yalm, 10f * ImGuiHelpers.GlobalScale, 20f * ImGuiHelpers.GlobalScale);
		var now = Place(step, token / yalm);
		var last = Place(before, token / yalm);

		// Without the fan-out of a stack: where the circles on players are.
		Vector2 Walk(PartyPosition p) => Vector2.Lerp(before.Spots[p], step.Spots[p], move);
		foreach (var shape in step.Shapes)
		{
			if (shape is { Kind: StratShapeKind.Eye, On: not null } || !Now(shape.When))
			{
				continue;
			}

			var at = shape.On is { } on && shape.Kind is StratShapeKind.Circle or StratShapeKind.Donut ? Walk(on) : shape.At;
			var to = shape.On is { } taker && shape.Kind == StratShapeKind.Line ? Walk(taker) : shape.To;
			DrawShape(dl, shape, Screen(at), Screen(to), yalm);
		}

		var mouse = ImGui.GetMousePos();
		PartyPosition? over = null;
		var cue = CueFor(step, me);
		var ring = MathF.Max(1f, token / yalm * 1.4f);
		if (cue is { } spot)
		{
			_cueFrom ??= _time;
			StratCueArt.DrawSpot(dl, spot, spot.State(Walk(me), ring), Walk(me), p => Screen(p), ring, _time - _cueFrom.Value);
		}
		else
		{
			_cueFrom = null;
		}

		foreach (var p in StratMap.Everyone)
		{
			if (p != me)
			{
				Token(p);
			}
		}

		Token(me);

		// An eye on a player is under them: the words and icons are above.
		foreach (var shape in step.Shapes)
		{
			if (shape is { Kind: StratShapeKind.Eye, On: { } holder })
			{
				var under = Screen(Vector2.Lerp(last[holder], now[holder], move)) + new Vector2(0f, token * 1.9f);
				DrawShape(dl, shape, under, under, yalm);
			}
		}

		if (cue is { } marked)
		{
			var edge = new Vector2(4f) * ImGuiHelpers.GlobalScale;
			StratCueArt.DrawWords(dl, marked, marked.State(Walk(me), ring), Walk(me), p => Screen(p), ring, min + edge, max - edge);
		}

		dl.PopClipRect();
		dl.AddRect(min, max, Ui.U32(Ui.Scheme.OutlineVariant), 4f * ImGuiHelpers.GlobalScale);
		if (hovered && over is { } p1)
		{
			var text = step.Has.TryGetValue(p1, out var has) ? $"{NameOf(p1)}: {has}" : NameOf(p1);
			foreach (var status in step.Statuses.GetValueOrDefault(p1) ?? [])
			{
				text += $"\n{StatusLook(status.Id).Name}{(status.Seconds > 0 ? $", {status.Seconds}s left" : "")}";
			}

			UiTooltip.Show(text);
		}

		void Token(PartyPosition p)
		{
			var at = Screen(Vector2.Lerp(last[p], now[p], move));
			if (step.Looks.TryGetValue(p, out var facing))
			{
				var way = StratMap.At(facing, 1f) - StratMap.Center;
				dl.AddLine(at + (way * token), at + (way * token * 1.6f), Ui.U32(new Vector4(0.1f, 0.1f, 0.1f, 0.9f)), 3f * ImGuiHelpers.GlobalScale);
			}

			DrawToken(dl, at, token, p, p == me, p == me && p == Fight.MySeat);
			if (step.Statuses.TryGetValue(p, out var statuses))
			{
				var x = 0f;
				foreach (var status in statuses)
				{
					x += DrawStatus(dl, at + new Vector2((token * 0.55f) + x, -token * 1.5f), token * 1.15f, status);
				}
			}

			if (Vector2.Distance(at, mouse) <= token)
			{
				over = p;
			}
		}
	}

	private bool Now(StratWhen when) => when == StratWhen.Always || when == StratWhen.After == _time >= ThereAt;

	// The duty's own map image around a clean floor.
	private void DrawFloor(ImDrawListPtr dl, StratArena arena, Vector2 min, Vector2 max, Vector2 middle, float yalm)
	{
		dl.AddRectFilled(min, max, Ui.U32(new Vector4(0.75f, 0.68f, 0.45f, 1f)));
		if (Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>().GetRow(Fight.Territory).Map.ValueNullable is { } map)
		{
			var id = arena.Map ?? map.Id.ExtractText();
			if (Svc.Texture.GetFromGame($"ui/map/{id}/{id.Replace("/", string.Empty)}_m.tex").GetWrapOrDefault() is { } wrap)
			{
				// 2048 pixels with the arena's middle in the middle.
				var half = new Vector2((arena.Radius + Margin) * map.SizeFactor / 100f / 2048f);
				dl.AddImage(wrap.Handle, min, max, new Vector2(0.5f) - half, new Vector2(0.5f) + half);
			}
		}

		var floor = Ui.U32(new Vector4(0.87f, 0.82f, 0.63f, 1f));
		var wall = Ui.U32(new Vector4(0.36f, 0.27f, 0.13f, 1f));
		var thick = 2f * ImGuiHelpers.GlobalScale;
		if (arena.Square)
		{
			var corner = new Vector2(arena.Radius * yalm);
			dl.AddRectFilled(middle - corner, middle + corner, floor);
			dl.AddRect(middle - corner, middle + corner, wall, 0f, ImDrawFlags.None, thick);
			return;
		}

		dl.AddCircleFilled(middle, arena.Radius * yalm, floor, 96);
		dl.AddCircle(middle, arena.Radius * yalm, wall, 96, thick);
	}

	// Everyone's place on the map: those on one spot stand in a ring around it so they can all be seen.
	private static Dictionary<PartyPosition, Vector2> Place(StratStep step, float token)
	{
		var places = new Dictionary<PartyPosition, Vector2>();
		foreach (var p in StratMap.Everyone)
		{
			if (places.ContainsKey(p))
			{
				continue;
			}

			var same = Array.FindAll(StratMap.Everyone, o => !places.ContainsKey(o) && Vector2.Distance(step.Spots[o], step.Spots[p]) < 0.6f);
			var ring = same.Length < 2 ? 0f : token * 0.95f / MathF.Sin(MathF.PI / same.Length);
			for (var i = 0; i < same.Length; i++)
			{
				places[same[i]] = step.Spots[p] + (StratMap.At((360f * i / same.Length) + (same.Length == 2 ? 90f : 0f), ring) - StratMap.Center);
			}
		}

		return places;
	}

	private static Vector4 ToneColor(StratTone tone) => tone switch
	{
		StratTone.Danger => new(0.95f, 0.42f, 0.10f, 1f),
		StratTone.Stack => new(0.13f, 0.45f, 0.95f, 1f),
		StratTone.Spread => new(0.90f, 0.18f, 0.55f, 1f),
		StratTone.Cone => new(0.55f, 0.25f, 0.85f, 1f),
		StratTone.Tower => new(0.05f, 0.55f, 0.60f, 1f),
		StratTone.Fire => new(0.86f, 0.20f, 0.10f, 1f),
		StratTone.Ice => new(0.05f, 0.55f, 0.90f, 1f),
		StratTone.Lightning => new(0.45f, 0.35f, 0.95f, 1f),
		StratTone.Safe => new(0.05f, 0.55f, 0.15f, 1f),
		StratTone.White => new(1f, 1f, 1f, 1f),
		StratTone.Black => new(0.10f, 0.05f, 0.16f, 1f),
		StratTone.Shown => new(0.40f, 0.36f, 0.32f, 1f),
		StratTone.Tether => new(0.50f, 0.10f, 0.65f, 1f),
		StratTone.Boss => new(0.55f, 0.08f, 0.08f, 1f),
		_ => new(0.25f, 0.20f, 0.30f, 1f),
	};

	// The fight itself. Its AoEs are close to the floor's color, so the mark stands out.
	private static void DrawShape(ImDrawListPtr dl, StratShape shape, Vector2 at, Vector2 to, float yalm)
	{
		var clear = shape.Kind is StratShapeKind.Marker or StratShapeKind.Eye || shape.Tone is StratTone.White or StratTone.Black;
		var color = clear ? ToneColor(shape.Tone) : Vector4.Lerp(ToneColor(shape.Tone), new Vector4(0.45f, 0.38f, 0.26f, 1f), 0.55f);
		var fill = Ui.U32(color, shape.Tone switch { StratTone.White or StratTone.Black => 0.55f, StratTone.Shown => 0.06f, _ => 0.12f });
		var edge = Ui.U32(color, shape.Tone == StratTone.Shown ? 0.3f : 0.55f);
		var thick = 1.6f * ImGuiHelpers.GlobalScale;
		var radius = shape.Radius * yalm;
		switch (shape.Kind)
		{
			case StratShapeKind.Circle:
				dl.AddCircleFilled(at, radius, fill, 48);
				dl.AddCircle(at, radius, edge, 48, thick);
				if (shape.Label.Length > 0)
				{
					Label(dl, at - new Vector2(0f, radius - (ImGui.GetTextLineHeight() * 0.7f)), shape.Label, color);
				}

				break;
			case StratShapeKind.Donut:
				var inner = shape.Inner * yalm;
				dl.AddCircle(at, (radius + inner) * 0.5f, fill, 64, radius - inner);
				dl.AddCircle(at, inner, edge, 48, thick);
				break;
			case StratShapeKind.Cone:
				Wedge(dl, at, radius, shape.Bearing, shape.Width, fill, edge, thick * 0.6f);
				break;
			case StratShapeKind.Line when shape.Radius > 0f:
				var along = Vector2.Normalize(to - at);
				var across = new Vector2(-along.Y, along.X) * radius;
				dl.AddQuadFilled(at + across, to + across, to - across, at - across, fill);
				dl.AddLine(at + across, to + across, edge, thick * 0.6f);
				dl.AddLine(at - across, to - across, edge, thick * 0.6f);
				break;
			case StratShapeKind.Arrow when Vector2.Distance(at, to) > 1f:
				var way = Vector2.Normalize(to - at);
				var wing = new Vector2(-way.Y, way.X) * (0.7f * yalm);
				var neck = to - (way * (1.3f * yalm));
				dl.AddLine(at, neck, edge, thick * 1.3f);
				dl.AddTriangleFilled(to, neck + wing, neck - wing, edge);
				break;
			case StratShapeKind.Arrow:
				break;
			case StratShapeKind.Eye:
				var half = new Vector2(1.1f * yalm);
				dl.AddCircleFilled(at, half.X, Ui.U32(color, 0.95f), 32);
				dl.AddCircle(at, half.X * 1.35f, edge, 32, thick);
				UiDraw.IconCentered(dl, FontAwesomeIcon.Eye, at - half, at + half, Vector4.One);
				break;
			case StratShapeKind.Line:
				dl.AddLine(at, to, edge, thick * 1.5f);
				break;
			default:
				dl.AddCircleFilled(at, 1.1f * yalm, Ui.U32(color, 0.9f), 24);
				dl.AddCircle(at, 1.1f * yalm, Ui.U32(Vector4.One, 0.8f), 24, thick * 0.6f);
				if (shape.Label.Length > 0)
				{
					Label(dl, at + new Vector2(0f, (1.1f * yalm) + (ImGui.GetTextLineHeight() * 0.5f)), shape.Label, color);
				}

				break;
		}
	}

	// In parts of a quarter turn at most: the filled path has to be convex.
	private static void Wedge(ImDrawListPtr dl, Vector2 at, float radius, float bearing, float width, uint fill, uint edge, float thick)
	{
		var parts = Math.Max(1, (int)MathF.Ceiling(width / 90f));
		var turn = width * MathF.PI / 180f / parts;
		var from = (bearing - 90f - (width * 0.5f)) * MathF.PI / 180f;
		for (var i = 0; i < parts; i++)
		{
			dl.PathLineTo(at);
			dl.PathArcTo(at, radius, from + (turn * i), from + (turn * (i + 1)), 16);
			dl.PathFillConvex(fill);
		}

		foreach (var side in (ReadOnlySpan<float>)[from, from + (turn * parts)])
		{
			dl.AddLine(at, at + (new Vector2(MathF.Cos(side), MathF.Sin(side)) * radius), edge, thick);
		}
	}

	// Dark enough on the parchment, with a light edge for when it's over a shape.
	private static void Label(ImDrawListPtr dl, Vector2 middle, string text, Vector4 color)
	{
		var ink = new Vector4(color.X * 0.7f, color.Y * 0.7f, color.Z * 0.7f, 1f);
		Outlined(dl, middle - (ImGui.CalcTextSize(text) * 0.5f), text, ink, new Vector4(1f, 0.98f, 0.9f, 0.8f));
	}

	private void DrawToken(ImDrawListPtr dl, Vector2 at, float radius, PartyPosition p, bool mine, bool you)
	{
		var color = p switch
		{
			PartyPosition.MT or PartyPosition.OT => new Vector4(0.20f, 0.33f, 0.80f, 1f),
			PartyPosition.H1 or PartyPosition.H2 => new Vector4(0.16f, 0.50f, 0.20f, 1f),
			_ => new Vector4(0.62f, 0.17f, 0.17f, 1f),
		};
		var scale = ImGuiHelpers.GlobalScale;
		dl.AddCircleFilled(at, radius, Ui.U32(color), 32);
		dl.AddCircle(at, radius, Ui.U32(mine ? new Vector4(1f, 0.85f, 0.25f, 1f) : new Vector4(1f, 1f, 1f, 0.85f)), 32, (mine ? 2.5f : 1.2f) * scale);
		if (you && Svc.Texture.GetFromGameIcon(new GameIconLookup(62100u + (uint)Player.Job)).GetWrapOrDefault() is { } icon)
		{
			var half = new Vector2(radius * 0.85f);
			dl.AddImage(icon.Handle, at - half, at + half);
			return;
		}

		var text = NameOf(p);
		dl.AddText(at - (ImGui.CalcTextSize(text) * 0.5f), Ui.U32(Vector4.One), text);
	}

	#endregion

	private void DrawControls()
	{
		var steps = _scene.Steps.Count;
		ImGui.Dummy(new Vector2(0f, Ui.Space1));
		if (UiWidgets.IconButton("##preview_back", FontAwesomeIcon.StepBackward, "Previous step", UiButtonStyle.Tonal))
		{
			_playing = false;
			Go((_step + steps - 1) % steps);
		}

		ImGui.SameLine(0f, Ui.Space1);
		if (UiWidgets.IconButton("##preview_play", _playing ? FontAwesomeIcon.Pause : FontAwesomeIcon.Play, _playing ? "Pause" : "Play", UiButtonStyle.Tonal))
		{
			_playing = !_playing;
		}

		ImGui.SameLine(0f, Ui.Space1);
		if (UiWidgets.IconButton("##preview_next", FontAwesomeIcon.StepForward, "Next step", UiButtonStyle.Tonal))
		{
			_playing = false;
			Go((_step + 1) % steps);
		}

		ImGui.SameLine(0f, Ui.Space1);
		if (UiWidgets.IconButton("##preview_other", FontAwesomeIcon.Random, "Another example: other debuffs and directions", UiButtonStyle.Tonal))
		{
			_scene = _mechanic!.Play(++_seed);
			Go(0);
		}
	}
}
