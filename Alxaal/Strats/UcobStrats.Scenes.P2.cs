// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P2: Nael deus Darnus.
internal static partial class UcobStrats
{
	// What Nael's quotes call.
	private enum NaelMove : byte
	{
		// Lunar Dynamo.
		In,

		// Iron Chariot.
		Out,

		// Thermionic Beam.
		Stack,

		// Raven Dive.
		Spread,

		// Meteor Stream on four, with Nael away.
		Rain,

		// Dalamud Dive on a tank, with Nael away.
		Dive,
	}

	private static StratScene LandingScene(bool na, Random random)
	{
		var nael = NaelSpot(na);
		var way = Bearing(Center, nael);
		Vector2 Slice(PartyPosition p, float turn) => At(way + turn + p switch
		{
			MT => 0f,
			OT => 180f,
			H1 => 225f,
			H2 => 135f,
			M1 => 270f,
			M2 => 90f,
			R1 => 315f,
			_ => 45f,
		}, 12f);
		var order = random.Shuffled(Everyone);
		var stack = Off(0f, 4.5f);
		var tower = new StratStep("Heavensfall: together a few steps south of the middle", p => Tight(stack, p));
		tower.Draw(Circle(StratTone.Object, Center, 2f), Arrow(StratTone.Object, stack, At(180f, 17f)));
		var first = new StratStep("Spread out between the slices: Meteor Stream on four", p => Slice(p, 22.5f));
		var second = new StratStep("One slice over: Meteor Stream on the other four", p => Slice(p, 0f));
		for (var i = 0; i < 8; i++)
		{
			first.Draw(Fan(StratTone.Danger, Center, way + (i * 45f), 22.5f, 24f));
			second.Draw(Fan(StratTone.Danger, Center, way + 22.5f + (i * 45f), 22.5f, 24f));
			(i < 4 ? first : second).AddOn(StratTone.Spread, order[i], 4f);
		}

		var dive = new StratStep("Dalamud Dive: off tank alone where Nael should land", p => p == OT ? nael : Tight(At(way + 180f, 2f), p));
		dive.AddOn(StratTone.Danger, OT, 5f);
		tower.Guide("Together", "Heavensfall: it throws you south").Throw(static _ => PushFrom(Center, 11f, 21f));
		first.Guide("First", "Between the slices");
		second.Guide("Second", "One slice over");
		dive.Guide("Second", p => p == OT ? "Dalamud Dive: alone where Nael should land" : null);
		return new StratScene("P2 Heavensfall", [tower, first, second, dive]);
	}

	private static StratScene EraScene(bool na)
	{
		var stack = EraStack(na);
		var step = new StratStep("Nael is gone and Bahamut Prime lands: together, the knockback throws you to the wall behind you", p => Tight(stack, p));
		step.Draw(Circle(StratTone.Object, Center, 2f), Arrow(StratTone.Object, stack, EraThrow(na)), Marker(StratTone.Boss, Center, "Bahamut"));
		step.Guide("Throw", "Seventh Umbral Era: it throws you back from here").Throw(static _ => PushFrom(Center, 11f, 21f));
		return new StratScene(Era, [step]);
	}

	// Around Nael, a quarter clockwise per step. The first one is on the side of the middle.
	private static Vector2 Dance(Vector2 nael, int step, float distance = 4.8f) => From(nael, Bearing(nael, Center) + (step * 90f), distance);

	// --- Quotes

	private static readonly (string Text, NaelMove First, NaelMove Second)[] NaelQuotes =
	[
		("Hallowed moon, take fire: in, stack", NaelMove.In, NaelMove.Stack),
		("Hallowed moon, iron path: in, out", NaelMove.In, NaelMove.Out),
		("Take fire, hallowed moon: stack, in", NaelMove.Stack, NaelMove.In),
		("Blazing path, iron rule: stack, out", NaelMove.Stack, NaelMove.Out),
		("From on high, hallowed moon: spread, in", NaelMove.Spread, NaelMove.In),
		("From on high, iron path: spread, out", NaelMove.Spread, NaelMove.Out),
		("Fleeting light, rain of stars: spread, tank away", NaelMove.Rain, NaelMove.Dive),
		("Fleeting light, red moon: tank away, stack", NaelMove.Dive, NaelMove.Stack),
	];

