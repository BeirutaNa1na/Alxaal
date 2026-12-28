// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Globalization;
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P3.
internal static partial class FruStrats
{
	/// <summary>Who goes first of two with the same fire, supports and then DPS.</summary>
	private static PartyPosition[] RelativityOrder(bool na) => na ? [H2, H1, MT, OT, R2, R1, M1, M2] : [H1, MT, OT, H2, R1, M1, M2, R2];

	/// <summary>How far out the fires go.</summary>
	private const float FireFar = 18f;

	/// <summary>Where you bait an hourglass: on the side its laser turns away from.</summary>
	private static Vector2 GlassSpot(float way, bool clockwise) => At(way + (clockwise ? -15f : 15f), 11f);

	/// <summary>How far out the first returns are placed, by lane: the eruptions between the hourglasses and the middle, the water in the middle.</summary>
	private static float ReturnFar(float lane) => lane switch { 270f => 1f, 90f => 10f, _ => 8f };

	private static StratScene RelativityScene(bool na, Random random)
	{
		// Bearings from the yellow side, as the script has them with "base is north" off.
		var turn = random.Next(8) * 45f;
		var list = RelativityOrder(na);
		var supports = random.Shuffled(Supports);
		var dps = random.Shuffled(Damage);
		var iceOnSupport = random.Next(2) == 0;
		var has = new Dictionary<PartyPosition, string>();
		var lane = new Dictionary<PartyPosition, float>();

		void Give(PartyPosition p, string what, float bearing)
		{
			has[p] = what;
			lane[p] = bearing;
		}

		Give(supports[0], "Fire, 10s", 180f);
		Give(supports[1], "Fire, 20s", 90f);
		Give(dps[0], "Fire, 20s", 270f);
		Give(dps[1], "Fire, 30s", 0f);
		var late = Array.FindAll(list, p => p == supports[2] || p == supports[3]);
		var early = Array.FindAll(list, p => p == dps[2] || p == dps[3]);
		Give(late[0], "Fire, 30s", 135f);
		Give(late[1], "Fire, 30s", 225f);
		Give(early[0], "Fire, 10s", 45f);
		Give(early[1], "Fire, 10s", 315f);

		// The ice replaces the only 10 second fire of a support, or the only 30 second one of a DPS.
		var ice = iceOnSupport ? supports[0] : dps[1];
		has[ice] = "Ice";

		// Stacks for the middle at 10, 20 and 30 seconds, never on someone who is out with a fire then.
		var holy = random.Shuffled(Everyone);
		var stack = new PartyPosition[3];
		for (var i = 0; i < 3; i++)
		{
			stack[i] = Array.Find(holy, p => has[p] != $"Fire, {i + 1}0s" && Array.IndexOf(stack, p, 0, i) < 0);
		}

		float[] clockwise = new float[8];
		for (var i = 0; i < 8; i++)
		{
			clockwise[i] = random.Next(2) == 0 ? -15f : 15f;
		}

		// Fires, returns and what goes off at the end, with the times from logs: the first returns are at 16 seconds, those of the
		// eyes at 26. The 20 second fire of a DPS has the water that's stacked in the middle, the other early returns an eruption.
		bool Eyes(PartyPosition p) => lane[p] is 0f or 135f or 225f;
		void Debuffs(StratStep step, int past)
		{
			foreach (var p in Everyone)
			{
				void Left(uint status, int seconds)
				{
					if (seconds > past)
					{
						step.Give(p, status, seconds - past);
					}
				}

				var fire = has[p] == "Ice" ? 21 : int.Parse(has[p][6..8], CultureInfo.InvariantCulture) + 1;
				var back = Eyes(p) ? 26 : 16;
				Left(has[p] == "Ice" ? 2462u : 2455u, fire);
				var holds = Array.IndexOf(stack, p);
				if (holds >= 0)
				{
					Left(2454, (holds * 10) + 11);
				}

				Left(2464, back);
				if (past >= back)
				{
					step.Give(p, 2452);
				}

				Left(Eyes(p) ? 2456u : lane[p] == 270f ? 2461u : 2460u, 43);
			}

			step.WaterSeconds();
		}

		// Your own circle only; Splatoon keeps the others' off. Size: 2 yalms in the fires' places, 1 for a return, half of one to bait.
		StratStep Step(string title, float[] glasses, Func<float, (Vector2 At, float Size)> spot, int past)
		{
			var step = new StratStep(title);
			foreach (var p in Everyone)
			{
				step.Spots[p] = spot(lane[p]).At;
				step.Has[p] = has[p];
			}

			foreach (var glass in (float[])[0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f])
			{
				step.Shapes.Add(Marker(glasses.Contains(glass) ? StratTone.Danger : StratTone.Object, At(glass + turn, 9.5f), string.Empty));
			}

			foreach (var p in Everyone)
			{
				if (glasses.Contains(lane[p]))
				{
					step.Draw(Cone(StratTone.Danger, At(lane[p] + turn, 9.5f), step.Spots[p], 10f, 12f));
				}
			}

			Debuffs(step, past);
			return step.Script(Scripts + "P3_Ultimate_Relativity", (me, m) =>
			{
				var (at, size) = spot(lane[me]);
				m.Add(Goal(at, size));
				foreach (var p in Everyone)
				{
					// The laser that follows whoever is closest to the hourglass.
					if (glasses.Contains(lane[p]))
					{
						var from = At(lane[p] + turn, 9.5f);
						m.Add(Strip(0xFF0000, from, from + (Vector2.Normalize(step.Spots[p] - from) * 20f), 2.5f, 0.25f) with { When = StratWhen.After });
					}
				}
			});
		}

		(Vector2 At, float Size) Hourglass(float at) => (GlassSpot(at + turn, clockwise[(int)(at / 45f)] < 0f), 0.5f);
		(Vector2 At, float Size) Middle = (Center, 2f);
		(Vector2 At, float Size) NearMiddle(float at) => (At(at + turn, 1f), 0.5f);

		StratStep Fire(string title, int past, params float[] outside)
		{
			// The ice stays in the middle in the place of its fire.
			var step = Step(title, [], at => !outside.Contains(at) ? Middle : at == lane[ice] ? (Center, 1f) : (At(at + turn, FireFar), 2f), past);
			foreach (var p in Everyone)
			{
				if (outside.Contains(lane[p]) && p != ice)
				{
					step.AddOn(StratTone.Fire, p, 8f);
				}
			}

			step.Shapes.Add(Circle(StratTone.Stack, Center, 6f));
			return step;
		}

		// Eruptions between the hourglass and the middle, the water in the middle.
		(Vector2 At, float Size) Return(float at) => at == 270f ? NearMiddle(at) : (At(at + turn, ReturnFar(at)), 1f);

		// Everyone is sent back to where they placed their return, and the eyes go off there. Nobody can turn by then.
		var back = new StratStep("Return", p => (Eyes(p) ? NearMiddle(lane[p]) : Return(lane[p])).At);
		Debuffs(back, 41);
		back.Hold(p => has[p]).Draw(Circle(StratTone.Stack, Center, 6f), new StratShape(StratShapeKind.Eye, StratTone.Danger, Center));
		foreach (var p in Everyone)
		{
			back.Looks[p] = Bearing(Center, back.Spots[p]);
			back.Guide("Return", "Look away from the middle");
			if (!Eyes(p) && lane[p] != 270f)
			{
				back.AddOn(StratTone.Spread, p, 6f);
			}
		}

		var last = Step("The last hourglasses", [90f, 270f], at => at is 90f or 270f ? Hourglass(at) : Middle, 33);
		last.Script(Scripts + "P3_Ultimate_Relativity", static (_, m) => m.Add(Words(Center, "Look Outside", size: 5f)));
		return new StratScene("P3 Ultimate Relativity",
		[
			Fire("First fires", 8, 45f, 315f, 180f),
			Step("The first hourglasses", [0f, 135f, 225f], at => at is 0f or 135f or 225f ? Hourglass(at) : Return(at), 13),
			Fire("Second fires", 18, 90f, 270f),
			Step("The hourglasses without a tether", [45f, 180f, 315f], at => at is 45f or 180f or 315f ? Hourglass(at) : at is 90f or 270f ? Middle : NearMiddle(at), 23),
			Fire("Third fires", 28, 0f, 135f, 225f),
			last,
			back,
		])
			.Case("Your debuff", p => has[p])
			.Case("Yellow side", Compass[(int)(turn / 45f)]);
	}

