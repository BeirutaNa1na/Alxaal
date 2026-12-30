// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P3: Bahamut Prime, from Heavensfall on.
internal static partial class UcobStrats
{
	private static StratScene HeavensfallScene(Random random)
	{
		var way = random.Next(8) * 45f;

		// The other two on both sides of Nael, both clockwise or both counterclockwise.
		var (bahamut, twintania, formation) = random.Next(3) switch
		{
			0 => (way - 45f, way + 45f, "Between the others"),
			1 => (way + 45f, way + 90f, "Left of the others"),
			_ => (way - 90f, way - 45f, "Right of the others"),
		};
		var middle = (way + bahamut + twintania) / 3f;
		Vector2 Beside(PartyPosition p, float distance) => At(p switch
		{
			MT => way - 10f,
			OT => way + 10f,
			H1 => middle - 80f,
			H2 => middle + 80f,
			M1 => way + 190f,
			M2 => way + 170f,
			R1 => middle - 100f,
			_ => middle + 100f,
		}, distance);

		// One tower is always at Nael, the other seven are at any of the fifteen other places.
		var rest = random.Shuffled(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15)[..7];
		Array.Sort(rest);
		int[] taken = [0, .. rest];
		float Tower(PartyPosition p) => way + (taken[Array.IndexOf(TowerOrder, p)] * 22.5f);

		var dives = new StratStep("Out of the two dives: tanks at Nael, healers and ranged beside the bosses, melee across", p => Beside(p, 19f));
		dives.Draw(Across(bahamut, 6f), Across(twintania, 4f));
		DiveMarks(dives, "HFT Divebombs", (bahamut, 0f, 6f), (twintania, 0f, 4f));
		TwisterPre(dives, true);
		var inner = new StratStep("Off the Twisters, Megaflare circles go down", p => Beside(p, 13f));
		TwisterDrop(inner, dives, random.Shuffled(Everyone)[..4], true);
		var puddles = random.Shuffled(Everyone)[..4];
		foreach (var p in puddles)
			inner.Draw(Circle(StratTone.Fire, inner.Spots[p], 6f) with { On = p });

		var count = new StratStep("Inside them, look at the towers: count clockwise from Nael", p => At(Tower(p), 4.5f));
		foreach (var p in puddles)
			count.Draw(Circle(StratTone.Fire, inner.Spots[p], 6f));

		var line = new StratStep("9 yalms out, in line with your tower", p => At(Tower(p), 9.5f));
		var land = new StratStep("The knockback puts you in it", p => At(Tower(p), 21f));
		var turn = random.Flip() ? 22.5f : -22.5f;
		var slice = way + (random.Next(8) * 22.5f);
		Vector2 InSlice(PartyPosition p) => At(MathF.Abs(Apart(Tower(p), slice)) <= 90f ? slice : slice + 180f, 9f);
		var slices = new StratStep("Slices sweep around from the middle: beside the first one, then in it as soon as it's gone", InSlice);
		slices.Draw(Fan(StratTone.Danger, Center, slice + turn, 22.5f, 24f), Fan(StratTone.Danger, Center, slice + turn + 180f, 22.5f, 24f));
		var stack = new StratStep("Then stack in the middle for the Fireball and Gigaflare", p => Tight(Center, p));
		Stack(stack, Center, 4f);
		var target = random.Shuffled(Everyone)[0];
		stack.Hold(p => p == target ? "Fireball" : null);
		stack.Layout(FireStack, (_, m) => m.Add(Ring(0x00FF00, target, 3.5f) with { Fill = 0.5f }));
		foreach (var step in (StratStep[])[count, line, land])
		{
			foreach (var slot in taken)
				step.Draw(Circle(StratTone.Tower, At(way + (slot * 22.5f), 22f), 3f) with { When = step == land ? StratWhen.Always : StratWhen.Before });

			step.Script(Towers, (me, m) =>
			{
				var index = Array.IndexOf(TowerOrder, me);
				m.Add((Ring(0xFF0000, At(Tower(me), 22f), 3f, $"Tower {TowerNames[index]}") with { Fill = Filled, Thick = 10f }).Led());
			});
			if (step != land)
				step.Layout("Heavensfall Knockback", (_, m) => m.Add(Band(0xFF0000, Center, 9.74f, 10.73f) with { Fill = Filled }));
		}

		foreach (var step in (StratStep[])[dives, inner, count, line, land])
		{
			step.Draw(Marker(StratTone.Boss, At(way, 23.5f), "Nael"));
			if (step == dives)
				step.Draw(Marker(StratTone.Boss, At(bahamut, 23.5f), "Bahamut"), Marker(StratTone.Boss, At(twintania, 23.5f), "Twintania"));
		}

		dives.Guide("Dives", "Out of the two dives");
		inner.Guide("Twisters", "Inward, off your Twister");
		count.Guide("Count", "Inside the Megaflare circles");
		line.Guide("Throw", "In line with your tower").Throw(static _ => PushFrom(Center, 11f, 21f));
		land.Guide("Tower", "Your tower");
		slices.Guide("Slices", "Where the first slice was");
		stack.Guide("Stack", "Share the Fireball");
		return new StratScene("P3 Heavensfall Trio", [dives, inner, count, line, land, slices, stack])
			.Case("Nael", Point(way))
			.Case("Nael is", formation);
	}

