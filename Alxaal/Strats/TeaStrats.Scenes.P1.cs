// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// P1: Living Liquid. Everything turns with the side that has no tornado, which counts as north.
internal static partial class TeaStrats
{
	private const uint ThrottleStatus = 700;

	// From the middle with the side without a tornado as north: MT, OT, H1, H2, M1, M2, R1, R2. The marks in the fight use them too.
	private static readonly float[] SplitSpots = [-9.4f, 15.9f, 3.4f, -13.4f, -3f, -8f, 9.7f, 9.3f, 0f, -1.8f, 1.9f, -0.1f, 13.5f, -9.3f, -12.4f, -8.8f];
	private static readonly float[] DodgeSpots = [-8.1f, 10.1f, 3.4f, -13.4f, -3f, -8f, 9.7f, 9.3f, 0f, -1.8f, 1.9f, -0.1f, 9.5f, -7.8f, -9.5f, -7.8f];
	private static readonly float[] DollSpots = [-8.9f, 14.6f, -7.6f, 8.9f, -3f, -8f, 9.7f, 9.3f, -5f, 1.7f, 3.8f, 4.9f, 13.2f, -8.8f, -12.5f, -8.7f];
	// H2 when it goes with the bosses, as in 21 of 24 kills: near the middle first, with them from the first wave until they move in.
	private static readonly Vector2 HealerMiddle = new(-1.6f, 0.9f);
	private static readonly Vector2 HealerWithBosses = new(-8.2f, 8.7f);

	private static readonly float[] DollHold = [0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3f, -9f, 3f, -9f, 9.4f, -7f, -9.8f, -7.4f];
	private static readonly float[] BusterSpots = [3f, 2.7f, -2.7f, 2.2f, -1.9f, -6.9f, 1.1f, -6.3f, -1.4f, -3.3f, 1f, -3.5f, 2.9f, -5f, -3.4f, -5f];
	private static readonly float[] LineSpots = [0f, 3.9f, 0f, 3f, 0.3f, -4.9f, -0.2f, -3.5f, 0.1f, -4.2f, 0.2f, -3.8f, -0.3f, -5.2f, 0.2f, -4.6f];
	private static readonly float[] MeleeSpots = [2.5f, 2.3f, -2.4f, 2.2f, -5f, -8f, 4.7f, -7.9f, -2.9f, 0.3f, 2.9f, 0.3f, 8.6f, -4.1f, -8.6f, -4.1f];
	private static readonly float[] RangedSpots = [3.5f, 3.7f, -3.7f, 3.7f, -1.9f, -2.6f, 2.1f, -2.3f, -5.4f, 4.7f, 5.4f, 5.1f, 3.7f, -0.5f, -3.6f, -0.5f];
	private static readonly float[] DrainageSpots = [4.1f, 3.7f, -4f, 3.8f, -0.9f, -4.9f, 1.3f, -4.6f, -2.1f, -4.4f, 1.9f, -5.2f, 1f, -6.2f, -0.5f, -6.2f];
	private static readonly float[] ThrottleSpots = [-0.3f, -6.9f, 0f, -3.7f, -0.2f, -5.3f, 0.1f, 5.9f, -0.4f, 2.6f, 0.1f, 7.1f, -0.1f, 4.3f, -0.1f, -8.5f];
	private static readonly float[] SecondMelee = [2.4f, -3.6f, -3.3f, -0.3f, -5.5f, -8.7f, -6.7f, 9.3f, -0.1f, 3.3f, 3.1f, -0.2f, 9.3f, 6.7f, -9.3f, -6.7f];
	private static readonly float[] SecondRanged = [5f, -5.6f, -4.1f, 2.9f, -2f, -3.3f, 0.2f, 2.3f, 2.3f, 5f, 7.1f, -3.4f, 2.8f, 0.9f, -3.3f, -0.7f];
	private static readonly float[] SecondTornado = [4.3f, -8.7f, -9.3f, 6.7f, -2f, -3.3f, 0.2f, 2.3f, 6.7f, 9.3f, 9.3f, -6.7f, 2.8f, 0.9f, -3.3f, -0.7f];
	private static readonly float[] BeforeHand = [-0.6f, -16f, -4.5f, 5f, 2f, -3f, 0.5f, -1.5f, 4f, 0f, -1f, -3f, 1f, -4f, 3f, -1.5f];
	private static readonly float[] ApartSpots = [11.6f, -12.2f, -11.4f, 11f, -2f, -1f, 0.6f, 2.3f, 6.2f, -8.6f, 8.6f, -6.2f, 3.1f, 0.4f, -4f, 2f];

