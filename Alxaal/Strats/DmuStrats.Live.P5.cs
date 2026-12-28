// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's marks for P5's Chaotic Flood and Celestriad. The other steps of P5 are with the rest of the fight.
internal static partial class DmuStrats
{
	private const uint FloodLane = 49539;
	private const uint ChoiceOut = 49742;
	private const uint ChoiceIn = 49743;

	// How a tower looks while it waits for its two players.
	private const uint TowerLit = 16;

	// Fire, ice and lightning: the towers, and the debuffs they leave.
	private static readonly uint[] TriadTowers = [2015294, 2015295, 2015296];
	private static readonly uint[] TriadDebuffs = [2902, 2903, 2998];

	/// <summary>
	/// Each pair of lanes covers the side of the one next to the middle. The first two pairs leave one way free, and the last two the
	/// way across from it, so the whole path is known once the second pair is there.
	/// </summary>
	private static StratCue? Flood(StratWorld w)
	{
		var lanes = w.Started(FloodLane);
		var near = lanes.FindAll(static l => Vector2.Distance(l.At, Center) < 10f);
		if (near.Count < 2)
		{
			return null;
		}

		var (one, two) = (Vector2.Normalize(near[0].At - Center), Vector2.Normalize(near[1].At - Center));
		Vector2[] ways = [-one - two, one - two, one + two];

		// The second wave hits 7 seconds after the first lanes appear and the third a second later. You move after each, and the mark
		// is there half a second before.
		var since = w.Clock - near[0].Start;
		var now = since < 6.5f ? 0 : since < 7.5f ? 1 : 2;
		return new(Center + (Vector2.Normalize(ways[now]) * FloodDistance), FloodWords(Array.ConvertAll(ways[now..], static way => (int)MathF.Round(Bearing(Center, Center + way) / 90f) % 4)));
	}

	/// <summary>
	/// The elements keep their thirds of the circle. From the debuff you begin with you go one third clockwise for each set, and are back
	/// at your own for the last; who has none takes the second of the two towers that are the same.
	/// </summary>
	private static StratCue? Triad(StratWorld w)
	{
		// The next towers light up as the last ones go off; the ring or circle comes a moment later.
		var set = w.Clock < 99.9f ? 0 : w.Clock < 106f ? 1 : 2;
		if (w.Keep<float>($"triad {set}", w => TriadTower(w, set)) is not { } way)
		{
			return null;
		}

		var begun = set == 0 ? 93f : 105f;
		bool? outside = set == 1 ? null : w.Began(ChoiceOut, begun) ? true : w.Began(ChoiceIn, begun) ? false : null;
		return new(At(way, SoakDistance(outside)), SoakWords(outside));
	}

	/// <summary>The way to your tower of this set, from what is lit now. Null: not known yet.</summary>
	private static float? TriadTower(StratWorld w, int set)
	{
		var towers = w.Objects.FindAll(static o => TriadTowers.Contains(o.Id));
		if (w.Keep<int>("triad", StartElement) is not { } own || towers.Count < 9)
		{
			return null;
		}

		var lit = towers.FindAll(static t => t.State == TowerLit);
		var none = own == TriadTowers.Length;
		var third = -1;
		if (none)
		{
			for (var i = 0; i < 3; i++)
			{
				if (lit.FindAll(t => Third(t) == i).Count > 1)
				{
					third = i;
				}
			}
		}
		else
		{
			third = (Third(towers.Find(t => t.Id == TriadTowers[own])) + set + 1) % 3;
		}

		var choices = lit.FindAll(t => Third(t) == third).ConvertAll(static t => Bearing(Center, t.At));
		choices.Sort();
		return choices.Count > (none ? 1 : 0) ? choices[none ? 1 : 0] : null;

		static int Third(StratObject tower) => (int)(Bearing(Center, tower.At) / 120f);

		// Everyone's debuffs come at once: with none on you, the others show that they're there.
		static int? StartElement(StratWorld w)
		{
			if (w.Clock > 99f || w.Party.FindAll(static p => Array.Exists(TriadDebuffs, p.Statuses.ContainsKey)).Count < 4)
			{
				return null;
			}

			var mine = Array.FindIndex(TriadDebuffs, w.You.Statuses.ContainsKey);
			return mine < 0 ? TriadTowers.Length : mine;
		}
	}
}
