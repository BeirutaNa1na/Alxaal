// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P2: Ifrit.
internal static partial class UwuStrats
{
	private static readonly string[] Counts = ["First", "Second", "Third", "Fourth"];

	private static StratScene PlumeScene(Random random)
	{
		var ifrit = random.Next(4) * 90f;
		var northSouth = random.Flip() ? 0f : 180f;
		var eastWest = random.Flip() ? 90f : 270f;
		var safe = (ifrit % 180f == 0f ? eastWest : northSouth) + 180f;
		var opener = new StratStep("Look at Ifrit: the safe wall is to Ifrit's left or right, the one without a plume", p => Near(At(safe, 17f), p));
		for (var turn = 0f; turn < 360f; turn += 90f)
			opener.Draw(Circle(StratTone.Danger, At(turn + 45f, 15.6f), 8f), Circle(StratTone.Danger, At(turn, 7f), 8f));

		opener.Draw(Circle(StratTone.Danger, At(northSouth, 18f), 8f), Circle(StratTone.Danger, At(eastWest, 18f), 8f));
		opener.Draw(Through(ifrit, 9f), Marker(StratTone.Boss, At(ifrit, 18.5f), "Ifrit"));
		CycloneMarks(opener, ifrit);

		var middle = new StratStep("Ifrit lands in the middle: tank Ifrit south, shields up for Vulcan Burst",
			p => Center + Of(p, 0f, 6.5f, 0f, -3.5f, -2f, -5.5f, 2f, -5.5f, -1f, -4.5f, 1f, -4.5f, -3f, -6.5f, 3f, -6.5f));
		middle.Draw(Marker(StratTone.Boss, Center, "Ifrit"));
		opener.Guide("Opener", "To the wall without a plume");
		middle.Guide("Middle", "North of Ifrit");
		return new StratScene("P2 Radiant Plume", [opener, middle]).Case("Ifrit", Point(ifrit));
	}

	// The four nails in the order they are killed, and later Ifrit's dashes.
	private static float[] Nails(float pattern) => [pattern + 225f, pattern, pattern + 135f, pattern + 90f];

	private static Vector2 Nail(float bearing) => At(bearing, bearing % 90f == 0f ? 10f : 9.9f);

	private static StratScene NailScene(UwuNails side, Random random)
	{
		var (left, right) = side == UwuNails.Left ? (R1, R2) : (R2, R1);

		// The pattern always looks the same, turned to one of four sides.
		var pattern = random.Next(4) * 90f;
		var nails = Nails(pattern);
		var healer = random.Flip() ? H1 : H2;
		var turn = pattern - 180f;
		Vector2 Local(float x, float z) => Turn(Off(x, z), turn);
		Vector2 Rim(float bearing) => At(bearing + turn, 16.5f);
		var ifrit = Local(-6f, -3f);
		Vector2 Party(PartyPosition p) => Near(Local(1.5f, -1.5f), p);
		var first = new StratStep("Ifrit between the two close nails, R1 and R2 drop Eruptions on the nails",
			p => p == MT ? Local(-9.5f, -3.5f) : p == left ? Rim(60f) : p == right ? Rim(160f) : Party(p));
		var last = new StratStep("Eruptions on along the wall, Searing Wind healer to the wall opposite",
			p => p == MT ? Local(-9.5f, -3.5f) : p == left ? Rim(-40.5f) : p == right ? Rim(260.5f) : p == healer ? Rim(112.5f) : Party(p));
		first.Hold(p => p is R1 or R2 ? "Eruption" : null);
		last.Hold(p => p is R1 or R2 ? "Eruption" : null);
		foreach (var step in (StratStep[])[first, last])
		{
			step.AddOn(StratTone.Spread, R1, 8f);
			step.AddOn(StratTone.Spread, R2, 8f);
		}

		foreach (var bait in (float[])[60f, 26.5f, -7f, 160f, 193.5f, 227f])
			last.Draw(Circle(StratTone.Danger, Rim(bait), 8f) with { When = StratWhen.Before });

		last.Give(healer, SearingWind, 18);
		last.AddOn(StratTone.Spread, healer, 14f);
		SearingMarks(last, healer);

		var kill = new StratStep("Kill order: the two far nails, then the close pair, each time the corner before the wall", p => p == MT ? Local(-9.5f, -3.5f) : Party(p));
		foreach (var step in (StratStep[])[first, last, kill])
		{
			step.Draw(Marker(StratTone.Boss, ifrit, "Ifrit"));
			for (var i = 0; i < 4; i++)
				step.Draw(Marker(StratTone.Object, Nail(nails[i]), $"{i + 1}"));
		}

		first.Guide("Nails", p => p == MT ? "Pull Ifrit between the two close nails" : p is R1 or R2 ? "Bait Eruptions here" : "Between the nails");
		last.Guide("Nails", p => p is R1 or R2 ? "On along the wall" : p == healer ? "Searing Wind: away from everyone" : p == MT ? null : "Between the nails");
		kill.Guide("Kill", "In the middle");
		return new StratScene("P2 Infernal Nails", [first, last, kill]).Case("Last nail", Point(nails[3])).Case("Searing Wind", healer.ToString());
	}