	/// <summary>Which quarter, clockwise from the side without a tornado, has a position's doll.</summary>
	private static int DollOrder(PartyPosition p) => p switch { R1 => 0, M2 => 1, M1 => 2, _ => 3 };

	// West, east and south of the open side.
	private static Vector2 Tornado(int i, float way) => Turn(i switch { 0 => Off(-15f, 0f), 1 => Off(15f, 0f), _ => Off(0f, 15f) }, way);

	private static float OpenSide(Random random) => random.Next(4) * 90f;

	private static void Tornadoes(StratStep step, float way, StratWhen when = StratWhen.Always)
	{
		for (var i = 0; i < 3; i++)
		{
			step.Draw(Circle(StratTone.Danger, Tornado(i, way), 7.6f) with { When = when });
		}
	}

	private static void Liquid(StratStep step, float way, float x, float z, float handX, float handZ) => step.Draw(
		Marker(StratTone.Boss, Turn(Off(x, z), way), "Liquid"),
		Marker(StratTone.Boss, Turn(Off(handX, handZ), way), "Hand"));

	/// <summary>Living Liquid's five waves: at the four closest and where it looks.</summary>
	private static void Waves(StratStep step, Vector2 from, float looks, StratWhen when, params ReadOnlySpan<PartyPosition> hit)
	{
		foreach (var p in hit)
		{
			step.Draw(Wave(from, step, p, when));
		}

		step.Draw(Fan(StratTone.Cone, from, looks, 30f) with { When = when });
	}

	private static void Sluices(StratStep step, StratStep at, StratWhen when, params ReadOnlySpan<PartyPosition> on)
	{
		foreach (var p in on)
		{
			step.Draw(Circle(step == at ? StratTone.Spread : StratTone.Danger, at.Spots[p], 5f) with { When = when, On = step == at ? p : null });
		}
	}

	private static float[] WithHealer(TeaStratPicks picks, float[] spots, Vector2 healer)
	{
		if (!picks.DollHealerWithBosses)
		{
			return spots;
		}

		var changed = (float[])spots.Clone();
		changed[2 * (int)H2] = healer.X;
		changed[(2 * (int)H2) + 1] = healer.Y;
		return changed;
	}

	private static StratScene CascadeScene(TeaStratPicks picks, Random random)
	{
		var way = OpenSide(random);
		var stack = Turned("Under Living Liquid until the tornadoes are there", way, 0f, -4f, 0f, 3.3f, 3.3f, 4.5f, -3.7f, 3.9f, -3f, 1.5f, 2.8f, 1.2f, -1.6f, 4.8f, 1.1f, 4.9f);
		var split = Turned("The side without a tornado is north. MT pulls Living Liquid between two tornadoes, OT the hand north; MT, R1 and R2 take a wave each",
			way, WithHealer(picks, SplitSpots, HealerMiddle));
		var dodge = Turned("Step out of the wave", way, WithHealer(picks, DodgeSpots, HealerWithBosses));
		var back = Turned("And back: a second wave comes at the same three", way, WithHealer(picks, SplitSpots, HealerWithBosses));
		Liquid(stack, way, -0.3f, -0.5f, 0.6f, 1f);
		Tornadoes(stack, way, StratWhen.After);
		foreach (var step in (StratStep[])[split, dodge, back])
		{
			Liquid(step, way, -8.4f, 12.3f, 1.2f, -11.6f);
			Tornadoes(step, way);
		}

		for (var i = 0; i < 3; i++)
		{
			var p = i switch { 0 => R2, 1 => R1, _ => MT };
			split.Draw(Wave(Tornado(i, way), split, p, StratWhen.After));
			dodge.Draw(Wave(Tornado(i, way), split, p, tone: StratTone.Danger));
			back.Draw(Wave(Tornado(i, way), back, p));
		}

		return new StratScene("P1 Cascade", [stack, split, dodge, back]).Case("No tornado", Point(way));
	}

