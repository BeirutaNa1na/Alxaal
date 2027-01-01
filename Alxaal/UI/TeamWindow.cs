using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface.Textures;
using ECommons.DalamudServices;
using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>Who has which position in the party, you included. Nothing changes until "Set roles" is pressed.</summary>
internal sealed class TeamWindow : PluginWindow
{
	// Milliseconds after entering a duty until everyone is there.
	private const long Settle = 3000;

	private string?[] _slots = new string?[TeamRoles.Size];

	// Changed here and not set yet: then it stays as it is.
	private bool _changed;
	private int _picked = -1;
	private int _dragged = -1;

	private uint _duty;
	private long _since;
	private bool _asked;

	// Who the party was when it asked: with someone new it asks again.
	private List<TeamMember> _seen = [];
	private string _party = string.Empty;

	// Opened by itself: then it also closes by itself.
	private bool _popped;

	public TeamWindow() : base("Alxaal team", "alxaalTeam", ImGuiWindowFlags.AlwaysAutoResize)
	{
	}

	/// <summary>Opens by itself, in a fight whose marks go by the party's positions, while those aren't set. Once for each party.</summary>
	public void Ask()
	{
		var now = Environment.TickCount64;
		var territory = Svc.ClientState.TerritoryType;
		if (_duty != territory)
		{
			(_duty, _since, _asked) = (territory, now, false);
			Dismiss();
		}

		if (!ReferenceEquals(_seen, TeamRoles.Members))
		{
			_seen = TeamRoles.Members;
			var party = string.Join('|', _seen.Select(static m => m.Key).Order());
			if (_party != party)
			{
				(_party, _since, _asked) = (party, now, false);
			}
		}

		// Set another way, such as from the party chat.
		if (TeamRoles.Set && !_changed)
		{
			Dismiss();
		}

		if (_asked || !Plugin.Config.Marks || !TeamRoles.Missing)
		{
			return;
		}

		if (!Player.Available || Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.OccupiedInCutSceneEvent])
		{
			_since = now;
			return;
		}

