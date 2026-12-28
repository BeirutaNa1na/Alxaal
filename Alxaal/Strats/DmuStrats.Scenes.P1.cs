// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P1. The spots are where 153 recorded pulls stood; NA and EU play this phase alike but for Graven Image 2's puddles and trap.
internal static partial class DmuStrats
{
	// Kefka's statue behind the arena, where its tethers come from, and its two heads.
	private static readonly Vector2 Statue = new(100f, 65f);
	private static readonly Vector2 YellowHead = new(95f, 25f);
	private static readonly Vector2 PurpleHead = new(107f, 43f);

	private const uint TrapStatus = 5078;
	private const uint SleepStatus = 4894;
	private const uint ConfusedStatus = 1283;

	private const string GeneralCasts = "Dmad P1 - General Casts";

	#region Mystery Magic

	// Ice hits two opposite quarters. Lightning hits every other one of four 10 yalm lanes along a diagonal.
	private readonly record struct Magic(bool IceNorthEast, bool Ice, float Along, bool Near, bool Lightning)
	{
		public static Magic Pick(Random random, bool ice = true, bool lightning = true) =>
			new(random.Flip(), ice, random.Flip() ? 45f : 135f, random.Flip(), lightning);

		/// <summary>The same with what isn't true turned around.</summary>
		public Magic Lie(bool ice, bool lightning) => this with { IceNorthEast = IceNorthEast != ice, Near = Near != lightning };

		private float IceBearing => IceNorthEast ? 45f : 135f;

		private (Vector2 From, Vector2 To)[] Lanes()
		{
			var end = At(Along, 28f) - Center;
			var (one, other) = (At(Along + 90f, Near ? 5f : -5f), At(Along + 90f, Near ? -15f : 15f));
			return [(one - end, one + end), (other - end, other + end)];
		}

		public void Draw(StratStep step, bool shown = false)
		{
			if (Ice)
			{
				var tone = shown ? StratTone.Shown : StratTone.Ice;
				step.Draw(Fan(tone, Center, IceBearing, 90f, 28f), Fan(tone, Center, IceBearing + 180f, 90f, 28f));
			}

			if (Lightning)
			{
				foreach (var (from, to) in Lanes())
				{
					step.Draw(Line(shown ? StratTone.Shown : StratTone.Lightning, from, to, 5f));
				}
			}
		}

		/// <summary>Splatoon shows what really hits, a lie or not.</summary>
		public void Mark(StratStep step)
		{
			var magic = this;
			_ = step.Layout(GeneralCasts, (_, m) =>
			{
				if (magic.Ice)
				{
					m.Add(Wedge(0x02D2CD, Center, magic.IceBearing, 90f, 30f, 0.5f));
					m.Add(Wedge(0x02D2CD, Center, magic.IceBearing + 180f, 90f, 30f, 0.5f));
				}

				if (magic.Lightning)
				{
					m.AddRange(magic.LaneMarks(0x00FFF3));
				}
			});
		}

		/// <summary>The lightning's lanes in one of Splatoon's colors.</summary>
		public StratMark[] LaneMarks(uint color, float fill = Filled) =>
			Array.ConvertAll(Lanes(), lane => Strip(color, lane.From, lane.To, 5f, fill));

		public bool Safe(Vector2 at, float margin)
		{
			var d = at - Center;
			if (Ice && (MathF.Min(MathF.Abs(d.X), MathF.Abs(d.Y)) < margin || (d.X * d.Y < 0f) == IceNorthEast))
			{
				return false;
			}

			// The hit lanes are 20 apart: how far from the middle of the closest.
			var across = Vector2.Dot(d, At(Along + 90f, 1f) - Center) - (Near ? 5f : -5f);
			return !Lightning || MathF.Abs(across - (MathF.Round(across / 20f) * 20f)) > 5f + margin;
		}

		/// <summary>The safe spot closest to a point.</summary>
		/// <param name="also">What else the spot has to be safe from.</param>
		public Vector2 Dodge(Vector2 from, Predicate<Vector2>? also = null)
		{
			var magic = this;
			return StratMap.Nearest(from, at => magic.Safe(at, 1f) && also?.Invoke(at) != false);
		}
	}

	private static string Truth(bool lie) => lie ? "A lie" : "True";

	private static StratShape Kefka(bool? lie = null) =>
		Marker(StratTone.Boss, Center, lie is { } l ? l ? "Kefka: lie" : "Kefka: true" : "Kefka");

	// The fire: a circle on everyone, or both stacks. When Kefka lies about it Splatoon only knows that it's a stack, and marks you.
	private static void FireMarks(StratStep step, bool stack, bool lie)
	{
		if (!stack)
		{
			_ = step.Layout("Dmad P1 - Stack/Spread", static (me, m) =>
			{
				m.Others(me, static p => Ring(0xFF0000, p, 5f) with { Fill = 0.27f, Thick = 4f });
				m.Add(Ring(0xFFF700, me, 5f, "<<< SPREAD >>>") with { Ink = 0xFFD800, Thick = 4f });
			});
			return;
		}

		foreach (var supports in (ReadOnlySpan<bool>)[true, false])
		{
			_ = step.Layout($"Dmad P1 - False spread {(supports ? "TH" : "DPS")}", (me, m) =>
			{
				if (IsSupport(me) != supports)
				{
					return;
				}

				foreach (var on in lie ? (PartyPosition[])[me] : [H1, R1])
				{
					m.Add(Band(0x00FF1B, on, 5.5f, 6f, ">>> STACK <<<") with { Fill = 0.5f, Ink = 0x00FF15 });
				}

				foreach (var p in Everyone)
				{
					if (p != me && IsSupport(p) == supports)
					{
						m.Add(Ring(0x00FF3A, p, 0f).Led() with { Thick = 5f });
					}
				}
			});
		}
	}

