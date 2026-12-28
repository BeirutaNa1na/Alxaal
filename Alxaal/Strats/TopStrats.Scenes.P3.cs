// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P3.
internal static partial class TopStrats
{
	private const uint SniperSpread = 3425;
	private const uint SniperStack = 3426;

	/// <summary>Where to go, clockwise from north. Place: 0 and 1 for the two stacks from the west to the east, 2 to 5 for the spreads.</summary>
	private static float TransitionSide(bool na, int place)
	{
		var (_, naur, lpdu) = TransitionSpots[place];
		return 30f + ((na ? naur : lpdu) * 60f);
	}

	// Everyone stands between a first and a second hand. North: the first three are north, southeast and southwest, else the other way
	// up. Over: yalms away from the first hand, or toward it; down: from the middle.
	private static Vector2 TransitionSpot(float side, bool north, float over, float down) =>
		Turn(Off((MathF.Round((side - 30f) / 60f) % 2f == 0f) == north ? over : -over, -down), side);

	private static Vector2 HugSpot(float side, bool north) => TransitionSpot(side, north, 3.5f, 18.4f);

	private static Vector2 RingSpot(float side, bool north) => TransitionSpot(side, north, 3f, 16.5f);

	private static Vector2 TuckSpot(float side, bool north) => TransitionSpot(side, north, -4.5f, 16f);

	private static StratScene TransitionScene(bool na, Random random)
	{
		var order = TransitionOrder(na);
		var players = random.Shuffled(Everyone);
		PartyPosition[] InOrder(PartyPosition[] some) => Array.FindAll(order, p => some.Contains(p));
		var spreads = InOrder(players[..4]);
		var stacks = InOrder(players[4..6]);
		var free = InOrder(players[6..]);
		int Group(PartyPosition p) => spreads.Contains(p) ? 2 + Array.IndexOf(spreads, p) : Array.IndexOf(stacks.Contains(p) ? stacks : free, p);
		float Side(PartyPosition p) => TransitionSide(na, Group(p));

		// The first three hands.
		var north = random.Flip();
		float[] first = north ? [0f, 120f, 240f] : [60f, 180f, 300f];
		float[] second = north ? [60f, 180f, 300f] : [0f, 120f, 240f];

		StratStep Step(string title, Func<PartyPosition, Vector2> spot, int seconds, float mark)
		{
			var step = new StratStep(title, spot);
			step.Hold(p => spreads.Contains(p) ? "Spread" : stacks.Contains(p) ? "Stack" : "Nothing");
			foreach (var p in Everyone)
			{
				if (!free.Contains(p))
				{
					step.Give(p, spreads.Contains(p) ? SniperSpread : SniperStack, seconds);
				}
			}

			step.Script(Scripts + "P3_Transition", (me, m) => m.Add(Goal(spot(me), mark) with { Fill = 0.5f, Thick = 10f }));
			step.Layout("P3 Stack/spread debuffs", (_, m) =>
			{
				foreach (var p in Everyone)
				{
					if (free.Contains(p))
					{
						continue;
					}

					var spread = spreads.Contains(p);
					m.Add(seconds > 15
						? Words(p, spread ? "SPREAD" : ">>>STACK<<<", 0x000000, 1.5f) with { Paper = spread ? 0xFF00FFu : 0xFFFFFFu, Dim = 1f }
						: Ring(spread ? 0xFF00FFu : 0xFFFFFFu, p, 5.5f) with { Fill = 0.31f });
				}
			});
			return step;
		}

		void Hands(StratStep step, float[] hands, bool danger, string layout)
		{
			foreach (var hand in hands)
			{
				if (danger)
				{
					step.Draw(Circle(StratTone.Danger, At(hand, 14f), 11f));
				}

				step.Draw(Marker(StratTone.Object, At(hand, 14f), "Hand"));
			}

			if (danger)
			{
				step.Layout(layout, (_, m) =>
				{
					foreach (var hand in hands)
					{
						m.Add(Ring(0xFF0000, At(hand, 14f), 11f) with { Fill = 0.27f });
					}
				});
			}
		}

		void Wave(StratStep step, int ring)
		{
			step.Draw(ring == 0 ? Circle(StratTone.Danger, Center, 6f) : Donut(StratTone.Danger, Center, ring * 6f, (ring + 1) * 6f));
			step.Layout($"P3/P4 Wave Repeater {ring + 1}", (_, m) => m.Add(ring == 0
				? Ring(0xFF0000, Center, 6f) with { Fill = 0.55f }
				: Band(0xFF0000, Center, ring * 6f, (ring + 1) * 6f) with { Fill = Filled, Thick = 5f }));
		}

		var go = Step("Debuffs: go to your side", p => At(Side(p), 17.3f), 19, 2.17f).Guide("Side", p => $"{(spreads.Contains(p) ? "Spread" : "Stack")}: your side");
		var hug = Step($"First hands {(north ? "north" : "south")}: lean away from them", p => HugSpot(Side(p), north), 16, 0.8f).Guide("Hands", "Away from the hand");
		Hands(hug, first, true, "P3 Hands explosion - 1");
		Wave(hug, 0);
		var step3 = Step("Last ring: step in, then back to the wall", p => RingSpot(Side(p), north), 9, 0.8f).Guide("Ring", "In for the ring");
		Hands(step3, first, true, "P3 Hands explosion - 1");
		Hands(step3, second, false, string.Empty);
		Wave(step3, 3);
		var tuck = Step("First hands are gone: tuck in, stacks and spreads", p => TuckSpot(Side(p), north), 1, 0.8f).Guide("Tuck", p => spreads.Contains(p) ? "Spread here" : "Stack here");
		Hands(tuck, second, true, "P3 Hands explosion - 2");
		Wave(tuck, 3);
		foreach (var p in spreads)
		{
			tuck.AddOn(StratTone.Spread, p, 6f);
		}

		foreach (var p in stacks)
		{
			tuck.AddOn(StratTone.Stack, p, 6f);
		}

		return new StratScene("P3 Transition", [go, hug, step3, tuck])
			.Case("Your debuff", p => spreads.Contains(p) ? "Spread" : stacks.Contains(p) ? "Stack" : "Nothing")
			.Case("Your place in the line", p => Places[spreads.Contains(p) ? Array.IndexOf(spreads, p) : Group(p)])
			.Case("First hands", north ? "North, southeast, southwest" : "South, northeast, northwest");
	}

