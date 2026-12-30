// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P5. Only Maddening Orchestra's spots differ between NA and EU. Holes and exaflare lanes are examples of what the game picks.
internal static partial class DmuStrats
{
	private static Vector2 FellSpot(PartyPosition p) => IsTank(p) ? new(100f, 92.5f) : IsHealer(p) ? new(95f, 105f) : new(105f, 105f);

	private static string FellWords(PartyPosition p) => IsTank(p) ? "Tank stack" : IsHealer(p) ? "Healer stack" : "DPS stack";

	private static StratScene FellScene(Random _)
	{
		var step = new StratStep("Fell Forces", FellSpot).Guide("Fell", static p => FellWords(p));
		step.Hold(static p => IsTank(p) ? "Tanks share" : IsHealer(p) ? "Healers share" : "DPS share");
		step.Draw(Kefka(), Circle(StratTone.Stack, FellSpot(MT), 3f), Circle(StratTone.Stack, FellSpot(H1), 5f), Circle(StratTone.Stack, FellSpot(M1), 5f));
		return new StratScene("P5 Fell Forces", [step]);
	}

	private static StratScene FloodScene(bool na, Random random)
	{
		// Three safe spots a quarter turn apart, each for two waves in a row. In all kills the party takes the first one for the first two waves; Splatoon's script goes on a wave earlier.
		var start = random.Next(4);
		var turn = random.Flip() ? 1 : -1;
		Vector2 Spot(int wave) => At((start + (turn * Math.Max(0, wave - 1))) * 90f, FloodDistance);
		Vector2 GuideSpot(int wave) => At((start + (turn * wave)) * 90f, 2f);
		Magic Wave(int wave)
		{
			var bearing = (start * 90f) + (turn * (wave % 2 == 0 ? 135f : 225f));
			return new Magic(false, false, bearing - 90f, wave < 2, true);
		}

		string[] letters = ["N", "E", "S", "W"];
		int Way(int wave) => (((start + (turn * wave)) % 4) + 4) % 4;
		var path = $"{letters[Way(0)]} > {letters[Way(1)]} > {letters[Way(2)]}";
		string Words(int wave)
		{
			int[] ways = [Way(0), Way(1), Way(2)];
			return FloodWords(ways[Math.Max(0, wave - 1)..]);
		}

		const string Guide = Scripts + "P5_Chaotic_Flood_Guide";
		static StratMark Goal(Vector2 at, string text) =>
			Ring(0x17FF00, at, 1f, text).Led() with { Fill = 0.3f, Thick = 6f, Size = 2f, Dim = 0.75f };

		// The spot for this wave and pointers along the rest of the way.
		void Guided(StratStep step, int wave) => step.Script(Guide, (_, m) =>
		{
			var now = Math.Min(wave, 2);
			m.Add(Goal(GuideSpot(now), now == 0 ? path : string.Empty));
			for (var i = now; i < 3; i++)
				m.Add(Strip(0x00E6FF, At(Way(i) * 90f, 5f), At(Way(i + 1) * 90f, 5f)) with { Thick = 4f, HeadTo = true });
		});

		var show = new StratStep("The first lanes appear", _ => Spot(0)).Guide("Waves", Words(0));
		Wave(0).Draw(show, shown: true);
		show.Draw(Kefka()).Layout("Dmad P5 - Exalines 2", (_, m) => m.AddRange(Wave(0).LaneMarks(0xFFF700, 0.34f)));
		Guided(show, 0);
		var steps = new List<StratStep> { show };
		for (var i = 0; i < 4; i++)
		{
			var wave = i;
			var step = new StratStep($"Wave {wave + 1} of 4", _ => Spot(wave)).Guide("Waves", Words(wave));
			if (wave is 1 or 2)
				step.Aside(Guide);

			step.Layout("Dmad P5 - Exalines 1", (_, m) => m.AddRange(Wave(wave).LaneMarks(0xFF0000)));
			if (wave < 3)
			{
				Wave(wave + 1).Draw(step, shown: true);
				step.Layout("Dmad P5 - Exalines Preview next", (_, m) => m.AddRange(Wave(wave + 1).LaneMarks(0xFFFD00, 0.34f)));
			}

			Wave(wave).Draw(step);
			Guided(step, wave);
			steps.Add(step.Draw(Circle(StratTone.Stack, Spot(wave), 6f), Kefka()));
		}

		steps.Add(new StratStep("After the last wave", p => OrchestraSpot(na, p)).Draw(Kefka()).Guide("Spread", "Spread")
			.Aside(Guide).Script(Guide, static (_, m) => m.Add(Goal(new(110f, 106f), "Spread"))));
		return new StratScene("P5 Chaotic Flood", steps)
			.Case("First safe spot", Compass4[start])
			.Case("Then", turn > 0 ? "Clockwise" : "Counterclockwise");
	}