	#endregion

	/// <summary>Whoever holds Kefka stands in front of him, the others behind.</summary>
	private static Vector2 BusterSpot(PartyPosition p, bool holds) => holds ? new(100f, 94f)
		: Of(p, 100, 103, 100, 103, 98, 106, 97, 105, 102, 104, 103, 104, 102, 107, 104, 106);

	/// <summary>Only for the tank who takes it: nobody else needs telling to stay behind.</summary>
	private static string? BusterWords(bool holds) => holds ? "Tankbuster on you" : null;

	private static StratScene BusterScene(Random _)
	{
		static StratStep Ruin(string title) => new StratStep(title, static p => BusterSpot(p, p == MT)).Hold(static p => p == MT ? "Tankbuster" : null)
			.Draw(Kefka(), Fan(StratTone.Danger, Center, 0f, 120f, 28f)).Guide("Ruin", static p => BusterWords(p == MT)).Rest(static p => p != MT);

		var hyper = new StratStep("Hyperdrive", static p => BusterSpot(p, p == OT)).Guide("Hyperdrive", static p => BusterWords(p == OT)).Rest(static p => p != OT);
		hyper.Hold(static p => p == OT ? "Tankbuster" : null).Draw(Kefka());
		hyper.AddOn(StratTone.Danger, OT, 5f);
		return new StratScene("P1 Tankbusters", [Ruin("Revolting Ruin III"), Ruin("Revolting Ruin III, second hit"), hyper]);
	}

	#region Graven Image 1

	/// <summary>Northeast and southwest are safe or the other two: the same spots, mirrored. Supports west, DPS east.</summary>
	private static Vector2 FireSpot(PartyPosition p, bool stack, bool iceNorthEast)
	{
		var at = stack
			? IsSupport(p) ? new Vector2(95f, 103f) : new Vector2(106f, 99f)
			: Of(p, 99, 106, 92, 101, 90, 108, 85, 102, 101, 92, 107, 98, 111, 86, 118, 99);
		return iceNorthEast ? at with { Y = 200f - at.Y } : at;
	}

	/// <summary>The statue pushes 13 yalms, so those it pushes start that much closer to it.</summary>
	private static Vector2 PushStart(Vector2 land)
	{
		var at = Statue + (Vector2.Normalize(land - Statue) * (Vector2.Distance(land, Statue) - 13f));
		return Vector2.Distance(at, Center) > 18f ? Center + (Vector2.Normalize(at - Center) * 18f) : at;
	}

	/// <summary>The lineup for Wave Cannon, west to east.</summary>
	private static readonly PartyPosition[] CannonOrder = [H2, H1, OT, MT, M1, M2, R1, R2];

	private static Vector2 CannonLane(PartyPosition p) => new(100f + ((Array.IndexOf(CannonOrder, p) - 3.5f) * 5f), 100f);

	private const float TowerRadius = 4f;

	/// <summary>
	/// Those Wave Cannon hit step out of the towers: a short way from where they stand, on the side of their trap spot. That spot itself
	/// was in a tower in 23 of 30 recorded pulls for the supports. The whole ring of the mark is clear of the towers.
	/// </summary>
	private static Vector2 CannonWait(PartyPosition p, Vector2 from, List<Vector2> towers)
	{
		var trap = FirstTrapSpot(p, false);
		var (best, least) = (trap, float.MaxValue);
		for (var x = -18f; x <= 18f; x += 0.5f)
		{
			for (var y = -18f; y <= 18f; y += 0.5f)
			{
				var at = Center + new Vector2(x, y);
				var cost = Vector2.Distance(at, from) + (0.35f * Vector2.Distance(at, trap));
				if (cost < least && Vector2.Distance(at, Center) < 18f && towers.TrueForAll(t => Vector2.Distance(t, at) > TowerRadius + 1.4f))
				{
					(best, least) = (at, cost);
				}
			}
		}

		return best;
	}

	/// <summary>Where to stand in your tower: its middle, or as close to it as is well out of the towers next to it.</summary>
	private static Vector2 TowerSpot(Vector2 own, List<Vector2> towers) =>
		StratMap.Nearest(own, at => Vector2.Distance(at, own) <= TowerRadius - 0.8f
			&& towers.TrueForAll(t => t == own || Vector2.Distance(t, at) >= TowerRadius + 0.6f), 19.5f);

	// The first trap: supports west and DPS east, with the trap outside of the group.
	private static Vector2 FirstTrapSpot(PartyPosition p, bool trap) => new(100f + ((IsSupport(p) ? -1f : 1f) * (trap ? 9f : 6f)), 100f);

	/// <summary>Where the trap throws those next to whoever has it.</summary>
	private static Vector2 TrapThrow(Vector2 holder, Vector2 group) => Push(holder, group, 14f);

	private static string TrapWords(bool trap) => trap ? "Trap on you: outside" : "Get knocked by the trap";