	private enum WorldRole : byte
	{
		Defamation,
		FarTether,
		Stack,
		CloseTether,
	}

	private enum WorldPart : byte
	{
		Towers,
		Take,
		Break,
	}

	// Defamations: the middle between their two towers; the stacks' are opposite. First: which of the two with the same debuff.
	private static Vector2 HelloSpot(bool na, WorldRole role, WorldPart part, bool last, float defamations, bool first)
	{
		Vector2 There(float by, float radius) => At(defamations + (first ? by : -by), radius);
		Vector2 Opposite(float by, float radius) => At(defamations + 180f + (first ? by : -by), radius);
		return (role, part) switch
		{
			(WorldRole.Defamation, _) => There(45f, 15.5f),
			(WorldRole.Stack, WorldPart.Break) when last => Opposite(na ? 45f : 60f, 14.5f),
			(WorldRole.Stack, _) => Opposite(25f, 12.5f),
			(WorldRole.FarTether, WorldPart.Towers) => Opposite(13f, 11.2f),
			(WorldRole.CloseTether, WorldPart.Towers) => last ? Opposite(4f, 9.5f) : There(77f, 15f),
			(WorldRole.FarTether, WorldPart.Take) => Opposite(25f, 12.5f),
			(_, WorldPart.Take) => There(45f, 15.5f),
			(WorldRole.FarTether, _) => last ? Opposite(80f, 7f) : Opposite(65f, 14f),
			_ => last ? Opposite(20f, 3f) : There(10f, 10f),
		};
	}

