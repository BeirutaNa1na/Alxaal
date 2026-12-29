// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P3: Bahamut Prime, up to Fellruin.
internal static partial class UcobStrats
{
	// The dive of a boss at the wall through the middle, as the two layouts draw it. Hitbox: what the second one adds to each side.
	private static void DiveMarks(StratStep step, string? layout, params (float Bearing, float Beside, float Half)[] dives)
	{
		step.Layout(Multi, (_, m) =>
		{
			foreach (var (bearing, beside, half) in dives)
				m.Add(Strip(0xFF0000, Turn(Off(beside, -23.5f), bearing), Turn(Off(beside, 26.5f), bearing), half));
		});
		if (layout == null)
			return;

		step.Layout(layout, (_, m) =>
		{
			foreach (var (bearing, beside, half) in dives)
				m.Add(Strip(0xC22525, Turn(Off(beside, -23.5f), bearing), Turn(Off(beside, 44f), bearing), half, 0.27f) with { Thick = 1f });
		});
	}

	private static StratScene QuickmarchScene(bool na, Random random)
	{
		var side = random.Next(8) * 45f;
		var shaker = random.Shuffled(Damage)[0];
		var puddles = random.Shuffled(Everyone)[..4];
		var twisters = random.Shuffled(Everyone)[..4];

		// Main tank's group on the left when looking at the dives. From their side: tank, healer, melee, ranged.
		static float Left(PartyPosition p) => IsFirst(p) ? -1f : 1f;
		static int Row(PartyPosition p) => (int)p / 2;
		float[] far = [16.5f, 19f, 20f, 18.5f];
		float[] ahead = [-10f, -4f, 1.5f, 7f];
		float[] outside = [25f, 60f, 100f, 140f];
		float[] inside = [37f, 70f, 110f, 150f];
		var dives = new StratStep("Beside the dives, light parties left and right: tank nearest to them, then healer, melee, ranged",
			p => Turn(Off(Left(p) * far[Row(p)], ahead[Row(p)]), side));
		foreach (var (beside, half) in ((float, float)[])[(0f, 6f), (-10f, 4f), (10f, 4f)])
			dives.Draw(Across(side, half, beside));

		dives.Draw(Marker(StratTone.Boss, At(side, 22f), "Bahamut"));
		dives.Draw(Marker(StratTone.Boss, Turn(Off(-10f, -20f), side), "Nael"), Marker(StratTone.Boss, Turn(Off(10f, -20f), side), "Twintania"));
		DiveMarks(dives, "QMT Divebombs", (side, 0f, 6f), (side, -10f, 4f), (side, 10f, 4f));
		TwisterPre(dives, true);

		var drop = new StratStep("Off the Twisters, and leave the Megaflare circles near the wall", p => At(side + (Left(p) * outside[Row(p)]), 14f));
		TwisterDrop(drop, dives, twisters, true);
		foreach (var p in puddles)
			drop.Draw(Circle(StratTone.Fire, drop.Spots[p], 6f) with { On = p });

		var into = new StratStep("Run inside them, to the middle", p => At(side + (Left(p) * inside[Row(p)]), 5f));
		foreach (var p in puddles)
			into.Draw(Circle(StratTone.Fire, drop.Spots[p], 6f));

		var last = na
			? new StratStep("Earth Shakers: healers beside the dive side, one DPS behind on the right. The other DPS stack behind on the left, tanks take the tethers at Bahamut",
				p => IsTank(p)
					? Turn(Off(Left(p) * 3.5f, -3.5f), side)
					: IsHealer(p) ? At(side + (Left(p) * 45f), 14f) : p == shaker ? At(side + 135f, 14f) : Tight(At(side + 225f, 8f), p))
			: new StratStep("Earth Shakers: healers left and right with a tank in front, one DPS at the dive side. The other DPS stack across from it",
				p => IsTank(p)
					? At(side + (Left(p) * 90f), 7f)
					: IsHealer(p) ? At(side + (Left(p) * 90f), 15f) : p == shaker ? At(side, 14f) : Tight(At(side + 180f, 8f), p));
		Stack(last, At(side + (na ? 225f : 180f), 8f), 5f);
		TankTethers(last, Center);
		Shake(last, H1, H2, shaker);
		last.Draw(Marker(StratTone.Boss, Center, "Bahamut"));
		dives.Guide("Beside", "Beside the dives");
		drop.Guide("Off", "Off your Twister, drop the Megaflare here");
		into.Guide("Inside", "Run inside the Megaflare");
		last.Guide("Shakers", p => IsTank(p) ? "Tether" : IsHealer(p) || p == shaker ? "Earth Shaker: away from the others" : "Stack: Megaflare");
		return new StratScene("P3 Quickmarch Trio", [dives, drop, into, last])
			.Case("Dives from", Point(side))
			.Case("You have", p => p == shaker || IsHealer(p) ? "Earth Shaker" : IsTank(p) ? "Tether" : "Stack");
	}

