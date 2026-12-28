// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P4: Nidhogg's eyes.
internal static partial class DsrStrats
{
	// The tethers of the eyes as debuffs.
	private const uint Clawbound = 2775;
	private const uint Fangbound = 2776;

	private static readonly Vector2 RedEye = Off(10f, 0f);
	private static readonly Vector2 BlueEye = Off(-10f, 0f);

	/// <summary>Tanks and melee hold red for the yellow orbs, healers and ranged after them for the blue orbs and the dives.</summary>
	private static bool Fighter(PartyPosition p) => p is MT or OT or M1 or M2;

	private static void Eyes(StratStep step, Func<PartyPosition, bool> red)
	{
		step.Draw(Marker(StratTone.Boss, RedEye, "Red"), Marker(StratTone.Boss, BlueEye, "Blue"));
		foreach (var p in Everyone)
		{
			step.Give(p, red(p) ? Clawbound : Fangbound);
			step.Tether(red(p) ? RedEye : BlueEye, p, red(p) ? StratTone.Fire : StratTone.Ice);
		}
	}

	private static Vector2 InBlueEye(PartyPosition p) => BlueEye + Of(p, -1f, -0.6f, 1f, -0.6f, 0.6f, -1.2f, 0.6f, 1.2f, -1f, 0.6f, 1f, 0.6f, -0.6f, -1.2f, -0.6f, 1.2f);

	#region Where to be between the eyes

	private static Vector2 OrbHit(PartyPosition p) => Center + Of(p, 6.5f, 2.3f, 6.5f, -1.7f, 5f, -5.6f, 5f, 6.6f, -5.9f, -1.8f, -5.9f, 2.3f, -3.3f, -5.6f, -4.2f, 6.6f);

	/// <summary>The tanks after they passed red: on the red eye, out of the blast of the blue orbs next to it.</summary>
	private static Vector2 OnRedEye(PartyPosition p) => Off(4.5f, p == MT ? -0.7f : 0.7f);

	private static Vector2 OrbYellow(PartyPosition p) => Off(IsSupport(p) ? 16.9f : -16.9f, 0f);

	private static Vector2 InYellow(PartyPosition p) => OrbYellow(p) + new Vector2(IsSupport(p) ? -1.2f : 1.2f, IsFirst(p) ? -0.6f : 0.6f);

	private static Vector2 BesideYellow(PartyPosition p) => Off(IsSupport(p) ? 14.4f : -14.4f, IsFirst(p) ? -1f : 1f);

	// Healers and ranged wait between their orb and the line between the eyes; light party 1 north, 2 south.
	private static Vector2 OrbBlue(PartyPosition p) => Off(IsSupport(p) ? 10f : -10f, IsFirst(p) ? -7f : 7f);

	private static Vector2 BesideBlue(PartyPosition p, float far) => OrbBlue(p) + new Vector2(0f, IsFirst(p) ? far : -far);

	/// <summary>While the tethers may still be the wrong way around: the middle until yours is right, then next to your orb.</summary>
	private static Vector2 OrbTrade(PartyPosition p, bool wrong) => wrong ? Near(Center, p) : Fighter(p) ? BesideYellow(p) : BesideBlue(p, 3.1f);

	private static string TradeWords(PartyPosition p, bool wrong) => wrong ? Fighter(p) ? "Get red in the middle" : "Get blue in the middle" : "Next to your orb";

	// The corners of a box around the blue eye: northwest 0, northeast 1, southeast 2, southwest 3.
	private static Vector2 DiveCorner(bool na, int place) => na
		? BlueEye + new Vector2(place is 1 or 2 ? 5f : -5f, place < 2 ? -5f : 5f)
		: place switch { 0 => Off(-10.5f, -7f), 1 => Off(-4.5f, -4.7f), 2 => Off(-4.5f, 4.5f), _ => Off(-11f, 6.5f) };

	// Who stands on them first.
	private static readonly PartyPosition[] DiveHomes = [R1, H1, H2, R2];

