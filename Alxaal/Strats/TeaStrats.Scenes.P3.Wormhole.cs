// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P3: Wormhole Formation. Spots are for Alexander in the south and turn with him; the numbers do the same jobs in both regions.
internal static partial class TeaStrats
{
	private const string WormholeScript = Scripts + "TEA_P3_Wormhole_Formation_Neo";

	private static StratScene WormholeScene(Random random)
	{
		var turn = random.Flip() ? 180f : 0f;

		// Brute Justice in the northwest jumps at 4 and burns towards 1; in the northeast at 3, towards 2.
		var four = random.Flip();
		var mirrored = random.Flip();
		var order = random.Shuffled(Everyone);
		int Number(PartyPosition p) => Array.IndexOf(order, p) + 1;
		Vector2 T(float x, float z) => Turn(Off(x, z), turn);

		// 1 to 8, with the two shapes the puddles can have.
		StratStep At(string title, params (float X, float Z)[] spots) => new(title, p => T(spots[Number(p) - 1].X, spots[Number(p) - 1].Z));
		(float, float) Puddle(float x, float z, float mirrorX, float mirrorZ) => mirrored ? (mirrorX, mirrorZ) : (x, z);
		var (hole, otherHole) = mirrored ? (T(-11.09f, 4.59f), T(11.09f, -4.59f)) : (T(-11.09f, -4.59f), T(11.09f, 4.59f));
		(float, float) one = (-13f, -13f), two = (13f, -13f), three = (-13.4f, 12.6f), last = (13.4f, 12.6f);
		var threeStart = four ? (-15.9f, 9.6f) : (-12.4f, 12.3f);
		var fourStart = four ? (12.4f, 12.3f) : (15.9f, 9.6f);
		var firstWest = Puddle(-17f, -5f, -17f, 1f);
		var firstEast = Puddle(17f, 1.4f, 17f, -4.7f);
		var secondWest = Puddle(-15f, -2.6f, -15.5f, 5f);
		var secondEast = Puddle(16f, 3.6f, 16f, -3.6f);
		var thirdWest = Puddle(-11.3f, -4.2f, -11.3f, 2.8f);
		var thirdEast = Puddle(11.4f, 3.2f, 11.4f, -4.2f);
		var sevenWaits = Puddle(-18.2f, 2.4f, -17.9f, -4.6f);
		var eightWaits = Puddle(18.3f, -3f, 18.4f, 2.8f);
		var oneWaits = Puddle(-18.4f, -2.4f, -18.3f, -1f);
		var twoWaits = Puddle(18.9f, -1f, 18.9f, 1.5f);
		var threeRests = Puddle(-17.6f, 2.4f, -18.2f, -4.2f);
		var fourRests = Puddle(18f, -2.4f, 18.2f, 4.4f);
		var baiter = four ? "4" : "3";
		var ray = four ? "1" : "2";

		StratStep[] steps =
		[
			At("Odd numbers left, even ones right when you look away from Alexander. 1 to 4 in the corners, 5 to 8 in between and out of the chakrams' lines",
				one, two, threeStart, fourStart, (-15.8f, -8.6f), (15.3f, -8.6f), (-17.3f, -6f), (17.3f, -5.6f)),
			At($"1 takes the cone and looks outside. Brute Justice jumps at the farthest one, {baiter}. 5 and 6 into the wormholes",
				one, two, threeStart, fourStart, firstWest, firstEast, sevenWaits, eightWaits),
			At($"2 takes the dash. {ray} stays for Apocalyptic Ray, {baiter} steps to the wall", one, two, four ? threeStart : (-15.9f, 9.6f), four ? (15.9f, 9.6f) : fourStart, firstWest, firstEast, sevenWaits, eightWaits),
			At("3 takes the cone, 5 and 6 soak", one, two, three, four ? (15.9f, 9.6f) : fourStart, firstWest, firstEast, sevenWaits, eightWaits),
			At("4 takes the dash. 5 and 6 to the corners away from Alexander, 7 and 8 into the wormholes, 1 and 2 stay out", oneWaits, twoWaits, threeRests, last, one, two, secondWest, secondEast),
			At("5 takes the cone, 7 and 8 soak. Sacrament from Alexander: along the walls you are safe", oneWaits, twoWaits, threeRests, fourRests, one, two, secondWest, secondEast),
			At("6 takes the dash. 7 and 8 to the corners at Alexander, 1 and 2 get ready", oneWaits, twoWaits, threeRests, fourRests, (-4f, -1f), two, three, last),
			At("7 takes the cone, 1 and 2 soak the last ones", thirdWest, thirdEast, (-1.2f, -3.4f), (1.2f, -3.4f), (-1.2f, -1f), (1.2f, -1f), three, last),
			At("8 takes the dash, everyone else goes to the middle", (-2f, -2.6f), (2f, -2.6f), (-1.2f, -3.8f), (1.2f, -3.8f), (-0.8f, -1f), (0.8f, -1f), (-2.2f, 0f), last),
			new StratStep("Incinerating Heat: everyone shares it in the middle", p => Near(Center, p)),
		];

		string[] phases = ["Prepare", "Limit_Cut_1", "Limit_Cut_2", "Limit_Cut_3", "Limit_Cut_4", "Limit_Cut_5", "Limit_Cut_6", "Limit_Cut_7", "Limit_Cut_8"];
		var alexander = T(0f, 19.2f);
		var start = T(four ? -14f : 14f, -15f);
		var landing = four ? T(12.4f, 12.3f) : T(-12.4f, 12.3f);
		for (var i = 0; i < steps.Length; i++)
		{
			var step = steps[i];
			var phase = i;
			step.Hold(p => $"{Number(p)}");
			step.Draw(Marker(StratTone.Boss, alexander, "Alex"));
			if (i < 9)
			{
				step.Draw(Marker(StratTone.Boss, i < 2 ? start : landing, "BJ"));
				step.Script(WormholeScript, (me, m) =>
				{
					m.Add(Banner($"Your number: {Number(me)}"));
					m.Add(Banner(($"Phase: {phases[phase]}", 0xB3B3B3u)));
					if (ScriptSpot(phase, Number(me), four, mirrored, turn) is { } spot)
					{
						m.Add(Ring(Attention, spot, 0.5f).Led() with { Thick = 4f });
					}
				});
			}

			// They shrink with every soak.
			var size = i switch { < 4 => 8f, < 6 => 6f, < 8 => 3f, _ => 0f };
			if (size > 0f)
			{
				step.Draw(Circle(StratTone.Object, hole, size) with { When = i == 0 ? StratWhen.After : StratWhen.Always },
					Circle(StratTone.Object, otherHole, size) with { When = i == 0 ? StratWhen.After : StratWhen.Always });
			}

			if (i is >= 2 and <= 7)
			{
				Soaks(step, i, Number, mirrored, turn);
			}
		}

		// Chakrams from the north and from Brute Justice's side.
		steps[0].Draw(Marker(StratTone.Object, T(0f, -18.6f), "S"), Marker(StratTone.Object, T(four ? -18.6f : 18.6f, 0f), "S"),
			Line(StratTone.Danger, T(0f, -21f), T(0f, 21f), 3f), Line(StratTone.Danger, T(-21f, 0f), T(21f, 0f), 3f));
		steps[0].Layout("P2/P3 Chakram Line AOE", (_, m) =>
		{
			m.Add(Strip(0xFF0000, T(0f, -23f), T(0f, 22f), 2.94f));
			m.Add(Strip(0xFF0000, T(four ? -23f : 23f, 0f), T(four ? 22f : -22f, 0f), 2.94f));
		});

		steps[1].Draw(Circle(StratTone.Spread, landing, 10f) with { On = order[four ? 3 : 2] });
		steps[2].Draw(Cone(StratTone.Danger, landing, T(four ? -13f : 13f, -13f), 90f, 25.5f) with { When = StratWhen.After });
		steps[3].Draw(Cone(StratTone.Shown, landing, T(four ? -13f : 13f, -13f), 90f, 25.5f));
		steps[5].Draw(Line(StratTone.Danger, T(0f, 21.5f), T(0f, -21f), 8f), Line(StratTone.Danger, T(-21f, 21.5f), T(21f, 21.5f), 8f));
		steps[9].Draw(Circle(StratTone.Stack, Center, 5f));

		// Cruise Chaser swings outward at an odd number, then dashes through the even one across.
		for (var i = 1; i <= 8; i++)
		{
			var step = steps[i];
			var (x, z) = i switch { 1 or 5 => one, 2 or 6 => two, 3 or 7 => three, _ => last };
			var spot = T(x, z);
			if (i % 2 == 1)
			{
				step.Draw(Fan(StratTone.Cone, spot, Bearing(Center, spot), 90f, 12f), Marker(StratTone.Boss, spot + ((Center - spot) * 0.12f), "CC"));
			}
			else
			{
				step.Draw(Line(StratTone.Cone, T(-x, z), T(x * 1.5f, z), 5f), Marker(StratTone.Boss, T(-x, z), "CC"));
			}
		}

		return new StratScene("P3 Wormhole", [.. steps])
			.Case("Alexander", turn == 0f ? "South" : "North")
			.Case("Brute Justice", four ? "Left, away from Alexander" : "Right, away from Alexander")
			.Case("Your number", p => $"{Number(p)}");
	}

