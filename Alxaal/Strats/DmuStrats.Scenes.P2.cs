// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

internal static partial class DmuStrats
{
	private const string Stack = "Stack";
	private const string Spread = "Spread";
	private const string Cone = "Cone";

	private const string FixedPartner = Scripts + "P2_Forsaken_Fixed_Partner";
	private const string AllThingsEnding = "Dmad P2 - All Things Ending";

	#region P2 towers

	// The spots for a tower in the south.
	private sealed record TowerSpots(Vector2 Stack, Vector2 Cone, Vector2 Spread, Vector2 Bait, Vector2 Helper);

	private static readonly TowerSpots OddLeftNA = new(new(99.5f, 107f), new(100f, 111f), default, new(100f, 112.5f), new(99.5f, 103.5f));
	private static readonly TowerSpots OddRightNA = new(new(102f, 105f), default, new(97.5f, 110.5f), default, new(101f, 103.5f));
	private static readonly TowerSpots EvenLeftNA = new(default, new(98f, 105f), new(102f, 111f), new(93f, 107f), new(94f, 99f));
	private static readonly TowerSpots EvenRightNA = new(default, new(102f, 105f), new(98f, 111f), new(107f, 107f), new(106f, 99f));
	private static readonly TowerSpots OddLeftEU = new(new(99.9f, 105.9f), new(103.3f, 108.4f), default, new(103.8f, 110.7f), new(99.4f, 103.2f));
	private static readonly TowerSpots OddRightEU = new(new(96.6f, 107f), default, new(103.5f, 108.8f), default, new(95.3f, 107f));
	private static readonly TowerSpots EvenLeftEU = new(default, new(97.9f, 104.9f), new(101.8f, 111f), new(92.3f, 107.5f), new(93.2f, 98.2f));
	private static readonly TowerSpots EvenRightEU = new(default, new(102f, 104.9f), new(98.2f, 111f), new(107.6f, 107.4f), new(106.7f, 98.7f));

	private static PartyPosition Partner(PartyPosition p) => p switch
	{
		MT => H1,
		H1 => MT,
		OT => H2,
		H2 => OT,
		M1 => R1,
		R1 => M1,
		M2 => R2,
		_ => M2,
	};

	/// <summary>Where the last bait of the towers goes in every recorded pull.</summary>
	private static readonly Vector2 LastBait = new(100f, 90f);

	/// <summary>NA's last bait: in between the last two towers.</summary>
	private static Vector2 LastBaitBetween(Vector2 one, Vector2 other) => At(Bearing(Center, (one + other) / 2f), 8f);

	/// <summary>Past's End then hits the other half, Future's End the one you stand in.</summary>
	private static Vector2 LastDodge(Vector2 bait, bool past) => past ? bait : At(Bearing(Center, bait) + 180f, 6f);

