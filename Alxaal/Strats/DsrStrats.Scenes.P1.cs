// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P1: Ser Adelphel, Ser Grinnaux and Ser Charibert. Both regions play it the same.
internal static partial class DsrStrats
{
	private const uint Skyblind = 2661;
	private const uint BurningChains = 769;

	private static Vector2 Base(PartyPosition p) => Center + Of(p, -0.8f, -4f, 0.8f, -4f, -1f, 4f, 1f, 4f, -1.5f, 3.2f, 1.5f, 3.2f, -1f, 5f, 1f, 5f);

	private static Vector2 BashSpot(PartyPosition p) => p == OT ? Off(0f, -4f) : p == MT ? Off(-3f, -4f) : Near(Off(0f, 3.8f), p);

	private static string BashWords(PartyPosition p) => p == OT ? "Take the tether, north" : p == MT ? "Stay close" : "Stack";

	/// <summary>The second one: close, or around him with the tanks north and the others along his south side.</summary>
	private static Vector2 DimensionSpot(PartyPosition p, bool full) => !full ? Base(p)
		: At(Place(p, 353f, 7f, 165f, 195f, 150f, 210f, 175f, 185f), 9f);

	private static string DimensionWords(bool full) => full ? "Full: out" : "Empty: in";

	private static StratScene DimensionScene(Random random)
	{
		var full = random.Flip();
		var tether = random.Shuffled(H1, H2, M1, M2, R1, R2)[0];
		var blaze = random.Shuffled(H1, H2, M1, M2, R1, R2)[0];

		// Adelphel stands beside Grinnaux, wherever the main tank has him.
		var adelphel = Off(-3f, 0f);
		var first = new StratStep("Off tank takes the tether, party stacks: everyone close", BashSpot).Guide("First", BashWords);
		first.Draw(Donut(StratTone.Danger, Center, 6f, 30f), Marker(StratTone.Boss, Center, "Grinnaux"), Marker(StratTone.Boss, adelphel, "Adelphel"));
		first.Tether(adelphel, tether, when: StratWhen.Before);
		first.Tether(adelphel, OT, when: StratWhen.After);
		first.AddOn(StratTone.Stack, blaze, 4f);

		var second = new StratStep(full ? "Second time, Full Dimension: outside the ring" : "Second time, Empty Dimension: close again", p => DimensionSpot(p, full))
			.Guide("Second", DimensionWords(full));
		second.Draw(full ? Circle(StratTone.Danger, Center, 6f) : Donut(StratTone.Danger, Center, 6f, 30f), Marker(StratTone.Boss, Center, "Grinnaux"));

		first.Layout("DSR P1 Empty/Full Dimension Ring", (_, m) => m.Add(Ring(0xFF0000, Center, 6f) with { Thick = 5f, Fill = Filled }));
		second.Layout("DSR P1 Empty/Full Dimension Ring", (_, m) =>
		{
			m.Add(Ring(0xFF0000, Center, 6f) with { Thick = 5f, Fill = Filled });
			if (full)
			{
				m.Add(Ring(0xFF0000, Center, 6f) with { Thick = 5f, Fill = 0.12f });
			}
		});
		return new StratScene("P1 Empty / Full Dimension", [first, second]).Case("Second one", full ? "Full: out" : "Empty: in");
	}

	// From west to east. The four with a mark share them without a fixed order: nobody's guide has one.
	private static readonly Vector2[] NorthSlash = [Off(-6.9f, -3.6f), Off(-3.2f, -6.7f), Off(3.4f, -6.9f), Off(6.7f, -3.6f)];
	private static readonly Vector2[] SouthSlash = [Off(-6.7f, 3.2f), Off(-3.2f, 6.7f), Off(3.2f, 6.7f), Off(6.6f, 3.2f)];

	private static Vector2 SlashStack(PartyPosition p, bool second) => Near(Off(0f, second ? -4.8f : 4.8f), p);

	private static string SlashWords(bool line, bool second) => line == second ? line ? "Your line, south" : "Stack south" : line ? "Your line, north" : "Stack north";

	// Where a line from the middle through a spot meets the wall: an Aetherial Tear opens there.
	private static Vector2 Tear(Vector2 through)
	{
		var d = through - Center;
		return Center + (d * (22f / MathF.Max(MathF.Abs(d.X), MathF.Abs(d.Y))));
	}

