// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

internal static partial class DmuStrats
{
	#region P3 Opening and Bowels of Agony

	private const uint EntropyP3 = 1600;
	private const uint FluidP3 = 1601;
	private const uint Headwind = 1602;
	private const uint Tailwind = 1603;

	/// <summary>Who fights Exdeath, the others Chaos. The main tank mostly has Exdeath in EU and Chaos in NA.</summary>
	private static bool AtExdeath(bool na, PartyPosition p) => p is H2 or R1 or R2 || p == (na ? OT : MT);

	private static Vector2 AeroSpot(bool exdeath) => exdeath ? new(101.5f, 100f) : new(98.5f, 100.2f);

	private static Vector2 AeroThrow(bool exdeath) => exdeath ? new(116.5f, 100f) : new(83.5f, 100.5f);

	/// <summary>Closest to your own boss as they lock, while the tanks bring them to the middle.</summary>
	private static Vector2 LockSpot(PartyPosition p, bool exdeath) => IsTank(p) ? new(exdeath ? 106f : 95f, 100f) : exdeath ? new(109f, 101f) : new(92f, 101f);

	/// <summary>A tankbuster of Exdeath's on his outer side, away from the party in the middle.</summary>
	private static Vector2 BusterSide(Vector2 exdeath)
	{
		var off = exdeath - Center;
		return exdeath + ((off.Length() < 3f ? new Vector2(0f, -1f) : Vector2.Normalize(off)) * 2.5f);
	}

	private static StratScene DecisiveScene(bool na, Random _)
	{
		bool Ex(PartyPosition p) => AtExdeath(na, p);
		var exdeath = Marker(StratTone.Boss, new(112f, 100f), "Exdeath");
		var chaos = Marker(StratTone.Boss, new(88f, 100f), "Chaos");
		var push = new StratStep("Aero III Assault", p => AeroSpot(Ex(p))).Guide("Aero", p => Ex(p) ? "Knocked to Exdeath" : "Knocked to Chaos").Throw(p => AeroThrow(Ex(p)));
		push.Hold(static _ => "Knockback, 15 yalms").Draw(exdeath, chaos);
		push.Draw(Arrow(StratTone.Tether, AeroSpot(true), AeroThrow(true)), Arrow(StratTone.Tether, AeroSpot(false), AeroThrow(false)));

		StratStep Locked(string title, Func<PartyPosition, Vector2> spot, StratShape ex, StratShape ch)
		{
			var step = new StratStep(title, spot);
			step.Hold(p => Ex(p) ? "Fated Hero: only Exdeath" : "Epic Hero: only Chaos").Draw(ex, ch);
			foreach (var p in Everyone)
			{
				step.Give(p, Ex(p) ? 4194u : 4192u);
			}

			return step.Layout("Dmad P3 Primary Target", (me, m) => m.Add(Ex(me)
				? Words(ex.At, "Beta - Exdeath").Led() with { Color = 0x6400FF, Paper = 0x6400FF, Dim = 1f }
				: Words(ch.At, "Alpha - Chaos") with { Paper = 0xFFC800, Dim = 1f }));
		}

		var first = Locked("Decisive Battle", p => LockSpot(p, Ex(p)), Marker(StratTone.Boss, new(103f, 100f), "Exdeath"), Marker(StratTone.Boss, new(98f, 100f), "Chaos"))
			.Guide("Lock", p => Ex(p) ? "Closest to Exdeath" : "Closest to Chaos");
		var second = Locked("Bosses in the middle",
			static p => Of(p, 95, 100, 106, 100, 99, 101, 101, 102, 96, 101, 95, 102, 105, 100, 107, 100),
			Marker(StratTone.Boss, new(102f, 100f), "Exdeath"), Marker(StratTone.Boss, new(99f, 100f), "Chaos")).Rest();
		var ex = new Vector2(108f, 93f);
		var holder = na ? OT : MT;
		var buster = Locked("Thunder III",
			p => p == holder ? BusterSide(ex) : IsTank(p) ? new(104f, 100f) : Of(p, 0, 0, 0, 0, 99, 104, 101, 106, 96, 101, 95, 102, 104, 104, 106, 104),
			Marker(StratTone.Boss, ex, "Exdeath"), Marker(StratTone.Boss, new(99f, 100f), "Chaos")).Rest(p => p != holder)
			.Guide("Buster", p => p == holder ? "Tankbuster out here" : null);
		buster.Has[holder] = "Tankbuster";
		buster.AddOn(StratTone.Danger, holder, 4.5f);
		buster.Layout("Dmad P3 Tankbuster", (_, m) => m.Add(Ring(0xDC00FF, holder, 4.5f, "Tankbuster, move out")
			with { Fill = 0.2f, Thick = 2.5f, Paper = 0xE800FF, Size = 1.25f }));
		return new StratScene("P3 Decisive Battle", [push, first, second, buster]);
	}

	// How far from the middle Exdeath stands for Vacuum Wave, at the wind crystal.
	private const float WaveDistance = 10.5f;