	// How far from the middle the flood's safe spots are, and what the mark says. Ways: where to go, from now on.
	private const float FloodDistance = 2.5f;

	private static string FloodWords(ReadOnlySpan<int> ways)
	{
		string[] letters = ["N", "E", "S", "W"];
		var words = "Safe spot";
		foreach (var way in ways[1..])
			words += $", then {letters[way]}";

		return words;
	}

	private static Vector2 OrchestraSpot(bool na, PartyPosition p) => na
		? Of(p, 96, 91, 103, 91, 97, 109, 102, 108, 90, 96, 110, 96, 91, 104, 109, 103)
		: Of(p, 96, 92, 104, 91, 91, 103, 109, 103, 96, 108, 104, 109, 91, 96, 110, 95);

	private static readonly Vector2 TankShare = new(100f, 91f);

	// For the three who weren't hit yet, from west to east: they have to be the closest to Kefka.
	private static readonly Vector2[] CloseSpots = [new(94.5f, 99.5f), new(100f, 105.5f), new(105.5f, 99.5f)];

	private static Vector2 FarSpot(bool na, PartyPosition p) => At(Bearing(Center, OrchestraSpot(na, p)), 14f);

	private static string SecondWords(PartyPosition p, bool close) => IsTank(p) ? "Share the Flares" : close ? "Go in: Holy on you" : "Stay out";

	private static Vector2 SurpriseSpot(PartyPosition p, bool flare) => !IsTank(p) ? new(100f, IsMelee(p) ? 110.5f : 113f) : flare ? new(100f, 83f) : new(100f, 92f);

	private static string SurpriseWords(PartyPosition p, bool flare) => !IsTank(p) ? "Away from the Flare" : flare ? "Flare: far north" : "Holy: stay here";

	private static StratScene OrchestraScene(bool na, Random random)
	{
		var picks = random.Shuffled(H1, H2, M1, M2, R1, R2)[..3];
		var flareOnMT = random.Flip();
		bool HasFlare(PartyPosition p) => p == (flareOnMT ? MT : OT);
		void Surprise(StratStep step, int left)
		{
			step.Give(MT, flareOnMT ? 5350u : 5351u, left);
			step.Give(OT, flareOnMT ? 5351u : 5350u, left);
		}

		const string Maddening = "Dmad P5 - Maddening";
		var first = new StratStep("Holy on three, Flare on the tanks", p => OrchestraSpot(na, p)).Guide("First", "Spread");
		first.Hold(p => IsTank(p) ? HasFlare(p) ? "Surprise Flare" : "Surprise Holy" : picks.Contains(p) ? "Hit now" : "Not hit").Draw(Kefka());
		first.Layout(Maddening, static (_, m) =>
		{
			foreach (var p in Everyone)
				m.Add(IsTank(p) ? Ring(0xFF2929, p, 5f) with { Fill = 0.5f } : Band(0x98ADFF, p, 5f, 5.1f) with { Fill = 0.5f });
		});
		Surprise(first, 7);
		foreach (var p in Everyone)
		{
			if (IsTank(p) || picks.Contains(p))
				first.AddOn(StratTone.Spread, p, 5f);
		}

		// The three who weren't hit have to be the closest for the second ones.
		var rest = Array.FindAll(Everyone, p => !IsTank(p) && !picks.Contains(p));
		Array.Sort(rest, (a, b) => OrchestraSpot(na, a).X.CompareTo(OrchestraSpot(na, b).X));
		var second = new StratStep("Holy on the closest three",
			p => IsTank(p) ? TankShare : rest.Contains(p) ? CloseSpots[Array.IndexOf(rest, p)] : FarSpot(na, p))
			.Guide("Second", p => SecondWords(p, rest.Contains(p)));
		second.Hold(p => IsTank(p) ? HasFlare(p) ? "Surprise Flare" : "Surprise Holy" : rest.Contains(p) ? "Not hit yet" : "Already hit").Draw(Kefka());
		second.Layout(Maddening, (me, m) =>
		{
			static StratMark Big(StratMark mark) => mark with { Size = 2f, Dim = 1f };
			foreach (var p in rest)
				m.Add(Ring(0x98ADFF, p, 5f) with { Fill = 0.5f });

			m.Add(Big(!IsTank(me) ? Words(me, picks.Contains(me) ? "Go Out" : "Go In")
				: Ring(0xFF2929, me, 5f, HasFlare(me) ? "Stack - Shirk" : "Stack - Provoke") with { Fill = 0.5f }));
		});
		Surprise(second, 4);
		foreach (var p in Everyone)
		{
			if (picks.Contains(p))
				second.Give(p, 2941);
			else if (!IsTank(p))
				second.AddOn(StratTone.Spread, p, 5f);
		}

		second.Draw(Circle(StratTone.Stack, TankShare, 5f));
		var last = new StratStep("Surprise", p => SurpriseSpot(p, HasFlare(p)))
			.Guide("Surprise", p => SurpriseWords(p, HasFlare(p)));
		last.Hold(p => IsTank(p) ? HasFlare(p) ? "Surprise Flare" : "Surprise Holy" : null).Draw(Kefka());
		Surprise(last, 1);
		var (flare, holy) = flareOnMT ? (MT, OT) : (OT, MT);
		last.AddOn(StratTone.Danger, flare, 25f);
		last.AddOn(StratTone.Lightning, holy, 6f);
		last.Layout(Maddening, (_, m) =>
		{
			m.Add(Ring(0xFFFFFF, holy, 6f) with { Fill = 0.5f });
			m.Add(Ring(0xFF0000, flare, 25f) with { Fill = Filled });
		});
		return new StratScene("P5 Maddening Orchestra", [first, second, last])
			.Case("First Holy", p => IsTank(p) ? "Tank" : picks.Contains(p) ? "On you" : "Not on you")
			.Case("Your surprise", p => !IsTank(p) ? "None" : HasFlare(p) ? "Flare" : "Holy");
	}