	private static StratScene SlashScene(Random random)
	{
		var order = random.Shuffled(Everyone);
		PartyPosition[][] sets = [order[..4], order[4..]];
		var steps = new List<StratStep>();
		for (var i = 0; i < 2; i++)
		{
			var set = i;
			Array.Sort(sets[set]);
			var spots = set == 0 ? NorthSlash : SouthSlash;
			var step = new StratStep(set == 0 ? "Four lines north, the others stack south" : "The other four south, stack north", p =>
			{
				var place = Array.IndexOf(sets[set], p);
				return place >= 0 ? spots[place] : SlashStack(p, set == 1);
			}).Guide(set == 0 ? "First" : "Second", p => SlashWords(sets[set].Contains(p), set == 1));
			step.Hold(p => sets[set].Contains(p) ? "Line" : "Stack");
			foreach (var spot in spots)
			{
				step.Draw(Line(StratTone.Danger, Center, Tear(spot), 4f));
			}

			step.Draw(Fan(StratTone.Stack, Center, set == 0 ? 180f : 0f, 120f, 40f), Marker(StratTone.Boss, Center, "Grinnaux"));
			step.Layout("DSR P1 Slash Safespots", (_, m) =>
			{
				m.Add(Ring(0xFF0000, Center, 9.5f) with { Thick = 5f, Fill = Filled });
				foreach (var spot in (float[])[28f, 58f, 122f, 152f, 208f, 238f, 302f, 332f])
				{
					// The eight marks lie across the ring, one per spot.
					m.Add(Strip(0x0000FD, At(spot - 2.2f, 9.5f), At(spot + 2.2f, 9.5f)) with { Thick = 15f });
				}
			});
			step.Layout("◆絶竜詩【P1】シェイカー/Hyperdimensional Slash", (_, m) =>
			{
				foreach (var spot in (Vector2[])[new(82.85f, 90.18f), new(90.1f, 82.84f), new(109.82f, 82.96f), new(117.29f, 90.11f)])
				{
					m.Add(Ring(0xFF24D7, spot, 1.3f) with { Thick = 5f, Fill = Filled });
				}

				foreach (var spot in (Vector2[])[new(117.15f, 109.96f), new(109.9f, 117.18f), new(90.12f, 117.18f), new(82.91f, 109.92f)])
				{
					m.Add(Ring(0x0046FF, spot, 1.3f) with { Thick = 5f, Fill = Filled });
				}
			});
			if (set == 1)
			{
				step.Layout("DSR P1 Aetherial Tear AoE", (_, m) => Tears(m, NorthSlash));
			}

			steps.Add(step);
		}

		return new StratScene("P1 Hyperdimensional Slash", steps).Case("Your line", p => sets[0].Contains(p) ? "First" : "Second");
	}

	private static void Tears(List<StratMark> m, params ReadOnlySpan<Vector2> spots)
	{
		foreach (var spot in spots)
		{
			m.Add(Ring(0xFF0000, Tear(spot), 9f) with { Thick = 4f, Fill = 0.12f });
		}
	}

	// He crosses the arena four times. The quarter he never touches is between his first dash and the side opposite to where he landed.
	private static float SafeQuarter(float lands, float dash) => dash + (MathF.IEEERemainder(lands + 180f - dash, 360f) / 2f);

	private static Vector2 BladeStart(PartyPosition p, float lands) => Near(At(lands + 180f, 5f), p);

	private static Vector2 BladeThrow(PartyPosition p, float lands) => Push(Center, BladeStart(p, lands), 16f, 21f);

	// His tank steps out for the last hit, toward where he dashed first.
	private static Vector2 BladeSafe(PartyPosition p, float lands, float dash, bool lastHit) => lastHit
		? At(dash + (Apart(lands + 180f, dash) / 9f), 11.2f)
		: Tight(At(SafeQuarter(lands, dash), 14.5f), p);

	private static string BladeWords(bool lastHit) => lastHit ? "Step out, his last hit is on you" : "Safe quarter";