	private static StratScene GravenOneScene(Random random)
	{
		var supportsTethered = random.Flip();
		var ice = Magic.Pick(random, lightning: false);
		var iceLie = random.Flip();
		var stack = random.Flip();
		var fireLie = random.Flip();
		bool Tethered(PartyPosition p) => IsSupport(p) == supportsTethered;

		Vector2 Land(PartyPosition p) => FireSpot(p, stack, ice.IceNorthEast);
		Vector2 Start(PartyPosition p) => PushStart(Land(p));

		var fire = stack ? "Stacks" : "Spread";
		var push = new StratStep("Tethers from the statue", p => Tethered(p) ? Start(p) : Land(p));
		push.Hold(p => Tethered(p) ? "Knockback tether" : "No tether").Guide("Knockback", p => Tethered(p) ? "Knockback from here" : stack ? "Stack" : "Spread")
			.Throw(p => Tethered(p) ? Push(Statue, Start(p), 13f) : null);
		push.Draw(Marker(StratTone.Boss, Center, $"Ice {(iceLie ? "lie" : "true")}, fire {(fireLie ? "lie" : "true")}"));
		(iceLie ? ice.Lie(true, false) : ice).Draw(push, shown: true);
		foreach (var p in Everyone)
		{
			if (Tethered(p))
			{
				push.Tether(Statue, p);
				push.Draw(Arrow(StratTone.Tether, push.Spots[p], Push(Statue, push.Spots[p], 13f)));
			}
		}

		push.Layout("Dmad P1 - knockback tether", (me, m) =>
		{
			if (Tethered(me))
			{
				m.Add(Ring(0xE800FF, Statue, 0f).Led() with { HeadTo = true, Thick = 4f });
			}
		});
		ice.Mark(push);
		FireMarks(push, stack, fireLie);

		var hit = new StratStep($"Ice and fire: {fire.ToLowerInvariant()}", p => Tethered(p) ? Push(Statue, push.Spots[p], 13f) : Land(p));
		hit.Hold(_ => $"Shown as {(stack != fireLie ? "stacks" : "spread")}, {(fireLie ? "a lie" : "true")}");
		hit.Draw(Kefka()).Guide("Fire", stack ? "Stack" : "Spread");
		ice.Draw(hit);
		ice.Mark(hit);
		FireMarks(hit, stack, fireLie);
		if (stack)
		{
			hit.Draw(Circle(StratTone.Stack, Land(H1), 6f), Circle(StratTone.Stack, Land(R1), 6f));
		}
		else
		{
			foreach (var p in Everyone)
			{
				hit.AddOn(StratTone.Fire, p, 5f);
			}
		}

		// The script's line, west to east; two supports and two DPS are hit, the others take the towers that appear in those lanes.
		var order = CannonOrder;
		var s = random.Shuffled(MT, OT, H1, H2);
		var d = random.Shuffled(M1, M2, R1, R2);
		PartyPosition[] lasers = [s[0], s[1], d[0], d[1]];

		const string Priority = SplaSim + "P1_Wave_Cannon_Tower_Priority";
		static StratMark Goal(Vector2 at, string text) =>
			Ring(Attention, at, 1.8f, text).Led() with { Fill = 0.25f, Thick = 6f, Size = 1.6f, Dim = 0.78f };

		var cannon = new StratStep("Wave Cannon", CannonLane).Guide("Cannon", "Your lane");
		cannon.Script(Priority, (me, m) =>
		{
			m.Add(Banner("Wave Cannon: initial lineup"));
			m.Add(Goal(CannonLane(me), "Start"));
		});
		var towers = new Dictionary<PartyPosition, Vector2>();
		var free = Array.FindAll(order, p => !lasers.Contains(p));
		var hitOnes = Array.FindAll(order, p => lasers.Contains(p));
		for (var i = 0; i < 4; i++)
		{
			towers[free[i]] = CannonLane(hitOnes[i]);
		}

		cannon.Hold(p => lasers.Contains(p) ? "Hit by Wave Cannon" : "Not hit");
		foreach (var p in hitOnes)
		{
			cannon.Draw(Line(StratTone.Danger, Statue, Statue + (Vector2.Normalize(CannonLane(p) - Statue) * 70f), 3f));
		}

		var take = new StratStep("Towers", p => towers.TryGetValue(p, out var tower) ? tower : CannonWait(p, CannonLane(p), [.. towers.Values]));
		take.Guide("Towers", p => towers.ContainsKey(p) ? null : "Stay out of the towers");
		take.Hold(p => towers.ContainsKey(p) ? "Not hit by Wave Cannon" : "Hit by Wave Cannon");
		take.Script(Priority, (me, m) =>
		{
			if (towers.TryGetValue(me, out var tower))
			{
				m.Add(Banner(IsSupport(me) ? "TAKE support tower" : "TAKE DPS tower"));
				m.Add(Goal(tower, "Tower"));
			}
			else
			{
				m.Add(Banner("BAIT Wave Cannon, do not soak"));
			}
		});
		foreach (var tower in towers.Values)
		{
			take.Draw(Circle(StratTone.Tower, tower, 4f));
		}

		// Confetti: one support and one DPS hold it and knock their own four across.
		PartyPosition[] traps = [s[random.Next(4)], d[random.Next(4)]];
		var trap = Trap(traps, static p => FirstTrapSpot(p, false), static p => FirstTrapSpot(p, true));

		// From where the trap left everyone: the others across, whoever had it where they were.
		return new StratScene("P1 Graven Image 1", [push, hit, cannon, take, trap, MagicStep(random)])
			.Case("Statue tether", p => Tethered(p) ? "Yes" : "No")
			.Case("Fire", $"{fire} ({(fireLie ? "shown as the other" : "as shown")})")
			.Case("Ice", Truth(iceLie))
			.Case("Wave Cannon", p => lasers.Contains(p) ? "Hits you" : "You take a tower")
			.Case("Trap", p => traps.Contains(p) ? "On you" : "Not on you");
	}