	private static StratScene TenstrikeScene(bool na, Random random)
	{
		var links = Links(na);
		var north = Off(0f, -8f);

		// Where everyone starts, clockwise from north.
		static float Home(PartyPosition p) => p switch
		{
			MT => 0f,
			OT => 180f,
			H1 => 270f,
			H2 => 90f,
			M1 => 225f,
			M2 => 135f,
			R1 => 45f,
			_ => 315f,
		};
		static PartyPosition[] Around(PartyPosition[] players)
		{
			var sorted = (PartyPosition[])players.Clone();
			Array.Sort(sorted, static (a, b) => Home(a).CompareTo(Home(b)));
			return sorted;
		}

		var hatch = random.Shuffled(Everyone);
		var one = Around(hatch[..3]);
		var two = Around(hatch[3..6]);

		// Clockwise from north as well: the neurolinks and the spots beside them, where the second three wait.
		Vector2[] rings = na ? [links[0], links[2], links[1]] : [links[1], links[2], links[0]];
		float[] beside = na ? [40f, 85f, 200f] : [95f, 145f, 265f];
		float[] free = na ? [160f, 290f] : [115f, 235f];
		Vector2 First(PartyPosition p) => Array.IndexOf(one, p) is >= 0 and var i ? rings[i]
			: Array.IndexOf(two, p) is >= 0 and var j ? At(beside[j], 17.5f) : At(free[p == hatch[6] ? 0 : 1], 18.5f);
		Vector2 Second(PartyPosition p) => Array.IndexOf(one, p) is >= 0 and var i ? At(Bearing(Center, rings[i]), 19f)
			: Array.IndexOf(two, p) is >= 0 and var j ? rings[j] : First(p);
		var three = new StratStep("First three marked: one into each neurolink, everyone else at the wall beside them", First);
		var six = new StratStep("The same three straight back to the wall: three others step in from the side for the second orbs", Second);
		foreach (var step in (StratStep[])[three, six])
		{
			step.Hold(p => Array.IndexOf(one, p) >= 0 ? "Hatch" : null);
			foreach (var p in one)
				step.Tether(Center, p);
		}

		var shake = random.Shuffled(Everyone);
		var set = Around(shake[..4]);
		var other = Around(shake[4..]);
		float[] turns = [67f, 140f, 220f, 293f];
		Vector2 Out(PartyPosition[] four, PartyPosition p, float distance) => Array.IndexOf(four, p) is >= 0 and var i ? At(turns[i], distance) : Tight(north, p);
		var away = na ? "marker 1" : "the north, between 1 and 2";
		var early = new StratStep($"Earth Shakers: the first four away from {away}, the others wait there", p => Out(set, p, 13f));
		var late = new StratStep("Swap: the second four out, closer to Bahamut than the circles on the floor", p => Out(other, p, 8.5f));
		Shake(early, set);
		Shake(late, other);
		foreach (var p in set)
			late.Draw(Circle(StratTone.Fire, early.Spots[p], 4f));

		foreach (var step in (StratStep[])[three, six, early, late])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Bahamut"));
			if (step == three || step == six)
			{
				foreach (var link in links)
					step.Draw(Link(link));
			}
		}

