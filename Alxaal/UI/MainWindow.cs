using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using ECommons.ExcelServices;
using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>The fight, your position and the strats, and a preview of every mechanic.</summary>
internal sealed class MainWindow : PluginWindow
{
	private readonly PreviewWindow _preview;
	private readonly TeamWindow _team;
	private Fight _fight = Fights.All[0];
	private Fight? _here;

	public MainWindow(PreviewWindow preview, TeamWindow team) : base("Alxaal", "alxaal")
	{
		(_preview, _team) = (preview, team);
		Size = new Vector2(460f, 640f);
		SizeCondition = ImGuiCond.FirstUseEver;
		SizeConstraints = new Dalamud.Interface.Windowing.WindowSizeConstraints { MinimumSize = new Vector2(360f, 300f), MaximumSize = new Vector2(900f, 2000f) };
	}

	public override void OnClose() => _preview.IsOpen = false;

	public override void Draw()
	{
		DrawFrame();
		DrawHeader("Alxaal", "Follow Alxaal outside Echoes of Vana'diel.");

		// Scrolls inside the frame: ImGui clips at the window's edge, and the frame's own edge is well inside that.
		using var body = ImRaii.Child("##body", new Vector2(0f, -Ui.Space1));
		if (!body)
		{
			return;
		}

		// Entering a fight shows it. After that the player can look at another one.
		var here = Fights.Here();
		if (here != _here)
		{
			_fight = here ?? _fight;
			_here = here;
		}

		DrawFight();
		DrawPosition();
		DrawStrats();
		DrawMarks();
		DrawMechanics();
		DrawLook();
	}

	private void DrawFight()
	{
		var picked = Array.IndexOf(Fights.All, _fight);
		if (UiWidgets.Combo("##fight", ref picked, Array.ConvertAll(Fights.All, static f => f.Name), ImGui.GetContentRegionAvail().X) && picked >= 0)
		{
			_fight = Fights.All[picked];
		}

		Fights.StartFromHome(_fight);
		_preview.Fight = _fight;
	}

	private void DrawPosition()
	{
		UiWidgets.SectionLabel("Your position");
		var job = Player.Job;
		var options = PartyPositions.Options(job);
		if (options.Length == 0)
		{
			UiText.Draw($"{job} has no position. The previews still work for every position.", UiTextStyle.Muted, wrap: true);
			return;
		}

		var mine = TeamRoles.Mine();
		PartyPosition Name(PartyPosition listed) => _fight.SeatOf(listed, (uint)job, TeamRoles.JobAt(StratRoles.Partner(listed)));

		// Where the strats say which of R1 and R2 you are, both can be picked and your place on the party's list stays.
		var ranged = _fight.PicksRanged && options[0] >= PartyPosition.R1;
		PartyPosition[] names = ranged ? [PartyPosition.R1, PartyPosition.R2, .. options[1..]] : options;
		var slots = Array.ConvertAll(names, o => new UiSegment(PartyPositions.IsFakeMelee(job, o) ? $"{o} (melee spot)" : o.ToString()));
		var slot = Row(job.ToString(), "position", slots, mine is { } p ? Array.IndexOf(names, Name(p)) : -1);
		if (slot >= 0 && ranged && names[slot] >= PartyPosition.R1)
		{
			var listed = mine is { } now && now >= PartyPosition.R1 ? now : options[0];
			if (listed != mine)
			{
				PartyPositions.Set(job, listed);
			}

			if (Name(listed) != names[slot])
			{
				_fight.TurnRanged();
			}
		}
		else if (slot >= 0)
		{
			PartyPositions.Set(job, names[slot]);
		}

		if (!ranged && mine is { } other && Array.IndexOf(options, other) < 0)
		{
			UiText.Draw($"You are {other} in the party's list.", UiTextStyle.Muted, wrap: true);
		}

		if (mine is { } at && (_fight.Picks as TopStratPicks)?.SwapWarning(Name(at), (uint)job) is { } warning)
		{
			UiText.Draw(warning, UiTextStyle.Warning, wrap: true);
		}

		if (_fight.Note?.Invoke(_fight.Picks.Region) is { } note)
		{
			UiText.Draw(note, UiTextStyle.Muted, wrap: true);
		}

		if (_fight.ByTeam && TeamRoles.Members.Count == TeamRoles.Size && !FightClock.InPractice)
		{
			if (!TeamRoles.Set)
			{
				UiText.Draw("The marks here go by who has which position. Set them before the pull.", UiTextStyle.Warning, wrap: true);
			}

			if (UiWidgets.Button("##team", TeamRoles.Set ? "Party roles" : "Set party roles", TeamRoles.Set ? UiButtonStyle.Tonal : UiButtonStyle.Filled, FontAwesomeIcon.Users))
			{
				_team.Toggle();
			}
		}
	}

