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

	// Takes over what a Party Finder text never says from the picks before.
	public virtual void KeepUnsaid(StratPicks old)
	{
	}

	// Whose spots a player on the party's list takes in these strats: one of the eight positions the spots are written for. job and partner: the rows of their job and of the one on the other half of
	// the pair (null: not known).
	public virtual PartyPosition Seat(PartyPosition listed, uint job, uint? partner) => listed;

	// What the strats themselves call those spots.
	public virtual PartyPosition NameOf(PartyPosition seat) => seat;

	// The same strats with the ranged and the caster the other way round. Null: no such choice in this fight.
	public virtual StratPicks? OtherRanged() => null;

	public StratPicks Copy() => (StratPicks)MemberwiseClone();
}