	private static string Says(NaelMove move) => move switch
	{
		NaelMove.In => "In: close to Nael",
		NaelMove.Out => "Out: away from Nael",
		NaelMove.Stack => "Stack",
		NaelMove.Spread => "Spread around Nael",
		NaelMove.Rain => "Spread: Meteor Stream on four",
		_ => "Dalamud Dive: off tank alone",
	};

	private static void DrawMove(StratStep step, NaelMove move, Vector2 nael, Vector2 stack, PartyPosition[] order)
	{
		switch (move)
		{
			case NaelMove.In:
				step.Draw(Donut(StratTone.Danger, nael, 6f, 40f));
				break;
			case NaelMove.Out:
				step.Draw(Circle(StratTone.Danger, nael, 8.55f));
				break;
			case NaelMove.Stack:
				Stack(step, stack, 4f);
				break;
			case NaelMove.Spread:
				step.AddOn(StratTone.Spread, order[0], 3f);
				break;
			case NaelMove.Rain:
				foreach (var p in order[..4])
					step.AddOn(StratTone.Spread, p, 4f);

				break;
			default:
				step.AddOn(StratTone.Danger, OT, 5f);
				break;
		}
	}

	// What the quote script draws. Its stack circle looks for a player by name, so it never shows.
	private static void QuoteMarks(StratStep step, NaelMove move, Vector2 nael)
	{
		if (move is NaelMove.Stack or NaelMove.Dive)
			return;

		step.Script(Quotes, (_, m) =>
		{
			if (move == NaelMove.In)
			{
				m.Add(Band(0xFF0000, nael, 5.7f, 24.4f) with { Fill = 0.17f, Thick = 5f });
				return;
			}

			if (move == NaelMove.Out)
			{
				m.Add(Ring(0xFF0000, nael, 10f) with { Fill = 0.17f, Thick = 5f });
				return;
			}

			foreach (var p in Everyone)
				m.Add(Ring(0xFFFC00, p, 4f) with { Fill = 0.5f, Thick = 4f });
		});
	}

	private static StratScene QuoteScene(bool na, Random random)
	{
		var (text, first, second) = NaelQuotes[random.Next(NaelQuotes.Length)];
		var away = first is NaelMove.Rain or NaelMove.Dive;
		var nael = NaelSpot(na);
		var home = Bearing(nael, Center);
		var stack = away ? Center : Dance(nael, 0);
		var order = random.Shuffled(Everyone);

		// The off tank, as the main tank has just had Twintania, keeps Nael turned away from the others.
		Vector2 Spot(NaelMove move, PartyPosition p) => move switch
		{
			NaelMove.In => p == OT ? From(nael, home + 180f, 4f) : Tight(From(nael, home, 3.5f), p),
			NaelMove.Out => p == OT ? From(nael, home + 180f, 10.5f) : Tight(From(nael, home, 11f), p),
			NaelMove.Stack => p == OT && !away ? From(nael, home + 180f, 4f) : Tight(stack, p),
			NaelMove.Spread => From(nael, home + 180f + ((p is MT or OT ? 1 - (int)p : (int)p) * 45f), 5.3f),
			NaelMove.Rain => At((int)p * 45f, 7f),
			_ => p == OT ? At(home + 180f, 12f) : Tight(Center, p),
		};
		List<StratStep> steps = [];
		foreach (var move in (NaelMove[])[first, second])
		{
			var step = new StratStep(Says(move), p => Spot(move, p));
			DrawMove(step, move, nael, stack, order);
			QuoteMarks(step, move, nael);
			if (!away)
				step.Draw(Marker(StratTone.Boss, nael, "Nael"));

			step.Guide(steps.Count == 0 ? "First" : "Second", p => p == OT && move is not (NaelMove.Dive or NaelMove.Rain or NaelMove.Out or NaelMove.Spread) ? null : Says(move));
			steps.Add(step);
		}

		return new StratScene("P2 Nael's quotes", steps).Case("Nael says", text);
	}