	private static StratScene DollScene(TeaStratPicks picks, Random random)
	{
		// They come a little counterclockwise of the four sides.
		var way = OpenSide(random);
		var takes = Turned("A doll for each DPS: M1 and M2 the closer ones, R1 and R2 the ones at their tornadoes. Stand on it and stop at 25%",
			way, WithHealer(picks, DollSpots, HealerWithBosses));
		var first = Turned("M1 and M2 feed theirs to a boss after the first Exhaust", way, -1.8f, 2.4f, -2.9f, 1.3f, 0.1f, 0f, 0f, -2.1f, -8.2f, 6.3f, -5.7f, 7.8f, 9.4f, -7f, -9.8f, -7.4f);
		var last = Turned("R1 and R2 after the second one", way, 2.1f, 1.5f, -2.1f, 1.6f, -1.9f, -6.9f, 1.1f, -6.3f, -1.4f, -3.3f, 1f, -3.5f, 2.6f, -1.7f, -3.4f, -1.9f);
		Liquid(takes, way, -8.4f, 11.2f, -7.7f, 10.9f);
		Liquid(first, way, -4.5f, 5.5f, -4.7f, 5.7f);
		Liquid(last, way, 0.2f, -0.1f, -0.2f, -0.3f);
		for (var i = 0; i < 4; i++)
		{
			var p = i switch { 0 => M1, 1 => M2, 2 => R1, _ => R2 };
			var spawn = Turn(At(i switch { 0 => 247.5f, 1 => 157.5f, 2 => 67.5f, _ => 337.5f }, 7f), way);
			takes.Draw(Marker(StratTone.Object, spawn, "Doll") with { When = StratWhen.Before });
			takes.Tether(spawn, p, StratTone.Tether, StratWhen.Before);
			takes.AddOn(StratTone.Shown, p, 8.8f);
			if (i > 1)
			{
				first.AddOn(StratTone.Shown, p, 8.8f);
			}

			var fed = i > 1 ? last : first;
			fed.Draw(Arrow(StratTone.Object, fed.Spots[p], i > 1 ? Turn(Off(0f, 0f), way) : Turn(Off(-4.5f, 5.5f), way)));
		}

		return new StratScene("P1 Jagd Dolls", [takes, first, last]).Case("No tornado was", Point(way));
	}

	private static StratScene FirstProteanScene(Random random)
	{
		var way = OpenSide(random);
		var south = way + 180f;
		var buster = Turned("Tanks turn the bosses away from the party and from each other", way, BusterSpots);
		var line = Turned("First waves: tanks south, everyone else north in a line", way, LineSpots);
		var melee = Turned("Tanks and melee take the next ones, the others bait Sluice outside", way, MeleeSpots);
		var ranged = Turned("Swap: healers and ranged in, tanks and melee out", way, RangedSpots);
		var tether = Turned("Tanks take the Drainage tethers in the south, everyone else back north", way, DrainageSpots);
		foreach (var step in (StratStep[])[buster, line, melee, ranged, tether])
		{
			Liquid(step, way, 0f, 0f, 0f, -0.3f);
		}

		buster.Draw(Cone(StratTone.Cone, Center, buster.Spots[MT], 90f, 11.5f), Cone(StratTone.Cone, Center, buster.Spots[OT], 90f, 11.5f));
		line.Draw(Fan(StratTone.Cone, Center, way, 30f), Fan(StratTone.Cone, Center, south, 30f));
		Waves(melee, Center, south, StratWhen.Always, MT, OT, M1, M2);
		Sluices(melee, melee, StratWhen.After, H1, H2, R1, R2);
		Waves(ranged, Center, south, StratWhen.Always, H1, H2, R1, R2);
		Sluices(ranged, melee, StratWhen.Before, H1, H2, R1, R2);
		foreach (var p in (PartyPosition[])[MT, OT])
		{
			tether.Tether(Center, p);
			tether.AddOn(StratTone.Danger, p, 6f);
		}

		return new StratScene("P1 Protean Wave 1", [buster, line, melee, ranged, tether]);
	}