	private static StratScene TowerScene(DmuStratPicks picks, Random random)
	{
		var na = picks.Region == StratRegion.NA;
		var firstTank = random.Next(2) == 0;
		var firstMelee = random.Next(2) == 0;
		PartyPosition[] first = [firstTank ? MT : OT, firstTank ? H1 : H2, firstMelee ? M1 : M2, firstMelee ? R1 : R2];
		var second = Array.FindAll(Everyone, p => !first.Contains(p));

		// Two towers 90 degrees apart that turn by one spot each time.
		var start = random.Next(8);
		var turn = random.Next(2) == 0 ? 1 : 7;
		var steps = new List<StratStep>();

		// Who stood where the last time they took towers, for south adjust.
		var lastLeft = new Dictionary<PartyPosition, bool>();
		var lastSpot = new Dictionary<PartyPosition, Vector2>();

		// The first debuff of each player, and whether the baits are Past's End.
		var starts = new Dictionary<PartyPosition, string>();
		var pasts = new bool[] { random.Flip(), random.Flip(), random.Flip(), random.Flip() };
		for (var set = 1; set <= 8; set++)
		{
			var odd = set % 2 == 1;
			var active = set is >= 4 and <= 7 ? second : first;
			var debuffs = Debuffs(active, odd, random);
			foreach (var (p, debuff) in debuffs)
			{
				_ = starts.TryAdd(p, $"{debuff}, {(set == 1 ? "first towers" : "from tower 4")}");
			}

			var right = (start + (turn * set)) % 8;
			var left = (right + 2) % 8;

			if (set is 3 or 5 or 7)
			{
				steps.Add(BaitStep(left, right, set, pasts[(set - 3) / 2], debuffs));
			}

			var step = new StratStep($"Tower {set} of 8");
			var names = new Dictionary<PartyPosition, string>();
			var partners = new Dictionary<PartyPosition, PartyPosition>();
			var sides = new Dictionary<PartyPosition, bool>();
			foreach (var p in Everyone)
			{
				var isActive = debuffs.TryGetValue(p, out var mine);
				var side = isActive ? TowerLeft(picks, p, mine!, set, debuffs, lastLeft, lastSpot) : IsSupport(p);
				step.Spots[p] = TowerSpot(na, odd, p, mine, side, side ? left : right);
				step.Has[p] = isActive ? mine! : "No debuff";
				names[p] = isActive ? mine == Cone ? "Fan" : mine! : BaitsCone(odd, p, side) ? "FanTaker" : odd ? "StackTaker" : "CloneBaiter";
				partners[p] = isActive ? Mate(picks, p, debuffs, lastLeft) : Partner(p);
				sides[p] = side;
			}

			step.Shapes.Add(Circle(StratTone.Tower, At(left * 45f, 8f), 4f, "Left"));
			step.Shapes.Add(Circle(StratTone.Tower, At(right * 45f, 8f), 4f, "Right"));
			step.Shapes.Add(Marker(StratTone.Boss, Center, "Kefka"));
			if (set is 3 or 5 or 7)
			{
				// Both baits send the clones' half-room cleave away from these towers.
				var behind = Bearing(Center, (At(left * 45f, 8f) + At(right * 45f, 8f)) / 2f) + 180f;
				step.Draw(Half(StratTone.Danger, Center, behind));
				step.Layout(AllThingsEnding, (_, m) => m.Add(Wedge(0xE2FF00, Center, behind, 180f, 40f, 0.1f)));
			}

			var number = set;
			Visualize(step, debuffs, left, right);
			step.Script(FixedPartner, (me, m) =>
			{
				Heads(m, me, partners[me], debuffs);
				m.Add(Goal(step.Spots[me], names[me]));
				Banners(m, number, me, partners[me], debuffs);
			});

			foreach (var (p, debuff) in debuffs)
			{
				if (debuff == Cone)
				{
					var near = Nearest(step, p);
					step.Shapes.Add(StratMap.Cone(StratTone.Cone, step.Spots[p], step.Spots[near], 90f));
				}
				else
				{
					step.AddOn(debuff == Stack ? StratTone.Stack : StratTone.Spread, p, 5f);
				}

				lastLeft[p] = sides[p];
				lastSpot[p] = step.Spots[p];
			}

			steps.Add(step.Guide($"Tower {set}", p => TowerWords(odd, p, debuffs.GetValueOrDefault(p), sides[p])));
		}

		// After the eighth everyone baits in the north, in NA in between its towers.
		var last = pasts[3];
		var lastRight = start * 45f;
		var spot8 = na ? LastBaitBetween(At(lastRight, 8f), At(lastRight + 90f, 8f)) : LastBait;
		var way = Bearing(Center, spot8);
		var bait = new StratStep($"{Bait(last)}: the last one", _ => spot8).Guide("Last bait", na ? "Bait between the towers" : "Bait north");
		bait.Draw(Marker(StratTone.Boss, Center, "Kefka")).Layout("Dmad P2 Clones bait", static (_, m) => m.Add(Band(0xFF00E4, Center, 5f, 5.1f) with { Fill = 0.4f }));
		bait.Script(FixedPartner, (me, m) =>
		{
			m.Add(Goal(na ? spot8 : new(100f, 88f), "Bait"));
			Banners(m, 8, me, Partner(me), []);
		});
		var dodge = new StratStep("All Things Ending", _ => LastDodge(spot8, last)).Guide("Last dodge", LastDodgeWords(last));
		dodge.Draw(Marker(StratTone.Boss, Center, "Kefka"), Half(StratTone.Danger, Center, last ? way + 180f : way));
		dodge.Layout(AllThingsEnding, (_, m) => m.Add(Wedge(0xE2FF00, Center, last ? way + 180f : way, 180f, 40f, 0.1f)));
		steps.Add(bait);
		steps.Add(dodge);
		return new StratScene("P2 towers", steps)
			.Case("You start with", p => starts[p])
			.Case("Towers turn", turn == 1 ? "Clockwise" : "Counterclockwise")
			.Case("First bait", Bait(pasts[0]));
	}

