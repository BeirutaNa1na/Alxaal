// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P1: Twintania.
internal static partial class UcobStrats
{
	private static readonly PartyPosition[] Damage = [M1, M2, R1, R2];

	private static StratScene TwisterScene(bool na, Random random)
	{
		var links = Links(na);
		var index = random.Next(3);
		var boss = links[index];
		var way = Bearing(Center, boss);

		// The tanks at her front and side, the others in a half circle behind her.
		var middle = At(way, 2f);
		Vector2 Camp(PartyPosition p, float step) => p switch
		{
			MT => Facing(At(way, 13f), way, step, 0f),
			OT => Facing(boss, way, 5f + step, -1f),
			_ => From(middle, way + 80f + (((int)p - 2) * 40f), 6.5f + step),
		};
		var wait = new StratStep("Twister cast: spread a little around Twintania", p => Camp(p, 0f));
		var move = new StratStep("As it ends: a step away from where you stood, and touch none", p => Camp(p, 2.8f));
		TwisterPre(wait);
		TwisterDrop(move, wait, random.Shuffled(Everyone)[..4]);
		foreach (var step in (StratStep[])[wait, move])
		{
			for (var i = 0; i < index; i++)
				step.Draw(Link(links[i]));

			step.Draw(Marker(StratTone.Boss, boss, "Twintania"));
		}

		wait.Guide("Wait", p => IsTank(p) ? null : "Spread behind Twintania");
		move.Guide("Move", p => IsTank(p) ? "A step aside, off your Twister" : "Back in, off your Twister");
		return new StratScene("P1 Twisters", [wait, move]).Case("Twintania", Point(way));
	}

	private static StratScene FireballScene(bool na, Random random)
	{
		var links = Links(na);
		var first = random.Flip();
		var healer = random.Flip() ? H1 : H2;
		var target = random.Shuffled(Damage)[0];
		var boss = links[first ? 0 : 2];
		var way = Bearing(Center, boss);
		var stack = !first ? At(way, 5f) : na ? Off(0f, -3f) : Off(-7.5f, 1f);
		var step = first
			? new StratStep("First Fireball: four DPS and one healer behind Twintania, both tanks and the other healer out", p => p == MT
				? At(way, 13f)
				: p == OT ? Facing(boss, way, 6f, 1f) : p == healer ? From(stack, way + 180f, 7f) : Tight(stack, p))
			: new StratStep("Second Fireball: everyone behind Twintania, only the main tank stays in front", p => p == MT ? At(way, 14f) : Tight(stack, p));
		Stack(step, stack, 4f);
		step.Hold(p => p == target ? "Fireball" : null);
		step.Draw(Fan(StratTone.Danger, boss, way, 120f, 12f) with { On = MT }, Marker(StratTone.Boss, boss, "Twintania"));
		step.Layout(FireStack, (_, m) => m.Add(Ring(0x00FF00, target, 3.5f) with { Fill = 0.5f }));
		var scene = new StratScene("P1 Fireball", [step]).Case("Fireball", first ? "First" : "Second");
		step.Guide("Stack", p => IsTank(p) ? null : first && p == healer ? "Stay out of the Fireball" : "Share the Fireball");
		return scene.Case("Healer out", first ? healer.ToString() : "None");
	}

	private static StratScene HellScene(bool na, Random random)
	{
		// The first set goes to the main group's second camp, along the wall far from it.
		var second = na && random.Flip();
		var baiter = random.Next(3) == 0 ? R2 : R1;
		Vector2[] path = !na
			? [Off(16.5f, -9.5f), Off(18.7f, -3.3f), Off(18.7f, 3.3f), Off(16.5f, 9.5f), Off(12.2f, 14.6f), Off(6f, 18.6f)]
			: second
				? [Off(12.7f, -14.1f), Off(7.7f, -17.4f), Off(2f, -18.9f), Off(-4f, -18.6f), Off(-9.5f, -16.5f), Off(-15.5f, -12.6f)]
				: [Off(14.1f, 12.7f), Off(17.1f, 8.3f), Off(18.7f, 3.3f), Off(18.9f, -2f), Off(17.6f, -7.1f), Off(12.7f, -14.1f)];
		var boss = Links(na)[na ? 1 : 0];
		var way = Bearing(Center, boss);
		Vector2 Camp(PartyPosition p) => p == MT ? At(way, 13f) : p == OT ? Facing(boss, way, 5f, -1f) : Tight(At(way, 4.5f), p);
		var wait = new StratStep($"{baiter} goes to the wall before the first circle", p => p == baiter ? path[0] : Camp(p));
		var run = new StratStep("Five circles, one after the other: keep running along the wall", p => p == baiter ? path[5] : Camp(p));
		for (var i = 0; i < 5; i++)
		{
			run.Draw(Circle(StratTone.Fire, path[i], 6f));
			wait.Draw(Arrow(StratTone.Object, path[i], path[i + 1]));
		}

		foreach (var step in (StratStep[])[wait, run])
			step.Draw(Marker(StratTone.Boss, boss, "Twintania")).Hold(p => p == baiter ? "Baits" : null);

		wait.Guide("Bait", p => p == baiter ? "Liquid Hell: to the wall" : null);
		run.Guide("Chased", p => p == baiter ? "Liquid Hell: along the wall" : null);
		return new StratScene("P1 Liquid Hell", [wait, run])
			.Case("Set", na ? second ? "Second" : "First" : "Any")
			.Case("Baits", baiter == R1 ? "R1" : "R2, because R1 has the Hatch");
	}

	private static StratScene HatchScene(bool na, Random random)
	{
		var links = Links(na);
		var count = random.Flip() ? 1 : 2;
		var marked = random.Shuffled(Damage)[..count];
		Array.Sort(marked);
		var boss = links[count];
		var way = Bearing(Center, boss);

		// The others on the side of her that the orbs don't fly past.
		float Clear(float side)
		{
			var clear = 180f;
			for (var i = 0; i < count; i++)
				clear = MathF.Min(clear, MathF.Abs(((way + side - Bearing(boss, links[i]) + 540f) % 360f) - 180f));

			return clear;
		}

		var camp = From(boss, way + (Clear(90f) > Clear(-90f) ? 90f : -90f), 5f);
		Vector2 Spot(PartyPosition p, bool inside)
		{
			var i = Array.IndexOf(marked, p);
			return i < 0 ? p == MT ? At(way, 14f) : Tight(camp, p)
				: inside ? links[i] : From(links[i], Bearing(boss, links[i]), 3f);
		}

		var walk = new StratStep(count == 1 ? "Marked: alone to the neurolink" : "Both marked: one to each neurolink", p => Spot(p, false));
		var burst = new StratStep("Inside it before the orb arrives. Nobody else crosses its way", p => Spot(p, true));
		foreach (var step in (StratStep[])[walk, burst])
		{
			step.Hold(p => Array.IndexOf(marked, p) >= 0 ? "Hatch" : null).Draw(Marker(StratTone.Boss, boss, "Twintania"));
			for (var i = 0; i < count; i++)
			{
				step.Draw(Link(links[i]));
				step.Tether(boss, marked[i]);
			}
		}

		foreach (var step in (StratStep[])[walk, burst])
			step.Guide("Inside", p => Array.IndexOf(marked, p) >= 0 ? "Hatch: into your neurolink" : null);

		return new StratScene("P1 Hatch", [walk, burst])
			.Case("Hatches", count == 1 ? "One" : "Two")
			.Case("You have", p => Array.IndexOf(marked, p) >= 0 ? "Hatch" : "Nothing");
	}
}
