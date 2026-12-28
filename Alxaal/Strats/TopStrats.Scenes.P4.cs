// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P4.
internal static partial class TopStrats
{
	// Both in the order of ScreenOrder: the west side north to south, then the east side south to north.
	private static readonly Vector2[] ScreenLines = [Off(-13.4f, -5.5f), Off(-14.2f, 0.1f), Off(-12.3f, 5.4f), Off(-9.9f, 9.9f), Off(9.4f, 9.4f), Off(12.3f, 5.3f), Off(13.8f, 0f), Off(12.8f, -5.2f)];
	private static readonly Vector2[] ScreenClump = [Off(-0.9f, 7.3f), Off(-3.9f, 9.3f), Off(-2.8f, 7.2f), Off(-3f, 8.4f), Off(3.6f, 7.7f), Off(1.1f, 8.1f), Off(0f, 8.7f), Off(6.1f, 4.8f)];

	private static Vector2 ScreenHome(PartyPosition[] order, PartyPosition p) => ScreenLines[Array.IndexOf(order, p)];

	// The first stack in the list goes left, the second right; of the other six the first three go left.
	private static bool ScreenLeft(PartyPosition[] order, PartyPosition[] stacks, PartyPosition p) => stacks.Contains(p)
		? Array.IndexOf(order, p) < Array.IndexOf(order, stacks[0] == p ? stacks[1] : stacks[0])
		: Array.IndexOf(Array.FindAll(order, o => !stacks.Contains(o)), p) < 3;

	private static Vector2 ScreenStack(bool left) => Off(left ? -4.8f : 4.8f, 13.5f);

	/// <summary>On the way from the line to the stack, inside of the wave repeater's third ring.</summary>
	private static Vector2 ScreenDuck(PartyPosition[] order, bool left, PartyPosition p)
	{
		var from = Bearing(Center, ScreenHome(order, p));
		return At(from + (Apart(Bearing(Center, ScreenStack(left)), from) / 2f), 9.5f);
	}

	private static string ScreenWords(PartyPosition[] order, bool left, PartyPosition p) =>
		$"{(left != Array.IndexOf(order, p) < 4 ? "Swap: stack" : "Stack")} {(left ? "left" : "right")}";

	private static StratScene ScreenScene(bool na, Random random)
	{
		var order = ScreenOrder(na);
		Vector2 Home(PartyPosition p) => ScreenHome(order, p);

		var targets = new PartyPosition[3][];
		for (var i = 0; i < targets.Length; i++)
		{
			var hit = random.Shuffled(Everyone);
			targets[i] = Array.FindAll(order, p => Array.IndexOf(hit, p) < 2);
		}

		bool Left(int round, PartyPosition p) => ScreenLeft(order, targets[round], p);
		bool Swaps(int round, PartyPosition p) => Left(round, p) != Array.IndexOf(order, p) < 4;

		var steps = new List<StratStep>();
		for (var round = 0; round < 3; round++)
		{
			var now = round;
			var lines = new StratStep($"{Places[round]} lines: your spot", Home).Guide("Lines", "Your line");
			var stacks = new StratStep($"{Places[round]} stacks{(Array.Exists(Everyone, p => Swaps(now, p)) ? $": {string.Join(" and ", Array.FindAll(order, p => Swaps(now, p)))} swap" : string.Empty)}",
				p => ScreenStack(Left(now, p))).Guide("Stacks", p => ScreenWords(order, Left(now, p), p));
			foreach (var p in Everyone)
			{
				// They hit once more where you stood.
				var end = At(Bearing(Center, Home(p)), 20f);
				lines.Draw(Line(StratTone.Danger, Center, end, 3f));
				stacks.Draw(Line(StratTone.Shown, Center, end, 3f));
			}

			foreach (var p in targets[round])
			{
				stacks.Draw(Line(StratTone.Stack, Center, At(Bearing(Center, stacks.Spots[p]), 20f), 3f));
			}

			stacks.Hold(p => targets[now].Contains(p) ? "Stack" : null);
			lines.Layout("P4 Wave Cannon", (_, m) =>
			{
				foreach (var p in Everyone)
				{
					m.Add(Strip(0x00FFFF, Center, At(Bearing(Center, Home(p)), 20f), 3f, 0.27f));
				}
			});
			stacks.Script(Scripts + "BSOD_Adjuster", (me, m) =>
				m.Add(Ring(0x42FF00, Left(now, me) ? new Vector2(95.74f, 112.62f) : new Vector2(103.92f, 112.46f), 0.3f).Led() with { Thick = 5f }));
			steps.Add(lines);
			if (round == 1)
			{
				Repeat(lines, 0);
				var duck = new StratStep("Wave repeater: step in on the way", p => ScreenDuck(order, Left(now, p), p)).Guide("Duck", "In for the ring");
				Repeat(duck, 2);
				steps.Add(duck);
			}

			steps.Add(stacks);
		}

		var screen = new StratStep("Blue Screen: together, limit break", p => ScreenClump[Array.IndexOf(order, p)]).Rest();
		screen.Draw(Circle(StratTone.Stack, Off(0f, 8f), 6f));
		steps.Add(screen);
		foreach (var step in steps)
		{
			step.Draw(Marker(StratTone.Boss, Center, "Omega"));

			// Silent outside the stacks.
			step.Script(Scripts + "BSOD_Adjuster", (_, _) => { });
		}

		return new StratScene("P4 Blue Screen", steps)
			.Case("First stacks", $"{targets[0][0]} {targets[0][1]}")
			.Case("You in the first stacks", p => $"{(Left(0, p) ? "West" : "East")}{(Swaps(0, p) ? ", you swap" : string.Empty)}");

		static void Repeat(StratStep step, int ring)
		{
			step.Draw(ring == 0 ? Circle(StratTone.Danger, Center, 6f) : Donut(StratTone.Danger, Center, ring * 6f, (ring + 1) * 6f));
			step.Layout($"P3/P4 Wave Repeater {ring + 1}", (_, m) => m.Add(ring == 0
				? Ring(0xFF0000, Center, 6f) with { Fill = 0.55f }
				: Band(0xFF0000, Center, ring * 6f, (ring + 1) * 6f) with { Fill = Filled, Thick = 5f }));
		}
	}
}