	// The healers and ranged take a cone where there is one, the tanks and melee help with a stack or bait the clones.
	private static bool BaitsCone(bool odd, PartyPosition p, bool left) => (IsHealer(p) || IsRanged(p)) && (left || !odd);

	/// <summary>Where a player stands for a tower. Mine: their debuff, null for those who don't take one. Tower: its way, in eighths from north.</summary>
	private static Vector2 TowerSpot(bool na, bool odd, PartyPosition p, string? mine, bool left, int tower)
	{
		var spots = (odd, left, na) switch
		{
			(true, true, true) => OddLeftNA,
			(true, true, false) => OddLeftEU,
			(true, false, true) => OddRightNA,
			(true, false, false) => OddRightEU,
			(false, true, true) => EvenLeftNA,
			(false, true, false) => EvenLeftEU,
			(false, false, true) => EvenRightNA,
			_ => EvenRightEU,
		};
		var spot = mine switch
		{
			Stack => spots.Stack,
			Cone => spots.Cone,
			Spread => spots.Spread,
			_ => BaitsCone(odd, p, left) ? spots.Bait : spots.Helper,
		};
		return Turn(spot, (tower * 45f) + 180f);
	}

	private static string TowerWords(bool odd, PartyPosition p, string? mine, bool left) => mine switch
	{
		Stack => "Tower: stack",
		Cone => "Tower: cone",
		Spread => "Tower: spread",
		_ => BaitsCone(odd, p, left) ? "Bait the cone" : odd ? "Help with the stack" : "Bait the clones",
	};

	private static Vector2 EndBait(int left, int right, bool past)
	{
		var middle = (At(left * 45f, 8f) + At(right * 45f, 8f)) / 2f;
		return At(Bearing(Center, middle) + (past ? 0f : 180f), Vector2.Distance(Center, middle) + 2f);
	}

	private static string EndBaitWords(bool past) => past ? "Bait at the next towers" : "Bait across from the next towers";

	/// <summary>Where everyone waits for the first towers: supports west, DPS east.</summary>
	private static Vector2 ForsakenWait(PartyPosition p) => Of(p, 94, 98, 94.5f, 103.5f, 94.5f, 96.5f, 97, 105.5f, 106, 98, 105.5f, 103.5f, 105.5f, 96.5f, 103, 105.5f);

	private static string Bait(bool past) => past ? "Past's End" : "Future's End";

	private static string LastDodgeWords(bool past) => past ? "Stay" : "Run to the other side";

	private static PartyPosition Nearest(StratStep step, PartyPosition p)
	{
		var nearest = p;
		foreach (var o in Everyone)
		{
			if (o != p && (nearest == p || Vector2.Distance(step.Spots[o], step.Spots[p]) < Vector2.Distance(step.Spots[nearest], step.Spots[p])))
			{
				nearest = o;
			}
		}

		return nearest;
	}

	// Odd towers: a stack on one support and one DPS, a cone and a spread on the other two. Even ones: two cones, two spreads.
	private static Dictionary<PartyPosition, string> Debuffs(PartyPosition[] four, bool odd, Random random)
	{
		var result = new Dictionary<PartyPosition, string>();
		if (odd)
		{
			var supports = random.Shuffled(Array.FindAll(four, IsSupport));
			var dps = random.Shuffled(Array.FindAll(four, static p => !IsSupport(p)));
			var rest = random.Shuffled(Cone, Spread);
			result[supports[0]] = Stack;
			result[dps[0]] = Stack;
			result[supports[1]] = rest[0];
			result[dps[1]] = rest[1];
			return result;
		}

		var kinds = random.Shuffled(Cone, Cone, Spread, Spread);
		for (var i = 0; i < four.Length; i++)
		{
			result[four[i]] = kinds[i];
		}

		return result;
	}