	private static StratScene ThrottleScene(Random random)
	{
		var way = OpenSide(random);
		var free = random.Shuffled(Everyone);
		var line = Turned("New tornadoes, a new north. MT, OT, H1 and R2 in a line north, H2, M1, M2 and R1 south", way, ThrottleSpots);
		var clean = Turned("H1 cleans the north line from the outside in, H2 the south one from the inside out", way, ThrottleSpots);
		Liquid(line, way, 0.2f, -0.1f, 0f, 0.6f);
		Liquid(clean, way, 0.2f, -0.1f, 0f, 0.6f);
		Tornadoes(line, way);
		Tornadoes(clean, way);
		foreach (var p in free[2..])
		{
			line.Give(p, ThrottleStatus, 15);
		}

		clean.Hold(p => p switch { H1 => "Esuna", H2 => "Esuna", _ => null });
		return new StratScene("P1 Throttle", [line, clean]).Case("No tornado", Point(way)).Case("You", p => p == free[0] || p == free[1] ? "No debuff" : "Throttle");
	}

	private static StratScene SecondProteanScene(Random random)
	{
		var way = OpenSide(random);
		var melee = Turned("Tanks and melee take Living Liquid's waves, H2, R1 and R2 a tornado's, H1 stays outside", way, SecondMelee);
		var ranged = Turned("Swap: healers and ranged in, tanks and melee out", way, SecondRanged);
		var tornado = Turned("OT takes the west tornado's wave, M1 the south one, M2 the east one", way, SecondTornado);
		foreach (var step in (StratStep[])[melee, ranged, tornado])
		{
			Tornadoes(step, way);
		}

		Liquid(melee, way, 0f, 0f, 0f, 0.7f);
		Liquid(ranged, way, 0f, 0f, -5.5f, 3.6f);
		Liquid(tornado, way, 3f, -5.7f, -9.5f, 7.3f);
		Waves(melee, Center, Bearing(Center, melee.Spots[MT]), StratWhen.Always, OT, M1, M2);
		Sluices(melee, melee, StratWhen.After, H1, H2, R1, R2);
		Waves(ranged, Center, Bearing(Center, ranged.Spots[MT]), StratWhen.Always, H1, H2, R1, R2);
		Sluices(ranged, melee, StratWhen.Before, H1, H2, R1, R2);
		for (var i = 0; i < 3; i++)
		{
			melee.Draw(Wave(Tornado(i, way), melee, i switch { 0 => R2, 1 => R1, _ => H2 }));
			tornado.Draw(Wave(Tornado(i, way), tornado, i switch { 0 => OT, 1 => M2, _ => M1 }));
		}

		return new StratScene("P1 Protean Wave 2", [melee, ranged, tornado]).Case("No tornado", Point(way));
	}

	private static StratScene HandScene(Random random)
	{
		var way = OpenSide(random);
		var together = random.Flip();
		var step = together
			? Turned("Hand of Parting: both bosses in one place", way, 6.3f, -6.7f, 1.2f, -7.4f, -2f, -1f, 0.2f, 2.3f, 3f, -2.1f, 5.6f, -2.8f, 2.7f, 1.2f, -3.6f, 1.6f)
			: Turned("Hand of Prayer: more than 20 yalms apart", way, ApartSpots);
		if (together)
		{
			Liquid(step, way, 3.9f, -5.2f, 2.4f, -4.9f);
		}
		else
		{
			Liquid(step, way, 9.4f, -9.9f, -9.2f, 8.8f);
		}

		Tornadoes(step, way);
		return new StratScene("P1 Hand of Prayer / Parting", [step]).Case("Hand", together ? "Parting" : "Prayer");
	}
}
