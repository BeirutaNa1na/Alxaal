using Dalamud.Configuration;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using Alxaal.UI;

namespace Alxaal;

public sealed class Config : IPluginConfiguration
{
	public int Version { get; set; } = 1;

	public GameTheme Theme = GameTheme.Dark;

	/// <summary>Whether spots are marked in the fight.</summary>
	public bool Marks = true;

	public DmuStratPicks Dmu = new();
	public FruStratPicks Fru = new();
	public TopStratPicks Top = new();
	public DsrStratPicks Dsr = new();
	public TeaStratPicks Tea = new();
	public UwuStratPicks Uwu = new();
	public UcobStratPicks Ucob = new();

	/// <summary>The position picked on each job.</summary>
	public Dictionary<Job, PartyPosition> Positions = [];

	/// <summary>Who had which position in the last parties.</summary>
	public List<SavedTeam> Parties = [];

	/// <summary>The version whose news this player has seen.</summary>
	public string SeenNews = string.Empty;

	public void Save() => Svc.PluginInterface.SavePluginConfig(this);
}

/// <summary>Eight players from MT to R2, and the job each was on.</summary>
public sealed class SavedTeam
{
	public string[] Players = [];
	public Job[] Jobs = [];
}