	/// <summary>In the middle at Exdeath for the hit, else over at the wind crystal.</summary>
	private static Vector2 ThunderSpot(bool mine, float wind) => At(wind, mine ? 1f : 9.5f);

	/// <summary>One ranged on the far side, everyone else at Exdeath. Wind: the way to the wind crystal.</summary>
	private static Vector2 UmbraSpot(PartyPosition p, float wind, bool baits) => baits
		? At(wind + 180f, 15.5f)
		: At(wind, WaveDistance) + (At(wind + 180f + (((int)p % 4) * 20f) - 30f, 4f) - Center);

	private static Vector2 WaveSpot(bool na, PartyPosition p, float wind)
	{
		var angle = na ? 0f : IsHealer(p) ? 50f : IsRanged(p) ? -20f : 0f;
		return At(wind, WaveDistance) + (At(wind + 180f + angle, 4f) - Center);
	}

	/// <summary>
	/// EU: a pair on each side, in all recorded pulls the tanks across from the wind crystal, the melee at it, the ranged clockwise
	/// from it and the healers counterclockwise. NA: all eight in one spot across from it.
	/// </summary>
	private static Vector2 CycloneSpot(bool na, PartyPosition p, float wind) => na
		? At(wind + 180f, 5.5f)
		: IsTank(p) ? At(wind + 180f, 6f) : IsHealer(p) ? At(wind - 90f, 8f) : IsRanged(p) ? At(wind + 90f, 7f) : At(wind, 8f);

	private static string CycloneWords(bool na) => na ? "Everyone in one stack" : "Stack with your partner";

	private const float CrystalDistance = 14.1f;

	/// <summary>Where the crystals hit nobody who shouldn't be. The ways to the three crystals, clockwise from north.</summary>
	private static Vector2 BowelsSpot(bool na, bool fire, bool first, PartyPosition p, float fireWay, float waterWay, float windWay)
	{
		static Vector2 From(float at, float left, float front) => Facing(At(at, CrystalDistance), at + 180f, left, front);

		// EU's healers share the first water crystal, one on each side of it: H1 on the eastern one. For the second element H2 goes in.
		static bool EastOf(float way) => At(way + 22.5f, 1f).X > At(way - 22.5f, 1f).X;
		return p switch
		{
			R1 when na => fire ? From(fireWay, -8f, -3f) : From(waterWay, 2f, -5f),
			R2 when na => fire ? From(fireWay, 8f, -3f) : From(waterWay, 2f, 5f),
			R1 or R2 => From(fireWay, 0f, -4f),
			H1 or H2 when !na && first => At(EastOf(waterWay) == (p == H1) ? waterWay + 22.5f : waterWay - 22.5f, 18f),
			H1 when !na => From(waterWay, 0f, 0f),
			H2 when !na => From(waterWay, 0f, 10f),
			_ => From(windWay, fire ? (IsMelee(p) ? 6f : -6f) : 0f, -2f),
		};
	}

	/// <summary>The closest spot out of the two quarters Chaos hits: front and back, or his sides. Facing: the way he looks.</summary>
	private static Vector2 ImplosionSpot(Vector2 from, Vector2 chaos, float facing, bool front) => StratMap.Nearest(from, at =>
	{
		var off = MathF.Abs(MathF.IEEERemainder(Bearing(chaos, at) - facing - (front ? 0f : 90f), 180f));
		return off > 53f && Vector2.Distance(at, chaos) > 2f;
	});

