// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P3: Titan, and the limit breaks between him and Ultima.
internal static partial class UwuStrats
{
	private static StratScene UpheavalScene(Random random)
	{
		var jump = random.Next(4) * 90f;

		// The gap between the bombs is on one side of the wall across from him.
		var gap = random.Flip() ? 1f : -1f;
		Vector2 Local(float x, float z) => Turn(Off(x, z), jump - 90f);
		var titan = Local(14f, 0f);
		var landing = Local(-13.2f, 4f * gap);
		var stand = titan + (Vector2.Normalize(landing - titan) * 3.8f);
		Vector2[] bombs = [Local(-11f, 11f), Local(-11f, -11f), Local(-5f, 5f), Local(-5f, -5f), Local(-12f, -5f * gap)];
		var run = new StratStep("Titan looks at a wall and jumps there: everyone to the one across", p => Near(Local(-13f, 0f), p));
		run.Draw(Circle(StratTone.Danger, titan, 18f));
		var aim = new StratStep("Into Titan, on the line to the gap between the bombs", p => Tight(stand, p));
		aim.Draw(Arrow(StratTone.Safe, stand, landing));
		var land = new StratStep("Upheaval lands you in the gap: sprint out, the sixth bomb falls there", p => Tight(landing, p));
		foreach (var bomb in bombs)
		{
			aim.Draw(Circle(StratTone.Fire, bomb, 5f) with { When = StratWhen.Before });
			land.Draw(Circle(StratTone.Fire, bomb, 5f));
		}

		land.Draw(Circle(StratTone.Fire, Local(-12f, 5f * gap), 5f) with { When = StratWhen.Before });
		foreach (var step in (StratStep[])[run, aim, land])
			step.Draw(Marker(StratTone.Boss, titan, "Titan"));

		aim.Layout("UWU Titan Upheaval", (_, m) =>
		{
			foreach (var side in (float[])[0.5f, -0.5f])
				m.Add(Ring(0xFF0000, Facing(titan, jump + 180f, side, 4.6f), 0.25f) with { Thick = 5f, Fill = Filled });
		});
		run.Guide("Run", "Across from where Titan jumps");
		aim.Guide("Aim", "In line with the gap between the bombs").Throw(p => p == MT ? null : PushFrom(titan, 24f));
		land.Guide("Land", p => p == MT ? null : "Out of the gap: a bomb falls there");
		return new StratScene("P3 Upheaval", [run, aim, land]).Case("Titan", Point(jump));
	}

	private static StratScene GaolScene(Random random)
	{
		var jump = random.Next(4) * 90f;
		var side = random.Flip() ? 1f : -1f;
		Vector2 Local(float x, float z) => Turn(Off(x, z), jump - 90f);
		var titan = Local(14f, 0f);
		var bomb = Local(-12f, 5f * side);
		var jailed = random.Shuffled(OT, H1, H2, M1, M2, R1, R2)[..3];
		Vector2[] beside = [Local(5.5f, 3.6f * side), Local(0f, 3.9f * side), Local(-6.7f, 3.9f * side)];
		Vector2[] gaols = [Local(6.7f, 0.5f * side), Local(0f, side), Local(-7f, 1.2f * side)];
		int Number(PartyPosition p) => Array.IndexOf(jailed, p);
		var bait = new StratStep("Three get Rock Throw. All through the middle, so Landslide goes down it", p => Tight(Local(-6f, 0f), p));
		var dodge = new StratStep("Marked ones step to the side of the last bomb, the others go left, looking at Titan",
			p => Number(p) is >= 0 and var n ? beside[n] : Tight(Local(-0.8f, -6.1f), p));
		var line = new StratStep("Marked ones into a line after the cast: 1 next to Titan, 3 at the bomb. Others go on up the left side",
			p => Number(p) is >= 0 and var n ? gaols[n] : Tight(Local(8.5f, -10.2f), p));
		var burst = new StratStep("The bomb sets off the gaols one after the other", p => line.Spots[p]);
		foreach (var step in (StratStep[])[bait, dodge, line, burst])
		{
			step.Draw(Marker(StratTone.Boss, titan, "Titan"));
			step.Hold(p => Number(p) is >= 0 and var n ? $"Gaol {n + 1}" : null);
		}

		Landslide(dodge, titan, jump + 180f, FirstLines);
		LandslideMarks(dodge, titan, jump + 180f);
		foreach (var step in (StratStep[])[line, burst])
		{
			foreach (var gaol in gaols)
				step.Draw(Circle(StratTone.Object, gaol, 1.5f));
		}

		line.Draw(Circle(StratTone.Fire, bomb, 5f) with { When = StratWhen.Before });
		burst.Draw(Circle(StratTone.Fire, bomb, 5f), Arrow(StratTone.Fire, bomb, gaols[2]), Arrow(StratTone.Fire, gaols[2], gaols[1]), Arrow(StratTone.Fire, gaols[1], gaols[0]));
		foreach (var step in (StratStep[])[bait, dodge, line])
		{
			step.Layout("UWU Titan Gaols", (_, m) =>
			{
				m.Add(Ring(0x0064FF, Center, 0.35f).Led() with { Thick = 5f, Fill = Filled });
				foreach (var (x, z) in ((float, float)[])[(-2f, 6.3f), (2f, 6.3f), (6.3f, -2f), (6.3f, 2f), (-6.3f, -2f), (-6.3f, 2f), (2f, -6.3f), (-2f, -6.3f)])
					m.Add(Ring(0x0064FF, Off(x, z), 0.35f) with { Thick = 5f, Fill = Filled });
			});
		}

		bait.Guide("Bait", "All through the middle");
		dodge.Guide("Dodge", p => Number(p) is >= 0 and var n ? $"Gaol {n + 1}: beside Titan's line" : "Out of Titan's lines, Titan's right side");
		line.Guide("Line", p => Number(p) is >= 0 and var n ? $"Gaol {n + 1}: into the line" : "On up that side");
		burst.Guide("Burst", "Stay");
		return new StratScene("P3 Granite Gaols", [bait, dodge, line, burst])
			.Case("Your gaol", p => Number(p) is >= 0 and var n ? $"{n + 1}" : "None")
			.Case("Titan", Point(jump));
	}