	// How far from the middle to stand in a tower, which is 10 yalms out itself: clear of the circle or the ring that comes right after it, as in all kills. Null: neither comes, or it isn't known
	// yet.
	private static float SoakDistance(bool? outside) => outside switch { true => 11.5f, false => 8.2f, _ => 9f };

	private static string SoakWords(bool? outside) => outside switch { true => "Your tower, outer side", false => "Your tower, inner side", _ => "Your tower" };

	private static StratScene CelestriadScene(Random random)
	{
		// Groups northwest, northeast and south, with three places each; the elements keep their order and turn between sets.
		uint[] down = [2902, 2903, 2998];
		string[] names = ["Fire", "Ice", "Lightning"];
		StratTone[] tones = [StratTone.Fire, StratTone.Ice, StratTone.Lightning];
		float[] firstPlace = [260f, 20f, 140f];
		var order = random.Flip() ? 1 : 2;
		var doubled = random.Shuffled(0, 1, 2);
		var outs = new bool[] { random.Flip(), false, random.Flip() };

		// Two players start with each element's debuff and two with none (3).
		var players = random.Shuffled(Everyone);
		var starts = new Dictionary<PartyPosition, int>();
		var newest = new Dictionary<PartyPosition, int>();
		var all = new Dictionary<PartyPosition, List<int>>();
		for (var i = 0; i < 8; i++)
		{
			starts[players[i]] = newest[players[i]] = i / 2;
			all[players[i]] = i / 2 < 3 ? [i / 2] : [];
		}

		var steps = new List<StratStep>();
		var offset = random.Next(3);
		for (var set = 0; set < 3; set++)
		{
			offset += random.Next(3);
			var shift = offset;
			int ElementOf(int group) => (((group * order) + shift) % 3 + 3) % 3;
			var inOut = set != 1;
			bool? outside = inOut ? outs[set] : null;
			var distance = SoakDistance(outside);
			var towers = new Dictionary<PartyPosition, (Vector2 At, int Element, Vector2 Middle)>();
			var step = new StratStep($"Towers {set + 1} of 3{(inOut ? outs[set] ? ", then a circle" : ", then a ring" : "")}");
			for (var group = 0; group < 3; group++)
			{
				var element = ElementOf(group);
				var two = doubled[set] == element;
				var places = random.Shuffled(0, 1, 2)[..(two ? 2 : 1)];
				Array.Sort(places);
				for (var i = 0; i < places.Length; i++)
				{
					var bearing = firstPlace[group] + (places[i] * 40f);
					step.Draw(Circle(tones[element], At(bearing, 10f), 3f, places.Length > 1 ? $"{i + 1}" : names[element]));
					foreach (var p in Everyone)
					{
						var mine = starts[p] == 3 ? two && i == 1 : i == 0 && ElementOf((group + 2) % 3) == newest[p];
						if (mine)
							towers[p] = (At(bearing, distance), element, At(bearing, 10f));
					}
				}
			}

			foreach (var p in Everyone)
			{
				var (at, _, _) = towers[p];
				step.Spots[p] = at;
				step.Has[p] = starts[p] == 3 ? "No debuff at the start" : $"Newest debuff: {names[newest[p]].ToLowerInvariant()}";
				foreach (var e in all[p])
					step.Give(p, down[e]);
			}

			foreach (var p in Everyone)
			{
				newest[p] = towers[p].Element;
				if (!all[p].Contains(newest[p]))
					all[p].Add(newest[p]);
			}

			step.Script(Scripts + "P5_Celestriad", (me, m) => m.Add(Band(Attention, towers[me].Middle, 2.5f, 3f).Led() with { Fill = 0.5f, Thick = 8f }));
			if (inOut)
			{
				var circle = outs[set];
				step.Draw(circle ? Circle(StratTone.Danger, Center, 10f) : Donut(StratTone.Danger, Center, 10f, 30f));
				step.Layout("Dmad P5 - Celestriad Towers in/out", (_, m) =>
					m.Add((circle ? Ring(0xFF0000, Center, 10f) : Band(0xFF0000, Center, 10f, 20f)) with { Fill = 0.5f }));
			}

			steps.Add(step.Draw(Kefka()).Guide("Towers", SoakWords(outside)));
		}

		return new StratScene("P5 Celestriad", steps)
			.Case("Your debuff", p => starts[p] == 3 ? "None" : names[starts[p]])
			.Case("After the first towers", outs[0] ? "Out" : "In")
			.Case("After the last towers", outs[2] ? "Out" : "In");
	}