	/// <summary>
	/// The corner to swap in for one of the two who were hit. First: light party 1, or whoever of the first two comes first in its order.
	/// NAUR: 1 goes counterclockwise from the northwest, 2 clockwise from the northeast. LPDU: 1 from the northwest, 2 from the southwest.
	/// </summary>
	private static int DiveSwap(bool na, int[] hit, bool first)
	{
		var mine = Array.Find<int>(na ? [0, 3, 2, 1] : [0, 1, 2, 3], at => hit.Contains(at));
		return first ? mine : Array.Find<int>(na ? [1, 2, 3, 0] : [3, 2, 1, 0], at => hit.Contains(at) && at != mine);
	}

	#endregion

	private static StratScene OrbScene(Random random)
	{
		var first = random.Shuffled(Everyone)[..4];
		bool Wrong(PartyPosition p) => first.Contains(p) != Fighter(p);
		var hit = new StratStep("Supports hit the red eye, DPS the blue one", OrbHit).Guide("Start", static p => IsSupport(p) ? "Hit the red eye" : "Hit the blue eye");
		var trade = new StratStep("Red for tanks and melee, blue for healers and ranged: wrong ones trade in the middle", p => OrbTrade(p, Wrong(p)))
			.Guide("Trade", p => TradeWords(p, Wrong(p)));
		var yellow = new StratStep("Tanks and melee pop the yellow orbs when they grow", static p => Fighter(p) ? InYellow(p) : BesideBlue(p, 3.1f))
			.Guide("Yellow", static p => Fighter(p) ? "Pop the orb when it grows" : "Wait here");
		var pass = new StratStep("They pass red to the healers and ranged: light party 1 north, 2 south", static p => BesideBlue(p, Fighter(p) ? 4.1f : 3.1f))
			.Guide("Pass", static p => Fighter(p) ? "Pass red here" : "Get red here");
		var blue = new StratStep("Healers and ranged pop the blue orbs once they have grown, melee into the blue eye, tanks on the red one until the dives", static p => IsTank(p) ? OnRedEye(p) : Fighter(p) ? InBlueEye(p) : BesideBlue(p, 1.2f))
			.Guide("Blue", static p => IsTank(p) ? "Hit the red eye" : Fighter(p) ? "Into the blue eye" : "Pop the orb when it grows");
		foreach (var step in (StratStep[])[hit, trade])
		{
			Eyes(step, p => first.Contains(p));
		}

		foreach (var step in (StratStep[])[yellow, pass])
		{
			Eyes(step, Fighter);
		}

		Eyes(blue, static p => !Fighter(p));
		foreach (var p in (PartyPosition[])[MT, M1])
		{
			trade.Draw(Circle(StratTone.Lightning, OrbYellow(p), 1.5f));
			yellow.Draw(Circle(StratTone.Lightning, OrbYellow(p), 1.5f) with { When = StratWhen.Before }, Circle(StratTone.Stack, OrbYellow(p), 6f) with { When = StratWhen.After });
		}

		foreach (var p in (PartyPosition[])[H1, H2, R1, R2])
		{
			foreach (var step in (StratStep[])[trade, yellow, pass, blue])
			{
				step.Draw(Circle(StratTone.Ice, OrbBlue(p), 1.5f) with { When = step == blue ? StratWhen.Before : StratWhen.Always });
			}

			blue.Draw(Circle(StratTone.Spread, OrbBlue(p), 6f) with { When = StratWhen.After });
		}

		yellow.Layout("◆絶竜詩【P4】Yellow ball/邪眼-黄色", (_, m) =>
		{
			m.Add(Ring(0xFFF100, OrbYellow(M1), 1f) with { Thick = 5f, Fill = Filled });
			m.Add(Ring(0xFFF100, OrbYellow(MT), 1f) with { Thick = 5f, Fill = Filled });
		});
		blue.Layout("◆絶竜詩【P4】Blue ball/邪眼-青色", (_, m) =>
		{
			foreach (var p in (PartyPosition[])[R2, R1, H1, H2])
			{
				m.Add(Ring(0x001BFF, OrbBlue(p), 1f) with { Thick = 5f, Fill = Filled });
			}
		});
		return new StratScene("P4 Orbs", [hit, trade, yellow, pass, blue])
			.Case("Your first tether", p => first.Contains(p) ? "Red" : "Blue");
	}