	private static StratScene BowelsScene(bool na, Random random)
	{
		var fireFirst = random.Flip();
		var windNorthWest = random.Flip();
		var wind = windNorthWest ? 315f : 135f;
		var frontFirst = random.Flip();
		const float Fire = 225f;
		const float Water = 45f;
		const float Away = CrystalDistance;

		// Entropy on one support and one DPS, Dynamic Fluid on another two, and a wind on everyone.
		var s = random.Shuffled(MT, OT, H1, H2);
		var d = random.Shuffled(M1, M2, R1, R2);
		PartyPosition[] entropy = [s[0], d[0]];
		PartyPosition[] fluid = [s[1], d[1]];
		var head = random.Shuffled(true, true, true, true, false, false, false, false);
		bool IsHead(PartyPosition p) => head[(int)p];

		Vector2 Spot(bool fire, bool first, PartyPosition p) => BowelsSpot(na, fire, first, p, Fire, Water, wind);

		void Crystals(StratStep step) => step.Draw(Marker(StratTone.Fire, At(Fire, Away), "Fire"), Marker(StratTone.Ice, At(Water, Away), "Water"), Marker(StratTone.Object, At(wind, Away), "Wind"));

		// General casts: the debuffs of the last 15 seconds with their time, the crystal that goes with them, and where your
		// wind has to point.
		void Debuffs(StratStep step, int past)
		{
			var (fireLeft, waterLeft, windLeft) = ((fireFirst ? 18 : 45) - past, (fireFirst ? 45 : 18) - past, 65 - past);
			step.Layout("Dmad P3 General casts", (me, m) =>
			{
				if (fireLeft is > 0 and <= 15)
				{
					foreach (var p in entropy)
					{
						m.Add(Ring(0xFFFD00, p, 5f, $"{fireLeft}.0") with { Fill = 0.2f });
					}

					m.Add(Ring(0xFF8200, At(Fire, Away), 4f) with { Thick = 4f });
				}

				if (waterLeft is > 0 and <= 15)
				{
					foreach (var p in fluid)
					{
						m.Add(Band(0xFFFD00, p, 5f, 9f, $"{waterLeft}.0") with { Fill = 0.17f });
					}

					m.Add(Band(0x00F3FF, At(Water, Away), 3.5f, 4f) with { Fill = 0.5f });
				}

				if (windLeft is > 0 and <= 15)
				{
					m.Add(IsHead(me) ? Words(me, "↓↓ Face AWAY ↓↓", 0xFF0000) : Words(me, "↑↑Face TOWARDS ↑↑", 0x04FF00));
				}
			});
			foreach (var p in Everyone)
			{
				var fire = entropy.Contains(p);
				var left = (fire == fireFirst ? 18 : 45) - past;
				if ((fire || fluid.Contains(p)) && left > 0)
				{
					step.Give(p, fire ? EntropyP3 : FluidP3, left);
				}

				step.Give(p, IsHead(p) ? Headwind : Tailwind, 65 - past);
				step.Has[p] = $"{(fire ? "Entropy, " : fluid.Contains(p) ? "Dynamic Fluid, " : "")}{(IsHead(p) ? "Headwind" : "Tailwind")}";
			}
		}

		// Splatoon's spot for an element, under the name of its own. It has the EU healers' second spots for both.
		void Cheese(StratStep step, bool fire) => step.Layout(na ? BowelsNA : BowelsEU, (me, m) =>
		{
			var name = me switch
			{
				R1 or R2 when !na => "R1/R2",
				R1 or R2 => $"{me}",
				H1 or H2 when !na => $"{me}",
				_ when !fire => na ? "M1/M2/MT/OT/H1/H2" : "M1/M2/MT/OT",
				M1 or M2 => "M1/M2",
				_ => na ? "MT/OT/H1/H2" : "MT/OT",
			};
			m.Add(Ring(0x00FF08, Spot(fire, false, me), 1f, name).Led() with { Thick = 4f });
		});

		StratStep Element(bool fire, bool first)
		{
			var step = new StratStep($"{(first ? "First" : "Second")}: {(fire ? "fire" : "water")}", p => Spot(fire, first, p)).Guide("Element", fire ? "Fire: your spot" : "Water: your spot");
			Crystals(step);
			Cheese(step, fire);
			if (first && !na)
			{
				_ = step.Aside(BowelsEU, IsHealer);
			}

			Debuffs(step, first ? 12 : 39);
			foreach (var p in fire ? entropy : fluid)
			{
				step.Draw((fire ? Circle(StratTone.Fire, step.Spots[p], 5f) : Donut(StratTone.Ice, step.Spots[p], 4f, 10f)) with { On = p });
			}

			// The crystal hits the two closest to it with the other shape.
			var crystal = At(fire ? Fire : Water, Away);
			var order = (PartyPosition[])Everyone.Clone();
			Array.Sort(order, (a, b) => Vector2.Distance(step.Spots[a], crystal).CompareTo(Vector2.Distance(step.Spots[b], crystal)));
			foreach (var p in order[..2])
			{
				step.Tether(crystal, p, fire ? StratTone.Fire : StratTone.Ice);
			}

			return step;
		}

		// Chaos hits front and back or both sides, then the other pair, 2 seconds later.
		var chaos = At(wind, 9f);
		StratStep Cones(bool front, bool second)
		{
			var step = new StratStep(second ? $"Then the {(front ? "front and back" : "sides")}" : frontFirst ? "Longitudinal Implosion: front and back first" : "Latitudinal Implosion: sides first",
				p => ImplosionSpot(Spot(!fireFirst, false, p), chaos, wind, front)).Guide("Implosion", second ? "Now over here" : "Safe spot");
			Crystals(step);
			Debuffs(step, second ? 34 : 32);
			Cheese(step, !fireFirst);

			// Its spots are for the element, not out of the cones.
			_ = step.Aside(na ? BowelsNA : BowelsEU);
			var bearing = wind + (front ? 0f : 90f);
			return step.Layout("Dmad P3 General casts", (_, m) =>
				{
					m.Add(Wedge(0xFF0000, chaos, bearing, 90f, 30f));
					m.Add(Wedge(0xFF0000, chaos, bearing + 180f, 90f, 30f));
				})
				.Draw(Fan(StratTone.Danger, chaos, bearing, 90f), Fan(StratTone.Danger, chaos, bearing + 180f, 90f), Marker(StratTone.Boss, chaos, "Chaos"), Arrow(StratTone.Boss, chaos, chaos + ((At(wind, 1f) - Center) * 5f)));
		}

		// Thunder III hits whoever is closest to Exdeath in the middle, twice: the tanks swap in one after the other.
		var thunder = new StratStep("Thunder III on the tanks", p => IsTank(p) ? ThunderSpot(p == MT, wind) : StratMap.Nearest(Spot(fireFirst, true, p), static at => Vector2.Distance(at, Center) > 9f));
		thunder.Hold(static p => IsTank(p) ? p == MT ? "First hit" : "Second hit" : null).Draw(Marker(StratTone.Boss, Center, "Exdeath"));
		Crystals(thunder);
		Debuffs(thunder, 28);
		thunder.AddOn(StratTone.Danger, MT, 5f);
		thunder.Rest(static p => !IsTank(p)).Guide("Thunder", static p => p == MT ? "First tankbuster" : p == OT ? "Swap in after the first" : null);
		thunder.Layout("Dmad P3 Tankbuster", static (_, m) => m.Add(Ring(0xDC00FF, MT, 4.5f, "Tankbuster, move out")
			with { Fill = 0.2f, Thick = 2.5f, Paper = 0xE800FF, Size = 1.25f }));

		// One ranged takes Umbra Smash on the far side; it hits the furthest player and hurts less the further you are.
		var boss = At(wind, WaveDistance);
		var jump = new StratStep("Umbra Smash", p => UmbraSpot(p, wind, p == R1)).Guide("Umbra", static p => p == R1 ? "Bait Umbra Smash" : "Stay at Exdeath");
		jump.Draw(Marker(StratTone.Boss, boss, "Exdeath"));
		Crystals(jump);
		Debuffs(jump, 52);
		jump.AddOn(StratTone.Danger, R1, 20f);

		// Exdeath pushes everyone away from the wind's side. EU spreads around Exdeath, NA stays together.
		var push = new StratStep("Vacuum Wave", p => WaveSpot(na, p, wind)).Guide("Vacuum", "Knockback from here").Throw(p => Push(boss, WaveSpot(na, p, wind), 10f));
		foreach (var p in Everyone)
		{
			push.Looks[p] = (Bearing(push.Spots[p], boss) + (IsHead(p) ? 180f : 0f)) % 360f;
			push.Draw(Arrow(StratTone.Tether, push.Spots[p], Push(boss, push.Spots[p], 10f)));
		}

		push.Draw(Marker(StratTone.Boss, boss, "Exdeath"));
		Debuffs(push, 56);
		if (!na)
		{
			push.Layout(BowelsEU, (me, m) => m.Add(Ring(0x35FF00, push.Spots[me], 1f).Led() with { Thick = 3f }));
		}

		// The winds end in circles for two players each.
		var pairs = new StratStep("Cyclones", p => CycloneSpot(na, p, wind)).Guide("Cyclones", CycloneWords(na));
		Crystals(pairs);
		foreach (var p in na ? (ReadOnlySpan<PartyPosition>)[MT] : [MT, H1, M1, R1])
		{
			pairs.AddOn(StratTone.Stack, p, 6f);
		}

		return new StratScene("P3 Bowels of Agony", [Element(fireFirst, true), thunder, Cones(frontFirst, false), Cones(!frontFirst, true), Element(!fireFirst, false), jump, push, pairs])
			.Case("Your wind", p => IsHead(p) ? "Headwind" : "Tailwind")
			.Case("Your element", p => entropy.Contains(p) ? "Entropy" : fluid.Contains(p) ? "Dynamic Fluid" : "None")
			.Case("First element", fireFirst ? "Fire" : "Water")
			.Case("Implosion", frontFirst ? "Front and back first" : "Sides first")
			.Case("Wind crystal", windNorthWest ? "Northwest" : "Southeast");
	}

