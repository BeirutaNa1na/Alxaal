// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using ECommons.Logging;
using ECommons.Reflection;

namespace Alxaal.Strats;

// Reads AsuMech's practice runs. Changes nothing there.
internal static class AsuMechLink
{
	// AsuMech may be reloaded at any time: its object is looked up again this often.
	private const long LookUpEvery = 2000;

	private static object? _game;
	private static long _gameReadAt;
	private static bool _looksFailed;

	// The statuses of AsuMech's enemies by its own list. One it gives an enemy that the game is still making never gets there: the awakened one of Ifrit's four clones doesn't glow, and nothing else
	// tells which it is (recording 2026-12-29, VPR).
	public static void ReadStatuses(Dictionary<uint, IReadOnlyList<(ushort Id, ushort Stacks, float Left)>> into)
	{
		into.Clear();
		if (_looksFailed)
			return;

		try
		{
			var now = Environment.TickCount64;
			if (_gameReadAt == 0 || now - _gameReadAt > LookUpEvery)
				(_game, _gameReadAt) = (Game(), now);

			if (_game is not { } game)
				return;

			foreach (var child in (System.Collections.IEnumerable)PluginReflection.Get<object>(PluginReflection.Get<object>(game, "World"), "Children"))
			{
				if (child.GetType().Name == "SimEnemy"
					&& PluginReflection.Get(child, "ActiveStatusSnapshot") is IReadOnlyList<(ushort Id, ushort Stacks, float Left)> { Count: > 0 } statuses
					&& PluginReflection.Get(child, "EntityId") is uint and not 0 and var entity)
					into[entity] = statuses;
			}
		}
		catch (Exception ex)
		{
			_looksFailed = true;
			into.Clear();
			PluginLog.Warning($"[AsuMechLink] AsuMech's enemies can't be read, so marks that go by how one looks may be wrong there: {ex}");
		}
	}

	private static object? Game() => PluginReflection.IsLoaded("AsuMech") && DalamudReflector.TryGetDalamudPlugin("AsuMech", out var plugin, true, true)
		? PluginReflection.Read(plugin.GetType(), null, "Game") : null;

	private static bool _startFailed;

	// The part that is being played, and whether it goes straight on from the one before.
	public static (bool GoesOn, string Part)? RunStart()
	{
		if (_startFailed)
			return null;

		try
		{
			if (Game() is not { } game || PluginReflection.Get(game, "ActiveScenario") is not { } scenario)
				return null;

			var goesOn = PluginReflection.Get(PluginReflection.Get<object>(game, "World"), "Continued") is true;
			return (goesOn, $"{scenario.GetType().FullName} {scenario.GetType().GetProperty("SelectedSection")?.GetValue(scenario)}");
		}
		catch (Exception ex)
		{
			_startFailed = true;
			PluginLog.Warning($"[AsuMechLink] AsuMech's part can't be read, so each one starts with a real pull's cooldowns only once its place is known: {ex.Message}");
			return null;
		}
	}

	private static PracticeRun? _run;
	private static long _runReadAt;
	private static bool _runFailed;

	// The run that is on, or null without one. Only names are kept, so AsuMech can be unloaded.
	public static PracticeRun? Run(uint territory)
	{
		var now = Environment.TickCount64;
		if (_runFailed || (_runReadAt != 0 && now - _runReadAt < LookUpEvery))
			return _run;

		_runReadAt = now;
		_run = null;
		try
		{
			_run = ReadRun(territory);
		}
		catch (Exception ex)
		{
			_runFailed = true;
			PluginLog.Warning($"[AsuMechLink] AsuMech's strat and role can't be read, so Alxaal can't warn when they differ from its own: {ex.Message}");
		}

		return _run;
	}

	private static PracticeRun? ReadRun(uint territory)
	{
		if (Game() is not { } game || PluginReflection.Get(game, "ActiveScenario") is not { } scenario || PluginReflection.Get(game, "ActiveStrat") is not { } strat)
			return null;

		// Through the interfaces: a strat without a group doesn't have that property itself.
		var assembly = game.GetType().Assembly;
		var listed = assembly.GetType("AsuMech.Core.Game.Ai.IScenarioAi", true)!;
		var (na, eu) = (false, false);
		foreach (var other in (System.Collections.IEnumerable)PluginReflection.Read(assembly.GetType("AsuMech.Scenarios.IScenario", true)!, scenario, "AiStrats")!)
		{
			var whose = Whose(other);
			(na, eu) = (na || whose == BotStrat.NA, eu || whose == BotStrat.EU);
		}

		var party = PluginReflection.Get<object>(PluginReflection.Get<object>(game, "World"), "Party");
		return new(NameOf(strat), Whose(strat), na, eu, PracticeStrat.Seat(PluginReflection.Get(party, "PlayerRole")?.ToString()));

		string NameOf(object ai) => (string)PluginReflection.Read(listed, ai, "Name")!;
		BotStrat Whose(object ai) => PracticeStrat.Of(territory, NameOf(ai), (string?)PluginReflection.Read(listed, ai, "Group"));
	}

	// Lets go of AsuMech once the marks stop, so that it can be unloaded.
	public static void ForgetGame() => (_game, _gameReadAt) = (null, 0);
}