	/// <summary>The script's own spot. It forgets to turn the soak spots when Alexander is in the north, and so does this.</summary>
	private static Vector2? ScriptSpot(int phase, int number, bool four, bool mirrored, float turn)
	{
		Vector2 T(float x, float z) => Turn(Off(x, z), turn);
		var left = number % 2 == 1;
		Vector2 Idle() => T(left ? -19f : 19f, 0f);
		Vector2 Wall() => T(left ? -15.9f : 15.9f, 11.7f);
		Vector2 South() => T(left ? -13f : 13f, 13f);
		Vector2 North() => T(left ? -13f : 13f, -13f);
		Vector2 Soak(int soak)
		{
			var (x, z, otherX, otherZ) = soak switch { 1 => (-18f, -5f, 18f, 2.5f), 2 => (-16f, -4.5f, 16f, 4f), _ => (-9.5f, -4.5f, 9.5f, 4f) };
			return left ? mirrored ? Off(-otherX, otherZ) : Off(x, z) : mirrored ? Off(-x, z) : Off(otherX, otherZ);
		}

		return (phase, number) switch
		{
			(0, 1 or 2) => North(),
			(0 or 1, 3) => four ? Wall() : South(),
			(0 or 1, 4) => four ? South() : Wall(),
			(0, _) => T(left ? -17.5f : 17.5f, -7.5f),
			( <= 3, 1 or 2) => North(),
			( <= 5, 3 or 4) => Wall(),
			( <= 4, 5 or 6) => Soak(1),
			( <= 4, 7 or 8) => Idle(),
			( <= 6, 1 or 2) => Idle(),
			(_, 3 or 4) => Idle(),
			(_, 5 or 6) => North(),
			( <= 6, 7 or 8) => Soak(2),
			(_, 1 or 2) => Soak(3),
			_ => South(),
		};
	}

	// The layouts look for the wormhole in the west for odd numbers and in the east for even ones, wherever Alexander is.
	private static void Soaks(StratStep step, int i, Func<PartyPosition, int> number, bool mirrored, float turn)
	{
		var (first, words, radius) = i switch { 2 or 3 => (5, "1st", 7.75f), 4 or 5 => (7, "2nd", 6f), _ => (1, "3rd", 3f) };
		foreach (var n in (int[])[first, first + 1])
		{
			step.Layout($"TEA Wormhole soak {n}", (me, m) =>
			{
				if (number(me) != n)
				{
					return;
				}

				// Turned by half a circle, the two holes only trade places.
				var west = n % 2 == 1;
				var spot = mirrored ? Off(west ? -11.09f : 11.09f, west ? 4.59f : -4.59f) : Off(west ? -11.09f : 11.09f, west ? -4.59f : 4.59f);
				m.Add(Ring(west ? 0x0A00FFu : 0xFF0000u, spot, radius, words).Led() with { Thick = 5f, Fill = west ? 0.78f : Filled });
			});
		}
	}
}
