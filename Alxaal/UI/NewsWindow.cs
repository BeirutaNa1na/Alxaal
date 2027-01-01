using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>What an update changed. Opens by itself once after the update, and never on a new install.</summary>
internal sealed class NewsWindow : PluginWindow
{
	/// <summary>The version the notes below are for. Only a new number here opens the window again, so an update without notes stays quiet.</summary>
	public const string Notes = "0.5.1.0";

	private static readonly (string Title, string[] Lines)[] _news =
	[
		("The Omega Protocol",
		[
			"Fixed: in P5 Delta, blue and green tethers could be sent to the wrong sides, in NA and EU.",
		]),
		("Dancing Mad",
		[
			"Statue gazes: the mark turns green as soon as your facing is safe. Before, it could stay red while you were fine.",
		]),
		("Strat choices",
		[
			"The choices now say which strat they belong to, NAUR or LPDU.",
		]),
		("If you skipped 0.5.0.0",
		[
			"The Omega Protocol: ranged and casters can pick R1 or R2. With NAUR, Bard, Machinist and Dancer are R2 and flex with H2. With LPDU they start as R1.",
			"Dancing Mad healers: before some spreads in P1 and P5, a mark shows where your heal reaches everyone.",
		]),
	];

	public NewsWindow() : base("Alxaal news", "alxaalNews", ImGuiWindowFlags.AlwaysAutoResize)
	{
		IsOpen = Plugin.Config.SeenNews != Notes;
	}

	// Waits for the end of a pull.
	public override bool DrawConditions() => Player.Available && !FightClock.InCombat;

	public override void PreDraw()
	{
		base.PreDraw();
		ImGui.SetNextWindowPos(ImGui.GetMainViewport().GetCenter(), ImGuiCond.Appearing, new Vector2(0.5f));
	}

	public override void Draw()
	{
		// Seen as soon as it shows: not again after a reload, however it was closed.
		if (Plugin.Config.SeenNews != Notes)
		{
			Plugin.Config.SeenNews = Notes;
			Plugin.Config.Save();
		}

		DrawFrame();
		var width = 420f * Ui.Scale;
		DrawHeader("What's new in Alxaal", $"Version {Notes}", width);
		foreach (var (title, lines) in _news)
		{
			ImGui.Dummy(new Vector2(0f, Ui.Space1));
			DrawText(title, UiTextStyle.Accent, width);
			foreach (var line in lines)
			{
				ImGui.Bullet();
				ImGui.SameLine();
				DrawText(line, UiTextStyle.Body, width - (ImGui.GetCursorPosX() - ImGui.GetStyle().WindowPadding.X));
			}
		}

		ImGui.Dummy(new Vector2(0f, Ui.Space1));
		if (UiWidgets.Button("##news_close", "Got it", UiButtonStyle.Filled, FontAwesomeIcon.Check))
		{
			IsOpen = false;
		}
	}
}