	private static StratScene BladeScene(Random random)
	{
		var lands = random.Next(4) * 90f;
		var dash = lands + (random.Flip() ? 90f : 270f);
		var opposite = lands + 180f;
		Vector2[] path = [At(lands, 22f), At(dash, 22f), At(dash + 180f, 22f), At(opposite, 22f), At(lands, 22f)];

		var before = new StratStep("Opposite of Adelphel, stack", p => BladeStart(p, lands)).Guide("Start", "Knockback from here").Throw(p => BladeThrow(p, lands));
		var push = new StratStep("Knocked back to the wall", p => BladeThrow(p, lands)).Rest();
		var dodge = new StratStep("Into the quarter he doesn't cross", p => BladeSafe(p, lands, dash, false)).Guide("Safe", BladeWords(false));
		var last = new StratStep("His last hit is a tankbuster: his tank steps out", p => BladeSafe(p, lands, dash, p == MT)).Guide("Last hit", p => BladeWords(p == MT));
		foreach (var step in (StratStep[])[before, push])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Grinnaux"), Marker(StratTone.Boss, At(lands, 21f), "Adelphel"));
		}

		foreach (var p in (PartyPosition[])[MT, OT])
		{
			before.AddOn(StratTone.Stack, p, 5f);
		}

		push.Draw(Arrow(StratTone.Shown, At(opposite, 5f), At(opposite, 21f)));
		for (var i = 0; i < 4; i++)
		{
			dodge.Draw(Line(StratTone.Danger, path[i], path[i + 1], 3f));
			for (var part = 0f; part < 1f; part += 1f / 3f)
			{
				dodge.Draw(Circle(StratTone.Danger, Vector2.Lerp(path[i], path[i + 1], part), 9f));
			}
		}

		last.AddOn(StratTone.Spread, MT, 5f);
		dodge.Draw(Marker(StratTone.Boss, At(lands, 21f), "Adelphel"));
		last.Draw(Marker(StratTone.Boss, At(lands, 21f), "Adelphel"));
		foreach (var step in (StratStep[])[before, push, dodge, last])
		{
			step.Layout("DSR P1 Knockback Tether", (_, m) => m.Add(Ring(0xFF0000, At(lands, 21f), 0f).Led() with { Thick = 5f }));
			step.Layout("DSR P1 Aetherial Tear AoE", (_, m) => Tears(m, [.. NorthSlash, .. SouthSlash]));
		}