	// The tethered players until shortly before the hit.
	private static Vector2 HelloWait(WorldRole role, bool last, float defamations, bool first) =>
		role == WorldRole.CloseTether && !last ? At(defamations + (first ? 75f : -75f), 5f) : At(defamations + 180f + (first ? 20f : -20f), role == WorldRole.CloseTether ? 2.5f : 5f);

	private static string HelloWords(WorldRole role, WorldPart part, bool last) => (role, part) switch
	{
		(WorldRole.Defamation, WorldPart.Towers) => "Defamation, in the tower",
		(WorldRole.Stack, WorldPart.Towers) => "Stack, in the tower",
		(WorldRole.FarTether, WorldPart.Towers) => "Stack between the towers",
		(_, WorldPart.Towers) => last ? "Stack between the towers" : "Out of the tower",
		(WorldRole.Defamation or WorldRole.Stack, WorldPart.Take) => "Wait, pass the rot on",
		(_, WorldPart.Take) => "Take the rot",
		(WorldRole.Defamation or WorldRole.Stack, _) => last ? "Alone, the rot runs out" : "Wait, the rot runs out",
		(WorldRole.FarTether, _) => last ? "Out of the rots" : "Break the tether: far",
		_ => last ? "Out of the rots" : "Break the tether: close",
	};

