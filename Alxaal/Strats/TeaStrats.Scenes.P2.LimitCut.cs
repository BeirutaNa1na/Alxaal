// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P2 begins with Limit Cut (1256). The explosions come in pairs across from each other, go clockwise, then the middle, all of it twice.
internal static partial class TeaStrats
{
	private const string LimitCutScript = Scripts + "TEA_P2_Transition";

	// Where 1 to 8 stand: clockwise degrees from the group's own first explosion, and yalms from the middle.
	private static readonly (string Title, float[] Spots)[] Cuts =
	[
		("1 2 5 6 follow the explosion between west and northeast, 3 4 7 8 the one across", [-15f, 12.5f, -10f, 13.5f, -15f, 12.5f, -10f, 13.5f, -13f, 15.6f, -8f, 16.4f, -13f, 15.6f, -8f, 16.4f]),
		("1 looks clockwise so the cone misses the party", [88f, 11.6f, 66f, 13.6f, 88f, 13.6f, 80f, 14.4f, 78f, 18f, 72f, 18.2f, 83f, 17.2f, 75f, 17f]),
		("2 stays behind Cruise Chaser and takes the dash, everyone else goes on", [116f, 18.2f, 69f, 14.1f, 127f, 13.6f, 112f, 13.6f, 108f, 18f, 101f, 18.2f, 122f, 18.2f, 114f, 18.2f]),
		("3 looks clockwise", [134f, 17.2f, 126f, 17.2f, 134f, 13.7f, 114f, 14f, 133f, 13.6f, 124f, 14f, 126f, 18.2f, 118f, 18.2f]),
		("4 takes the dash", [172f, 16.6f, 165f, 16.6f, 170f, 16.6f, 115f, 14f, 180f, 13.6f, 164f, 13.8f, 163f, 17f, 156f, 16f]),
		("5 looks clockwise", [212f, 18f, 206f, 18f, 221f, 17.4f, 214f, 17.4f, 219f, 13.7f, 199f, 14f, 220f, 13.6f, 210f, 14.4f]),
		("6 takes the dash", [244f, 16.6f, 237f, 17.5f, 269f, 16.8f, 262f, 16.8f, 252f, 15.2f, 202f, 14f, 266f, 13.6f, 255f, 14.6f]),
		("7 looks clockwise", [289f, 16.6f, 296f, 18f, 308f, 18.2f, 301f, 18.2f, 306f, 18.2f, 279f, 18f, 314f, 13.8f, 291f, 14.2f]),
		("8 takes the dash, everyone else goes to the middle", [0f, 1.6f, 90f, 1.6f, 20f, 3.4f, 70f, 3.4f, 180f, 1.6f, 270f, 1.6f, 120f, 3.4f, 291f, 14.4f]),
	];

	private static StratScene LimitCutScene(Random random)
	{
		var way = random.Next(4) switch { 0 => 270f, 1 => 315f, 2 => 0f, _ => 45f };
		var order = random.Shuffled(Everyone);
		int Number(PartyPosition p) => Array.IndexOf(order, p) + 1;
		float Group(int number) => number is 1 or 2 or 5 or 6 ? way : way + 180f;
		Vector2 Spot(int cut, int number)
		{
			var spots = Cuts[cut].Spots;
			return At(Group(number) + spots[(number - 1) * 2], spots[((number - 1) * 2) + 1]);
		}

		var start = new StratStep("Read your number, then everyone into the middle", p => Near(Center, p));
		var steps = new List<StratStep> { start };
		for (var i = 0; i < Cuts.Length; i++)
		{
			var cut = i;
			steps.Add(new StratStep(Cuts[i].Title, p => Spot(cut, Number(p))));
		}

		// The explosion that comes in each step: a pair by its degrees, or the middle.
		float?[] next = [45f, 135f, null, 0f, 45f, 90f, 135f, null];
		for (var i = 0; i < next.Length; i++)
		{
			var step = steps[i + 1];
			if (next[i] is { } at)
			{
				step.Draw(Circle(StratTone.Danger, At(way + at, 14f), 10f), Circle(StratTone.Danger, At(way + at + 180f, 14f), 10f));
			}
			else
			{
				step.Draw(Circle(StratTone.Danger, Center, 10f));
			}
		}

		steps[1].Draw(Circle(StratTone.Shown, At(way, 14f), 10f), Circle(StratTone.Shown, At(way + 180f, 14f), 10f));

		// Cruise Chaser comes behind an odd number and swings where it looks, then dashes through the next one.
		var chaser = Center;
		for (var number = 1; number <= 8; number++)
		{
			var step = steps[number + 1];
			var spot = Spot(number, number);
			if (number % 2 == 1)
			{
				var bearing = Bearing(Center, spot);
				chaser = At(bearing - 12f, Vector2.Distance(Center, spot) + 0.2f);
				step.Draw(Fan(StratTone.Cone, chaser, bearing + 90f, 90f, 25f), Marker(StratTone.Boss, chaser, "CC"));
				var from = chaser;
				step.Layout("P2 Transition CC Cleaves", (me, m) =>
				{
					// It only draws for whoever is within 6 yalms of him.
					if (Vector2.Distance(step.Spots[me], from) <= 6f)
					{
						m.Add(Wedge(0xFF0000, from, bearing + 90f, 90f, 34f));
					}
				});
				chaser = spot;
			}
			else
			{
				step.Draw(Line(StratTone.Cone, chaser, chaser + (Vector2.Normalize(spot - chaser) * 45f), 5f), Marker(StratTone.Boss, chaser, "CC"));
			}
		}

		for (var i = 0; i < steps.Count; i++)
		{
			var step = steps[i];

			// Each number goes once its hit is over.
			var gone = i - 1;
			step.Hold(p => $"{Number(p)}");
			step.Layout("P2 Transition LC Numbers", (_, m) =>
			{
				foreach (var p in Everyone)
				{
					if (Number(p) >= gone)
					{
						m.Add(Words(p, $"{Number(p)}", size: 2f));
					}
				}
			});
		}

		for (var i = 0; i < next.Length; i++)
		{
			var at = next[i];
			var (label, spot) = i switch { 0 => (0, 0f), 1 => (1, 90f), 2 or 3 or 4 => (3, 135f), 5 or 6 => (5, 45f), _ => (7, 135f) };
			steps[i + 1].Script(LimitCutScript, (me, m) =>
			{
				foreach (var side in (float[])[0f, 180f])
				{
					if (at is { } pair)
					{
						m.Add(Ring(0xFF0000, At(way + pair + side, 14f), 10f) with { Fill = Filled });
					}

					if (label > 0)
					{
						var mark = Ring(0xFF0000, At(way + spot + side, 14f), 1f, $"{label}") with { Size = 2f, Fill = Filled };
						m.Add(Number(me) == label ? mark.Led() : mark);
					}
				}

				if (at is null)
				{
					m.Add(Ring(0xFF0000, Center, 10f) with { Fill = Filled });
				}
			});
		}

		return new StratScene("P2 Limit Cut", steps)
			.Case("First explosions", $"{Point(way)} and {Point(way + 180f).ToLowerInvariant()}")
			.Case("Your number", p => $"{Number(p)}");
	}
}
