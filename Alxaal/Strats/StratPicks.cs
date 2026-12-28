// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

/// <summary>Whose Party Finder strats a party runs.</summary>
public enum StratRegion : byte
{
	NA,
	EU,
}

/// <summary>The strats a party runs in one fight, as picked in the Strats window. Saved with the settings.</summary>
public abstract class StratPicks
{
	public StratRegion Region { get; set; } = StratRegion.EU;

	/// <summary>The data centre's region the picks were last started from: a visit to another one starts them over.</summary>
	public StratRegion? Home { get; set; }

	/// <summary>Whether the other picks (of the same fight) are the same strats.</summary>
	public abstract bool Same(StratPicks other);

	public StratPicks Copy() => (StratPicks)MemberwiseClone();
}