	private static readonly string[] DiveKeys = ["First", "Second", "Third", "Fourth"];

	private static StratScene MirageScene(bool na, Random random)
	{
		Vector2 Corner(int place) => DiveCorner(na, place);
		int Home(PartyPosition p) => Array.IndexOf(DiveHomes, p);
		PartyPosition[] holders = [.. DiveHomes];
		var steps = new List<StratStep>();
		var dives = new List<PartyPosition[]>();
		var places = new List<int[]>();
		string[] titles =
		[
			"Healers and ranged on the corners of the blue eye: two of them are hit",
			"Tanks swap in for the ones who were hit",
			"Then the melee swap in",
			"Then the two who were hit first",
		];
		for (var dive = 0; dive < 4; dive++)
		{
			if (dive > 0)
			{
				// Who was hit first goes by where they stood: the first in light party 1's order takes its turn.
				var last = places[dive - 1];
				var (a, b) = dive switch { 1 => (MT, OT), 2 => (M1, M2), _ => (DiveHomes[DiveSwap(na, places[0], true)], DiveHomes[DiveSwap(na, places[0], false)]) };
				holders[DiveSwap(na, last, true)] = a;
				holders[DiveSwap(na, last, false)] = b;
			}

			int[] hit = random.Shuffled(0, 1, 2, 3)[..2];
			PartyPosition[] now = [.. holders];
			places.Add(hit);
			dives.Add([now[hit[0]], now[hit[1]]]);
			var step = new StratStep(titles[dive], p => Array.IndexOf(now, p) is var place and >= 0 ? Corner(place) : InBlueEye(p))
				.Guide(DiveKeys[dive], p => now.Contains(p) ? "Your corner" : "Into the blue eye");
			Eyes(step, p => now.Contains(p));
			foreach (var p in dives[dive])
			{
				step.AddOn(StratTone.Danger, p, 4f);
			}

			steps.Add(step);
		}

		for (var i = 0; i < 4; i++)
		{
			var dive = i;
			if (!na)
			{
				// It goes off in a player's circle once they have been hit.
				steps[i].Layout("DSR P4 Mirage Dives", (_, m) =>
				{
					foreach (var p in Everyone)
					{
						if (steps[dive].Statuses[p].Exists(static s => s.Id == Clawbound) && !dives[..dive].Exists(hit => hit.Contains(p)))
						{
							m.Add(Ring(0xFF0000, p, 4f) with { Thick = 4f, Fill = Filled });
						}
					}
				});
				continue;
			}

			steps[i].Script(Scripts + "P4_Dives", (me, m) =>
			{
				static StratMark Hint(Vector2 at) => Ring(0x00FF3A, at, 1f).Led() with { Thick = 4f };
				if (dive == 3 && dives[0].Contains(me))
				{
					// The two who were hit first: clockwise from the north takes clockwise from the north.
					int[] around = [1, 2, 3, 0];
					var place = Array.IndexOf(Array.FindAll(around, at => places[0].Contains(at)), Home(me));
					m.Add(Hint(Corner(Array.FindAll(around, at => places[2].Contains(at))[place])));
				}
				else if (dives[..dive].Exists(hit => hit.Contains(me)))
				{
					m.Add(Hint(BlueEye));
				}
				else if (Home(me) >= 0)
				{
					m.Add(Hint(Corner(Home(me))));
				}
			});
		}

		string[] corners = ["Northwest", "Northeast", "Southeast", "Southwest"];
		return new StratScene("P4 Mirage Dive", steps)
			.Case("First dive", $"{corners[places[0][0]]} and {corners[places[0][1]].ToLowerInvariant()}")
			.Case("You are hit", p => dives.FindIndex(hit => hit.Contains(p)) is var i and >= 0 ? $"By dive {i + 1}" : "Never");
	}
}
