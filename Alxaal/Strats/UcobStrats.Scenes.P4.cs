// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P4: Twintania and Nael together. P5: Golden Bahamut Prime.
internal static partial class UcobStrats
{
	/// <summary>Where the tanks hold both bosses: clockwise from north. In NA that's between the markers 1 and 3.</summary>
	private static float AddsNorth(bool na) => na ? 69.4f : 0f;

	private static StratScene AddsScene(bool na, Random random)
	{
		var way = AddsNorth(na);
		Vector2 Spot(float x, float ahead) => Turn(Off(x, -ahead), way);
		var links = Links(na);

		// M1, M2 and the physical ranged have their own, the caster the one that is left. The last of the three is the far one.
		Vector2[] rings = na ? [links[0], links[2], links[1]] : [links[0], links[1], links[2]];
		var spare = random.Shuffled(Damage)[0];
		int Ring(PartyPosition p) => p == spare || p < M1 ? -1 : p != R2 ? (int)p - (int)M1 : (int)spare - (int)M1;
		var twisters = random.Shuffled(Everyone)[..4];
		Vector2[] path = na
			? [.. Array.ConvertAll((float[])[230f, 210f, 190f, 170f, 150f], d => At(way + d, 19f)), Spot(5f, -9f)]
			: [.. Array.ConvertAll((float[])[120f, 140f, 160f, 180f, 200f], d => At(d, 19.5f)), Off(-5f, 10f)];
		Vector2 Boss(PartyPosition p) => p switch
		{
			MT => na ? Spot(-2f, 17f) : Off(-3.5f, -15f),
			OT => na ? Spot(5f, 17f) : Off(3.5f, -15f),
			H1 => na ? Spot(-6f, 3f) : Off(-2f, -5f),
			H2 => na ? Spot(7f, 3f) : Off(2f, -5f),
			M1 => na ? Spot(-3f, 8f) : Off(-1.5f, -7f),
			M2 => na ? Spot(4f, 8.5f) : Off(1.5f, -7f),
			R1 => na ? Spot(0f, -5f) : Off(6f, 3f),
			_ => na ? Spot(0f, 2f) : Off(0f, -6f),
		};

		// Out of the way of the orbs: NA all on one side of the bosses, EU at the walls.
		Vector2 Edge(PartyPosition p) => p switch
		{
			MT or OT => Boss(p),
			H1 => na ? Spot(-8.5f, 17f) : Off(-16.5f, -11f),
			H2 => na ? Spot(-13.5f, 14f) : Off(16.5f, -11f),
			_ when na => Spot(-17.5f, 9.5f),
			M1 => Off(-11f, -17f),
			M2 => Off(11f, -17f),
			R1 => Off(-13f, 11f),
			_ => Off(0f, -19.5f),
		};
		var far = rings[2];
		var beside = From(far, na ? way + 180f : 270f, 3f);
		var hells = new StratStep("Physical ranged baits five Liquid Hells along the wall, across from the bosses", p => p == R1 ? path[5] : Boss(p));
		for (var i = 0; i < 5; i++)
		{
			hells.Draw(Circle(StratTone.Fire, path[i], 6f));
		}

		var wait = new StratStep("Three Hatches: into the neurolinks, for the far one only beside it. The others out of the way",
			p => Ring(p) switch { -1 => Edge(p), 2 => beside, var i => rings[i] });
		wait.Hold(p => Ring(p) >= 0 ? "Hatch" : null);
		TwisterPre(wait);

		// Toward the middle, or for the two in their neurolinks to its edge.
		var step2 = new StratStep("Twisters: a step away, and the far one into the neurolink", p => Ring(p) == 2
			? far
			: Ring(p) >= 0 ? From(rings[Ring(p)], Bearing(rings[Ring(p)], Center), 1.8f) : From(wait.Spots[p], Bearing(wait.Spots[p], Center), 3.5f));
		step2.Hold(p => Ring(p) >= 0 ? "Hatch" : null);
		TwisterDrop(step2, wait, twisters);
		foreach (var step in (StratStep[])[hells, wait, step2])
		{
			foreach (var ring in rings)
			{
				step.Draw(Link(ring));
			}

			step.Draw(Marker(StratTone.Boss, na ? Spot(-2f, 12.5f) : Off(-3f, -10.5f), "Twintania"), Marker(StratTone.Boss, na ? Spot(4.5f, 12.5f) : Off(3f, -10.5f), "Nael"));
		}

		return new StratScene("P4 Hatch and Twisters", [hells, wait, step2])
			.Case("No Hatch", spare.ToString())
			.Case("Your neurolink", p => Ring(p) is >= 0 and var i ? Point(Bearing(Center, rings[i])) : "None");
	}

	private static readonly (string Text, NaelMove[] Moves)[] TripleQuotes =
	[
		("Hallowed moon, bare iron: in, out, spread", [NaelMove.In, NaelMove.Out, NaelMove.Spread]),
		("Hallowed moon, burning earth: in, spread, stack", [NaelMove.In, NaelMove.Spread, NaelMove.Stack]),
		("Unbending iron, take fire: out, stack, spread", [NaelMove.Out, NaelMove.Stack, NaelMove.Spread]),
		("Unbending iron, fiery edge: out, spread, stack", [NaelMove.Out, NaelMove.Spread, NaelMove.Stack]),
	];