	private static StratScene ThunderScene(bool na, Random random)
	{
		var nael = NaelSpot(na);
		var back = Bearing(nael, Center) + 180f;
		var marked = random.Shuffled(MT, H1, H2, M1, M2, R1, R2)[..2];
		Array.Sort(marked);
		var party = Dance(nael, 0);
		var step = new StratStep("Thunderstruck: both to the far side of Nael, one left and one right", p => p == marked[0]
			? From(nael, back + 35f, 11f)
			: p == marked[1] ? From(nael, back - 35f, 11f) : p == OT ? From(nael, back, 4f) : Tight(party, p));
		foreach (var p in marked)
		{
			step.AddOn(StratTone.Lightning, p, 5f);
			step.Give(p, Thunderstruck);
		}

		step.Draw(Marker(StratTone.Boss, nael, "Nael"));
		step.Layout(Multi, (_, m) =>
		{
			foreach (var p in marked)
				m.Add(Ring(0x8800FF, p, 4f) with { Fill = 0.31f });
		});
		step.Guide("Apart", p => Array.IndexOf(marked, p) >= 0 ? "Thunderstruck: away from everyone" : null);
		return new StratScene("P2 Thunderstruck", [step]).Case("You have", p => Array.IndexOf(marked, p) >= 0 ? "Thunderstruck" : "Nothing");
	}

	private static StratScene FireScene(bool na, Random random)
	{
		var nael = NaelSpot(na);
		var home = Bearing(nael, Center);
		var stack = Dance(nael, 0);
		var targets = random.Shuffled(MT, H1, H2, M1, M2, R1, R2)[..4];
		var alone = targets[1];
		string[] titles =
		[
			"First Fireball: everyone stacks",
			"Second: only the tether goes out, alone",
			"Third: everyone stacks, but the one who was alone stays out",
			"Fourth: everyone stacks",
		];
		List<StratStep> steps = [];
		for (var i = 0; i < 4; i++)
		{
			var index = i;
			var step = new StratStep(titles[i], p => p == OT
				? From(nael, home + 180f, 4f)
				: index is 1 or 2 && p == alone ? From(nael, home + 70f, 12f) : Tight(stack, p));
			step.Tether(nael, targets[i], StratTone.Fire);
			step.Draw(Circle(StratTone.Stack, step.Spots[targets[i]], 4f) with { On = targets[i] }, Marker(StratTone.Boss, nael, "Nael"));
			for (var p = MT; p <= R2; p++)
			{
				// Everyone who shared one burns until the next but one.
				if (p != OT && ((i == 1 && p != alone) || (i == 2 && p == alone)))
					step.Give(p, Firescorched);
			}

			step.Layout(FireStack, (_, m) => m.Add(Ring(0xFFFF00, targets[index], 4f) with { Fill = 0.5f }));
			step.Guide(((string[])["First", "Second", "Third", "Fourth"])[i], p => p == OT ? null : index is 1 or 2 && p == alone ? "Stay out, alone" : "Share the Fireball");
			steps.Add(step);
		}

		return new StratScene("P2 Fireballs", steps).Case("Second tether", alone.ToString());
	}

	private static StratScene DoomScene(bool na, Random random)
	{
		var set = random.Next(3);
		var count = set == 0 ? 2 : 3;
		int[] seconds = [6, 10, 16];
		string[] names = ["shortest", set == 0 ? "longer" : "second", "longest"];
		var nael = NaelSpot(na);
		var home = Bearing(nael, Center);
		var doomed = random.Shuffled(MT, H1, H2, M1, M2, R1, R2)[..count];
		List<StratStep> steps = [];
		for (var i = 0; i <= count; i++)
		{
			var turn = i;
			var last = i == count;
			var title = i == 0
				? "White circle under the party: everyone a quarter clockwise around Nael"
				: $"The {names[i - 1]} Doom into the small circle{(last ? string.Empty : ", the others a quarter further")}";

			// The third circle lands where the off tank stands.
			var step = new StratStep(title, p => p == OT
				? turn == 2 && !last ? From(nael, home + 90f, 2f) : From(nael, home + 180f, 2.5f)
				: turn > 0 && p == doomed[turn - 1] ? Dance(nael, turn - 1) : Tight(Dance(nael, last ? turn : turn + 1), p));
			if (!last)
				step.Draw(Circle(StratTone.Danger, Dance(nael, i), 4f));

			if (i > 0)
				step.Draw(Circle(StratTone.Safe, Dance(nael, i - 1), 1.5f));

			for (var d = Math.Max(0, i - 1); d < count; d++)
				step.Give(doomed[d], Doom, i == 0 ? seconds[d] : 0);

			step.Draw(Marker(StratTone.Boss, nael, "Nael"));
			step.Guide(i == 0 ? "Turn" : "Cleanse", p => p == OT ? null : turn > 0 && p == doomed[turn - 1] ? "Doom: into the small circle" : "A quarter further around Nael");
			steps.Add(step);
		}

		return new StratScene("P2 Doom", steps)
			.Case("Set", set == 0 ? "First: 2 Dooms" : "Later: 3 Dooms")
			.Case("Your Doom", p => Array.IndexOf(doomed, p) is >= 0 and var i ? $"{seconds[i]} s" : "None");
	}