	private static StratScene HelloWorldScene(bool na, Random random)
	{
		// Each patch everyone moves on: defamation, tether that breaks far, stack, tether that breaks close, and around.
		var players = random.Shuffled(Everyone);
		int Pair(PartyPosition p) => Array.IndexOf(players, p) / 2;
		WorldRole In(PartyPosition p, int patch) => (WorldRole)((Pair(p) + patch) % 4);
		bool FirstOfPair(PartyPosition p) => Array.IndexOf(players, p) % 2 == 0;
		var redDefamation = random.Flip();
		const uint Red = 0xFF0000;
		const uint Blue = 0x0000FF;
		uint ColorOf(WorldRole role) => role == WorldRole.Defamation == redDefamation ? Red : Blue;

		// Everyone takes each color once.
		bool Had(PartyPosition p, uint color, int patch)
		{
			for (var i = 0; i < patch; i++)
			{
				if (In(p, i) is WorldRole.Defamation or WorldRole.Stack && ColorOf(In(p, i)) == color)
				{
					return true;
				}
			}

			return false;
		}

		var steps = new List<StratStep>();
		var firstTowers = string.Empty;
		for (var patch = 0; patch < 4; patch++)
		{
			var now = patch;

			// Between the two towers with the defamations' color; the stacks' are opposite.
			var defamations = (random.Next(4) * 90f) + (random.Flip() ? 45f : 0f);
			var last = patch == 3;
			firstTowers = patch == 0 ? defamations % 90f == 0f ? "Intercardinals" : "Cardinals" : firstTowers;
			(float Side, uint Color)[] towers =
			[
				(defamations - 45f, ColorOf(WorldRole.Defamation)), (defamations + 45f, ColorOf(WorldRole.Defamation)),
				(defamations + 135f, ColorOf(WorldRole.Stack)), (defamations + 225f, ColorOf(WorldRole.Stack)),
			];

			StratStep Part(string title, WorldPart part) => new StratStep(title, p => HelloSpot(na, In(p, now), part, last, defamations, FirstOfPair(p)))
				.Guide($"{part} {now + 1}", p => HelloWords(In(p, now), part, last));

			var soak = Part($"Patch {patch + 1}: {(last ? "the last stack" : "towers")}", WorldPart.Towers);
			var take = Part("Far tethers take the rot from the stacks, close ones from the defamations", WorldPart.Take);
			var pass = Part(last ? "The last rots run out: spread" : "Far tethers break first, then the close ones", WorldPart.Break);
			StratStep[] parts = last ? [soak, pass] : [soak, take, pass];
			foreach (var step in parts)
			{
				var soaking = step == soak;
				step.Hold(p => In(p, now) switch
				{
					WorldRole.Defamation => $"Defamation, {(redDefamation ? "red" : "blue")} rot",
					WorldRole.Stack => $"Stack, {(redDefamation ? "blue" : "red")} rot",
					WorldRole.FarTether => "Tether breaks far",
					_ => "Tether breaks close",
				});
				foreach (var p in Everyone)
				{
					var role = In(p, now);
					if (role is WorldRole.Defamation or WorldRole.Stack)
					{
						if (soaking)
						{
							step.Give(p, role == WorldRole.Defamation ? 3525u : 3524u, 9);
						}

						step.Give(p, ColorOf(role) == Red ? 3526u : 3429u, soaking ? 12 : step == take ? 5 : 2);
					}
					else
					{
						step.Give(p, role == WorldRole.FarTether ? 3530u : 3529u, 10);
					}
				}

				foreach (var role in (WorldRole[])[WorldRole.FarTether, WorldRole.CloseTether])
				{
					var pair = Array.FindAll(Everyone, p => In(p, now) == role);
					if (!last || soaking)
					{
						step.Tether(step.Spots[pair[0]], pair[1]);
					}
				}

				step.Draw(Marker(StratTone.Boss, Center, "Omega"));
			}

			foreach (var (side, color) in towers)
			{
				soak.Draw(Circle(color == Red ? StratTone.Fire : StratTone.Ice, At(side, 14f), 6f));
			}

			foreach (var p in Everyone)
			{
				if (In(p, now) == WorldRole.Defamation)
				{
					soak.AddOn(StratTone.Danger, p, 20f);
				}

				if (In(p, now) == WorldRole.Stack)
				{
					soak.AddOn(StratTone.Stack, p, 6f);
				}

				if (In(p, now) is WorldRole.Defamation or WorldRole.Stack)
				{
					pass.AddOn(StratTone.Danger, p, 5f);
					take.AddOn(StratTone.Shown, p, 5f);
				}
			}

			soak.Script(Scripts + "Hello_World", (me, m) =>
			{
				var role = In(me, now);

				// The towers that matter to you, filled when you stay out of them.
				var mine = role switch
				{
					WorldRole.Defamation or WorldRole.CloseTether when !last || role == WorldRole.Defamation => ColorOf(WorldRole.Defamation),
					_ => ColorOf(WorldRole.Stack),
				};
				var outside = role is WorldRole.FarTether or WorldRole.CloseTether;
				foreach (var (side, color) in towers)
				{
					if (color == mine)
					{
						m.Add(Ring(color, At(side, 14f), 6f).Led() with { Thick = 7f, Fill = outside ? 0.3f : 0f });
					}
				}

				var name = mine == Red ? "red" : "blue";
				m.Add(Call(me, role switch
				{
					WorldRole.Defamation => $"Defamation: inside {name} tower",
					WorldRole.Stack => $"Inside {name} tower >>stack<<",
					WorldRole.FarTether => $"Between {name} towers - {(last ? "final STACK" : "STACK")}",
					_ => last ? $"Between {name} towers - final stack or avoid" : $"Far out of {name} tower - pick up DEFAMATION",
				}, mine == Red ? 0xFF0000u : 0x0099FFu));
				if (role == WorldRole.CloseTether && !last)
				{
					var partner = Array.Find(Everyone, p => p != me && In(p, now) == role);
					m.Add(Ring(0xFF00FF, partner, 0.5f, "Defamation\nTaker") with { Paper = 0xFF00FF, Dim = 1f });
				}

				Warnings(me, m, now, false);
			});
			take.Script(Scripts + "Hello_World", (me, m) =>
			{
				if (In(me, now) is WorldRole.FarTether or WorldRole.CloseTether)
				{
					m.Add(Call(me, "Pick up rot", 0x000000));
				}

				Warnings(me, m, now, true);
			});
			pass.Script(Scripts + "Hello_World", (me, m) =>
			{
				var role = In(me, now);
				if (role is WorldRole.FarTether or WorldRole.CloseTether)
				{
					m.Add(Call(me, role == WorldRole.FarTether ? "Break tethers - go FAR" : "Break tethers - go CLOSE", role == WorldRole.FarTether ? 0x00CC22u : 0x0070FFu));
				}
			});
			foreach (var step in parts)
			{
				var soaking = step == soak;
				step.Layout("P3 Hello World highlights", (_, m) =>
				{
					foreach (var p in Everyone)
					{
						var role = In(p, now);
						if (role is not (WorldRole.Defamation or WorldRole.Stack))
						{
							continue;
						}

						m.Add(Band(ColorOf(role), p, 0.5f, 1.1f) with { Thick = 5f });
						if (!soaking)
						{
							m.Add(Ring(ColorOf(role), p, 5f) with { Thick = 5f, Fill = 0.31f });
						}
						else if (role == WorldRole.Stack)
						{
							m.Add(Ring(0xFFF700, p, 6f));
						}
						else
						{
							m.Add(Band(0xFF00FF, p, 19f, 20f) with { Thick = 5f });
							m.Add(StratMarks.Around(0xFF00FF, p, new(-2f, 0f), new(2f, 0f)) with { Thick = 10f });
							m.Add(StratMarks.Around(0xFF00FF, p, new(0f, -2f), new(0f, 2f)) with { Thick = 10f });
						}
					}
				});
				steps.Add(step);
			}
		}

		return new StratScene("P3 Hello, World", steps)
			.Case("Your first debuff", p => In(p, 0) switch
			{
				WorldRole.Defamation => "Defamation",
				WorldRole.Stack => "Stack",
				WorldRole.FarTether => "Tether that breaks far",
				_ => "Tether that breaks close",
			})
			.Case("Defamations", redDefamation ? "Red" : "Blue")
			.Case("First towers", firstTowers);

		// A mark over everyone you would pass your rot to, or get one from.
		void Warnings(PartyPosition me, List<StratMark> m, int patch, bool passing)
		{
			foreach (var color in (uint[])[Red, Blue])
			{
				bool Has(PartyPosition p) => In(p, patch) is WorldRole.Defamation or WorldRole.Stack && ColorOf(In(p, patch)) == color;
				foreach (var p in Everyone)
				{
					if (p != me && (Has(me) ? !Has(p) && !Had(p, color, patch) : !Had(me, color, patch) && Has(p)))
					{
						m.Add(Ring(0xFF7500, p, 0.3f) with { Fill = 1f, Thick = 5f, When = passing ? StratWhen.Before : StratWhen.Always });
					}
				}
			}
		}
	}