	#endregion

	#region P3 limit cut and Slap Happy

	/// <summary>Across from where a number's clone charges from, half a step on. Start: the first one's; turn: to the next one's.</summary>
	private static Vector2 CutSpot(float start, float turn, int number) => At(start + (turn * (number - 1)) + 180f + (turn / 2f), 19f);

	private static StratScene CutScene(Random random)
	{
		var numbers = random.Shuffled(1, 2, 3, 4, 5, 6, 7, 8);
		var start = random.Next(8) * 45f;
		var turn = random.Flip() ? 45f : -45f;
		float Clone(PartyPosition p) => start + (turn * (numbers[(int)p] - 1));
		Vector2 Spot(PartyPosition p) => CutSpot(start, turn, numbers[(int)p]);

		StratStep Step(string title, int from, int to)
		{
			var step = new StratStep(title, Spot).Guide("Number", p => $"Number {numbers[(int)p]}: your spot");
			foreach (var p in Everyone)
			{
				var n = numbers[(int)p];
				step.Has[p] = $"Number {n}";
				step.Draw(Marker(n >= from && n <= to ? StratTone.Boss : StratTone.Object, At(Clone(p), 21f), $"{n}"));
				if (n >= from && n <= to)
				{
					step.Draw(new StratShape(StratShapeKind.Line, StratTone.Danger, At(Clone(p), 21f), 3f) { To = At(Clone(p), 21f) + (Vector2.Normalize(Spot(p) - At(Clone(p), 21f)) * 44f) });
				}
			}

			// It knows your spot once it has seen the first charge.
			return step.Script(SplaSim + "P3_Limit_Cut", (me, m) => m.Add(to > 0
				? Ring(Attention, Spot(me), 1.15f, $"LC {numbers[(int)me]}").Led() with { Fill = 0.25f, Thick = 5f, Size = 1.8f }
				: Words(me, $"Limit Cut {numbers[(int)me]}: waiting for dash direction", size: 1.8f) with { Dim = 0.78f }));
		}

		var get = Step("Numbers", 0, 0).Rest();
		var first = Step("Charges 1 to 4", 1, 4);
		var second = Step("Charges 5 to 8", 5, 8);
		return new StratScene("P3 Ultima Blaster", [get, first, second])
			.Case("Your number", p => $"{numbers[(int)p]}")
			.Case("Clones appear", turn > 0f ? "Clockwise" : "Counterclockwise");
	}