	// Splatoon marks the trap for its last seconds: a ring on those who have it, and a line to one that's close.
	private static StratStep Trap(PartyPosition[] holders, Func<PartyPosition, Vector2> group, Func<PartyPosition, Vector2> holder)
	{
		var step = new StratStep("Double-trouble Trap", p => holders.Contains(p) ? holder(p) : group(p));
		step.Hold(p => holders.Contains(p) ? "Trap on you" : "No trap").Guide("Trap", p => TrapWords(holders.Contains(p)))
			.Throw(p => holders.Contains(p) ? null : TrapThrow(holder(p), group(p)));
		foreach (var p in holders)
		{
			step.Give(p, TrapStatus, 4);
			step.AddOn(StratTone.Stack, p, 6f);
			step.Draw(Arrow(StratTone.Stack, group(p), TrapThrow(holder(p), group(p))));
		}

		return step.Layout(GeneralCasts, (me, m) =>
		{
			foreach (var p in holders)
			{
				var mine = p == me;
				m.Add(Band(mine ? 0xFBFF00u : 0x0AFF00u, p, 5.5f, 6f, mine ? "!!! Knock Trap ON YOU !!!!" : "Knock Trap")
					with { Fill = 0.5f, Thick = 2.5f, Ink = 0xFFFF00, Paper = 0xF000FF, Dim = 0.59f, Size = 1.25f });
				if (!mine && Vector2.Distance(step.Spots[p], step.Spots[me]) <= 6f)
				{
					m.Add(Ring(0x0AFF00, p, 0f).Led() with { HeadTo = true });
				}
			}
		});
	}

	// Ice and lightning at once, each true or a lie. Everyone goes to the closest safe spot, from the middle or from where they
	// were. Stand: what is written in the chat. NearBoss: the safe spot closest to Kefka that is in reach.
	private static StratStep MagicStep(Random random, string title = "Ice and lightning", Func<bool, bool, string>? stand = null)
	{
		var (iceLie, lightningLie) = (random.Flip(), random.Flip());
		var magic = Magic.Pick(random);
		var step = new StratStep(title, _ => magic.Dodge(Center)).Guide("Dodge", "Safe spot");
		step.Hold(_ => $"Ice {(iceLie ? "is a lie" : "is true")}, lightning {(lightningLie ? "is a lie" : "is true")}");
		step.Draw(Marker(StratTone.Boss, Center, $"Ice {(iceLie ? "lie" : "true")}, lightning {(lightningLie ? "lie" : "true")}"));
		magic.Draw(step);
		magic.Mark(step);
		if (stand is not null)
		{
			_ = step.Script(Scripts + "P4_Debuff_Reminder", (_, m) => m.Add(Chat(stand(iceLie, lightningLie), 0xFA89B6)));
		}

		return step;
	}

	#endregion

	#region Graven Image 2

	/// <summary>North for the first shared puddles, on the side without ice, and south for the second. NA drops them further out.</summary>
	private static Vector2 GravitasSpot(bool na, bool second, bool? iceNorthEast) => second ? new(100f, na ? 112f : 110f)
		: new(iceNorthEast switch { true => 99f, false => 101f, _ => 100f }, na ? 88f : 90f);

	/// <summary>Where the puddles lie after that.</summary>
	private static Vector2 PuddleAt(bool na, bool south) => Center + new Vector2(0f, (na ? 12f : 11f) * (south ? 1f : -1f));

	/// <summary>
	/// Where the spreads go; the others wait in the middle. Everyone keeps their side of Kefka: he faces north for the first and south
	/// for the second, where the party stacked, so west and east trade places.
	/// </summary>
	private static Vector2 VitrophyreSpot(PartyPosition p, bool second, bool spreads) => !spreads
		? new Vector2(100f, second ? 100f : 105f)
		: second ? Of(p, 92, 100, 108, 100, 88, 108, 112, 108, 92, 100, 108, 100, 88, 108, 112, 108)
		: Of(p, 109, 100, 92, 100, 113, 93, 87, 93, 108, 101, 92, 101, 113, 92, 87, 92);

	private static Vector2 CleaveSpot(bool east, bool holds) => new(east ? 97f : 103f, holds ? 97f : 104f);

	/// <summary>The second half room hit: supports already north and DPS south, where the trap comes next (so in the recorded pulls, EU and NA).</summary>
	private static Vector2 SecondCleaveSpot(bool na, PartyPosition p, bool east) =>
		na ? new(east ? 97f : 103f, IsSupport(p) ? 96f : 104f) : SecondTrapSpot(false, p, east, false);

	/// <summary>
	/// The second trap: supports north, DPS south. EU stays on the side the statue leaves alone, NA goes back to the line between the
	/// puddles once it has hit (13 of 16 NA pulls, 1 of 12 EU ones).
	/// </summary>
	private static Vector2 SecondTrapSpot(bool na, PartyPosition p, bool east, bool trap)
	{
		var way = IsSupport(p) ? -1f : 1f;
		return Center + (na ? new Vector2(0f, way * (trap ? 5.5f : 4f)) : new Vector2(east ? -1f : 1f, way) * (trap ? 6f : 4.5f));
	}

