namespace Alxaal.Engine;

/// <summary>Preview steps where nobody has to go anywhere, so none is marked "Your spot". By their mechanic: its other steps have words of their own.</summary>
internal static class IdleSteps
{
	// Tools/sync_from_xiva.py checks that XIVA still has these.
	private static readonly HashSet<string> Mechanics =
	[
		"P1 Graven Image 3",
		"P3 Decisive Battle",
		"P3 Stomp-a-Mole",
		"P4 Grand Cross",
		"P1 Shining Blade",
		"P4 Blue Screen",
		"P6 Magic Number",
		"P1 Feather Rain",
		"P1 Mesohigh",
		"P4 Limit breaks",
	];

	public static bool Has(StratMechanic mechanic) => Mechanics.Contains(mechanic.Title);
}