	private static Vector2 EdictSpot(Vector2 chaos, float bearing) => chaos + ((At(bearing + 180f, 1f) - Center) * 5f);

	/// <summary>Beside Kefka, away from the hand that slaps. Stack: one cone on everyone, else one for each role. Facing: the way he looks.</summary>
	private static Vector2 SlapSpot(bool stack, PartyPosition p, float facing)
	{
		var (left, front) = stack ? (-8.5f, 0f) : IsHealer(p) ? (8.5f, 0f) : IsTank(p) ? (6f, -6f) : (6f, 6f);
		return Facing(Center, facing, left, front);
	}

	private static StratScene SlapScene(Random random)
	{
		var facing = random.Next(4) * 90f;
		var right = random.Flip();
		var side = right ? 1f : -1f;

		// Offsets are looking at Kefka's face. His right hand is on that side's left.
		Vector2 On(float left, float front) => Facing(Center, facing, left, front);
		StratStep Slap(bool late)
		{
			var step = new StratStep(late ? "The slaps land" : right ? "Slap Happy: right hand" : "Slap Happy: left hand",
				p => SlapSpot(right, p, facing)).Guide("Slap", right ? "Stack with everyone" : "Stack with your role");
			foreach (var along in (ReadOnlySpan<float>)[-10f, 0f, 10f])
			{
				step.Draw(Circle(StratTone.Danger, On(side * 10f, along), 13f));
			}

			step.Hold(p => right ? "Stack for all" : IsHealer(p) ? "Stack for healers" : IsTank(p) ? "Stack for tanks" : "Stack for DPS");
			step.Draw(Kefka(), Arrow(StratTone.Boss, Center, On(0f, 5f)));
			if (right)
			{
				step.Draw(Cone(StratTone.Stack, Center, On(-8.5f, 0f), 60f, 20f));
			}
			else
			{
				step.Draw(Cone(StratTone.Cone, Center, On(6f, 6f), 60f, 20f), Cone(StratTone.Cone, Center, On(8.5f, 0f), 60f, 20f), Cone(StratTone.Cone, Center, On(6f, -6f), 60f, 20f));
			}

			// Splatoon's half is yellow for the first 3.7 seconds, then red.
			return step.Layout("Dmad P3 Gigakefka", (me, m) =>
			{
				m.Add(Wedge(late ? 0xFF0000 : right ? 0xFFEA00u : 0xFFFD00u, On(-5f * side, 0f), facing + (90f * side), 180f, 27f, late ? Filled : 0.2f));
				if (right)
				{
					m.Add(Ring(0x00FF0E, On(-8f, 0f), 3f, "Stack!").Led() with { Thick = 4f });
					m.Add(Wedge(0x00FFF9, Center, Bearing(Center, step.Spots[me]), 30f, 20f, 0f) with { Thick = 4f, Text = "Stack!" });
				}
				else
				{
					m.Add(Ring(0x00ECFF, On(7f, -8f), 2f, "Tank") with { Thick = 4f, Ink = 0x00FFE0 });
					m.Add(Ring(0xA5FF00, On(7f, 0f), 2f, "Healer") with { Thick = 4f, Ink = 0xABFF00 });
					m.Add(Ring(0xFF00DE, On(7f, 8f), 2f, "dps") with { Thick = 4f, Ink = 0xE800FF });
				}

				if (late)
				{
					m.Add(Ring(0xFF0000, Center, 6f, "Stack!") with { Fill = 0.5f });
				}
			});
		}

		// Chaos cleaves the half in front of him while Kefka throws himself along a line.
		var edict = random.Next(4) * 90f;
		var chaos = At(edict + 180f, 4f);
		var behind = new StratStep("Damning Edict", _ => EdictSpot(chaos, edict)).Guide("Edict", "Behind Chaos");
		behind.Draw(Half(StratTone.Danger, chaos, edict), Marker(StratTone.Boss, chaos, "Chaos"), Arrow(StratTone.Boss, chaos, At(edict, 2f)));
		behind.Layout("Dmad P3 Gigakefka", (_, m) => m.Add(Wedge(0xFF0000, chaos, edict, 180f, 20f)));
		return new StratScene("P3 Slap Happy", [Slap(false), Slap(true), behind])
			.Case("Hand", right ? "Right: stack" : "Left: roles apart")
			.Case("Kefka faces", Compass4[(int)(facing / 90f)]);
	}

