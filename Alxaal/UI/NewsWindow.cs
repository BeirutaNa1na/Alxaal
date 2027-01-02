using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>What an update changed. Opens by itself once after the update, and never on a new install.</summary>
internal sealed class NewsWindow : PluginWindow
{
	/// <summary>The version the notes below are for. Only a new number here opens the window again, so an update without notes stays quiet.</summary>
	public const string Notes = "0.5.2.0";

	private static readonly (string Title, string[] Lines)[] _news =
	[
		("The Omega Protocol",
		[
			"Physical ranged is now R1 and the caster R2 by default, with both NAUR and LPDU. NAUR's slides call them the other way round.",
			"You only pick R1 or R2 as your position. The extra \"Phys. ranged\" choice is gone.",
			"Your R1 / R2 choice was reset. If your party swaps the two, pick again.",
		]),
		("If you skipped 0.5.1.0",
		[
			"The Omega Protocol: in P5 Delta, blue and green tethers could be sent to the wrong sides. Fixed in NA and EU.",
			"Dancing Mad: the mark for statue gazes turns green as soon as your facing is safe.",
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