	private static StratScene CornerScene(Random random)
	{
		var pattern = random.Next(4) * 90f;
		var turn = pattern - 180f;
		var healer = random.Flip() ? H1 : H2;
		var second = random.Flip() ? H1 : H2;
		var crush = random.Shuffled(M1, M2, R1, R2)[0];
		Vector2 Rim(float bearing, float far = 16.5f) => At(bearing + turn, far);
		var corner = Rim(315f, 15.8f);
		Vector2 Party(PartyPosition p) => p == MT ? Rim(315f, 17.8f) : Near(corner, p);
		var bait = new StratStep("Ifrit to the corner clockwise of the last nail. R1 and R2 start clockwise, the healer counterclockwise",
			p => p == R1 ? Rim(97f) : p == R2 ? Rim(103f) : p == healer ? Rim(225f) : Party(p));
		bait.Hold(p => p is R1 or R2 ? "Eruption" : null);
		bait.AddOn(StratTone.Spread, healer, 14f);

		var dash = new StratStep("Eruptions dropped toward the party, two clones dash across: all in the corners", p => p == healer ? Rim(225f) : Party(p));
		foreach (var spot in (float[])[100f, 66.5f, 33f, -0.5f])
		{
			var drop = Circle(StratTone.Danger, Rim(spot, 17f), 8f);
			bait.Draw(spot == 100f ? drop with { On = R1 } : drop with { When = StratWhen.Before, On = R1 });
		}

		dash.Draw(Through(turn, 9f), Through(turn + 90f, 9f));
		dash.AddOn(StratTone.Spread, healer, 14f);
		CycloneMarks(dash, turn, turn + 90f);
		var stack = new StratStep("Flaming Crush: party stacks, the next Searing Wind healer goes one corner clockwise",
			p => p == second ? Rim(45f) : p == healer ? Rim(225f) : Tight(corner, p));
		stack.AddOn(StratTone.Stack, crush, 4f);
		foreach (var step in (StratStep[])[bait, dash, stack])
		{
			step.Give(healer, SearingWind);
			step.Draw(Marker(StratTone.Boss, Rim(315f, 12f), "Ifrit"));
			SearingMarks(step, healer);
		}

		string? Stay(PartyPosition p) => p == MT ? "Pull Ifrit into the corner" : "Corner clockwise of the last nail";
		bait.Guide("Bait", p => p is R1 or R2 ? "Bait Eruptions here" : p == healer ? "Searing Wind: a corner for yourself" : Stay(p));
		dash.Guide("Dash", p => p == healer ? "Searing Wind: a corner for yourself" : Stay(p));
		stack.Guide("Stack", p => p == second ? "Searing Wind: a corner for yourself" : Stay(p));
		return new StratScene("P2 Crimson Cyclone 1", [bait, dash, stack])
			.Case("Last nail", Point(turn + 270f))
			.Case("Searing Wind", healer == second ? $"{healer} twice" : $"{healer}, then {second}")
			.Case("Flaming Crush", crush.ToString());
	}

	private static StratScene DashScene(Random random)
	{
		var pattern = random.Next(4) * 90f;
		var dashes = Nails(pattern);
		var awake = random.Next(4);
		var healer = random.Flip() ? H1 : H2;
		var last = dashes[3];

		// First and third stop in the corner, second and fourth one step on.
		var far = awake is 1 or 3;
		Vector2 Spot(PartyPosition p, float turn) => p == healer ? At(last + turn + 180f, 17f) : Near(At(last + turn, 17f), p);
		var wait = new StratStep("Wait at the last nail, Searing Wind healer across: the first one goes past you", p => Spot(p, 0f));
		var step = new StratStep("Counterclockwise, to where the first one passed", p => Spot(p, -45f));
		var end = new StratStep(far ? "The blue one came second or fourth: one more step counterclockwise" : "The blue one came first or third: stay", p => Spot(p, far ? -90f : -45f));
		wait.Draw(Through(dashes[0], 9f));

		// The blue one dashes a second time as a cross, two seconds after its own dash.
		step.Draw(Through(dashes[1], 9f));
		if (!far)
			step.Draw(Through(dashes[2], 9f));

		end.Draw(Through(dashes[3], 9f));
		var cross = awake == 0 ? step : end;
		cross.Draw(Through(dashes[awake] + 45f, 5f), Through(dashes[awake] - 45f, 5f));
		if (far)
			end.Draw(Through(dashes[2], 9f));

		foreach (var s in (StratStep[])[wait, step, end])
		{
			s.Give(healer, SearingWind);
			s.AddOn(StratTone.Spread, healer, 14f);
			SearingMarks(s, healer);
			for (var i = 0; i < 4; i++)
				s.Draw(Marker(i == awake ? StratTone.Lightning : StratTone.Boss, At(dashes[i], 19f), $"{i + 1}"));
		}

		CycloneMarks(wait, dashes[0], dashes[1]);
		CycloneMarks(step, dashes[1], dashes[2]);
		CycloneMarks(end, dashes[2], dashes[3]);
		wait.Guide("Dash", p => p == healer ? "Wait across from the party" : "Wait at the last nail");
		step.Guide("Dash", "One step counterclockwise");
		end.Guide("Dash", far ? "One step counterclockwise" : "Stay");
		return new StratScene("P2 Crimson Cyclone 2", [wait, step, end])
			.Case("Blue one", $"{Counts[awake]}")
			.Case("Last nail", Point(last))
			.Case("Searing Wind", healer.ToString());
	}
}
