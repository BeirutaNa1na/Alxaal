using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>A window drawn as one of the game's own in the picked theme.</summary>
internal abstract class PluginWindow : Window
{
	private readonly string _id;
	private UiStyle.Scope _style;

	protected PluginWindow(string title, string id, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
		: base($"{title}###{id}", flags | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse)
	{
		_id = id;
		AllowPinning = false;
		AllowClickthrough = false;
	}

	public override bool DrawConditions() => Player.Available;

	public override void PreDraw()
	{
		_style = UiStyle.Push(UiStyle.DefaultDensity);

		// The game's window frame is the background; the content keeps clear of its edge.
		ImGui.PushStyleColor(ImGuiCol.WindowBg, Vector4.Zero);
		ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(16f, 14f) * ImGuiHelpers.GlobalScale);
		ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
	}

	public override void PostDraw()
	{
		ImGui.PopStyleVar(2);
		ImGui.PopStyleColor();
		_style.Dispose();
		_style = default;
	}

	protected static void DrawFrame()
	{
		var dl = ImGui.GetWindowDrawList();
		var min = ImGui.GetWindowPos();
		var max = min + ImGui.GetWindowSize();
		dl.PushClipRect(min, max, false);
		if (!GameParts.DrawWindowFrame(dl, min, max, ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows), ImGuiHelpers.GlobalScale))
		{
			dl.AddRectFilled(min, max, Ui.U32(Ui.Scheme.Surface), 10f * ImGuiHelpers.GlobalScale);
		}

		dl.PopClipRect();
	}

	protected static void DrawText(string text, UiTextStyle style, float width)
	{
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
		using (UiText.Push(style))
		{
			ImGui.TextWrapped(text);
		}

		ImGui.PopTextWrapPos();
	}

	/// <summary>The title with the close button, and a line under it.</summary>
	protected void DrawHeader(string title, string? under = null, float? wide = null)
	{
		var start = ImGui.GetCursorScreenPos();
		var width = wide ?? ImGui.GetContentRegionAvail().X;
		var close = UiWidgets.IconButtonSize;
		var room = width - close - Ui.Space2;
		var dl = ImGui.GetWindowDrawList();
		ImGui.PushFont(Ui.Heading);
		var height = ImGui.GetTextLineHeight();
		dl.AddText(start, Ui.U32(Ui.Scheme.OnSurface), UiDraw.Truncate(title, room));
		ImGui.PopFont();
		if (under != null)
		{
			dl.AddText(start + new Vector2(0f, height + Ui.Space1), Ui.U32(Ui.Scheme.OnSurfaceVariant), UiDraw.Truncate(under, room));
			height += Ui.Space1 + ImGui.GetTextLineHeight();
		}

		ImGui.SetCursorScreenPos(start + new Vector2(width - close, 0f));
		if (UiWidgets.CloseButton($"##{_id}_close"))
		{
			IsOpen = false;
		}

		ImGui.SetCursorScreenPos(start);
		ImGui.Dummy(new Vector2(width, MathF.Max(close, height)));
	}
}