	// Exaflares come in six sets, by turns from the northwest and the northeast, and each side sends its three kinds in any order. A set is two lanes; the first is the one Splatoon's
	// P5_Stray_Apocalypse_Melee goes by, and so is the spot for each pair of sets (northwest first), clear of all four lanes.
	private static readonly Vector2[] NorthWestLanes = [new(85f, 80f), new(75f, 90f), new(95f, 70f)];
	private static readonly Vector2[] NorthEastLanes = [new(120f, 85f), new(110f, 75f), new(115f, 80f)];
	private static readonly Vector2[] NorthWestTwins = [new(70f, 95f), new(90f, 75f), new(80f, 85f)];
	private static readonly Vector2[] NorthEastTwins = [new(105f, 70f), new(125f, 90f), new(130f, 95f)];

	private static readonly Vector2[][] LaneSpots =
	[
		[new(95f, 100f), new(95f, 100f), new(100f, 105f)],
		[new(100f, 95f), new(105f, 100f), new(105f, 100f)],
		[new(100f, 95f), new(105f, 100f), new(105f, 100f)],
	];

	// How long a pair's spot counts from its first cast. Whatever the order, it's safe to walk to the next one from 8.4 to 9 seconds, and it takes 0.7 seconds to a second to see the mark and go. That
	// script's own 7 seconds are too short.
	private const float PairLasts = 7.8f;