	private static StratScene BlackfireScene(Random random)
	{
		var way = random.Next(8) * 45f;
		var baiter = random.Shuffled(Everyone)[0];
		var supports = random.Shuffled(MT, OT, H1, H2);
		var damage = random.Shuffled(Damage);
		PartyPosition[] stacked = [supports[2], supports[3], damage[2], damage[3]];

		// The tank or else the first healer takes the tower at Nael.
		PartyPosition[] soak = [supports[0], supports[1]];
		Array.Sort(soak);
		PartyPosition[] others = [damage[0], damage[1]];
		Array.Sort(others);
		static float Side(PartyPosition p) => IsSupport(p) ? 1f : -1f;
		float Tower(PartyPosition p) => way + (Side(p) * (p == soak[0] || p == others[0] ? 45f : 135f));
		bool Soaks(PartyPosition p) => Array.IndexOf(stacked, p) < 0;

		var run = new StratStep("Everyone from the middle to Nael at the wall, Liquid Hells behind you", p => p == baiter ? At(way, 21.5f) : Tight(At(way, 19.5f), p));
		var bahamut = way + 225f;
		run.Draw(Across(bahamut, 6f));
		DiveMarks(run, null, (bahamut, 0f, 6f));
		run.Layout("BFT/FRT Nael Location", (_, m) => m.Add((Ring(0x0ED9C0, At(way, 23.6f), 0f, "Nael") with { Thick = 5f }).Led()));
		var split = new StratStep("Then along the wall: tanks and healers clockwise, DPS counterclockwise", p => Near(At(way + (Side(p) * 30f), 19.5f), p));
		var wait = new StratStep("No marker: beside your tower until two Hypernovas are down. Marked: on the way to the stack",
			p => Soaks(p) ? At(Tower(p), 20f) : Near(At(way + (Side(p) * 135f), 9f), p));
		var last = new StratStep("One in each tower, the four marked stack across from Nael", p => Soaks(p) ? At(Tower(p), 14f) : Tight(At(way + 180f, 9f), p));
		Stack(last, At(way + 180f, 9f), 5f);
		foreach (var far in (float[])[1f, 7f, 13f])
			run.Draw(Circle(StratTone.Fire, At(way, far), 6f));

		foreach (var far in (float[])[7f, 13f, 17f, 21.5f])
			split.Draw(Circle(StratTone.Fire, At(way, far), 6f));

		PartyPosition[] nova = [soak[0], others[1]];
		foreach (var p in nova)
		{
			var spot = At(Tower(p), 20f);
			wait.Draw(Circle(StratTone.Fire, spot, 5f) with { On = p });
			last.Draw(Circle(StratTone.Fire, spot, 5f));
			last.Layout(HypernovaCircles, (_, m) => m.Add(Ring(0xFF0000, spot, 5f) with { Fill = Filled }));
		}

		foreach (var step in (StratStep[])[wait, last])
		{
			foreach (var turn in (float[])[45f, 135f, 225f, 315f])
				step.Draw(Circle(StratTone.Tower, At(way + turn, 14f), 3f) with { When = step == wait ? StratWhen.Before : StratWhen.Always });

			step.Hold(p => Soaks(p) ? null : "Stack");
		}

		foreach (var step in (StratStep[])[run, split, wait, last])
			step.Draw(Marker(StratTone.Boss, At(way, 23.6f), "Nael"));

		var together = new StratStep("Gigaflare: everyone together at Bahamut, across from Nael", p => p == MT ? At(way, 2.5f) : Tight(At(way + 180f, 3f), p));
		together.Draw(Marker(StratTone.Boss, Center, "Bahamut"));
		run.Guide("Run", "To Nael at the wall, Liquid Hell behind you");
		split.Guide("Split", p => Side(p) > 0f ? "Along the wall clockwise" : "Along the wall counterclockwise");
		wait.Guide("Wait", p => Soaks(p) ? "Beside your tower until two pools are down" : "On to the stack across from Nael");
		last.Guide("Towers", p => Soaks(p) ? "Into your tower" : "Stack across from Nael");
		together.Guide("Together", "Gigaflare: everyone together");
		return new StratScene("P3 Blackfire Trio", [run, split, wait, last, together])
			.Case("Nael", Point(way))
			.Case("You have", p => Soaks(p) ? "Nothing: tower" : "Stack");
	}