		dodge.Layout("DSR Brightsphere Circles", (_, m) =>
		{
			for (var i = 0; i < 4; i++)
			{
				for (var part = 0f; part < 1f; part += 1f / 3f)
				{
					m.Add(Ring(0xFF0000, Vector2.Lerp(path[i], path[i + 1], part), 9f) with { Thick = 4f, Fill = 0.12f });
				}
			}
		});
		return new StratScene("P1 Shining Blade", [before, push, dodge, last])
			.Case("Adelphel lands", Point(lands))
			.Case("First dash to", Point(dash));
	}

	private static float ChainWay(PartyPosition p, string symbol) => symbol switch
	{
		"Cross" => IsTank(p) ? 0f : 180f,
		"Square" => IsTank(p) ? 45f : 225f,
		_ => IsHealer(p) ? 135f : 315f,
	};

	private static Vector2 ChainStart(float way) => At(way, way % 90f == 0f ? 2f : 2.8f);

	private static Vector2 ChainEnd(float way) => At(way, way % 90f == 0f ? 17.5f : 18.5f);

	private static string ChainWords(string symbol) => $"{symbol}: knockback from here";

	private static StratScene ChainScene(Random random)
	{
		var tanks = random.Shuffled(MT, OT);
		var healers = random.Shuffled(H1, H2);
		var dps = random.Shuffled(M1, M2, R1, R2);
		string Symbol(PartyPosition p) => p == tanks[0] || p == healers[0] ? "Cross"
			: p == tanks[1] || p == dps[2] ? "Square"
			: p == healers[1] || p == dps[3] ? "Triangle" : "Circle";

		// Circles: the melee west when only one of them is, else the first of the two.
		var west = dps[0] < dps[1] ? dps[0] : dps[1];
		float Way(PartyPosition p) => Symbol(p) == "Circle" ? p == west ? 270f : 90f : ChainWay(p, Symbol(p));
		var start = new StratStep("Around Grinnaux, opposite of your symbol", p => ChainStart(Way(p))).Guide("Start", p => ChainWords(Symbol(p))).Throw(p => ChainEnd(Way(p)));
		var end = new StratStep("Knocked back: chains break, everyone alone", p => ChainEnd(Way(p))).Guide("End", "Alone, break the chain");
		foreach (var step in (StratStep[])[start, end])
		{
			step.Hold(Symbol);
			step.Draw(Marker(StratTone.Boss, Center, "Grinnaux"));
			foreach (var p in Everyone)
			{
				step.Give(p, BurningChains);
			}
		}

		foreach (var way in (float[])[0f, 45f, 90f, 135f])
		{
			end.Draw(Line(StratTone.Tether, At(way, 17.5f), At(way + 180f, 17.5f)) with { When = StratWhen.Before });
		}

		foreach (var p in Everyone)
		{
			end.AddOn(StratTone.Spread, p, 6f);
		}

		start.Layout("DSR P1 Grinnaux Knockback", (_, m) => m.Add(Ring(0x00FFE6, Center, 2f) with { Fill = Filled }));
		start.Layout("DSR Grinnaux knockback precise", (_, m) =>
		{
			m.Add(Ring(0x00FFE6, Center, 2f) with { Fill = Filled });

			// Thin lines on the four ways, as wide as the ring.
			foreach (var way in (float[])[0f, 45f, 90f, 135f])
			{
				m.Add(Strip(0x00FFE6, At(way, 2f), At(way + 180f, 2f)) with { Thick = 5f });
			}
		});
		return new StratScene("P1 Holy Chains", [start, end]).Case("Your symbol", Symbol);
	}

	private static readonly Vector2 Prison = Off(-11f, 0f);

	// Who takes Charibert's cones, in order.
	private static readonly PartyPosition[][] ConePairs = [[H1, H2], [M1, M2], [R1, R2], [MT, OT]];

	/// <summary>The time of the cones: 0 to 3. The pair before drops its puddles, east and west in turn; everyone else stays behind him.</summary>
	private static Vector2 PrisonSpot(PartyPosition p, int now)
	{
		var turn = ((int)p / 2) switch { 0 => 3, 1 => 0, 2 => 1, _ => 2 };
		var side = IsFirst(p) ? 1f : -1f;
		return turn == now ? Prison + new Vector2(1.6f * side, 6.6f)
			: turn == now - 1 ? Prison + (now % 2 == 0 ? new Vector2(-5.6f, 2.8f) : new Vector2(6.4f, 0f)) + new Vector2(0f, -0.8f * side)
			: Near(Prison + new Vector2(0f, -1f), p);
	}

	private static string PrisonWords(PartyPosition p, int now) => ConePairs[now].Contains(p) ? "Your cones"
		: now > 0 && ConePairs[now - 1].Contains(p) ? "Drop your puddle" : "Wait behind him";

	/// <summary>Charibert's cones around the prison: in P1, and once more before the other timeline.</summary>
	private static StratScene PrisonScene(string title)
	{
		var prison = Prison;
		var charibert = prison + new Vector2(0f, 5f);
		var pairs = ConePairs;
		var steps = new List<StratStep>();
		for (var i = 0; i < 4; i++)
		{
			var now = i;
			var step = new StratStep($"{Names(pairs[now])} take the cones{(now > 0 ? $", {Names(pairs[now - 1])} drop their puddles {(now % 2 == 0 ? "west" : "east")}" : string.Empty)}", p => PrisonSpot(p, now)).Guide(Places[now], p => PrisonWords(p, now));
			step.Draw(Donut(StratTone.Danger, prison, 9f, 30f), Marker(StratTone.Boss, charibert, "Charibert"));
			foreach (var p in pairs[now])
			{
				step.Draw(Cone(StratTone.Cone, charibert, step.Spots[p], 30f, 18f));
			}

			if (now > 0)
			{
				foreach (var p in pairs[now - 1])
				{
					step.Give(p, Skyblind, 3);
					step.AddOn(StratTone.Danger, p, 3f);
				}
			}

			if (title.StartsWith("P1", StringComparison.Ordinal))
			{
				step.Layout("DSR P1 Prison Cone", (me, m) => m.Add(Wedge(0xFF0000, charibert, Bearing(charibert, step.Spots[me]), 30f, 10f)));
			}
			step.Layout("DSR P1 Prison Skyblind", (_, m) =>
			{
				if (now > 0)
				{
					foreach (var p in pairs[now - 1])
					{
						m.Add(Ring(0xFF0000, p, 2f) with { Thick = 4f, Fill = Filled });
					}
				}
			});
			steps.Add(step);
		}

		return new StratScene(title, steps).Case("Your cone", p => Places[Array.FindIndex(pairs, pair => pair.Contains(p))]);
	}

	private static readonly string[] Places = ["1st", "2nd", "3rd", "4th"];
}