	// Which tower the script sends a player with a debuff to: supports left, DPS right, and the tank or melee of a pair with
	// the same debuff swaps. South adjust: stay on the last side, and the outer of the two who shared it swaps.
	private static bool TowerLeft(DmuStratPicks picks, PartyPosition p, string mine, int set, Dictionary<PartyPosition, string> debuffs,
		Dictionary<PartyPosition, bool> lastLeft, Dictionary<PartyPosition, Vector2> lastSpot)
	{
		var odd = set % 2 == 1;
		if (picks.Towers == DmuTowers.SouthAdjust && lastLeft.TryGetValue(p, out var last) && (!odd || mine == Stack))
		{
			var mate = Array.Find(Everyone, o => o != p && debuffs.ContainsKey(o) && lastLeft[o] == last);
			var outer = Vector2.Distance(lastSpot[p], Center) > Vector2.Distance(lastSpot[mate], Center);
			return last ^ (outer && debuffs[mate] == mine);
		}

		if (set == 1 && mine == Stack && picks.Towers == DmuTowers.Buddy)
		{
			return debuffs[Partner(p)] == Cone;
		}

		var left = odd ? mine == Cone || (IsSupport(p) && mine != Spread) : IsSupport(p);
		var swaps = !IsHealer(p) && !IsRanged(p) && debuffs[Partner(p)] == mine;
		return left ^ swaps;
	}

	// Whose debuff decides who swaps: the partner, or with south adjust the one who shared the last tower.
	private static PartyPosition Mate(DmuStratPicks picks, PartyPosition p, Dictionary<PartyPosition, string> debuffs, Dictionary<PartyPosition, bool> lastLeft) =>
		picks.Towers == DmuTowers.SouthAdjust && lastLeft.TryGetValue(p, out var last)
			? Array.Find(Everyone, o => o != p && debuffs.ContainsKey(o) && lastLeft.TryGetValue(o, out var other) && other == last)
			: Partner(p);

	#region Splatoon's P2 Forsaken scripts

	private static StratMark Goal(Vector2 at, string name) => Ring(Attention, at, 0.5f, name).Led() with { Thick = 5f };

	private static StratMark Head(PartyPosition p, string debuff) => debuff switch
	{
		Stack => Words(p, ">>> Stack <<<", 0x00FF08),
		Spread => Words(p, "<<< Spread >>>", 0xFF0000),
		_ => Words(p, "^^^ Cone ^^^", 0x00FFF3),
	};

	private static void Heads(List<StratMark> m, PartyPosition me, PartyPosition partner, Dictionary<PartyPosition, string> debuffs)
	{
		foreach (var p in (ReadOnlySpan<PartyPosition>)[me, partner])
		{
			if (debuffs.TryGetValue(p, out var debuff))
			{
				m.Add(Head(p, debuff));
			}
		}
	}

	// The attention window: which towers it is, then your debuff and your partner's.
	private static void Banners(List<StratMark> m, int set, PartyPosition me, PartyPosition partner, Dictionary<PartyPosition, string> debuffs)
	{
		var sets = new (string, uint)[8];
		for (var i = 0; i < 8; i++)
		{
			sets[i] = ($" [{i + 1}] ", i + 1 == set ? Blink : i + 1 < set ? 0xFFFFFFu : 0x4D4D4Du);
		}

		(string, uint) Of(PartyPosition p) => debuffs.TryGetValue(p, out var debuff)
			? (debuff, debuff switch { Stack => 0x1EFF00u, Spread => 0xFF0000u, _ => 0x00FFFFu })
			: ("No debuff", 0xFFFFFFu);

		m.Add(Banner(sets));
		m.Add(Banner(("You: ", 0xFFFFFF), Of(me), ($" | {partner}: ", 0xFFFFFF), Of(partner)));
	}

	// "P2 Forsaken": your debuff over your head, a cross through both towers, and the shapes of the debuffs in them.
	private static void Visualize(StratStep step, Dictionary<PartyPosition, string> debuffs, int left, int right) => step.Script(Scripts + "P2_Forsaken", (me, m) =>
	{
		if (debuffs.TryGetValue(me, out var mine))
		{
			m.Add(Head(me, mine));
		}

		foreach (var way in (ReadOnlySpan<int>)[left, right])
		{
			var tower = At(way * 45f, 8f);
			var (along, across) = (At(way * 45f, 4f) - Center, At((way * 45f) + 90f, 4f) - Center);
			m.Add(Strip(0xFF0000, tower - along, tower + along));
			m.Add(Strip(0xFF0000, tower - across, tower + across));
			foreach (var (p, debuff) in debuffs)
			{
				if (Vector2.Distance(step.Spots[p], tower) <= 4f)
				{
					m.Add(debuff switch
					{
						Stack => Band(0x00FF1B, p, 4.5f, 5f) with { Fill = 0.5f },
						Spread => Ring(0xFF0000, p, 5f) with { Fill = 0.21f },
						_ => Wedge(0x00FFDA, p, Bearing(step.Spots[p], step.Spots[Nearest(step, p)]), 90f, 40f, 0.2f),
					});
				}
			}
		}
	});

