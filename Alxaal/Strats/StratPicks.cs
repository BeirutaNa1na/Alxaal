// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

// Whose Party Finder strats a party runs.
public enum StratRegion : byte
{
	NA,
	EU,
}

// The strats a party runs in one fight, as picked in the Strats window. Saved with the settings.
public abstract class StratPicks
{
	public StratRegion Region { get; set; } = StratRegion.EU;

	// The data centre's region the picks were last started from: a visit to another one starts them over.
	public StratRegion? Home { get; set; }

	// Whether the other picks (of the same fight) are the same strats.
	public abstract bool Same(StratPicks other);

	public StratPicks Copy() => (StratPicks)MemberwiseClone();
}
