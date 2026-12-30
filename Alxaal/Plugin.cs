using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using Alxaal.UI;

namespace Alxaal;

public sealed class Plugin : IDalamudPlugin
{
	private const string Command = "/alxaal";

	private readonly WindowSystem _windows = new("Alxaal");
	private readonly MainWindow _main;
	private readonly TeamWindow _team;
	private readonly FightMarks _marks = new();
	private readonly GameEvents _events;
	private DateTime _nextError;

	internal static Config Config { get; private set; } = new();

	public Plugin(IDalamudPluginInterface pluginInterface)
	{
		ECommonsMain.Init(pluginInterface, this);
		Config = pluginInterface.GetPluginConfig() as Config ?? new Config { SeenNews = NewsWindow.Notes };

		var preview = new PreviewWindow();
		_team = new TeamWindow();
		_main = new MainWindow(preview, _team);
		_windows.AddWindow(_main);
		_windows.AddWindow(preview);
		_windows.AddWindow(_team);
		_windows.AddWindow(new NewsWindow());

		Svc.Commands.AddHandler(Command, new CommandInfo(OnCommand)
		{
			HelpMessage = "Opens Alxaal. Also: roles (who has which role in the party), MT / OT / H1 / H2 / M1 / M2 / R1 / R2 (your own role), marks (turn the marks in fights on / off).",
		});

		Svc.PluginInterface.UiBuilder.Draw += OnDraw;
		Svc.PluginInterface.UiBuilder.OpenConfigUi += OpenMain;
		Svc.PluginInterface.UiBuilder.OpenMainUi += OpenMain;
		Svc.Framework.Update += OnUpdate;
		_events = new GameEvents();
		PartyPositionChat.Enable();
		StratReader.Enable();
	}

	public void Dispose()
	{
		PartyPositionChat.Disable();
		StratReader.Disable();
		_events.Dispose();
		Svc.Framework.Update -= OnUpdate;
		Svc.PluginInterface.UiBuilder.Draw -= OnDraw;
		Svc.PluginInterface.UiBuilder.OpenConfigUi -= OpenMain;
		Svc.PluginInterface.UiBuilder.OpenMainUi -= OpenMain;
		_ = Svc.Commands.RemoveHandler(Command);
		_windows.RemoveAllWindows();
		Config.Save();
		StratReader.Stop();
		StratCueTextures.Dispose();
		Ui.Dispose();
		ECommonsMain.Dispose();
	}

	private void OpenMain() => _main.IsOpen = true;

	private void OnDraw()
	{
		_marks.Draw();
		_windows.Draw();
	}

	private void OnUpdate(IFramework framework)
	{
		try
		{
			TeamRoles.Update();
			FightClock.Update();
			_team.Ask();
		}
		catch (Exception ex)
		{
			if (DateTime.Now >= _nextError)
			{
				_nextError = DateTime.Now.AddSeconds(10);
				Svc.Log.Error($"Following the fight failed: {ex}");
			}
		}
	}

	private void OnCommand(string command, string args)
	{
		var word = args.Trim();
		if (Array.Find(StratMap.Everyone, p => word.Equals(p.ToString(), StringComparison.OrdinalIgnoreCase)) is var role
			&& word.Equals(role.ToString(), StringComparison.OrdinalIgnoreCase))
		{
			SetRole(role);
			return;
		}

		switch (word.ToLowerInvariant())
		{
			case "":
				_main.Toggle();
				break;
			case "marks":
				Config.Marks = !Config.Marks;
				Config.Save();
				Svc.Chat.Print($"Alxaal: marks in fights are {(Config.Marks ? "on" : "off")}.");
				break;
			case "roles" or "role" or "team":
				_team.Toggle();
				break;
			default:
				Svc.Chat.PrintError($"Alxaal: \"{word}\" isn't a command. Use roles, marks, or a role such as H1.");
				break;
		}
	}

	private static void SetRole(PartyPosition role)
	{
		if (!Player.Available)
		{
			return;
		}

		var options = PartyPositions.Options(Player.Job);
		if (Array.IndexOf(options, role) < 0)
		{
			Svc.Chat.PrintError(options.Length == 0 ? $"Alxaal: {Player.Job} has no role." : $"Alxaal: {Player.Job} can't be {role}, only {string.Join(" or ", options)}.");
			return;
		}

		PartyPositions.Set(Player.Job, role);
		Svc.Chat.Print($"Alxaal: you are {role}.");
	}
}