	private static StratScene StrayScene(bool na, Random random)
	{
		string[] names = ["left", "middle", "right"];
		var west = random.Shuffled(0, 1, 2);
		var east = random.Shuffled(0, 1, 2);

		static void Lane(StratStep step, Vector2 from, float way, StratTone tone)
		{
			var move = new Vector2(way, 1f) * 5f;
			var inside = new List<Vector2>();
			for (var i = 0; i < 7; i++)
			{
				var at = from + (move * i);
				if (Vector2.Distance(at, Center) < 25f)
				{
					step.Draw(Circle(tone, at, 6f));
					inside.Add(at);
				}
			}

			if (tone != StratTone.Shown && inside.Count > 1)
				step.Draw(Arrow(StratTone.Danger, inside[0], inside[^1]));
		}

		// Seven circles along a lane: yellow while it's cast, red once it runs, and gone one by one.
		static void Flares(List<StratMark> m, (Vector2 From, float Way)[] lanes, uint color, float fill, StratWhen when)
		{
			foreach (var (from, way) in lanes)
			{
				for (var i = 1; i <= 7; i++)
				{
					var at = from + (new Vector2(way, 1f) * 5f * i);
					if (Vector2.Distance(at, Center) < 25f)
						m.Add(Ring(color, at, 6f) with { Fill = fill, When = when });
				}
			}
		}

		(Vector2 From, float Way)[] Pair(int i) => i >= 3 ? [] :
		[
			(NorthWestLanes[west[i]], 1f), (NorthWestTwins[west[i]], 1f), (NorthEastLanes[east[i]], -1f), (NorthEastTwins[east[i]], -1f),
		];

		var steps = new List<StratStep>();
		for (var i = 0; i < 3; i++)
		{
			var at = LaneSpots[west[i]][east[i]];
			var step = new StratStep($"Exaflares {(i * 2) + 1} and {(i * 2) + 2} of 6", _ => at).Guide("Exaflares", "Safe spot");
			var (now, next) = (Pair(i), Pair(i + 1));
			step.Layout("Dmad P5 - Exaflares v2", (_, m) =>
			{
				Flares(m, now, 0xFFF700, 0.3f, StratWhen.Before);
				Flares(m, next, 0xFFF700, 0.3f, StratWhen.After);
			});
			step.Layout("Dmad P5 - Exaflares 1 v2", (_, m) => Flares(m, now, 0xFF0000, 0.5f, StratWhen.After));
			step.Aside(Scripts + "P5_Stray_Apocalypse_Melee").Script(Scripts + "P5_Stray_Apocalypse_Melee", (_, m) => m.Add(Ring(Attention, at, 0.5f).Led() with { Fill = 0.5f, Thick = 4f }));
			foreach (var (from, way) in next)
				Lane(step, from, way, StratTone.Shown);

			foreach (var (from, way) in now)
				Lane(step, from, way, StratTone.Danger);

			steps.Add(step.Draw(Kefka()));
		}

		var spread = new StratStep("Stray Entropy", p => OrchestraSpot(na, p)).Guide("Entropy", "Spread");
		spread.Draw(Kefka()).Layout("Dmad P5 - Stray entropy", static (_, m) =>
		{
			foreach (var p in Everyone)
				m.Add(Band(0x98ADFF, p, 5f, 5.1f) with { Fill = 0.5f });
		});
		foreach (var p in Everyone)
			spread.AddOn(StratTone.Fire, p, 5f);

		steps.Add(spread);
		return new StratScene("P5 Stray Apocalypse", steps)
			.Case("First lanes", $"Northwest {names[west[0]]}, northeast {names[east[0]]}");
	}

	// Clockwise from the south, a waymark for each stack: C, 4, 1, 2, 3. All recorded pulls went this way. The holes are 8 yalms wide around a grid of 13.5: the corners are right between the four
	// around them, 1.5 yalms from each, and at C the parties stand 1.8 from the one in the middle.
	private static readonly (string Name, Vector2 At)[] ForsakenStacks =
		[("C", new(100f, 109.8f)), ("4", new(93.25f, 106.75f)), ("1", new(93.25f, 93.25f)), ("2", new(106.75f, 93.25f)), ("3", new(106.75f, 106.75f))];

	// The hole in the middle is 8 yalms wide to each side. The way around it (StratWalk.Way: 1.5 further out) is then in the middle of the lane, as the holes in the corners begin at 11.1.
	private const float HoleEdge = 8f;

	// The mark, in yalms: with the points of its reticle it still stays off the holes.
	private const float HoleMark = 0.7f;

	private static string ForsakenWords(int stack) => stack == ForsakenStacks.Length - 1
		? $"Stack at {ForsakenStacks[stack].Name}, the last"
		: $"Stack at {ForsakenStacks[stack].Name}, then {ForsakenStacks[stack + 1].Name}";

	private static StratScene HoleyScene(Random random)
	{
		var stacks = ForsakenStacks;
		var south = new Vector2(100f, 113.5f);
		var next = new List<Vector2>(random.Shuffled<Vector2>(new(113.5f, 100f), new(100f, 86.5f), new(86.5f, 100f), new(113.5f, 113.5f), new(113.5f, 86.5f), new(86.5f, 86.5f), new(86.5f, 113.5f)));
		next.Insert(1, south);
		var steps = new List<StratStep>();
		for (var i = 0; i < stacks.Length; i++)
		{
			var (name, at) = stacks[i];
			var step = new StratStep($"Stack {i + 1} of 5: waymark {name}", _ => at).Guide("Forsaken", ForsakenWords(i), HoleEdge);
			step.Draw(Circle(StratTone.Danger, Center, 8f, "Hole"));
			if (i > 0)
			{
				// The puddle under the last stack: the words stay until you're out of it.
				step.Draw(Circle(StratTone.Danger, stacks[i - 1].At, 8f) with { When = StratWhen.Before });
				step.Layout("Dmad P5 - Forsaken enrage move", static (me, m) =>
					m.Add(Words(me, "Move to the next spot", size: 2f) with { Dim = 1f, When = StratWhen.Before }));
			}

			for (var hole = 0; hole < i * 2; hole++)
				step.Draw(Circle(StratTone.Danger, next[hole], 8f, "Hole"));

			steps.Add(step.Draw(Circle(StratTone.Stack, at, 6f)));
		}

		return new StratScene("P5 Forsaken", steps);
	}
}