	#endregion

	// Between an even and an odd tower everyone baits together: 2 yalms outside the middle of the next two towers, or across.
	private static StratStep BaitStep(int left, int right, int set, bool past, Dictionary<PartyPosition, string> debuffs)
	{
		var spot = EndBait(left, right, past);
		var step = new StratStep(Bait(past), _ => spot).Guide($"Bait {set}", EndBaitWords(past));
		if (set > 0)
		{
			step.Draw(Circle(StratTone.Tower, At(left * 45f, 8f), 4f, $"{set}"), Circle(StratTone.Tower, At(right * 45f, 8f), 4f, $"{set}"));
			step.Hold(p => debuffs.TryGetValue(p, out var debuff) ? debuff : "No debuff");
			Visualize(step, debuffs, left, right);
		}

		step.Draw(Marker(StratTone.Boss, Center, "Kefka"));
		step.Script(FixedPartner, (me, m) =>
		{
			Heads(m, me, Partner(me), debuffs);
			m.Add(Goal(spot, "Bait"));
			Banners(m, set > 0 ? set : 8, me, Partner(me), debuffs);
		});
		return step.Layout("Dmad P2 Clones bait", static (_, m) => m.Add(Band(0xFF00E4, Center, 5f, 5.1f) with { Fill = 0.4f }));
	}

	#endregion

	#region P2 Ultimate Embrace and trines

	/// <summary>The tanks north and the others south; after the trines the tanks west and the others east.</summary>
	private static Vector2 EmbraceSpot(PartyPosition p, bool second) => Turn(IsTank(p)
		? new(100f, 94f)
		: Of(p, 0, 0, 0, 0, 98, 105, 98, 106, 102, 104, 103, 105, 105, 105, 103, 106), second ? 270f : 0f);

	private static string? EmbraceWords(PartyPosition p) => IsTank(p) ? "Share the tankbuster" : null;

	private static StratScene EmbraceScene(Random _)
	{
		static StratStep Embrace(bool second)
		{
			var step = new StratStep(second ? "After the trines" : "Before the towers", p => EmbraceSpot(p, second)).Guide(second ? "Embrace again" : "Embrace", static p => EmbraceWords(p)).Rest(static p => !IsTank(p));
			return step.Hold(static p => IsTank(p) ? "Shared tankbuster" : null)
				.Draw(Marker(StratTone.Boss, Center, "Kefka"), Circle(StratTone.Stack, step.Spots[MT], 5f));
		}

		return new StratScene("P2 Ultimate Embrace", [Embrace(false), Embrace(true)]);
	}

	private static bool IsTank(PartyPosition p) => p is MT or OT;

	/// <summary>Three circles of 6 yalms around a middle. East: the lone one points east, the pair west, or the other way round.</summary>
	private readonly record struct Trine(Vector2 At, bool East)
	{
		public Vector2[] Circles()
		{
			var side = East ? 1f : -1f;
			return [At + new Vector2(side * 5.77f, 0f), At + new Vector2(side * -2.89f, 5f), At + new Vector2(side * -2.89f, -5f)];
		}
	}

	// They're always at these places: three of them go off first, then one, then the last two with the one in the middle.
	private static readonly Trine[] OuterTrines =
	[
		new(new(102.89f, 85f), true), new(new(111.55f, 110f), true), new(new(85.57f, 105f), true),
		new(new(114.43f, 95f), false), new(new(88.45f, 90f), false), new(new(97.11f, 115f), false),
	];