	#endregion

	#region P3 Black hole

	// Who takes the first, second and third hole of each wave: 1-3 their number, 4 and 5 the first and second Accretion.
	private static readonly int[][] OldDps = [[1, 0, 0], [1, 0, 0], [1, 0, 4], [2, 0, 4], [2, 0, 4], [2, 0, 5], [3, 0, 5], [3, 0, 5], [3, 0, 0], [0, 0, 0]];
	private static readonly int[][] OldSupport = [[0, 0, 0], [0, 1, 0], [0, 1, 4], [0, 1, 4], [0, 2, 4], [0, 2, 5], [0, 2, 5], [0, 3, 5], [0, 3, 0], [3, 0, 0]];
	private static readonly int[][] DoubleDps = [[0, 0, 0], [1, 1, 0], [1, 0, 4], [2, 0, 4], [2, 0, 4], [2, 0, 5], [3, 0, 5], [3, 0, 5], [0, 0, 0], [3, 0, 0]];
	private static readonly int[][] DoubleSupport = [[1, 0, 0], [0, 0, 0], [0, 1, 4], [0, 1, 4], [0, 2, 4], [0, 2, 5], [0, 2, 5], [0, 3, 5], [3, 3, 0], [0, 0, 0]];

	// The holes of two real pulls in the order Kefka counts them (clockwise from where Kefka is).
	private static readonly (float Kefka, float[] Holes)[][] HolePulls =
	[
		[
			(0f, [0f]), (0f, [180f, 270f]), (0f, [0f, 180f, 270f]), (0f, [0f, 180f, 270f]), (0f, [0f, 180f, 270f]),
			(270f, [270f, 0f, 180f]), (270f, [270f, 0f, 180f]), (270f, [270f, 0f, 180f]), (270f, [270f, 0f]), (270f, [90f]),
		],
		[
			(0f, [0f]), (0f, [180f, 270f]), (0f, [90f, 180f, 270f]), (0f, [90f, 180f, 270f]), (0f, [90f, 180f, 270f]),
			(180f, [180f, 270f, 90f]), (180f, [180f, 270f, 90f]), (180f, [180f, 270f, 90f]), (180f, [180f, 270f]), (180f, [0f]),
		],
	];

	/// <summary>Who takes which hole in each wave, for the DPS and the supports.</summary>
	private static (int[][] Dps, int[][] Support) HoleTakes(DmuBlackHole strat) => strat switch
	{
		DmuBlackHole.DoubleTether => (DoubleDps, DoubleSupport),
		DmuBlackHole.SupportsFirst => (OldSupport, OldDps),
		_ => (OldDps, OldSupport),
	};

	private static StratScene HoleScene(DmuBlackHole strat, Random random)
	{
		var pull = HolePulls[random.Next(HolePulls.Length)];
		var accretion = random.Shuffled(4, 5);
		var supports = random.Shuffled(1, 2, 3, accretion[0]);
		var dps = random.Shuffled(1, 2, 3, accretion[1]);
		var (dpsTakes, supportTakes) = HoleTakes(strat);

		var steps = new List<StratStep>();
		var lastTakers = Array.Empty<PartyPosition?>();
		for (var wave = 0; wave < pull.Length; wave++)
		{
			var (kefka, holes) = pull[wave];
			var step = new StratStep($"Wave {wave + 1} of {pull.Length}");
			var before = steps.Count > 0 ? steps[^1] : null;
			var takers = new PartyPosition?[holes.Length];
			step.Shapes.Add(Marker(StratTone.Boss, At(kefka, 19.5f), "Kefka"));
			for (var i = 0; i < holes.Length; i++)
			{
				step.Shapes.Add(Marker(StratTone.Object, At(holes[i], 17f), $"{i + 1}"));
			}

			for (var n = 0; n < 8; n++)
			{
				var p = Everyone[n];
				var support = IsSupport(p);
				var number = support ? supports[n] : dps[n - 4];
				var takes = (support ? supportTakes : dpsTakes)[wave];
				var mine = new List<Vector2>();
				for (var i = 0; i < holes.Length; i++)
				{
					if (takes[i] == number)
					{
						mine.Add(At(holes[i], 17f));
						takers[i] = p;
					}
				}

				step.Has[p] = number > 3 ? $"Accretion {number - 3}" : $"Number {number}";
				step.Give(p, number > 3 ? 1604u : 3003u + (uint)number);
				step.Spots[p] = mine.Count switch
				{
					0 => Center,
					1 => Facing(mine[0], Bearing(mine[0], Center), -10f, 10f),
					_ => (mine[0] + mine[1]) / 2f,
				};
			}

			// A tether starts on whoever took it last, or on anyone: the one who takes it over walks through it.
			var starts = new PartyPosition[holes.Length];
			for (var i = 0; i < holes.Length; i++)
			{
				starts[i] = i < lastTakers.Length && lastTakers[i] is { } last && last != takers[i] ? last
					: Array.Find(Everyone, p => p != takers[i] && !Array.Exists(starts[..i], o => o == p) && IsHealer(p) == (i < 2));
				step.Tether(At(holes[i], 17f), starts[i], when: StratWhen.Before);
				if (takers[i] is { } taker)
				{
					step.Tether(At(holes[i], 17f), taker, when: StratWhen.After);
				}
			}

			_ = step.Guide("Tether", p => Array.IndexOf(takers, p) >= 0 ? "Hold it here" : "Wait in the middle");
			HoleMarks(step, wave + 1, Array.ConvertAll(holes, static h => At(h, 17f)), starts, takers, before);
			lastTakers = takers;
			steps.Add(step);
		}

		string Number(PartyPosition p)
		{
			var number = IsSupport(p) ? supports[(int)p] : dps[(int)p - 4];
			return number > 3 ? $"Accretion {number - 3}" : $"Number {number}";
		}

		return new StratScene("P3 Black hole", steps).Case("Your debuff", Number);
	}