	private static StratScene TripleScene(bool na, Random random)
	{
		var (text, moves) = TripleQuotes[random.Next(TripleQuotes.Length)];
		var way = AddsNorth(na);
		var nael = Turn(Off(na ? 4.5f : 3f, na ? -12.5f : -10.5f), way);
		var home = Bearing(nael, Center);
		var order = random.Shuffled(Everyone);

		// In an arc on the middle's side of Nael; in EU spread around the middle.
		float Arc(PartyPosition p) => na
			? p switch
			{
				M1 => 80f,
				H1 => 57f,
				R2 => 34f,
				MT => 11f,
				OT => -11f,
				R1 => -34f,
				H2 => -57f,
				_ => -80f,
			}
			: p switch
			{
				MT => 80f,
				M1 => 57f,
				H1 => 34f,
				R1 => 11f,
				R2 => -11f,
				H2 => -34f,
				M2 => -57f,
				_ => -80f,
			};
		static float Clock(PartyPosition p) => p switch
		{
			MT => -22.5f,
			OT => 22.5f,
			M1 => -67.5f,
			M2 => 67.5f,
			H1 => -112.5f,
			H2 => 112.5f,
			R1 => -157.5f,
			_ => 157.5f,
		};
		List<StratStep> steps = [];
		foreach (var move in moves)
		{
			var title = move switch
			{
				NaelMove.In => "In: close to Nael",
				NaelMove.Out => "Out: away from Nael",
				NaelMove.Stack => "Stack in the middle",
				_ => "Spread",
			};
			var step = new StratStep(title, p => move switch
			{
				NaelMove.In => From(nael, home + Arc(p), 3.5f),
				NaelMove.Stack => Tight(Center, p),
				NaelMove.Spread when !na => At(Clock(p), 9.2f),
				_ => From(nael, home + Arc(p), 10f),
			});
			DrawMove(step, move, nael, Center, order);
			QuoteMarks(step, move, nael);
			step.Draw(Marker(StratTone.Boss, nael, "Nael"));
			steps.Add(step);
		}

		return new StratScene("P4 Nael's quotes", steps).Case("Nael says", text);
	}

	#region P5

	private static StratScene MornScene(Random random)
	{
		var target = random.Shuffled(H1, H2, M1, M2, R1, R2)[0];
		var step = new StratStep("Everyone together in the middle", p => Tight(Center, p));
		Stack(step, Center, 4f);
		step.Hold(p => p == target ? "Morn Afah" : null);
		return new StratScene("P5 Morn Afah", [step]);
	}

	private static StratScene AkhScene(Random random)
	{
		var number = random.Next(4) + 1;
		var alone = number == 2 ? MT : OT;
		var both = number is 1 or 4;
		var front = Off(0f, -6f);
		var step = new StratStep(both ? "Both tanks share it in front of him, the party behind" : $"{alone} alone with an invulnerability, the party behind",
			p => p == alone || (both && p is MT or OT) ? Tight(front, p) : Tight(Off(0f, 4f), p));
		step.Draw(Circle(both ? StratTone.Stack : StratTone.Danger, front, 4f) with { On = alone }, Marker(StratTone.Boss, Center, "Bahamut"));
		return new StratScene("P5 Akh Morn", [step]).Case("Akh Morn", $"{number}");
	}

	private static StratScene ExaflareScene(Random random)
	{
		var way = random.Next(8) * 45f;
		var lanes = random.Shuffled(-20f, -12f, -4f, 4f, 12f, 20f);

		// The one of the first two that is closer to the middle, and its side away from the other one.
		var (lane, other) = MathF.Abs(lanes[0]) <= MathF.Abs(lanes[1]) ? (lanes[0], lanes[1]) : (lanes[1], lanes[0]);
		var side = lane > 0f ? -1f : 1f;
		if (other == lane + (side * 8f))
		{
			side = -side;
		}

		// Eight yalms per explosion, in the direction the lanes run. Hits: 0 is at the wall they start from.
		Vector2 Hit(float at, int hit) => Turn(Off(at, 20f - (hit * 8f)), way);
		var beside = new StratStep("Beside a lane that explodes first, near the middle", p => Tight(Turn(Off(lane + (side * 7f), 0f), way), p));
		var into = new StratStep("As soon as it has gone past you: into that lane", p => Tight(Turn(Off(lane, 0f), way), p));
		foreach (var first in (float[])[lane, other])
		{
			for (var hit = 0; hit < 4; hit++)
			{
				beside.Draw(Circle(StratTone.Danger, Hit(first, hit), 6f));
			}

			for (var hit = 4; hit < 6; hit++)
			{
				into.Draw(Circle(StratTone.Danger, Hit(first, hit), 6f));
			}
		}

		for (var i = 2; i < 6; i++)
		{
			for (var hit = i < 4 ? 2 : 0; hit < 6; hit++)
			{
				into.Draw(Circle(StratTone.Danger, Hit(lanes[i], hit), 6f));
			}
		}

		foreach (var step in (StratStep[])[beside, into])
		{
			step.Draw(Arrow(StratTone.Object, Hit(lane, 0), Hit(lane, 5)));
			step.Layout("UCOB First exaflare safe line", (_, m) =>
			{
				foreach (var first in (float[])[lane, other])
				{
					m.Add(Strip(0x00FF00, Turn(Off(first, 22f), way), Turn(Off(first, -40f), way), 2f, 0.27f) with { Thick = 4f });
				}
			});
			for (var hit = 0; hit < 6; hit++)
			{
				var index = hit;
				if (step == into && hit < 4)
				{
					continue;
				}

				step.Layout($"UCOB Exaflare only first - {hit + 1}", (_, m) =>
				{
					foreach (var first in (float[])[lane, other])
					{
						var mark = Ring(0xFFFF00, Hit(first, index), 6f) with { Fill = 0.31f };
						m.Add(index > 0 ? mark : mark with { Text = "--- FIRST ---", Ink = 0x000000, Paper = 0xFF0000, Size = 3f });
					}
				});
			}
		}

		return new StratScene("P5 Exaflare", [beside, into]).Case("They run toward", Point(way));
	}

	#endregion
}
