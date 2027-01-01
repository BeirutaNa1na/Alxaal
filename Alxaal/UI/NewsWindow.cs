using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>What an update changed. Opens by itself once after the update, and never on a new install.</summary>
internal sealed class NewsWindow : PluginWindow
{
	/// <summary>The version the notes below are for. Only a new number here opens the window again, so an update without notes stays quiet.</summary>
	public const string Notes = "0.5.0.0";

	private static readonly (string Title, string[] Lines)[] _news =
	[
		("The Omega Protocol",
		[
			"Ranged and casters can now pick R1 or R2. The marks, flexes and previews follow it.",
			"NA (NAUR): Bard, Machinist and Dancer are R2 and flex with H2. They were called R1 here before.",
			"EU (LPDU): they start as R1. Pick R2 if your group plays it that way.",
			"Check that Region is the strat your party runs: it starts from your data centre.",
		]),
		("Dancing Mad",
		[
			"Healers: before some spreads in P1 and P5, a mark shows where your heal reaches everyone. Then it sends you to your spot.",
			"P1 arrows: the way to your spot keeps clear of your own arrows.",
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