	private static void HoleMarks(StratStep step, int wave, Vector2[] holes, PartyPosition[] starts, PartyPosition?[] takers, StratStep? before)
	{
		// The layout: every hole, and a red lane from it through whoever has its tether.
		step.Layout("Dmad P3 Blackhole tether", (_, m) =>
		{
			for (var i = 0; i < holes.Length; i++)
			{
				m.Add(Ring(0xFFCC00, holes[i], 2f) with { Fill = 0.3f, Thick = 3f });
				if (takers[i] is { } taker)
				{
					var end = holes[i] + (Vector2.Normalize(step.Spots[taker] - holes[i]) * 40f);
					m.Add(Strip(0xFF0000, holes[i], end, 3f, 0.15f) with { When = StratWhen.After });
				}
			}
		});

		// The script: the tether to take in the attention color with a red line to its middle, and once it's yours a white
		// circle where you take it. Everyone else waits in the middle.
		step.Script(Scripts + "P3_Blackhole_Lite", (me, m) =>
		{
			var mine = new List<int>();
			for (var i = 0; i < holes.Length; i++)
			{
				if (takers[i] == me)
				{
					mine.Add(i);
				}
			}

			if (mine.Count == 0)
			{
				m.Add(Words(me, $"Sequence: {wave} | Idle", 0x00FF02) with { Dim = 0.78f });
				m.Add(Ring(Attention, Center, 4f).Led() with { Thick = 4f });
				return;
			}

			m.Add(Words(me, $"Sequence: {wave} | Take tether", 0xFF0000, 1.5f) with { Dim = 0.78f });
			foreach (var i in mine)
			{
				var holder = before?.Spots[starts[i]] ?? Center;
				m.Add(Strip(Attention, holes[i], holder) with { Toward = starts[i], Thick = 8f, When = StratWhen.Before });
				m.Add(Strip(0xFF0000, Center, (holes[i] + holder) / 2f) with { On = me, Thick = 6f, HeadTo = true, When = StratWhen.Before });
				m.Add(Strip(0x00FF00, holes[i], step.Spots[me]) with { Toward = me, Thick = 4f, When = StratWhen.After });
			}

			m.Add(Ring(0xFFFFFF, step.Spots[me], 5f).Led() with { Thick = 4f, HeadAt = true, When = StratWhen.After });
		});
	}

	#endregion

	#region P3 Stomp-a-Mole