		if (now - _since > Settle && !FightClock.InCombat)
		{
			(_asked, _popped, IsOpen) = (true, !IsOpen, true);
		}
	}

	private void Dismiss()
	{
		if (_popped)
		{
			IsOpen = false;
		}
	}

	public override void OnClose() => _popped = false;

	public override void OnOpen()
	{
		_changed = false;
		_picked = _dragged = -1;
	}

	public override void Draw()
	{
		DrawFrame();
		if (_changed)
		{
			TeamRoles.Fill(_slots);
		}
		else
		{
			_slots = TeamRoles.Suggest();
		}

		var width = 330f * Ui.Scale;
		DrawHeader("Party roles", wide: width);
		DrawText("Drag a player onto another one to swap them, or click both.", UiTextStyle.Muted, width);
		if (TeamRoles.Missing)
		{
			DrawText("The marks in this fight need this.", UiTextStyle.Warning, width);
		}

		if (Fights.Here()?.PicksRanged == true)
		{
			DrawText("Who is R1 and who is R2 is picked in the main window here.", UiTextStyle.Muted, width);
		}

		ImGui.Dummy(new Vector2(0f, Ui.Space1));
		DrawPlayers(width);
		ImGui.Dummy(new Vector2(0f, Ui.Space1));
		DrawFooter(width);
	}

	private void DrawPlayers(float width)
	{
		var drawList = ImGui.GetWindowDrawList();
		var height = UiWidgets.ChipHeight;
		var step = height + Ui.Space1;
		var chip = 0f;
		foreach (var p in StratMap.Everyone)
		{
			chip = MathF.Max(chip, PositionChip.Width(p, height));
		}

		var top = ImGui.GetCursorScreenPos();
		var mouse = ImGui.GetMousePos();
		var over = mouse.X >= top.X && mouse.X <= top.X + width && mouse.Y >= top.Y && mouse.Y < top.Y + (step * TeamRoles.Size)
			? (int)((mouse.Y - top.Y) / step) : -1;
		for (var i = 0; i < TeamRoles.Size; i++)
		{
			var position = StratMap.Everyone[i];
			var min = top + new Vector2(0f, step * i);
			ImGui.SetCursorScreenPos(min);
			_ = ImGui.InvisibleButton($"##team_{i}", new Vector2(width, height));
			if (ImGui.IsItemActivated())
			{
				_dragged = i;
			}

			if (_dragged == i && ImGui.IsItemDeactivated())
			{
				Release(i, over);
			}

			var member = TeamRoles.Members.Find(m => m.Key == _slots[i]);
			_ = PositionChip.Paint(drawList, min, height, position, member.Key != null && PartyPositions.IsFakeMelee(member.Job, position),
				called: member.Key == null ? null : Fights.Here()?.NameFor(position, (uint)member.Job,
					TeamRoles.Members.Find(m => m.Key == _slots[(int)StratRoles.Partner(position)]) is { Key: not null } partner ? (uint)partner.Job : null));

			var from = new Vector2(min.X + chip + Ui.Space1, min.Y);
			var to = new Vector2(min.X + width, min.Y + height);
			UiWidgets.ToggleTile(drawList, from, to, _picked == i, null, over == i, _dragged == i, member.Key != null);
			var x = from.X + Ui.Space2;
			if (member.Key == null)
			{
				drawList.AddText(new Vector2(x, TextTop(min.Y, height)), Ui.U32(UiText.ColorOf(UiTextStyle.Faint)), "Empty");
				continue;
			}

			PaintPlayer(drawList, member, new Vector2(x, min.Y), height, to.X - Ui.Space2, _picked == i);
		}

		// The player being dragged goes with the mouse.
		if (_dragged >= 0 && ImGui.IsMouseDragging(ImGuiMouseButton.Left) && TeamRoles.Members.Find(m => m.Key == _slots[_dragged]) is { Key: not null } held)
		{
			var min = mouse + new Vector2(Ui.Space2, -height * 0.5f);
			var front = ImGui.GetForegroundDrawList();
			UiWidgets.ToggleTile(front, min, min + new Vector2(width - chip - Ui.Space1, height), true, null, false, false, true);
			PaintPlayer(front, held, min + new Vector2(Ui.Space2, 0f), height, min.X + width - chip - Ui.Space2, true);
		}

		ImGui.SetCursorScreenPos(top);
		ImGui.Dummy(new Vector2(width, (step * TeamRoles.Size) - Ui.Space1));
	}

	private static float TextTop(float top, float height) => top + ((height - ImGui.GetTextLineHeight()) * 0.5f);

	private static void PaintPlayer(ImDrawListPtr drawList, TeamMember member, Vector2 at, float height, float right, bool selected)
	{
		var size = height * 0.8f;
		var x = at.X;
		if (Svc.Texture.GetFromGameIcon(new GameIconLookup(62100u + (uint)member.Job)).GetWrapOrDefault() is { } icon)
		{
			var min = new Vector2(x, at.Y + ((height - size) * 0.5f));
			drawList.AddImage(icon.Handle, min, min + new Vector2(size));
			x += size + Ui.Space1;
		}

		var name = member.You ? $"{member.Name} (you)" : member.Name;
		drawList.AddText(new Vector2(x, TextTop(at.Y, height)), Ui.U32(UiWidgets.ToggleInk(selected, null, true)), UiDraw.Truncate(name, right - x));
	}

	// Let go on another one: they swap. On the same one: that was a click, and the second of two swaps them.
	private void Release(int from, int to)
	{
		_dragged = -1;
		if (to < 0)
		{
			return;
		}

		if (from == to)
		{
			if (_picked < 0 || _picked == from)
			{
				_picked = _picked == from ? -1 : from;
				return;
			}

			from = _picked;
		}

		(_slots[from], _slots[to]) = (_slots[to], _slots[from]);
		_changed = true;
		_picked = -1;
	}

	private void DrawFooter(float width)
	{
		if (TeamRoles.Members.Count != TeamRoles.Size)
		{
			DrawText("The party isn't full: only your own position is kept.", UiTextStyle.Muted, width);
		}

		// The marks of a pull go by the list.
		var fighting = FightClock.InCombat;
		var complete = !_changed && TeamRoles.Set;
		if (UiWidgets.Button("##team_set", complete ? "Roles are set" : "Set roles", UiButtonStyle.Filled, FontAwesomeIcon.Check, enabled: !fighting && !complete,
			tooltip: fighting ? "Can't change during a pull." : "Kept for the next time with this party."))
		{
			TeamRoles.Apply(_slots);
			IsOpen = false;
		}

		ImGui.SameLine(0f, Ui.Space2);
		if (UiWidgets.Button("##team_sort", "Sort by job", enabled: !fighting, tooltip: "Puts everyone where their job usually plays. Check M1 / M2 and H1 / H2 after."))
		{
			(_slots, _changed, _picked) = (TeamRoles.Suggest(true), true, -1);
		}
	}
}