	/// <summary>
	/// Where to go once the first three went off: the party in the first of them clockwise from north, one tank close to Kefka and one
	/// far away, both clear of the party and of the circles that still come.
	/// </summary>
	private static Vector2 TrineSpot(PartyPosition p, IReadOnlyList<Trine> trines)
	{
		var party = trines[0].At;
		for (var i = 1; i < 3; i++)
		{
			if (Bearing(Center, trines[i].At) < Bearing(Center, party))
			{
				party = trines[i].At;
			}
		}

		if (!IsTank(p))
		{
			return party;
		}

		var far = Search(18f, 19.3f, 9f, true, party);
		return p == OT ? far : Search(4f, 13.5f, 8f, false, party, far);

		Vector2 Search(float from, float to, float apart, bool outer, params ReadOnlySpan<Vector2> others)
		{
			const float Clear = 6.8f;
			var (best, bestOut) = (At(Bearing(Center, party) + 180f, from), outer ? 0f : float.MaxValue);
			for (var x = 80f; x <= 120f; x += 0.5f)
			{
				for (var z = 80f; z <= 120f; z += 0.5f)
				{
					var at = new Vector2(x, z);
					var off = Vector2.Distance(at, Center);
					if (off >= from && off <= to && (outer ? off > bestOut : off < bestOut) && Apart(at, others, apart) && Missed(at, Clear))
					{
						(best, bestOut) = (at, off);
					}
				}
			}

			return best;
		}

		static bool Apart(Vector2 at, ReadOnlySpan<Vector2> others, float apart)
		{
			foreach (var other in others)
			{
				if (Vector2.Distance(at, other) < apart)
				{
					return false;
				}
			}

			return true;
		}

		bool Missed(Vector2 at, float clear)
		{
			for (var i = 3; i < trines.Count; i++)
			{
				foreach (var circle in trines[i].Circles())
				{
					if (Vector2.Distance(at, circle) < clear)
					{
						return false;
					}
				}
			}

			return true;
		}
	}

	private static Vector2 WingsSpot(bool east) => new(east ? 97f : 103f, 100f);

	private static string TrineWords(PartyPosition p) => p switch
	{
		MT => "Tankbuster: close to Kefka",
		OT => "Tankbuster: far from Kefka",
		_ => "Run to the first triangle",
	};

	private static StratScene TrineScene(Random random)
	{
		const string Trine = SplaSim + "P2_Trine_Beta";
		static StratMark Go(PartyPosition me, Vector2 at) => Ring(Attention, at, me == MT ? 0.625f : 1.25f).Led();

		var east = random.Flip();
		var wings = new StratStep($"Wings of Destruction: {(east ? "east" : "west")} half", _ => WingsSpot(east)).Guide("Wings", "Safe half");
		wings.Layout("Dmad P2 Wings of Destruction", (_, m) => m.Add(Wedge(0xFF0000, Center, east ? 90f : 270f, 180f, 20f)));
		wings.Script(Trine, (me, m) => m.Add(Go(me, wings.Spots[me])));
		wings.Draw(Half(StratTone.Danger, Center, east ? 90f : 270f), Marker(StratTone.Boss, Center, "Kefka"));

		var outer = random.Shuffled(OuterTrines);
		Trine[] trines = [outer[0], outer[1], outer[2], outer[3], new(Center, random.Flip()), outer[4], outer[5]];
		StratStep Wave(int number, int from, int to, Func<PartyPosition, Vector2> spot)
		{
			var step = new StratStep($"Trines, wave {number} of 3", spot);
			step.Script(Trine, (me, m) => m.Add(Go(me, step.Spots[me])));
			for (var i = from; i < to; i++)
			{
				foreach (var circle in trines[i].Circles())
				{
					step.Draw(Circle(StratTone.Danger, circle, 6f));
				}
			}

			return step.Draw(Marker(StratTone.Boss, Center, "Kefka"));
		}

		// With the last wave Kefka hits the closest and the furthest player.
		var bust = Wave(3, 4, 7, p => TrineSpot(p, trines)).Hold(static p => p == MT ? "Tankbuster on the closest" : p == OT ? "Tankbuster on the furthest" : null);
		bust.AddOn(StratTone.Danger, MT, 7f);
		bust.AddOn(StratTone.Danger, OT, 7f);
		return new StratScene("P2 Trines and wings",
			[wings, Wave(1, 0, 3, static _ => Center).Guide("Middle", "Wait in the middle"), Wave(2, 3, 4, p => TrineSpot(p, trines)).Guide("Run", TrineWords), bust])
			.Case("Wings", east ? "East half hit" : "West half hit");
	}

	#endregion
}