	private static readonly string[] FacingNames = ["North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];

	private static Vector2 BangSpot(PartyPosition p, bool left, float facing) => Facing(Center, facing, left ? 10f : -10f, IsSupport(p) ? -4f : 4f);

	/// <summary>Where Blizzard III drops first: the supports behind Kefka, the DPS in front of him.</summary>
	private static Vector2 StompBait(bool support, float facing) => Facing(Center, facing, 0f, support ? -9f : 9f);

	private static Vector2 StompCorner(bool support, bool left, float facing) => Facing(Center, facing, left ? 8f : -8f, support ? -9f : 9f);

	private static Vector2 StompTower(bool left, float facing) => Facing(Center, facing, left ? 10f : -10f, 0f);

	private static StratScene StompScene(DmuStomps stomps, Random random)
	{
		var facing = random.Next(8) * 45f;

		// The first stack marker picks a role; the other one takes the first towers.
		var supportsStack = random.Flip();

		Vector2 On(float left, float front) => Facing(Center, facing, left, front);

		StratStep Step(string title, Func<PartyPosition, bool, Vector2> spot) => new StratStep(title, p => spot(p, StompsLeft(stomps, p)))
			.Draw(Kefka(), Arrow(StratTone.Boss, Center, On(0f, 5f)));

		// Splatoon's layout for your role, with the configuration for your side: its elements are called [A] to [G].
		StratStep Marks(StratStep step, Action<PartyPosition, bool, float, List<StratMark>> draw) =>
			step.Layout("Dmad P3 Stomp a mole", (me, m) => draw(me, StompsLeft(stomps, me), IsSupport(me) ? -9f : 9f, m));

		static StratMark Spot(uint color, Vector2 at) => Band(color, at, 2f, 2.5f) with { Fill = 0.5f, Thick = 5f };
		static StratMark Tower(uint color, Vector2 at) => Band(color, at, 4f, 5f) with { Fill = 0.5f, Thick = 4f };
		void NoTowers(List<StratMark> m)
		{
			m.Add(Ring(0xFF0000, On(-10f, 0f), 5f) with { Fill = 0.7f, Thick = 4f });
			m.Add(Ring(0xFF0000, On(10f, 0f), 5f) with { Fill = 0.7f, Thick = 4f });
		}

		StratStep Stomp(bool second)
		{
			var supports = supportsStack == second;
			var step = Step(second ? "Stomps 3 and 4" : "Stomps 1 and 2", (p, left) => IsSupport(p) == supports ? StompTower(left, facing) : Center)
				.Guide("Stomps", p => IsSupport(p) == supports ? "Your tower" : "Stack in the middle");
			step.Draw(Circle(StratTone.Tower, On(10f, 0f), 5f, "Left"), Circle(StratTone.Tower, On(-10f, 0f), 5f, "Right"), Circle(StratTone.Stack, Center, 6f));
			step.Hold(p => IsSupport(p) == supports ? "Tower" : "Stack marker on your role");
			return Marks(step, (me, left, _, m) =>
			{
				if (IsSupport(me) == supports)
				{
					m.Add(Tower(left ? 0x00FF15u : 0x00FF1Bu, On(left ? 10f : -10f, 0f)).Led());
				}
				else
				{
					NoTowers(m);
					m.Add(Spot(0x00FF21, Center).Led());
				}
			});
		}

		var bait = Step("Blizzard III", (p, _) => StompBait(IsSupport(p), facing)).Guide("Stomps", "Bait Blizzard here");
		bait.Draw(Circle(StratTone.Ice, On(0f, 9f), 6f), Circle(StratTone.Ice, On(0f, -9f), 6f));
		_ = Marks(bait, (_, left, side, m) =>
		{
			m.Add(Spot(0x10FF00, On(0f, side)).Led());
			m.Add(Spot(left ? 0xFBFF00u : 0xE2FF00u, On(left ? 8f : -8f, side)));
		});

		var ready = Step("Stomp-a-Mole: the first stack marker", (p, left) => StompCorner(IsSupport(p), left, facing)).Guide("Stomps", "Your corner");
		ready.Hold(p => IsSupport(p) == supportsStack ? "Stack marker on your role" : "Stack marker on the others");
		ready.Draw(Circle(StratTone.Ice, On(0f, 9f), 6f), Circle(StratTone.Ice, On(0f, -9f), 6f));
		_ = Marks(ready, (me, left, side, m) =>
		{
			if (IsSupport(me) == supportsStack)
			{
				NoTowers(m);
			}
			else
			{
				m.Add(Tower(left ? 0xF5FF00u : 0xFFF700u, On(left ? 10f : -10f, 0f)));
			}

			m.Add(Spot(0x10FF00, On(left ? 8f : -8f, side)).Led());
		});

		const string Ending = "Dmad P3 - End of towers casts";
		var bang = Step("Big Bang", (p, left) => BangSpot(p, left, facing)).Guide("Big Bang", "Out of the middle");
		bang.Draw(Circle(StratTone.Danger, Center, 8f)).Layout(Ending, static (_, m) => m.Add(Ring(0xFF0000, Center, 8f) with { Fill = Filled }));
		var freeze = Step("Blizzard III: the freeze", (p, left) => On(left ? 6f : -6f, IsSupport(p) ? -6f : 6f)).Rest();
		freeze.Layout(Ending, static (me, m) =>
		{
			foreach (var way in (ReadOnlySpan<Vector2>)[new(-1f, -1f), new(-1f, 1f), new(1f, 1f), new(1f, -1f)])
			{
				m.Add(Around(0x00FF21, me, way * 0.5f, way * 2f) with { Thick = 4f, HeadTo = true });
			}

			m.Add(Words(me, "<<< Keep moving >>>", 0x00FF02));
		});
		return new StratScene("P3 Stomp-a-Mole", [bait, ready, Stomp(false), Stomp(true), bang, freeze])
			.Case("First stack", supportsStack ? "Supports" : "DPS")
			.Case("Kefka faces", FacingNames[(int)(facing / 45f)]);
	}

	#endregion
}