	private static StratScene FellruinScene(bool na, Random random)
	{
		var slot = random.Next(3);
		var turn = random.Flip() ? 120f : -120f;
		var first = random.Flip() ? NaelMove.In : NaelMove.Spread;
		var second = first == NaelMove.In ? NaelMove.Spread : NaelMove.In;
		var bahamutWay = 60f + (slot * 120f);
		var naelWay = bahamutWay + turn;
		var bahamut = At(bahamutWay, 10f);
		var nael = At(naelWay, 10f);
		var twintania = At(bahamutWay - turn, 10f);
		var links = Links(na);
		var order = random.Shuffled(H1, H2, M1, M2, R1, R2, MT, OT);

		// NA: tanks left and right of Bahamut, the party across from him. EU: each under a boss.
		(Vector2, Vector2, Vector2) three = (bahamut, nael, twintania);
		var ends = FellLinks(na, three, links);
		Vector2 AtNael(NaelMove move, PartyPosition p) => move == NaelMove.In ? FellStack(na, p, three) : FellSpread(na, p, three);
		List<StratStep> steps = [];
		foreach (var move in (NaelMove[])[first, second])
		{
			var step = new StratStep($"{Says(move)}, tanks {(na ? "on Bahamut's side" : "toward the middle")}", p => AtNael(move, p));
			DrawMove(step, move, nael, nael, order);
			QuoteMarks(step, move, nael);
			step.Guide(steps.Count == 0 ? "First" : "Second", Says(move));
			steps.Add(step);
		}

		var where = na ? "tanks left and right of Bahamut, the party across from Bahamut" : "main tank under Bahamut, off tank under Twintania, the party under Nael";
		var links3 = new StratStep($"Aetheric Profusion: in the neurolinks, {where}", p => FellLink(na, p, bahamut, ends));
		var rain = new StratStep("Meteor Stream: the party spreads around its neurolink",
			p => FellRain(na, p, bahamut, ends));
		foreach (var p in order[..4])
			rain.AddOn(StratTone.Spread, p, 4f);

		TankTethers(links3, bahamut);
		steps.Add(links3);
		steps.Add(rain);
		links3.Guide("Links", p => IsTank(p) ? "Tether: into your neurolink" : "Together into the neurolink");
		rain.Guide("Rain", p => IsTank(p) ? "Stay in your neurolink" : "Meteor Stream: spread around the neurolink");
		steps.Add(new StratStep("Gigaflare: everyone together in the middle", p => Tight(Center, p)).Guide("Together", "Gigaflare: everyone together"));
		foreach (var step in steps)
		{
			foreach (var link in links)
				step.Draw(Link(link));

			step.Draw(Marker(StratTone.Boss, bahamut, "Bahamut"), Marker(StratTone.Boss, nael, "Nael"), Marker(StratTone.Boss, twintania, "Twintania"));
		}

		return new StratScene("P3 Fellruin Trio", steps)
			.Case("Bahamut", Point(bahamutWay))
			.Case("Nael", Point(naelWay))
			.Case("Quote", first == NaelMove.In ? "In, spread" : "Spread, in");
	}
}