	#region Apocalypse

	/// <summary>Who starts on which side for the waters, in the order that decides who swaps: the earlier one of two with the same water.</summary>
	private static (PartyPosition[] Left, PartyPosition[] Right) WaterSides(bool byGroup) =>
		byGroup ? ([MT, M1, R1, H1], [OT, M2, R2, H2]) : ([MT, OT, H1, H2], [M1, M2, R1, R2]);

	private static (bool Left, int Slot) HomePlace(bool byGroup, PartyPosition p)
	{
		var (left, right) = WaterSides(byGroup);
		return left.Contains(p) ? (true, Array.IndexOf(left, p)) : (false, Array.IndexOf(right, p));
	}

	/// <summary>
	/// Everyone's side and place there. Who has the same water as someone after them on their side goes over, to the place of the one
	/// who comes the other way.
	/// </summary>
	/// <param name="shortFirst">Whether two who swap go in the order of their waters, as AsuMech's party, and not in that of the list.</param>
	private static Dictionary<PartyPosition, (bool Left, int Slot)> WaterPlaces<T>(bool byGroup, Func<PartyPosition, T> water, bool shortFirst = false) where T : IEquatable<T>
	{
		var places = new Dictionary<PartyPosition, (bool, int)>();
		var (left, right) = WaterSides(byGroup);
		foreach (var p in Everyone)
		{
			places[p] = HomePlace(byGroup, p);
		}

		List<PartyPosition> Goes(PartyPosition[] four, Func<PartyPosition, T> water)
		{
			var goes = new List<PartyPosition>();
			for (var i = 0; i < four.Length - 1; i++)
			{
				var mine = water(four[i]);
				if (Array.Exists(four[(i + 1)..], o => water(o).Equals(mine)))
				{
					// By their waters: those without one come first there too.
					var place = shortFirst ? goes.FindIndex(p => Comparer<T>.Default.Compare(water(p), mine) > 0) : -1;
					goes.Insert(place < 0 ? goes.Count : place, four[i]);
				}
			}

			return goes;
		}

		var (overLeft, overRight) = (Goes(left, water), Goes(right, water));
		for (var i = 0; i < Math.Min(overLeft.Count, overRight.Count); i++)
		{
			(places[overLeft[i]], places[overRight[i]]) = (places[overRight[i]], places[overLeft[i]]);
		}

		return places;
	}

