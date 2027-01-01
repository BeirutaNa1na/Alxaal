using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using ECommons.DalamudServices;
using ECommons.GameHelpers;

namespace Alxaal.UI;

/// <summary>The mark for this moment of the fight, on the floor.</summary>
internal sealed class FightMarks
{
	private StratCue? _cue;
	private StratLive? _live;
	private double _cueSince;
	private List<Vector2[]> _danger = [];
	private List<Vector2[]> _touch = [];
	private bool _failed;

	public void Draw()
	{
		if (!Plugin.Config.Marks || !Player.Available || Fights.Here() is not { } fight || TeamRoles.Mine() is not { } position)
		{
			Stop();
			return;
		}

		Fights.StartFromHome(fight);
		WarnOfMismatch(fight, position);
		if (fight.Live.Count == 0 || !FightClock.InCombat || (FightClock.Phase ?? (FightClock.InPractice ? string.Empty : null)) is not { } phase)
		{
			Stop();
			return;
		}

		try
		{
			if (StratReader.Read(phase, position, fight.Picks))
			{
				var world = StratReader.World;
				Follow(NextCue(fight, world, out _live));
				_danger = Areas(fight, world, static live => live.Danger);
				_touch = Areas(fight, world, static live => live.Touch);
			}
		}
		catch (Exception ex)
		{
			_cue = null;
			(_danger, _touch) = ([], []);
			if (!_failed)
			{
				_failed = true;
				Svc.Log.Error($"Marks: {ex}");
			}
		}

		if (Player.Object is not { IsDead: false } me)
		{
			return;
		}

		var dl = ImGui.GetBackgroundDrawList(ImGuiHelpers.MainViewport);
		var screen = OnFloor(me.Position);
		if (_danger.Count > 0)
		{
			StratCueArt.DrawDanger(dl, _danger, screen);
		}

		if (_touch.Count > 0)
		{
			StratCueArt.DrawTouch(dl, _touch, screen);
		}

		if (_cue is { } cue)
		{
			DrawCue(dl, cue, me.Position, StratReader.Bearing(me.Rotation), screen);
		}
	}

	// In AsuMech the bots may play another strat than the marks, or you another position: then the marks lead you into them.
	private static void WarnOfMismatch(Fight fight, PartyPosition position)
	{
		if (fight.Live.Count == 0 || !FightClock.InPractice || AsuMechLink.Run(fight.Territory) is not { } run)
		{
			return;
		}

		var lines = PracticeStrat.Mismatches(run, fight.Picks.Region, position);
		if (lines.Count > 0)
		{
			using var font = ImRaii.PushFont(Ui.TitleMedium);
			StratCueArt.DrawWarning(ImGui.GetBackgroundDrawList(ImGuiHelpers.MainViewport), lines, ImGuiHelpers.MainViewport.Pos, ImGuiHelpers.MainViewport.Size);
		}
	}

	private void Stop()
	{
		_cue = null;
		(_danger, _touch) = ([], []);
		StratReader.Stop();
	}

	// The first step of the moment with a known spot.
	private static StratCue? NextCue(Fight fight, StratWorld world, out StratLive? step)
	{
		foreach (var live in fight.Live)
		{
			if (live.IsNow(world) && live.Cue(world) is { } cue)
			{
				step = live;
				return cue;
			}
		}

		step = null;
		return null;
	}

	private static List<Vector2[]> Areas(Fight fight, StratWorld world, Func<StratLive, Func<StratWorld, List<Vector2[]>>?> of)
	{
		List<Vector2[]> areas = [];
		foreach (var live in fight.Live)
		{
			if (of(live) is { } found && live.IsNow(world))
			{
				areas.AddRange(found(world));
			}
		}

		return areas;
	}

	private void Follow(StratCue? cue)
	{
		// Comes in again for another spot. ImGui's clock, as the system's is too coarse for a smooth spin.
		if (cue is { } now && (_cue is not { } last || Vector2.Distance(last.At, now.At) > 1f))
		{
			_cueSince = ImGui.GetTime();
		}

		_cue = cue;
	}

	// From a place on the floor to the screen. The arenas are flat: jumps and knock-ups don't lift the mark.
	private static Func<Vector2, Vector2?> OnFloor(Vector3 me)
	{
		var floor = MathF.Abs(me.Y) < 4f ? 0f : me.Y;
		return at => Svc.GameGui.WorldToScreen(StratReader.InGame(at, floor), out var point, out _) ? point : null;
	}

	private void DrawCue(ImDrawListPtr dl, StratCue cue, Vector3 me, float facing, Func<Vector2, Vector2?> screen)
	{
		const float Fade = 0.25f;

		var age = (float)(ImGui.GetTime() - _cueSince);
		var alpha = Math.Clamp(age / Fade, 0f, 1f);
		var here = StratReader.Flat(me);
		var view = ImGuiHelpers.MainViewport;
		var edge = new Vector2(12f) * ImGuiHelpers.GlobalScale;
		using var font = ImRaii.PushFont(Ui.TitleMedium);
		var state = cue.State(here, cue.Size, facing, Player.IsMoving);
		StratCueArt.DrawSpot(dl, cue, state, here, screen, cue.Size, age, alpha);
		StratCueArt.DrawWords(dl, WithStay(WithTurn(cue, facing), here, age), state, here, screen, cue.Size, view.Pos + edge, view.Pos + view.Size - edge, alpha);
	}

	// The mark the countdown was up for.
	private double _stayedFor = double.MinValue;

	// For a melee at the boss: how long to stay there before going to the mark, then "Go" until you're there. As in XIVA. No countdown under a second.
	private StratCue WithStay(StratCue cue, Vector2 here, float age)
	{
		var world = StratReader.World;
		if (!world.You.Melee || cue.Free || _live is not { } live || Vector2.Distance(here, cue.At) <= MathF.Max(1f, cue.Size)
			|| Player.Object is not { } me || Svc.Targets.Target is not Dalamud.Game.ClientState.Objects.Types.IBattleNpc { IsDead: false, IsTargetable: true, BattleNpcKind: Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Combatant } boss)
		{
			return cue;
		}

		var until = StratMelee.Until(Svc.ClientState.TerritoryType, world.Phase, world.Clock);
		var hits = new WalkHits(StratReader.Flat(boss.Position), boss.HitboxRadius + me.HitboxRadius + 3f, until > 0f);
		var left = StratStay.StaysFor(cue, here, hits, StratMelee.HintOf(live) - age, live.Ends(world), until);
		var shown = _stayedFor == _cueSince;
		if (left > (shown ? 0f : 1f))
		{
			_stayedFor = _cueSince;
			return cue with { Text = $"Stay {MathF.Ceiling(left):0}: {cue.Text}" };
		}

		return shown ? cue with { Text = $"Go: {cue.Text}" } : cue;
	}

	// Where the facing must be exact: how far to turn, as you can't see a few degrees.
	private static StratCue WithTurn(StratCue cue, float facing)
	{
		if (!cue.Exact || cue.Look is not { } look)
		{
			return cue;
		}

		var turn = StratMap.Apart(look, facing);
		return cue with { Text = MathF.Abs(turn) <= cue.LookWithin ? $"{cue.Text}: right" : $"{cue.Text}: turn {MathF.Abs(turn):0}° {(turn > 0f ? "right" : "left")}" };
	}
}