	private static StratScene LandslideScene(Random random)
	{
		var facing = random.Next(8) * 45f;
		var side = random.Flip() ? 1f : -1f;
		var first = new StratStep("Between two lines, well away from Titan", p => Tight(At(facing + (22.5f * side), 10f), p));
		Landslide(first, Center, facing, FirstLines);
		LandslideMarks(first, Center, facing);
		var second = new StratStep("Then onto a line that just hit: the second hit goes through the gaps, without a warning", p => Tight(At(facing, 10f), p));
		Landslide(second, Center, facing, SecondLines);
		LandslideMarks(second, Center, facing, true);
		foreach (var step in (StratStep[])[first, second])
			step.Draw(Marker(StratTone.Boss, Center, "Titan"));

		first.Guide("First", "Between two lines");
		second.Guide("Second", "The second hit goes through the gaps");
		return new StratScene("P3 Landslide", [first, second]);
	}

	private static StratScene WeightScene(Random random)
	{
		var jump = random.Next(4) * 90f;
		var healer = random.Flip() ? H1 : H2;
		Vector2 Local(float x, float z) => Turn(Off(x, z), jump);
		var titan = Local(0f, -3f);
		var gaol = new StratStep("After the second jump a healer is jailed: free them at once", p => p == MT ? Local(0f, -6.5f) : p == healer ? Local(0f, 4f) : Near(Local(0f, 1.5f), p));
		gaol.Hold(p => p == healer ? "Gaol" : null);
		gaol.Draw(Circle(StratTone.Object, gaol.Spots[healer], 1.5f));

		// Ranged keep going the same way around, melee go back and forth.
		bool Melee(PartyPosition p) => IsTank(p) || p is M1 or M2;
		var one = new StratStep("Everyone stacks on the main tank for the first weight", p => Tight(Local(0f, -9.8f), p));
		var two = new StratStep("Melee counterclockwise, ranged and healers clockwise", p => Tight(At(jump + (Melee(p) ? -45f : 45f), 9.8f), p));
		var three = new StratStep("Melee back, ranged and healers on clockwise. Bombs go off in the middle", p => Tight(At(jump + (Melee(p) ? 0f : 90f), 9.8f), p));
		two.Draw(Circle(StratTone.Danger, Local(0f, -9.8f), 6f));
		foreach (var way in (float[])[-45f, 45f])
			three.Draw(Circle(StratTone.Danger, At(jump + way, 9.8f), 6f));

		for (var way = 45f; way < 360f; way += 90f)
		{
			two.Draw(Circle(StratTone.Fire, At(jump + way, 4.24f), 5f) with { When = StratWhen.Before });
			three.Draw(Circle(StratTone.Fire, At(jump + way, 4.24f), 5f));
		}

		foreach (var step in (StratStep[])[gaol, one, two, three])
			step.Draw(Marker(StratTone.Boss, titan, "Titan"));

		gaol.Guide("Gaol", p => p == healer ? "Your gaol: stay in the middle" : "Free the healer");
		one.Guide("One", "Together on the main tank");
		two.Guide("Two", "Out of the weights");
		three.Guide("Three", "Out of the weights and bombs");
		return new StratScene("P3 Weight of the Land", [gaol, one, two, three]).Case("Jailed", healer.ToString());
	}

	private static StratScene BitScene(Random random)
	{
		var melee = random.Flip() ? M1 : M2;
		var healer = random.Flip() ? H1 : H2;
		Vector2 Ring(PartyPosition p) => At(((int)p * 45f) + 22.5f, 2.5f);
		var caster = new StratStep("Bits all around: caster limit break from the very middle", p => p == R2 ? Center : Ring(p));
		for (var way = 0f; way < 360f; way += 45f)
			caster.Draw(Marker(StratTone.Object, At(way, 14f), "Bit"));

		caster.Draw(Circle(StratTone.Safe, Center, 15f));
		var heal = new StratStep("Everyone almost dead: healer limit break as soon as it lets you", Ring);
		var burn = new StratStep("Lahabrea: melee limit break, then all on Lahabrea before the cast ends", p => IsTank(p) ? At(p == MT ? 340f : 20f, 3f) : Ring(p));
		burn.Draw(Marker(StratTone.Boss, Center, "Lahabrea"));
		var tank = new StratStep("Ultima Weapon: tank limit break, then the main tank goes north", p => p == MT ? Off(0f, -3f) : Near(Off(0f, 1f), p));
		caster.Hold(p => p == R2 ? "Limit break" : null);
		heal.Hold(p => p == healer ? "Limit break" : null);
		burn.Hold(p => p == melee ? "Limit break" : null);
		tank.Hold(p => p == MT ? "Limit break" : null);
		caster.Guide("Caster", p => p == R2 ? "Limit break: from the very middle" : null);
		tank.Guide("Tank", p => p == MT ? "Limit break, then hold Ultima north" : null);
		return new StratScene("P4 Limit breaks", [caster, heal, burn, tank]);
	}
}