	/// <summary>The first stacks: northwest and southeast in EU, west and east in NA.</summary>
	private static Vector2 WaterStack(bool na, bool left) => At((na ? 270f : 315f) + (left ? 0f : 180f), na ? 7f : 8.3f);

	private static string WaterWords(bool left, bool swaps) => $"{(swaps ? "Swap" : "Stay")}: stack {(left ? "left" : "right")}";

	// Spirit Taker, by side and place there, as in 8 EU and 8 NA kills.
	private static readonly Vector2[] TakerEU = [new(100.2f, 92.7f), new(93.8f, 99.7f), new(94f, 87.1f), new(87.3f, 93.6f), new(100.8f, 106.8f), new(106.3f, 101.2f), new(106.2f, 115f), new(112.3f, 106.4f)];
	private static readonly Vector2[] TakerNA = [new(95.2f, 95.5f), new(96.2f, 104.8f), new(87.9f, 96.4f), new(87.1f, 104.8f), new(104.7f, 106.2f), new(104.8f, 94.8f), new(114.5f, 105.7f), new(113.4f, 95.7f)];

	private static Vector2 TakerSpot(bool na, (bool Left, int Slot) place) => (na ? TakerNA : TakerEU)[place.Slot + (place.Left ? 0 : 4)];

	/// <summary>The way to the side that is safe at first, for the players on the left or the right.</summary>
	/// <param name="line">The first two explosions' line, clockwise from north.</param>
	private static float SafeSide(bool left, float line, bool clockwise)
	{
		var safe = (clockwise ? 315f : 45f) + line;
		int[] own = [315, 0, 270, 225];
		return own.Contains((int)safe % 360) == left ? safe : safe + 180f;
	}