	private void DrawStrats()
	{
		UiWidgets.SectionLabel("Strats");
		var regions = new[] { "NA", "EU" };
		var region = Row("Region", "region", [.. Array.ConvertAll(regions, r => _fight.Regions[Array.IndexOf(regions, r)]).Select((s, i) => s with { Label = $"{regions[i]} ({s.Label})" })], (int)_fight.Picks.Region);
		if (region >= 0)
		{
			_fight.SetRegion((StratRegion)region);
		}

		var i = 0;
		foreach (var (label, names, now, pick) in _fight.Choices)
		{
			var picked = Row(label, $"choice{i++}", names, now);
			if (picked >= 0)
			{
				pick(picked);
			}
		}
	}

	private void DrawMarks()
	{
		UiWidgets.SectionLabel("In the fight");
		if (_fight.Live.Count == 0)
		{
			UiText.Draw("This fight has previews only, no marks yet.", UiTextStyle.Muted, wrap: true);
			return;
		}

		var on = Plugin.Config.Marks;
		if (UiWidgets.Checkbox("##marks", ref on))
		{
			Plugin.Config.Marks = on;
			Plugin.Config.Save();
		}

		ImGui.SameLine(0f, Ui.Space2);
		UiText.Draw("Mark my spot, in the real fight and in AsuMech", wrap: true);
		if (ImGui.IsItemHovered())
		{
			UiTooltip.Show("Gold: go there. Green: you're there. Red: you look the wrong way, or move when you must stand still.");
		}
	}

	private void DrawMechanics()
	{
		UiWidgets.SectionLabel("Mechanics");
		var phase = string.Empty;
		var width = ImGui.GetContentRegionAvail().X;
		var button = UiWidgets.ButtonWidth(FontAwesomeIcon.Eye, "Preview");
		foreach (var mechanic in _fight.Mechanics)
		{
			if (mechanic.Phase != phase)
			{
				phase = mechanic.Phase;
				ImGui.Dummy(new Vector2(0f, Ui.Space1));
				UiText.Draw($"Phase {phase[1..]}", UiTextStyle.Accent);
			}

			var start = ImGui.GetCursorScreenPos();
			var title = mechanic.Title.StartsWith($"{phase} ", StringComparison.Ordinal) ? mechanic.Title[(phase.Length + 1)..] : mechanic.Title;
			title = $"{char.ToUpperInvariant(title[0])}{title[1..]}";
			ImGui.GetWindowDrawList().AddText(start + new Vector2(0f, (UiWidgets.ButtonHeight - ImGui.GetTextLineHeight()) * 0.5f), Ui.U32(Ui.Scheme.OnSurface),
				UiDraw.Truncate(title, width - button - Ui.Space2));
			ImGui.SetCursorScreenPos(start + new Vector2(width - button, 0f));
			if (UiWidgets.Button($"##preview_{mechanic.Title}", "Preview", _preview.Shows(mechanic) ? UiButtonStyle.Filled : UiButtonStyle.Tonal, FontAwesomeIcon.Eye))
			{
				_preview.Toggle(mechanic);
			}
		}
	}

	private static void DrawLook()
	{
		UiWidgets.SectionLabel("Window");
		var theme = (int)Theme.Id;
		ImGui.AlignTextToFramePadding();
		UiText.Draw("Theme", UiTextStyle.Muted);
		ImGui.SameLine(Column);
		if (UiWidgets.Combo("##theme", ref theme, Theme.Names, 180f * ImGuiHelpers.GlobalScale) && theme >= 0)
		{
			Plugin.Config.Theme = (GameTheme)theme;
			Plugin.Config.Save();
		}
	}

	private static float Column => 110f * ImGuiHelpers.GlobalScale;

	// A label and its choices. Narrow window: the choices go on a line of their own, then into a drop-down. Returns a new pick, or -1.
	private static int Row(string label, string id, UiSegment[] segments, int selected)
	{
		var start = ImGui.GetCursorPosX();
		var room = ImGui.GetContentRegionAvail().X;
		var width = UiWidgets.SegmentedWidth(segments);
		ImGui.AlignTextToFramePadding();
		UiText.Draw(label, UiTextStyle.Muted);
		if (Column + width <= room)
		{
			ImGui.SameLine(start + Column);
		}
		else if (width > room)
		{
			var picked = selected;
			return UiWidgets.Combo($"##{id}", ref picked, Array.ConvertAll(segments, static s => s.Label), room) && picked != selected ? picked : -1;
		}

		var now = UiWidgets.SegmentedButtons($"##{id}", segments, selected);
		return now == selected ? -1 : now;
	}
}
