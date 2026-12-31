// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

// The boss a melee hits. Reach: how far from its middle a GCD still lands. AtBoss: real melee are in reach now (StratMelee).
internal readonly record struct WalkHits(Vector2 Boss, float Reach, bool AtBoss)
{
	public bool Lands(Vector2 from) => Vector2.Distance(from, Boss) <= Reach;
}

internal static class StratStay
{
	private const float Pace = 6f;
	private const float Early = 1f;
	private const float HintSpare = 1.2f;

	public static float StaysFor(StratCue cue, Vector2 me, WalkHits hits, float by, float ends, float until) =>
		!hits.AtBoss || !hits.Lands(me) || cue is not { Slides: false, Flows: false, Around: 0f, Lead: null, Pace: null, People: null, Pools: null, Avoid: null } ? 0f
			: MathF.Max(0f, MathF.Min(until, MathF.Min(by, ends) - (Vector2.Distance(me, cue.At) / Pace) - Early - HintSpare));
}
