using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>What an update changed. Opens by itself once after the update, and never on a new install.</summary>
internal sealed class NewsWindow : PluginWindow
{
	/// <summary>The version the notes below are for. Only a new number here opens the window again, so an update without notes stays quiet.</summary>
	public const string Notes = "0.4.0.0";

	private static readonly (string Title, string[] Lines)[] _news =
	[
		("Melee in Dancing Mad",
		[
			"\"Stay 3\" next to a mark: you can keep hitting the boss that long before you have to move. Then it says \"Go\".",
			"P2 towers: your spread spot stays in reach of Kefka when that is safe.",
		]),
		("Dancing Mad",
		[
			"Checked against real pulls and kills.",
			"P1 Graven Image 2: the marks lead you out of the gravity puddles and keep rocks away from them.",
			"P3: the two implosion spots are closer together, and after the last stomps the mark tells you to keep moving.",
		]),
		("The Weapon's Refrain",
		[
			"P2 Nails: pick which side R1 takes for the Eruptions. The other ranged's side shows as a blue ring.",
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