	/// <summary>
	/// The four spots of a side, as Splatoon marks them too: tanks or melee closer in and the other two at the wall, each with 1 on
	/// the clockwise side.
	/// </summary>
	private static Vector2 SpreadSpot(int slot, float side, bool clockwise)
	{
		Vector2[] spots = [new(100f, 90.5f), new(93f, 93.5f), new(106f, 81.5f), new(96f, 81f)];
		var spot = spots[clockwise ? slot : slot ^ 1];
		return StratMap.Turn(clockwise ? spot : new Vector2(200f - spot.X, spot.Y), side);
	}

	/// <summary>The way to where Darkest Dance is baited: next to the safe side, where the explosions are over.</summary>
	private static float DanceSide(float safe, bool clockwise) => safe + (clockwise ? -45f : 45f);

	private static string DanceWords(bool baits) => baits ? "Tankbuster: far out" : "Stay in the middle";

	#endregion

	private static StratScene ApocalypseScene(bool na, FruApocalypse strat, Random random)
	{
		var byGroup = !na && strat == FruApocalypse.ByGroup;
		var (northwest, southeast) = WaterSides(byGroup);

		// Two of each water. With the same one twice on a side, the second in the list swaps over.
		var waters = random.Shuffled("Water, 10s", "Water, 10s", "Water, 29s", "Water, 29s", "Water, 38s", "Water, 38s", "No water", "No water");
		var has = new Dictionary<PartyPosition, string>();
		for (var i = 0; i < 8; i++)
		{
			has[Everyone[i]] = waters[i];
		}

		var places = WaterPlaces(byGroup, p => has[p]);
		var swaps = new HashSet<PartyPosition>(Array.FindAll(Everyone, p => places[p].Left != northwest.Contains(p)));
		bool Left(PartyPosition p) => places[p].Left;
		string Has(PartyPosition p) => swaps.Contains(p) ? $"{has[p]}, swap" : has[p];

		StratStep Waters(StratStep step, int past)
		{
			foreach (var p in Everyone)
			{
				step.Has[p] = Has(p);
				var seconds = has[p] == "No water" ? 0 : int.Parse(has[p][7..9], CultureInfo.InvariantCulture);
				if (seconds > past)
				{
					step.Give(p, 2461, seconds - past);
				}
			}

			return step.WaterSeconds();
		}

		// The first two explosions' line, and which way the rest go round from it.
		var clockwise = random.Next(2) == 0;
		var line = random.Next(4) * 45f;
		var leftSafe = SafeSide(true, line, clockwise);
		// The script's places, turned by the line: 1 to 4 from north to southeast, their opposites below zero, 0 in the middle.
		Vector2 Blast(int place) => place == 0 ? Center
			: At(line + (place switch { 1 => 0f, 2 => 45f, 3 => 90f, 4 => 135f, -1 => 180f, -2 => 225f, -3 => 270f, _ => 315f }), 14f);
		int[][] blasts = clockwise
			? [[0, 1, -1], [0, 1, -1, 2, -2], [1, 2, 3, -1, -2, -3], [2, 3, 4, -2, -3, -4], [1, 3, 4, -1, -3, -4], [1, 2, 4, -1, -2, -4]]
			: [[0, 1, -1], [0, 1, -1, 4, -4], [1, 3, 4, -1, -3, -4], [2, 3, 4, -2, -3, -4], [1, 2, 3, -1, -2, -3], [1, 2, 4, -1, -2, -4]];

		// The next explosions in red and the ones after them, where they're new, in yellow.
		void Blasts(List<StratMark> m, int wave, StratWhen when = StratWhen.Always)
		{
			foreach (var place in blasts[wave])
			{
				m.Add(Ring(0xFF0000, Blast(place), 9f) with { Fill = Filled, When = when });
			}

			foreach (var place in wave < 5 ? blasts[wave + 1] : [])
			{
				if (!blasts[wave].Contains(place))
				{
					m.Add(Ring(0xFFFD00, Blast(place), 9f) with { Fill = 0.25f, When = when });
				}
			}
		}

		const string Apocalypse = Scripts + "P3_Apocalypse";

		// NA spreads by role, without the swaps.
		(bool Left, int Slot) SpreadPlace(PartyPosition p) => na ? HomePlace(byGroup, p) : places[p];
		float SpreadSide(PartyPosition p) => SpreadPlace(p).Left ? leftSafe : leftSafe + 180f;
		StratMark FirstLine() => Strip(0xFF0000, Blast(1), Blast(-1)) with { Thick = 4f };
		void SpreadSpots(PartyPosition me, List<StratMark> m)
		{
			for (var slot = 0; slot < 4; slot++)
			{
				m.Add(Band(0x00FF21, SpreadSpot(slot, SpreadSide(me), clockwise), 0.5f, 0.7f) with { Fill = 1f, Thick = 1f });
			}
		}

		var first = new StratStep("First stacks");
		foreach (var p in Everyone)
		{
			first.Spots[p] = WaterStack(na, Left(p));
		}

		first.Guide("First stacks", p => WaterWords(places[p].Left, swaps.Contains(p)));
		first.Shapes.Add(Marker(StratTone.Boss, Center, "Gaia"));
		first.Shapes.Add(Circle(StratTone.Stack, WaterStack(na, true), 6f));
		first.Shapes.Add(Circle(StratTone.Stack, WaterStack(na, false), 6f));

		Waters(first, 9).Script(Apocalypse, (_, m) =>
		{
			m.Add(FirstLine());
		});
		first.Layout("P3 - Spirit taker stack", static (me, m) => StackMark(me, m, ">>> STACK <<<"));

		// Gaia jumps at a random player: everyone apart on their own side. Who swapped takes the other one's spot.
		var taker = new StratStep("Spirit Taker", p => TakerSpot(na, places[p])).Guide("Spirit Taker", "Spread");
		foreach (var p in Everyone)
		{
			taker.AddOn(StratTone.Spread, p, 5f);
		}

		Waters(taker, 13).Draw(Marker(StratTone.Boss, Center, "Gaia")).Script(Apocalypse, (me, m) =>
		{
			m.Add(FirstLine());
			SpreadSpots(me, m);
			Blasts(m, 0);
		});
		taker.Layout("P3 - Spirit taker spread", static (me, m) => SpreadMarks(me, m, 5.1f));

		var spread = new StratStep("Spread", p => SpreadSpot(SpreadPlace(p).Slot, SpreadSide(p), clockwise)).Guide("Spread", "Spread");

		// The script's circles before the second stacks are for a whole side, so four players would stand in one: hidden.
		foreach (var step in (StratStep[])[first, taker, spread])
		{
			_ = step.Aside(Apocalypse).Hidden(Apocalypse);
		}

		foreach (var p in Everyone)
		{
			spread.AddOn(StratTone.Spread, p, 6f);
		}

		foreach (var place in blasts[1])
		{
			spread.Shapes.Add(Circle(StratTone.Danger, Blast(place), 9f));
		}

		var second = new StratStep("Second stacks");
		foreach (var p in Everyone)
		{
			second.Spots[p] = At(Left(p) ? leftSafe : leftSafe + 180f, 4f);
		}

		foreach (var place in blasts[4])
		{
			second.Shapes.Add(Circle(StratTone.Danger, Blast(place), 9f));
		}

		second.Shapes.Add(Circle(StratTone.Stack, At(leftSafe, 4f), 6f));
		second.Shapes.Add(Circle(StratTone.Stack, At(leftSafe + 180f, 4f), 6f));

		Waters(spread, 21).Script(Apocalypse, (me, m) =>
		{
			SpreadSpots(me, m);
			Blasts(m, 0, StratWhen.Before);
			Blasts(m, 1, StratWhen.After);
		});
		Waters(second, 26).Script(Apocalypse, (me, m) =>
		{
			m.Add(Ring(0xFFF000, second.Spots[me], 0.75f, ">>> Stack <<<").Led() with { Thick = 5f, Ink = 0xFFAD00 });
			Blasts(m, 3, StratWhen.Before);
			Blasts(m, 4, StratWhen.After);
		});

		// The OT takes it far out where no explosion comes any more, on their own side.
		var gaia = DanceSide(Left(OT) ? leftSafe : leftSafe + 180f, clockwise);
		var dance = new StratStep("Darkest Dance", p => p == OT ? At(gaia, 17f) : At(Left(p) ? leftSafe : leftSafe + 180f, 2f));
		dance.Guide("Dance", p => DanceWords(p == OT));
		Waters(dance, 31).Draw(Circle(StratTone.Danger, At(gaia, 17f), 8f));
		dance.Script(Apocalypse, (_, m) => Blasts(m, 5, StratWhen.Before));
		var last = new StratStep("Knockback and last stacks");
		foreach (var p in Everyone)
		{
			last.Spots[p] = At(gaia + (Left(p) ? -20f : 20f), 8f);
		}

		last.Shapes.Add(Marker(StratTone.Boss, At(gaia, 12f), "Gaia"));
		Waters(last, 34).Script(Apocalypse, (me, m) =>
		{
			m.Add(Ring(0xFF8200, last.Spots[me], 1f, ">>> Stack <<<").Led() with { Thick = 4f, Dim = 1f });
			m.Add(Ring(0xFF0000, At(gaia, 12f), 0f).Led() with { Thick = 4f, Past = 22f, HeadTo = true });
		});
		foreach (var side in (bool[])[true, false])
		{
			var from = At(gaia + (side ? -20f : 20f), 8f);
			last.Draw(Arrow(StratTone.Tether, from, Push(At(gaia, 12f), from, 21f)));
		}

		return new StratScene("P3 Apocalypse", [first, taker, spread, second, dance, last])
			.Case("Your water", p => has[p])
			.Case("Swap", p => swaps.Contains(p) ? "You swap over" : "You stay")
			.Case("Explosions turn", clockwise ? "Clockwise" : "Counterclockwise")
			.Case("They start", $"{Compass[(int)(line / 45f)]} and {Compass[(int)(line / 45f) + 4]}");
	}

	/// <summary>One tank takes it alone in front; everyone else is behind her.</summary>
	private static Vector2 HaloSpot(PartyPosition p, bool takes) => takes ? new(100f, 92.5f)
		: Of(p, 97, 104.5f, 97, 104.5f, 97.5f, 107, 99, 105.5f, 100.5f, 104.5f, 103, 104.5f, 102.5f, 107.5f, 104, 106);

	private static string? HaloWords(bool takes) => takes ? "Tankbuster: alone in front" : null;

	private static StratScene HaloScene(Random _)
	{
		var step = new StratStep("Black Halo", static p => HaloSpot(p, p == MT)).Guide("Halo", static p => HaloWords(p == MT)).Rest(static p => p != MT);
		step.Hold(static p => p == MT ? "Tankbuster" : null).Draw(Marker(StratTone.Boss, Center, "Gaia"), Fan(StratTone.Danger, Center, 0f, 90f, 20f));
		return new StratScene("P3 Black Halo", [step]);
	}
}