	/// <summary>The trap throws supports south and DPS north into the puddles; the two who had it stay behind and take the other side.</summary>
	private static Vector2 SoakSpot(bool na, PartyPosition p, bool trap) => Center + new Vector2(0f, (na ? 10f : 8f) * (IsSupport(p) != trap ? 1f : -1f));

	private static Vector2 SecondRuinSpot(bool holds) => new(100f, holds ? 97f : 108f);

	private static StratScene GravenTwoScene(bool na, Random random)
	{
		// Four are tethered for the shared puddles, four for the spreads; the second time the other way round.
		var supportsSpread = random.Flip();
		var eastFirst = random.Flip();
		var eastSecond = random.Flip();
		bool Spreads(PartyPosition p, bool second) => IsSupport(p) == (supportsSpread != second);

		// Ice with the first puddles, true or a lie.
		var ice = Magic.Pick(random, lightning: false);
		var iceLie = random.Flip();

		const string Tethers = "Dmad P1 - Graven 2 Aoe/Puddle (w/spot)";

		StratStep Puddles(bool second)
		{
			var at = GravitasSpot(na, second, second ? null : ice.IceNorthEast);
			var step = new StratStep(second ? "Gravitas again: south" : "Gravitas: stack north", _ => at).Guide("Gravitas", second ? "Stack south" : "Stack north");
			if (!second)
			{
				(iceLie ? ice.Lie(true, false) : ice).Draw(step, shown: true);
				ice.Draw(step);
				ice.Mark(step);
			}

			step.Hold(p => Spreads(p, second) ? "Tether for Vitrophyre (AoE)" : "Tether for Gravitas (puddle)");
			step.Draw(Kefka());
			foreach (var p in Everyone)
			{
				if (Spreads(p, second))
				{
					step.Tether(new Vector2(126f, 41.5f), p, StratTone.Spread);
				}
				else
				{
					step.Tether(new Vector2(102.5f, 27f), p, StratTone.Stack);
				}
			}

			step.Draw(Circle(StratTone.Stack, at, 5f));
			if (second)
			{
				step.Draw(Circle(StratTone.Tower, PuddleAt(na, false), 6f, "Puddles"));
			}

			return step.Layout(Tethers, (me, m) => m.Add(Spreads(me, second)
				? Ring(0xFFFC9B, me, 5f, "AOE tether on YOU") with { Fill = 0.15f, Ink = 0xFFFD00 }
				: Ring(0xFF9BF5, me, 5f, "Puddle tether on YOU") with { Fill = 0.15f, Ink = 0xEF00FF }));
		}

		StratStep Out(bool second)
		{
			var step = new StratStep(second ? "Vitrophyre again" : "Vitrophyre", p => VitrophyreSpot(p, second, Spreads(p, second)))
				.Guide("Vitrophyre", p => Spreads(p, second) ? "Spread" : "Wait in the middle");
			step.Hold(p => Spreads(p, second) ? "Tether for Vitrophyre (AoE)" : "Nothing");
			step.Draw(Circle(StratTone.Tower, PuddleAt(na, false), 6f, "Puddles"));
			if (second)
			{
				step.Draw(Circle(StratTone.Tower, PuddleAt(na, true), 6f, "Puddles"));
			}

			foreach (var p in Everyone)
			{
				if (Spreads(p, second))
				{
					step.AddOn(StratTone.Spread, p, 5f);
				}
			}

			return step.Layout(Tethers, (me, m) =>
			{
				if (Spreads(me, second))
				{
					m.Add(Ring(0xFF9B9B, me, 5f, "<<< GO AWAY >>>AOE tether on YOU") with { Fill = 0.15f, Ink = 0xFF0000 });
				}
				else
				{
					m.Add(Words(me, "^^^ Return to middle ^^^"));
					m.Add(Ring(0x00FF02, new Vector2(100f, 103f), 2f).Led() with { Thick = 3f });
				}
			});
		}

		StratStep Cleave(bool east, bool second)
		{
			var x = east ? 110f : 90f;
			return new StratStep($"{(east ? "East" : "West")} half is hit", p => second ? SecondCleaveSpot(na, p, east) : CleaveSpot(east, p == MT)).Guide("Cleave", "Safe half")
				.Draw(Half(StratTone.Danger, Center, east ? 90f : 270f), Kefka())
				.Layout(GeneralCasts, (_, m) => m.Add(Strip(0xFF0000, new(x, 27f), new(x, 127f), 10f)));
		}

		var ruin = new StratStep("Revolting Ruin III", static p => SecondRuinSpot(p == MT)).Guide("Ruin", static p => BusterWords(p == MT)).Rest(static p => p != MT);
		ruin.Hold(static p => p == MT ? "Tankbuster" : null).Draw(Fan(StratTone.Danger, Center, 0f, 120f, 28f), Kefka());

		PartyPosition[] traps = [random.Shuffled(MT, OT, H1, H2)[0], random.Shuffled(M1, M2, R1, R2)[0]];
		var trap = Trap(traps, p => SecondTrapSpot(na, p, eastSecond, false), p => SecondTrapSpot(na, p, eastSecond, true));
		var soak = new StratStep("Puddles go off", p => SoakSpot(na, p, traps.Contains(p))).Guide("Soak", "Soak the puddles");
		soak.Draw(Circle(StratTone.Tower, PuddleAt(na, false), 6f, "Puddles"), Circle(StratTone.Tower, PuddleAt(na, true), 6f, "Puddles"));

		return new StratScene("P1 Graven Image 2", [Puddles(false), Out(false), ruin, Cleave(eastFirst, false), Puddles(true), Out(true), Cleave(eastSecond, true), trap, soak])
			.Case("First tether", p => Spreads(p, false) ? "AoE" : "Puddle")
			.Case("Ice", Truth(iceLie))
			.Case("First cleave", eastFirst ? "East" : "West")
			.Case("Second cleave", eastSecond ? "East" : "West")
			.Case("Trap", p => traps.Contains(p) ? "On you" : "Not on you");
	}

