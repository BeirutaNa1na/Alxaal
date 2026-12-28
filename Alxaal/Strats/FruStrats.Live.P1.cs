// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's marks for P1.
internal static partial class FruStrats
{
	private const uint FatebreakerImage = 17820;
	private const uint HaloOfFlame = 17821;
	private const uint HaloOfLevin = 17822;

	// How an image looks that will hit its lane.
	private const byte RaisedSword = 4;

	/// <summary>On whoever has a tether of Bound of Faith.</summary>
	private const uint FaithPrey = 1051;

	private readonly record struct FaithTurn(int Side, int Lane, int Round, bool Fire);

	/// <summary>Burnt Strike's towers: how many players each takes from north to south, and which side they're on.</summary>
	private readonly record struct FaithTowers(int North, int Middle, int South, float Side);

	private static List<StratLive> LiveP1(bool na)
	{
		const string Phase = "P1";
		const string Break = "P1 Cyclonic Break";
		const string Faith = "P1 Fall of Faith";
		const string Towers = "P1 Towers";
		const string Utopian = "P1 Utopian Sky";

		// Aimed: when the first cones go to where everyone stands. They hit 0.6s later, but by then all have moved on; the others follow
		// 2, 4 and 6 seconds after it. A mark comes a moment before, as nobody moves at once.
		static List<StratLive> Cones(float since, float aimed, uint pairs, uint spread)
		{
			const float Early = 0.45f;
			StratLive Cone(int cone, float from, float to) => new(Break, $"Cone {cone + 1}", Phase, from, to, w =>
				Which(w, aimed - 12f, pairs, spread) is { } paired ? new(BreakSpot(w.Position, cone, paired, since > 10f), BreakWords(cone, paired))
				: cone == 0 && since < 10f ? new(BreakSpot(w.Position, 0, true), BreakWords(0, true)) : null);
			return [Cone(0, since, aimed - Early), Cone(1, aimed - Early, aimed + 2.1f - Early), Cone(2, aimed + 2.1f - Early, aimed + 4.1f - Early), Cone(3, aimed + 4.1f - Early, aimed + 6.1f)];
		}

		// Three of the eight images raise their sword, each hits the lane through the middle it stands in. Null: not raised yet.
		static float? SafeLane(StratWorld w) => w.Keep<float>("safe lane", static w =>
		{
			var raised = w.Objects.FindAll(static o => o.Id == FatebreakerImage && o.Form == RaisedSword).ConvertAll(static o => Eighth(Bearing(Center, o.At)) % 180f);
			return raised.Count == 3 ? Array.Find([0f, 45f, 90f, 135f], lane => !raised.Contains(lane)) : null;
		});

		StratCue? Lane(StratWorld w) => SafeLane(w) is { } lane && Which(w, 30f, 40154, 40155) is { } fire
			? new(UtopianSpot(na, w.Position, lane, fire), fire ? "Safe lane: stack" : "Safe lane: spread")
			: null;

		// How the party finds the lane without Alxaal: whoever's image raises its sword walks in, then whoever sees the player across walk in. The
		// two who still stand at the wall have the safe one.
		StratCue? Clones(StratWorld w)
		{
			if (SafeLane(w) is not { } lane)
			{
				return null;
			}

			var start = UtopianStart(w.Position);
			var way = Eighth(Bearing(Center, start));
			var own = w.Keep("own sword", w => w.Objects.Exists(o => o.Id == FatebreakerImage && o.Form == RaisedSword
				&& MathF.Abs(MathF.IEEERemainder(Bearing(Center, o.At) - way, 360f)) < 20f) ? true : (bool?)false) == true;
			var then = Compass[(int)(Eighth(Bearing(Center, UtopianSpot(na, w.Position, lane, true))) / 45f) % 8];
			return way % 180f == lane ? new(start, "Stay: this lane is safe")
				: own ? new(At(way, 6f), $"Your clone: walk in, then {then}")
				: w.Clock < 42.2f ? new(start, "Watch the player across")
				: new(At(way, 6f), $"Across walked in: walk in, then {then}");
		}

		// The side whose small halos only hit where they stand: those of the other element than the image's own.
		static float? HaloSide(StratWorld w) => w.Keep<float>("halo side", static w =>
		{
			if (Which(w, 55f, 40150, 40151) is not { } fire)
			{
				return null;
			}

			var small = w.Objects.FindAll(o => o.Id == (fire ? HaloOfLevin : HaloOfFlame) && MathF.Abs(o.At.X - 100f) > 12f);
			return small.Count == 0 ? null : small[0].At.X > 100f ? 1f : -1f;
		});

		// Which half everyone goes to for the stacks, once both are known.
		bool? North(StratWorld w) => w.Keep<bool>("heavens north", w =>
		{
			var marked = w.Party.FindAll(static p => p.Statuses.ContainsKey(FaithPrey));
			return marked.Count == 2 && w.Clock > 64f ? HeavensNorth(na, w.Practice, w.Position, w.PositionOf(marked[0]), w.PositionOf(marked[1])) : null;
		});

		// The first line goes through the middle from west to east and gets wide. Until it's over everyone waits in the middle of the half
		// they start in, as in kills: that shows who is marked, and so who has to swap.
		StratCue? FirstLine(StratWorld w)
		{
			var north = Math.Abs(MathF.IEEERemainder(Clock(w.Position), 360f)) < 100f && w.Position != OT;
			return new(Off(0f, north ? -13f : 13f), North(w) is not { } to ? north ? "North: out of the line" : "South: out of the line"
				: to == north ? "Wait, then your side" : $"Wait, then swap {(to ? "north" : "south")}");
		}

		StratCue? Heavens(StratWorld w, float x, float z, string text) =>
			HaloSide(w) is { } side && North(w) is { } north ? new(Off(side * x, north ? -z : z), $"{(north ? "North" : "South")}: {text}") : null;

		// Which side and place you have, by your tether or by who has none; and whose turn it is on that side.
		FaithTurn? Turn(StratWorld w)
		{
			var ties = w.Tied(90f, FireTether, LightningTether);
			var mine = ties.FindIndex(t => t.To == w.You.Id);
			int side, place;
			if (mine >= 0)
			{
				(side, place) = (mine % 2, -1);
			}
			else if (ties.Count == 4 && w.Keep("no tether", w => w.Whoever<int>(who =>
				Array.IndexOf(Array.FindAll(FaithOrder(na), p => !ties.Exists(t => t.To == who(p).Id)), w.Position))) is { } free and >= 0)
			{
				(side, place) = (free / 2, free % 2);
			}
			else
			{
				return null;
			}

			var round = w.Clock > (side == 0 ? 107.6f : 110.7f) ? 1 : 0;
			var front = (round * 2) + side;
			if (ties.Count <= front)
			{
				return null;
			}

			var fire = ties[front].Id == FireTether;
			return new(side, place < 0 ? mine / 2 == round ? 0 : 1 : fire ? 1 : 2 + place, round, fire);
		}

		StratCue? AtFaith(StratWorld w, int round) =>
			Turn(w) is { } turn && turn.Round == round ? new(FaithSpot(na, turn.Side, turn.Lane), FaithWords(turn.Lane, turn.Fire)) : null;

		static FaithTowers? Found(StratWorld w)
		{
			var counts = new int[3];
			var side = 0f;
			foreach (var cast in w.Casts)
			{
				var count = cast.Action switch { 40131 or 40135 => 1, 40122 or 40125 => 2, 40123 or 40126 => 3, 40124 or 40127 => 4, _ => 0 };
				if (count > 0)
				{
					counts[cast.At.Y < 96f ? 0 : cast.At.Y < 104f ? 1 : 2] = count;
					side = cast.At.X > 100f ? 1f : -1f;
				}
			}

			return counts.Contains(0) ? null : new(counts[0], counts[1], counts[2], side);
		}

		StratCue? Strike(StratWorld w, bool second)
		{
			if (w.Keep("towers", Found) is not { } towers || Which(w, 130f, 40133, 40129) is not { } wide)
			{
				return null;
			}

			var lane = TowerLanes(na, [towers.North, towers.Middle, towers.South]).GetValueOrDefault(w.Position, 1);
			return new(StrikeSpot(na, w.Position, lane, towers.Side, wide, second), StrikeWords(second, wide)) { Throw = second && !wide ? StrikeThrow(StrikeSpot(na, w.Position, lane, towers.Side, wide, second)) : null };
		}

		StratCue? InTower(StratWorld w)
		{
			if (w.Keep("towers", Found) is not { } towers)
			{
				return null;
			}

			var tank = IsTank(w.Position);
			var lane = TowerLanes(na, [towers.North, towers.Middle, towers.South]).GetValueOrDefault(w.Position, 1);
			return new(tank ? StrikeSpot(na, w.Position, 1, towers.Side, false, false) : TowerAt(lane, towers.Side), TowerWords(na, tank));
		}

		return
		[
			.. Cones(2f, 15.05f, 40144, 40148),
			new("P1 Powder Mark Trail", "Explosion", Phase, 34f, 41.8f, static w => new(UtopianStart(w.Position), PowderWords(w.Position))),
			// A tank's mark goes off at 41.2 where everyone still stands.
			new(Utopian, "Clones", Phase, 41.2f, 44.8f, Clones),
			new(Utopian, "Lane", Phase, 44.8f, 51.2f, Lane),
			.. Cones(51.2f, 57.1f, 40329, 40330).ConvertAll(static cone => cone with { From = cone.Key == "Cone 1" ? 49.6f : cone.From, If = w => w.Clock >= 51.2f || w.Start > 45f }),
			// The line lands at 66.8, and whoever swaps must be across before the next one at 71.2.
			new(Utopian, "First line", Phase, 62.8f, 66.4f, FirstLine),
			new(Utopian, "Your side", Phase, 66.4f, 71.3f, w => Heavens(w, 7f, 12f, "next to the line")),
			new(Utopian, "Knockback", Phase, 71.3f, 73.6f, w => Heavens(w, 1.5f, 6f, "knockback from here") is { } cue ? cue with { Throw = StrikeThrow(cue.At) } : null),
			new(Utopian, "Stacks", Phase, 75.3f, 80f, w => Heavens(w, 5.5f, 4.5f, "stack")),
			// One line, in the order that gives the sides.
			new(Faith, "Line up", Phase, 87f, 96f, w => new(FaithLine(na, w.Position), "Line up")),
			new(Faith, "First", Phase, 96f, 110.7f, w => AtFaith(w, 0)),
			new(Faith, "Second", Phase, 107.6f, 115.8f, w => AtFaith(w, 1)),
			new(Towers, "Line", Phase, 136.3f, 142.35f, w => Strike(w, false)),
			new(Towers, "After", Phase, 142.35f, 144.5f, w => Strike(w, true)),
			new(Towers, "Towers", Phase, 144.5f, 147.9f, InTower),
			StratLive.Idle(Faith, "Back", Phase, 116.4f, 136.3f, static w => IsTank(w.Position) ? null : Near(Off(0f, 4.5f), w.Position)),
		];
	}
}