		var together = new StratStep("Gigaflare: everyone together", p => Tight(north, p));
		together.Draw(Marker(StratTone.Boss, Center, "Bahamut"));
		three.Guide("First", p => Array.IndexOf(one, p) >= 0 ? "Hatch: into your neurolink" : "To the wall, beside the neurolinks");
		six.Guide("Second", p => Array.IndexOf(one, p) >= 0 ? "Straight back to the wall" : Array.IndexOf(two, p) >= 0 ? "Step in: the second orbs are yours" : null);
		early.Guide("Early", p => Array.IndexOf(set, p) >= 0 ? "Earth Shaker: away from the others" : "Wait: your Earth Shaker is next");
		late.Guide("Late", p => Array.IndexOf(other, p) >= 0 ? "Earth Shaker: out, inside the circles" : "Back to the others");
		together.Guide("Together", "Gigaflare: everyone together");
		return new StratScene("P3 Tenstrike Trio", [three, six, early, late, together])
			.Case("Hatch", p => Array.IndexOf(one, p) >= 0 ? "Yours" : Array.IndexOf(two, p) >= 0 ? "You take the second orb" : "None")
			.Case("Your Earth Shaker", p => Array.IndexOf(set, p) >= 0 ? "First" : "Second");
	}

	private static StratScene OctetScene(Random random)
	{
		var slots = random.Shuffled(0, 1, 2, 3, 4, 5, 6, 7);
		var (bahamut, nael, twintania) = (slots[0], slots[1], slots[2]);
		var dragons = slots[3..];

		// Bahamut north, east, south or west: counterclockwise. In between: clockwise.
		var turn = bahamut % 2 == 0 ? -1 : 1;
		var start = (bahamut + 4) % 8;
		var skips = start == nael;
		if (skips)
			start += turn;

		Vector2 Wall(float slot, float distance = 24f) => At(slot * 45f, distance);
		var words = turn > 0 ? "clockwise" : "counterclockwise";
		var baiter = random.Shuffled(Everyone)[0];
		var marks = random.Shuffled(Everyone);
		var stacked = marks[..4];
		var open = Array.FindAll(marks[4..], p => p != baiter);

		// Whoever baits Twintania takes the tower nearest to her.
		Vector2[] towers = [Off(0f, -11f), Off(11f, 0f), Off(-7.78f, 7.78f), Off(-7.78f, -7.78f)];
		Array.Sort(towers, (a, b) => Vector2.Distance(b, Wall(twintania)).CompareTo(Vector2.Distance(a, Wall(twintania))));
		PartyPosition[] soak = Array.IndexOf(stacked, baiter) >= 0 ? open : [.. open, baiter];
		var bait = At((twintania * 45f) - 20f, 19f);
		var huddle = At((twintania * 45f) + 25f, 7f);

		var pick = new StratStep(skips
				? "From the middle to across from Bahamut: Nael is there, so one dragon further"
				: "From the middle to across from Bahamut",
			p => Tight(Wall(start, 19f), p));
		var run = new StratStep($"Nael dives: along the wall, {words}, until every dragon has dived", p => Tight(Wall(start + (turn * 3f), 19f), p));
		var back = new StratStep("Bahamut's marker: back to the middle. Twintania's: to the wall, counterclockwise of Twintania", p => p == baiter ? bait : Tight(Center, p));
		var last = new StratStep("One in each tower, the four marked together clockwise of Twintania. With a tank limit break they only spread out",
			p => Array.IndexOf(soak, p) is >= 0 and var i ? towers[i] : Tight(huddle, p));
		var path = turn * 45f;
		for (var i = 0; i < 3; i++)
			pick.Draw(Arrow(StratTone.Object, At((start * 45f) + (path * (i + 0.3f)), 19f), At((start * 45f) + (path * (i + 0.95f)), 19f)));

		run.Draw(Line(StratTone.Danger, Wall(nael), Wall(nael) + (Vector2.Normalize(Wall(start, 19f) - Wall(nael)) * 50f), 4f) with { When = StratWhen.Before });
		run.Layout("Octet Nael", (_, m) => m.Add(Strip(0xFF0C00, Wall(nael), Wall(nael) + (Vector2.Normalize(Wall(start, 19f) - Wall(nael)) * 50f), 4f) with { Thick = 5.5f, When = StratWhen.Before }));
		Stack(last, huddle, 5f);
		foreach (var tower in towers)
			last.Draw(Circle(StratTone.Tower, tower, 3f));

		back.Hold(p => p == baiter ? "Twintania" : null);
		last.Hold(p => Array.IndexOf(stacked, p) >= 0 ? "Stack" : null);
		Dive(back, bahamut, Wall(start + (turn * 6f), 19f), 6f, 0x0033FF);
		Dive(last, twintania, bait, 4f, 0xFF6900);
		foreach (var step in (StratStep[])[pick, run])
		{
			step.Script(Marathon, (_, m) =>
			{
				m.Add(Words(Center, turn > 0 ? "Clockwise" : "Counterclockwise", 0xFFFFFF, 3f) with { Paper = 0x000000, Dim = 0.59f });
				m.Add(Strip(0x00FEFF, Center, Wall(start, 16f)) with { Thick = 10f, HeadTo = true });
				m.Add(Strip(0x00FEFF, Wall(start, 16f), Wall(start + turn, 16f)) with { Thick = 10f, HeadTo = true });
				m.Add(Strip(0x00FEFF, Wall(bahamut), Wall(bahamut + 4, 22f)) with { Thick = 4f });
			});
		}

		foreach (var step in (StratStep[])[pick, run, back])
		{
			step.Draw(Marker(StratTone.Boss, Wall(twintania), "Twintania"));
			if (step == back)
				continue;

			step.Draw(Marker(StratTone.Boss, Wall(bahamut), "Bahamut"), Marker(StratTone.Boss, Wall(nael), "Nael"));
			foreach (var dragon in dragons)
				step.Draw(Marker(StratTone.Object, Wall(dragon), string.Empty));
		}

		pick.Guide("Across", $"Across from Bahamut, then {words}");
		run.Guide("Run", $"Along the wall, {words}");
		back.Guide("Back", p => p == baiter ? "Twintania dives at you" : "Back to the middle");
		last.Guide("Towers", p => Array.IndexOf(stacked, p) >= 0 ? "Stack: Megaflare" : "Your tower");
		return new StratScene("P3 Grand Octet", [pick, run, back, last])
			.Case("Bahamut", Point(bahamut * 45f))
			.Case("Nael", Point(nael * 45f))
			.Case("Twintania", Point(twintania * 45f))
			.Case("You have", p => p == baiter ? "Twintania" : Array.IndexOf(stacked, p) >= 0 ? "Stack" : "Nothing: tower");

		// Splatoon draws these from the moment the boss locks its line.
		void Dive(StratStep step, int slot, Vector2 aim, float half, uint color)
		{
			var end = Wall(slot) + (Vector2.Normalize(aim - Wall(slot)) * 50f);
			step.Draw(Line(StratTone.Danger, Wall(slot), end, half) with { When = StratWhen.Before });
			step.Layout("On hitbox color change and movement - dodge.", (_, m) => m.Add(Strip(color, Wall(slot), end, half) with { When = StratWhen.Before }));
		}
	}
}