	// --- Dragon dives

	private static StratScene DiveScene(Random random)
	{
		while (true)
		{
			if (TryDives(random) is { } scene)
				return scene;
		}
	}

	private static StratScene? TryDives(Random random)
	{
		var slots = random.Shuffled(0, 1, 2, 3, 4, 5, 6, 7)[..5];
		Array.Sort(slots);
		var dragons = Array.ConvertAll(slots, s => At(s * 45f, 24f));
		int[][] sets = [[0, 1], [2], [3, 4]];
		bool Safe(int set, Vector2 aim, Vector2 at) => !Array.Exists(sets[set], d => Hits(at, dragons[d], aim, 11f));

		// Between the two dragons, and for the third one beside it, where the earlier and later lines leave room.
		var first = At((slots[0] + slots[1]) * 22.5f, 21f);
		var last = At((slots[3] + slots[4]) * 22.5f, 21f);
		Vector2? second = null;
		foreach (var beside in (float[])[35f, -35f, 45f, -45f, 25f, -25f, 55f, -55f])
		{
			var at = At((slots[2] * 45f) + beside, 21f);
			if (Safe(0, first, at) && Safe(1, at, Center) && Safe(1, at, last))
			{
				second = at;
				break;
			}
		}

		if (second is not { } middle || !Safe(0, first, Center) || !Safe(2, last, Center))
			return null;

		Vector2[] aims = [first, middle, last];
		var marked = random.Shuffled(Everyone)[..3];
		string[] titles =
		[
			"First mark: to the wall between the first two dragons, clockwise from north",
			"First back to the middle, second mark to the wall beside the third dragon",
			"Second back, third mark to the wall between the last two dragons",
			"Third back to the middle, out of the last dives",
		];
		List<StratStep> steps = [];
		for (var i = 0; i < 4; i++)
		{
			var turn = i;
			var step = new StratStep(titles[i], p => turn < 3 && p == marked[turn] ? aims[turn] : Tight(Center, p));
			if (i > 0)
			{
				foreach (var d in sets[i - 1])
					step.Draw(Line(StratTone.Danger, dragons[d], dragons[d] + (Vector2.Normalize(aims[i - 1] - dragons[d]) * 48f), 10f));

				step.Layout(Multi, (_, m) =>
				{
					foreach (var d in sets[turn - 1])
						m.Add(Strip(0xFF0000, dragons[d], dragons[d] + (Vector2.Normalize(aims[turn - 1] - dragons[d]) * 47.1f), 10f) with { Thick = 4.2f });
				});
			}

			step.Hold(p => turn < 3 && p == marked[turn] ? "Marked" : null);
			step.Script(Baits, (_, m) =>
			{
				for (var set = Math.Max(0, turn - 1); set <= Math.Min(2, turn); set++)
				{
					foreach (var d in sets[set])
						m.Add(Strip(0xFF0000, dragons[d], aims[set], 5f, 0.39f) with { Toward = set == turn ? marked[set] : null });
				}
			});
			for (var d = 0; d < 5; d++)
				step.Draw(Marker(StratTone.Boss, dragons[d], (d + 1).ToString()));

			step.Guide(((string[])["First", "Second", "Third", "Back"])[i], p => turn < 3 && p == marked[turn] ? "To the wall: lead the dive" : "Middle: out of the dives");
			steps.Add(step);
		}

		return new StratScene("P2 Dragon dives", steps)
			.Case("Your mark", p => Array.IndexOf(marked, p) is >= 0 and var i ? $"{i + 1}" : "None");
	}
}