	#endregion

	#region Tele-trouncing

	private static readonly string[] Compass4 = ["North", "East", "South", "West"];
	private static readonly string[] Compass8 = ["North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];
	private static readonly string[] Arrows = ["↑", "→", "↓", "←"];

	/// <summary>The trap after the arrows: supports northwest, DPS southeast.</summary>
	private static Vector2 ArrowTrapSpot(PartyPosition p, bool trap) => Center + (new Vector2(1f, 1f) * (IsSupport(p) ? -1f : 1f) * (trap ? 6f : 4f));

	// The arrows N, E, S, W. The second row: the one of two different arrows that goes in the corner.
	private static readonly uint[] SideArrows = [4876, 4878, 4877, 4879];
	private static readonly uint[] CornerArrows = [5079, 5081, 5080, 5082];

	/// <summary>Whether an arrow goes in the corner where its side meets the one of the player's other arrow.</summary>
	private static bool InCorner(int arrow, int with) => arrow == (with + 1) % 4;

	/// <summary>
	/// Where a player drops an arrow. Clockwise box: north arrows run up the west side, east ones along the north. The same twice: the
	/// two places in the middle of its side. Two that meet in a corner: one in it, the other just before it.
	/// </summary>
	private static Vector2 ArrowSpot((int First, int Second) pair, bool second)
	{
		var (arrow, with) = second ? (pair.Second, pair.First) : (pair.First, pair.Second);
		var along = At(arrow * 90f, 1f) - Center;
		var middle = At((arrow * 90f) + 270f, 12f);
		return arrow == with ? middle + (along * (second ? 0f : -6f)) : middle + (along * (InCorner(arrow, with) ? -12f : 6f));
	}

	private static string ArrowWords((int First, int Second) pair, bool second) =>
		second ? $"Second arrow: {Compass4[pair.Second].ToLowerInvariant()}" : $"First arrow: {Compass4[pair.First].ToLowerInvariant()}";

	private static StratScene ArrowScene(Random random)
	{
		// Four players have the same arrow twice, four have two that meet in a corner.
		(int First, int Second)[] pairs = [(0, 0), (1, 1), (2, 2), (3, 3), (0, 1), (1, 2), (2, 3), (3, 0)];
		random.Shuffle(pairs);
		var has = new Dictionary<PartyPosition, (int First, int Second)>();
		for (var i = 0; i < 8; i++)
		{
			var (a, b) = pairs[i];
			has[Everyone[i]] = random.Flip() ? (a, b) : (b, a);
		}

		// The script's own name for a spot: both arrows clockwise, then 1 or 2.
		static StratMark Spot((int First, int Second) pair, bool second)
		{
			var turned = pair.First != pair.Second && (pair.First + 1) % 4 != pair.Second;
			var name = turned ? $"{Arrows[pair.Second]}{Arrows[pair.First]}" : $"{Arrows[pair.First]}{Arrows[pair.Second]}";
			return Ring(0x00FF2D, ArrowSpot(pair, second), 0.5f, $"{name} {(second != turned ? 2 : 1)}") with { Thick = 5f };
		}

		StratStep Step(bool second)
		{
			var step = new StratStep(second ? "Second arrow" : "First arrow", p => ArrowSpot(has[p], second))
				.Guide(second ? "Second arrow" : "First arrow", p => ArrowWords(has[p], second));
			step.Draw(Kefka());
			foreach (var p in Everyone)
			{
				var (a, b) = has[p];
				step.Has[p] = second ? $"{Compass4[b]} arrow" : $"{Compass4[a]}, then {Compass4[b].ToLowerInvariant()}";
				if (!second)
				{
					step.Give(p, InCorner(a, b) ? CornerArrows[a] : SideArrows[a], 8);
				}

				step.Give(p, InCorner(b, a) ? CornerArrows[b] : SideArrows[b], second ? 3 : 11);
				step.Draw(Arrow(StratTone.Tether, step.Spots[p], step.Spots[p] + ((At((second ? b : a) * 90f, 1f) - Center) * 5f)));
			}

			return step.Script(Scripts + "P1_Arrows", (me, m) =>
			{
				m.Add(Spot(has[me], second).Led() with { Color = Attention });
				if (!second)
				{
					m.Add(Spot(has[me], true));
				}
			});
		}

		PartyPosition[] traps = [random.Shuffled(MT, OT, H1, H2)[0], random.Shuffled(M1, M2, R1, R2)[0]];
		var trap = Trap(traps, static p => ArrowTrapSpot(p, false), static p => ArrowTrapSpot(p, true));
		return new StratScene("P1 Tele-trouncing", [Step(false), Step(true), trap])
			.Case("Your arrows", p => $"{Compass4[has[p].First]}, then {Compass4[has[p].Second].ToLowerInvariant()}")
			.Case("Trap", p => traps.Contains(p) ? "On you" : "Not on you");
	}

	#endregion

	#region Graven Image 3

	private static Vector2 BoxSpot(PartyPosition p) => Of(p, 100, 92, 92, 100, 100, 116, 116, 100, 100, 108, 108, 100, 100, 84, 84, 100);

	// Where P1_Graven3_FinalSpread sends everyone: right at the edge of a lane.
	private static Vector2 WakeSpotEdge(PartyPosition p, bool stack, bool northwest) => (stack, northwest) switch
	{
		(true, true) => IsSupport(p) ? new(104.4f, 104f) : new(95.8f, 95.7f),
		(true, false) => IsSupport(p) ? new(96.6f, 103.4f) : new(103f, 96.8f),
		(false, true) => Of(p, 95.8f, 95.9f, 103.4f, 89.3f, 102.7f, 117.1f, 117.2f, 103.2f, 103.9f, 104.1f, 111f, 96.9f, 83.2f, 96.7f, 97.2f, 83f),
		_ => Of(p, 89.6f, 96.2f, 96f, 90f, 97.7f, 116.7f, 116.8f, 97.6f, 96.9f, 102.9f, 102.6f, 97.1f, 83.2f, 102.4f, 102.7f, 83.2f),
	};

	/// <summary>
	/// The same a step into the safe part. Northwest: the lanes go from there to the southeast. Other: the lightning is in the
	/// other two of the four lanes.
	/// </summary>
	private static Vector2 WakeSpot(PartyPosition p, bool stack, bool northwest, bool other = false) =>
		StratMap.Nearest(WakeSpotEdge(p, stack, northwest), at => ClearOfWake(at, northwest, other, 0.94f), 19f);

	/// <summary>Whether a place is at least this far next to the lightning's lanes, which are 10 yalms wide.</summary>
	private static bool ClearOfWake(Vector2 at, bool northwest, bool other, float margin)
	{
		float[] lanes = (northwest, other) switch
		{
			(true, false) => [7f, -21.2f],
			(true, true) => [-7f, 21.2f],
			(false, false) => [193f, 221.2f],
			_ => [207f, 178.8f],
		};
		return !Array.Exists(lanes, lane => MathF.Abs((northwest ? at.X - at.Y : at.X + at.Y) - lane) < (5f + margin) * MathF.Sqrt(2f));
	}

	/// <summary>
	/// The spread in EU, and of AsuMech's party in both regions. Melee and tanks near Kefka, ranged and healers on a side each at the
	/// wall; in EU those whose group the arrows carried go one side further clockwise. Everyone makes way for the lightning and for those
	/// placed before them.
	/// </summary>
	/// <param name="supportsSent">Whether supports or DPS were confused. Null: not known.</param>
	private static Vector2 WakeSpread(bool na, PartyPosition p, bool northwest, bool other, bool? supportsSent)
	{
		const float Apart = 6f;
		const float Aside = 2.5f;
		var taken = new Dictionary<PartyPosition, Vector2>();
		bool Free(Vector2 at)
		{
			foreach (var one in taken.Values)
			{
				if (Vector2.Distance(one, at) < Apart)
				{
					return false;
				}
			}

			return ClearOfWake(at, northwest, other, 1.5f);
		}

		// Those who keep their side come first.
		bool Sent(PartyPosition one) => !na && IsSupport(one) == supportsSent;
		PartyPosition[] far = [R1, R2, H1, H2];
		foreach (var sent in (bool[])[false, true])
		{
			foreach (var one in Array.FindAll(far, one => Sent(one) == sent))
			{
				var side = one switch { R1 => 0f, H2 => 90f, H1 => 180f, _ => 270f };
				taken[one] = StratMap.Nearest(At(side + (sent ? 90f : 0f), 18f), Free, 19.5f);
			}
		}

		// Whose place is in the lightning takes what is left, close to Kefka.
		List<PartyPosition> left = [];
		foreach (var one in (PartyPosition[])(na ? [M1, MT, OT, M2] : [M1, M2, OT, MT]))
		{
			var place = Center + (na
				? one switch { M1 => new Vector2(-6f, -6f), MT => new(6f, -6f), OT => new(6f, 6f), _ => new(-6f, 6f) }
				: one switch { M1 => new Vector2(-5f, -5f), M2 => new(5f, -5f), OT => new(5f, 5f), _ => new(-5f, 5f) });
			var at = StratMap.Nearest(place, Free);
			if (Vector2.Distance(at, place) <= Aside)
			{
				taken[one] = at;
			}
			else
			{
				left.Add(one);
			}
		}

		foreach (var one in left)
		{
			taken[one] = StratMap.Nearest(Center, Free);
		}

		return taken[p];
	}

	/// <summary>
	/// Where AsuMech's party stacks instead: supports southeast and DPS northwest, in its LPDU version south and north. In lightning
	/// they go a little to the side, else further out.
	/// </summary>
	private static Vector2 PracticeWakeStack(bool na, PartyPosition p, bool northwest, bool other)
	{
		var way = Vector2.Normalize(na ? new Vector2(1f, 1f) : new Vector2(0f, 1f)) * (IsSupport(p) ? 1f : -1f);
		var side = new Vector2(-way.Y, way.X);
		var first = na ? 8.485f : 6f;
		List<Vector2> spots = [way * first];
		foreach (var sign in (float[])[1f, -1f])
		{
			for (var far = 1f; far <= 4f; far++)
			{
				spots.Add((way * first) + (side * (far * sign)));
			}
		}

		for (var away = first + 1f; away <= 17f; away += 0.5f)
		{
			spots.Add(way * away);
		}

		var clear = spots.FindIndex(at => ClearOfWake(Center + at, northwest, other, 2f));
		return Center + spots[Math.Max(clear, 0)];
	}

	private static StratScene GravenThreeScene(bool na, Random random)
	{
		var supportsConfused = random.Flip();
		bool Confused(PartyPosition p) => IsSupport(p) == supportsConfused;
		var box = new StratStep("Tethers from the statue's heads", BoxSpot).Guide("Box", "Your place");
		box.Hold(p => Confused(p) ? "Confused next" : "Asleep next");
		foreach (var p in Everyone)
		{
			box.Tether(Confused(p) ? YellowHead : PurpleHead, p, Confused(p) ? StratTone.Fire : StratTone.Tether);
			box.Give(p, Confused(p) ? ConfusedStatus : SleepStatus, 10);
		}

		var carried = new StratStep("The arrows carry the confused", p => Confused(p) ? At(Bearing(Center, BoxSpot(p)) + 90f, 12f) : BoxSpot(p)).Rest();
		carried.Hold(p => Confused(p) ? "Confused" : "Asleep");
		foreach (var p in Everyone)
		{
			carried.Give(p, Confused(p) ? ConfusedStatus : SleepStatus, 5);
			if (Confused(p))
			{
				carried.Draw(Arrow(StratTone.Fire, BoxSpot(p), carried.Spots[p]));
			}
		}

		// Two lanes from northwest to southeast, or from northeast to southwest. The script's spots are right at a lane's edge (and not those of EU's spread):
		// the players stand a step into the safe part, so the map shows which side that is.
		var northwest = random.Flip();
		var stack = random.Flip();
		var fireLie = random.Flip();
		var away = random.Flip();
		(Vector2 From, Vector2 To)[] lanes = northwest
			? [(new(80f, 73f), new(125f, 118f)), (new(68.75f, 90f), new(110f, 131.25f))]
			: [(new(118f, 75f), new(75f, 118f)), (new(125.5f, 95.7f), new(92f, 129.3f))];
		Vector2 Spot(PartyPosition p) => WakeSpotEdge(p, stack, northwest);
		var end = new StratStep($"Gaze, lightning, {(stack ? "stacks" : "spread")}", p => !na && !stack ? WakeSpread(na, p, northwest, false, supportsConfused) : WakeSpot(p, stack, northwest))
			.Guide("End", stack ? "Stack" : "Spread");
		foreach (var (from, to) in lanes)
		{
			end.Draw(Line(StratTone.Lightning, from, to, 5f));
		}

		if (stack)
		{
			end.Draw(Circle(StratTone.Stack, end.Spots[H1], 6f), Circle(StratTone.Stack, end.Spots[R1], 6f));
		}
		else
		{
			foreach (var p in Everyone)
			{
				end.AddOn(StratTone.Fire, p, 5f);
			}
		}

		// The heads are off the map: the eye is at its edge, on the way there.
		end.Gaze(away ? new Vector2(102.5f, 79f) : new Vector2(98.5f, 79f), away);
		end.Hold(_ => $"{(stack ? "Stack" : "Spread")} (shown as {(stack != fireLie ? "stacks" : "spread")}, {(fireLie ? "a lie" : "true")})");
		end.Layout("Dmad P1 - Eye", (me, m) =>
		{
			m.Add(Ring(away ? 0xFF0000u : 0x0AFF00u, away ? PurpleHead : YellowHead, 0.35f).Led() with { Thick = 6f });
			m.Add(Wedge(away ? 0xEFFF00u : 0xFFF700u, me, end.Looks[me], 90f, 15f, 0.12f));
			m.Add(away ? Words(me, "DON'T LOOK", 0xFF0000, 2f) : Words(me, "Look at statue", 0x00FF21, 2f));
		});
		FireMarks(end, stack, fireLie);
		end.Layout(GeneralCasts, (_, m) =>
		{
			foreach (var (from, to) in lanes)
			{
				m.Add(Strip(0x00FFF3, from, to, 5f));
			}
		});
		end.Script(Scripts + "P1_Graven3_FinalSpread", (me, m) =>
		{
			m.Add(Band(Attention, Spot(me), 2.5f, 2.7f).Led() with { Fill = 0.5f });
			m.Add(Words(me, stack ? "Stack" : "Spread", size: 2f));
		});
		return new StratScene("P1 Graven Image 3", [box, carried, end])
			.Case("Your tether", p => Confused(p) ? "Confused" : "Asleep")
			.Case("Statue", away ? "Purple: look away" : "Yellow: look at it")
			.Case("Fire", $"{(stack ? "Stacks" : "Spread")} ({(fireLie ? "shown as the other" : "as shown")})")
			.Case("Lightning", northwest ? "Northwest to southeast" : "Northeast to southwest");
	}

	#endregion
}