	private static Vector2 MonitorLine(bool na, PartyPosition p) => Off(-12.8f, -9.8f + (2.8f * Array.IndexOf(MonitorOrder(na), p)));

	/// <summary>The way a monitor's player looks, so that the screen on their right or left shoots the right way.</summary>
	private static float MonitorLook(bool na, bool east, int place, bool right)
	{
		var (_, _, from, to) = Monitor(na, east, place);
		return (((from + to) / 2f) + (right ? 90f : 270f) + 360f) % 360f;
	}

	private static StratScene MonitorsScene(bool na, Random random)
	{
		var order = MonitorOrder(na);
		var players = random.Shuffled(Everyone);
		var monitors = Array.FindAll(order, p => Array.IndexOf(players, p) < 3);
		var others = Array.FindAll(order, p => Array.IndexOf(players, p) >= 3);
		var east = random.Flip();

		// Which side of the player the screen is on, and which way it has to point.
		var right = Array.ConvertAll(monitors, _ => random.Flip());
		float Shot(int i)
		{
			var (_, _, from, to) = Monitor(na, east, i);
			return ((from + to) / 2f) + 180f;
		}

		float Look(int i) => MonitorLook(na, east, i, right[i]);

		var line = new StratStep("Line up in the west, north to south", p => MonitorLine(na, p)).Guide("Line", "Your place in the line");
		var spots = new StratStep($"Omega shoots {(east ? "east" : "west")}: monitors face their side", p => monitors.Contains(p)
			? Monitor(na, east, Array.IndexOf(monitors, p)).Spot
			: MonitorFree(na, east, Array.IndexOf(others, p)))
			.Guide("Spots", p => monitors.Contains(p) ? "Monitor: face this way" : "Spread here");
		foreach (var step in (StratStep[])[line, spots])
		{
			step.Hold(p => monitors.Contains(p) ? $"Monitor on the {(right[Array.IndexOf(monitors, p)] ? "right" : "left")}" : null);
			for (var i = 0; i < monitors.Length; i++)
			{
				step.Give(monitors[i], right[i] ? 3452u : 3453u, step == line ? 10 : 3);
			}

			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
			step.Layout("P3 - Oversampled Wave Cannon screens", (me, m) =>
			{
				if (step == spots)
				{
					m.Add(Wedge(0xFFFF00, Center, east ? 90f : 270f, 180f, 40f, 0.59f) with { Thick = 3f });
				}

				for (var i = 0; i < monitors.Length; i++)
				{
					// Which way they face while lined up is anyone's guess: at Omega.
					var look = step == spots ? Look(i) : 90f;
					var p = monitors[i];
					var color = p == me ? 0xFF00FFu : 0x00FFFFu;
					var thick = p == me ? 5f : 4f;
					Vector2 To(float side, float front) => Facing(Vector2.Zero, look, side, front);
					m.Add(StratMarks.Around(color, p, To(0f, -40f), To(0f, 40f)) with { Thick = thick });

					// Splatoon's bones: from the player to the screen's side.
					foreach (var front in (float[])[0f, 5f, 15f, 35f, -5f, -15f, -35f])
					{
						m.Add(StratMarks.Around(color, p, Vector2.Zero, To(right[i] ? 4f : -4f, front)) with { Thick = thick });
					}
				}
			});
		}

		spots.Draw(Half(StratTone.Cone, Center, east ? 90f : 270f));
		for (var i = 0; i < monitors.Length; i++)
		{
			var at = spots.Spots[monitors[i]];
			spots.Looks[monitors[i]] = Look(i);
			spots.Draw(Arrow(StratTone.Cone, at, at + (At(Shot(i), 7f) - Center)));
		}

		foreach (var p in Everyone)
		{
			spots.AddOn(StratTone.Spread, p, 7f);
		}

		spots.Script(Scripts + "Oversampled_Wave_Cannon", (me, m) =>
		{
			var i = Array.IndexOf(monitors, me);
			if (i < 0)
			{
				m.Add(Ring(0xFF0000, spots.Spots[me], 1f, $"{Array.IndexOf(others, me) + 1}").Led() with { Thick = 5f, Fill = Filled });
				return;
			}

			var (at, text, _, _) = Monitor(na, east, i);
			m.Add(Ring(0xFF0000, at, 1f, text).Led() with { Thick = 5f, Fill = Filled, Dim = 1f });
			m.Add(Wedge(0xFF0000, at, Shot(i), 180f, 4f) with { Thick = 1f, Text = MonitorPoint(na, text), Dim = 1f });
		});
		spots.Layout("P3 - Oversampled Wave Cannon explosion", (me, m) => m.Add(Ring(0xE1FF00, me, 7f) with { Fill = 0.27f }));
		return new StratScene("P3 Oversampled Wave Cannon", [line, spots])
			.Case("Omega shoots", east ? "East" : "West")
			.Case("You", p => monitors.Contains(p) ? $"Monitor {Array.IndexOf(monitors, p) + 1}" : $"Free {Array.IndexOf(others, p) + 1}")
			.Case("Your screen", p => !monitors.Contains(p) ? "None" : right[Array.IndexOf(monitors, p)] ? "Right" : "Left");
	}
}
