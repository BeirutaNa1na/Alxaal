// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P6.
internal static partial class TopStrats
{
	private const uint MagicNumber = 3532;

	// The spots of the script, from the north clockwise.
	private static readonly Vector2[] ScriptClock = [new(100f, 87f), new(109f, 91f), new(113f, 100f), new(109f, 109f), new(100f, 112.5f), new(91f, 109f), new(87f, 100f), new(91f, 91f)];

	// Where everyone stands for Cosmo Meteor, from the north clockwise.
	private static readonly Vector2[] MeteorSpots = [Off(0f, -15.5f), Off(10f, -10f), Off(12.5f, 0f), Off(10f, 10f), Off(0f, 14f), Off(-10.5f, 10.5f), Off(-12f, 0f), Off(-10.5f, -10.5f)];

	private static readonly PartyPosition[] NonTanks = [H1, H2, M1, M2, R1, R2];

	private static StratMark ClockSpot(int place) => Ring(0x48FF00, ScriptClock[place], 0.3f).Led() with { Thick = 3f };

	// Where to stand on the way to a corner, hit by hit. In: the cross through the middle goes off first.
	private static float[] ArrowSpots(bool inFirst) => inFirst ? [6.5f, 3.5f, 3.5f, 11.5f, 11.5f, 11.5f, 8.5f, 8.5f] : [8.5f, 11.5f, 11.5f, 8.5f, 11.5f, 8.5f, 8.5f];

	private static string[] ArrowWords(bool inFirst) => inFirst ? ["Next to the cross", "In", "Wait", "Out", "Wait", "Wait", "In", "Done"] : ["Next to the sides", "Out", "Wait", "In", "Out", "In", "Done"];

	// The party stays in one corner. The tanks are on their way to their spots for the dive as soon as the last lines let them:
	// NAUR's start in the corners next to it, LPDU's with the party.
	private static Vector2 ArrowSpot(bool na, PartyPosition p, bool inFirst, int hit)
	{
		var spot = ArrowSpots(inFirst)[hit];
		if (!IsTank(p))
		{
			return Off(na ? -spot : spot, spot);
		}

		var (near, far) = (inFirst, hit) switch
		{
			(true, 3) => (6.5f, 8.5f),
			(true, 4) => (6.5f, 11.5f),
			(true, 5) => (3f, 12f),
			(false, 4) => (3.5f, 11.5f),
			(true, > 5) or (false, > 4) => (0f, 8.5f),
			_ => (spot, spot),
		};
		return p == OT ? Off(far, near) : na ? Off(-near, -far) : Off(near, far);
	}

	private static StratScene ArrowScene(bool na, Random random)
	{
		// The first one in one corner. In: the cross through the middle goes off first; out: the four sides.
		var inFirst = random.Flip();

		// Yalms from the middle lines the hits are centered on, how far they reach to each side, and where you stand.
		(float At, float Half)[][] pulses = inFirst
			? [[(0f, 5f)], [(7.5f, 2.5f), (15f, 5f)], [(12.5f, 2.5f), (7.5f, 2.5f)], [(17.5f, 2.5f), (2.5f, 2.5f)], [(2.5f, 2.5f)], [(7.5f, 2.5f)], [(12.5f, 2.5f)], [(17.5f, 2.5f)]]
			: [[(15f, 5f)], [(0f, 5f), (7.5f, 2.5f)], [(2.5f, 2.5f), (7.5f, 2.5f)], [(2.5f, 2.5f), (12.5f, 2.5f)], [(7.5f, 2.5f), (17.5f, 2.5f)], [(12.5f, 2.5f)], [(17.5f, 2.5f)]];
		var words = ArrowWords(inFirst);
		var steps = new List<StratStep>();
		for (var i = 0; i < pulses.Length; i++)
		{
			var pulse = i;
			var step = new StratStep(words[i], p => ArrowSpot(na, p, inFirst, pulse)).Guide($"Hit {i + 1}", words[i]);
			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
			foreach (var (at, half) in pulses[i])
			{
				foreach (var side in at == 0f ? (float[])[1f] : [1f, -1f])
				{
					step.Draw(Line(StratTone.Danger, Off(at * side, -20f), Off(at * side, 20f), half), Line(StratTone.Danger, Off(-20f, at * side), Off(20f, at * side), half));
				}
			}

			// It starts with the second hit, and leaves out what still has its orange telegraph.
			step.Script(Scripts + "Exasquares", (_, m) =>
			{
				if (pulse == 0)
				{
					return;
				}

				foreach (var (at, half) in pulses[pulse])
				{
					if (pulse == 1 && half > 3f)
					{
						continue;
					}

					foreach (var side in (float[])[1f, -1f])
					{
						m.Add(Strip(0xFF0000, Off(at * side, -20f), Off(at * side, 20f), half));
						m.Add(Strip(0xFF0000, Off(-20f, at * side), Off(20f, at * side), half));
					}
				}
			});
			steps.Add(step);
		}

		return new StratScene("P6 Cosmo Arrow", steps).Case("Pattern", inFirst ? "In first (cross)" : "Out first (sides)");
	}

	// After the first arrows: the party stays in its corner, the tanks go to the other sides. Autos: the two after the dive.
	private static Vector2 DiveSpot(bool na, PartyPosition p, bool autos) => p switch
	{
		MT => At(na || autos ? 0f : 315f, na && autos ? 8.5f : 6.5f),
		OT => At(na ? autos ? 112f : 95f : autos ? 74f : 45f, autos ? 15f : 7f),
		_ => !na && autos ? At(152f, 9f) : At(na ? 225f : 135f, autos ? 10.5f : 12f),
	};

	/// <summary>The second time: party is where the others are, clockwise from north.</summary>
	private static Vector2 DiveAgain(PartyPosition p, float party) => p switch
	{
		MT => At(party + 125f, 6f),
		OT => At(party + 245f, 6f),
		_ => At(party, 12.5f),
	};

	private static string DiveWords(PartyPosition p) => IsTank(p) ? "Close, apart from all" : "Stack";

	private static StratScene DiveScene(bool na, Random random)
	{
		var hit = random.Shuffled(NonTanks)[0];
		var dive = new StratStep("Tanks close to it and apart, party stacks behind", p => DiveSpot(na, p, false)).Guide("First", DiveWords);
		var wind = new StratStep("Two autos: main tank close, off tank far away", p => DiveSpot(na, p, true))
			.Guide("Autos", static p => p switch { MT => "Auto: stay close", OT => "Auto: farthest away", _ => "Between the tanks' spots" });

		// After the second puddles, wherever those ended.
		var party = random.Next(8) * 45f;
		var second = new StratStep("Second time, after the puddles: tanks left and right, melee limit break", p => DiveAgain(p, party)).Guide("Second", DiveWords);
		foreach (var step in (StratStep[])[dive, second])
		{
			step.AddOn(StratTone.Danger, MT, 8f);
			step.AddOn(StratTone.Danger, OT, 8f);
			step.AddOn(StratTone.Stack, hit, 6f);
			step.Script(Scripts + "P6_MultiScript", (_, m) =>
			{
				m.Add(Ring(0xFF0000, MT, 8f) with { Fill = 0.5f });
				m.Add(Ring(0xFF0000, OT, 8f) with { Fill = 0.5f });
				m.Add(Ring(0x57FF00, NonTanks[0], 6f) with { Fill = 0.5f });
			});
		}

		wind.AddOn(StratTone.Danger, MT, 5f);
		wind.AddOn(StratTone.Danger, OT, 5f);
		wind.Script(Scripts + "P6_MultiScript", (_, m) =>
		{
			m.Add(Ring(0xFF0000, MT, 5f) with { Fill = 0.4f });
			m.Add(Ring(0xFF0000, OT, 5f) with { Fill = 0.4f });
		});
		foreach (var step in (StratStep[])[dive, wind, second])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
		}

		return new StratScene("P6 Cosmo Dive", [dive, wind, second]);
	}

	// The puddles as seen from the free marker: how far around, in the direction the flares go, and from the middle.
	private static readonly (float Bearing, float Radius)[] Puddles = [(0f, 0f), (0f, 6.3f), (0f, 15f), (23f, 17f), (55f, 16f), (88f, 15f)];

	// One more than there are: on in the same direction, so the last one lands behind you.
	private static Vector2 PuddleSpot(float free, float turn, int puddle) =>
		puddle < Puddles.Length ? At(free + (turn * Puddles[puddle].Bearing), Puddles[puddle].Radius) : At(free + (turn * 125f), 14f);

	private static Vector2 ClockAt(bool na, PartyPosition p) => At(Array.IndexOf(ProteanOrder(na), p) * 45f, 11.5f);

	private static StratScene FlareScene(bool na, Random random)
	{
		// Four exaflares from the wall, one after the other, each at the next marker. The free marker is on the other side of the first.
		var start = random.Next(8);
		var turn = random.Flip() ? 1f : -1f;
		var free = (start * 45f) - (turn * 45f);
		float Source(int flare) => (start * 45f) + (turn * flare * 45f);
		float[] delays = [0f, 1.025f, 2.005f, 3.03f];
		string[] words = ["First puddle in the middle", "Toward the free marker", "To the wall", "Along the wall toward the first flare", "Along the wall", "The last one"];
		Vector2 Drop(int puddle) => PuddleSpot(free, turn, puddle);

		// When a flare's hit lands: the first after the cast, then one every second, 8 yalms further.
		static float Lands(float delay, int hit) => delay + 11.995f + (hit == 0 ? 0f : 1.114f + ((hit - 1) * 0.998f));
		var clock = ProteanOrder(na);
		var steps = new List<StratStep>();
		for (var i = 0; i <= Puddles.Length; i++)
		{
			var puddle = i;
			var now = 10.033f + (puddle * 2.005f);
			var step = i < Puddles.Length
				? new StratStep(words[i], _ => Drop(puddle)).Guide($"Puddle {i + 1}", $"Puddle {i + 1}")
				: new StratStep("To your spot for Wave Cannon", p => ClockAt(na, p)).Guide("Clock", "Your spot for the beams");
			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
			for (var flare = 0; flare < delays.Length; flare++)
			{
				step.Draw(Arrow(StratTone.Shown, At(Source(flare), 19f), At(Source(flare), 13f)));
				for (var hit = 0; hit < 7; hit++)
				{
					var lands = Lands(delays[flare], hit);
					if (lands > now - 0.6f && lands <= now + 0.6f && Vector2.Distance(At(Source(flare), 24f - (8f * hit)), Center) < 26f)
					{
						step.Draw(Circle(StratTone.Danger, FlareAt(flare, hit), 8f));
					}
				}
			}

			// Dropped two seconds ago, off in one.
			if (puddle > 0)
			{
				step.Draw(Circle(StratTone.Danger, Drop(puddle - 1), 6f) with { When = i < Puddles.Length ? StratWhen.Always : StratWhen.Before });
			}

			for (var n = 0; n < 7; n++)
			{
				var hit = n;
				var from = hit < 2 ? 0f : 11.5f + ((hit - 2) * 1f);
				var until = 12.5f + hit;
				step.Layout($"P6 Exaflares {hit + 1}", (_, m) =>
				{
					for (var flare = 0; flare < delays.Length; flare++)
					{
						if (now >= delays[flare] + from && now < delays[flare] + until)
						{
							m.Add(Ring(0xFF0000, FlareAt(flare, hit), 8f) with { Fill = 0.27f });
						}
					}
				});
			}

			step.Layout("P6 Exaflares First flare indicator", (_, m) =>
			{
				if (now < 12.5f)
				{
					m.Add(Ring(0xFF0000, FlareAt(0, 0), 8f, "!!! First Exaflare !!!") with { Fill = 0.27f, Thick = 4f, Ink = 0xFF0000, Size = 2f, Dim = 1f });
				}
			});
			step.Script(Scripts + "P6_MultiScript", (me, m) =>
			{
				if (puddle < Puddles.Length)
				{
					m.Add(Words(me, puddle.ToString(), 0x35FF00, 3f) with { Dim = 0.79f });
				}

				if (puddle >= Puddles.Length - 1)
				{
					m.Add(ClockSpot(Array.IndexOf(clock, me)));
				}
			});
			steps.Add(step);
		}

		return new StratScene("P6 Unlimited Wave Cannon", steps)
			.Case("First flare", Around[start])
			.Case("They go", turn > 0f ? "Clockwise" : "Counterclockwise")
			.Case("Free marker", Around[(int)MathF.Round((free + 360f) / 45f) % 8]);

		Vector2 FlareAt(int flare, int hit) => At(Source(flare), 24f - (8f * hit));
	}

	// The tankbuster hits the two closest: everyone else stays well behind the tanks.
	private static Vector2 CannonStack(PartyPosition p) => p switch
	{
		MT => Off(0f, 5.4f),
		OT => Off(0f, 7f),
		_ => Off(((Array.IndexOf(NonTanks, p) % 3) - 1) * 0.5f, 10.9f + (Array.IndexOf(NonTanks, p) * 0.25f)),
	};

	private static string CannonWords(PartyPosition p) => IsTank(p) ? "Stack, in front" : "Stack behind the tanks";

	// The second arrows are the same in all four corners, so everyone goes to the one next to their own beam.
	private static (float X, float Z) CannonSide(bool na, PartyPosition p) => p switch
	{
		MT => (na ? 1f : -1f, -1f),
		OT => (1f, na ? 1f : -1f),
		H1 => (-1f, na ? -1f : 1f),
		H2 or M2 => (1f, 1f),
		M1 => (-1f, 1f),
		R1 => (na ? 1f : -1f, -1f),
		_ => (na ? -1f : 1f, -1f),
	};

	private static Vector2 CannonCorner(bool na, PartyPosition p, float spot)
	{
		var (x, z) = CannonSide(na, p);
		return Off(x * spot, z * spot);
	}

	/// <summary>The same, already on the way to your beam where the arrows leave room for it.</summary>
	private static Vector2 CannonCorner(bool na, PartyPosition p, bool inFirst, int hit)
	{
		var (x, z) = CannonSide(na, p);
		if (hit < 3 || (na && p is M1 or M2 or R1 or R2))
		{
			return CannonCorner(na, p, ArrowSpots(inFirst)[hit]);
		}

		var along = na ? Array.IndexOf(ProteanOrder(na), p) % 4 == 0 : p is MT or OT or H1 or H2;
		var far = inFirst ? 12f : 9f;
		return along ? Off(x * 6f, z * far) : Off(x * far, z * 6f);
	}

	// NAUR has the same beams as the first time, LPDU's partners split up on both sides of their corner. Spot: how far the arrows
	// let you out.
	private static Vector2 CannonAgain(bool na, PartyPosition p, float spot)
	{
		var (x, z) = CannonSide(na, p);
		if (na)
		{
			return p is M1 or M2 or R1 or R2 ? Off(x * spot, z * spot) : At(Array.IndexOf(ProteanOrder(na), p) * 45f, spot);
		}

		return p is MT or OT or H1 or H2 ? Off(x * 3.7f, z * spot) : Off(x * spot, z * 3.7f);
	}

	private static StratScene CannonScene(bool na, Random random)
	{
		var clock = ProteanOrder(na);
		int Place(PartyPosition p) => Array.IndexOf(clock, p);
		var shot = random.Shuffled(NonTanks)[0];
		var lines = new StratStep("Your spot: four beams, then the other four", p => ClockAt(na, p)).Guide("Beams", "Your beam");
		var stack = new StratStep("Stack in the south, tanks in front", CannonStack).Guide("Stack", CannonWords);
		var again = new StratStep(na ? "Second time, during the last arrows: the same spots" : "Second time, during the last arrows: partners on both sides of their corner",
			p => CannonAgain(na, p, 8.5f)).Guide("Again", "Your beam");
		var corners = new StratStep("Second arrows: to the corner next to your beam", p => CannonCorner(na, p, 8.5f)).Guide("Corners", "Your corner for the arrows");
		foreach (var step in (StratStep[])[lines, again])
		{
			foreach (var p in Everyone)
			{
				step.Draw(Line(StratTone.Spread, Center, At(Bearing(Center, step.Spots[p]), 20f), na || step == lines ? 4f : 3f) with { On = null });
			}

			step.Script(Scripts + "P6_MultiScript", (me, m) =>
			{
				foreach (var p in Everyone)
				{
					m.Add(Strip(0xFF0000, Center, Center, 4f, 0.5f) with { Toward = p });
				}

				if (step == lines)
				{
					m.Add(ClockSpot(Place(me)));
				}
			});
		}

		stack.Draw(Line(StratTone.Stack, Center, Off(0f, 20f), 4f));
		stack.Has[shot] = "Targeted";
		stack.Script(Scripts + "P6_MultiScript", (_, m) => m.Add(Strip(0xFF0000, Center, Off(0f, 20f), 4f, 0.5f)));
		foreach (var step in (StratStep[])[lines, stack, corners, again])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
		}

		return new StratScene("P6 Wave Cannon", [lines, stack, corners, again]).Case("Your spot", p => Around[Place(p)]);
	}

	/// <summary>Flares go to the walls, clockwise in the order of the lineup; the others stack where the physical ranged is stuck in the limit break.</summary>
	private static Vector2 MeteorEnd(bool na, PartyPosition p, PartyPosition[] flares)
	{
		var north = !flares.Contains(R1);
		if (!flares.Contains(p))
		{
			return north ? Off(0f, -15f) : Off(0f, 14.5f);
		}

		var order = MeteorOrder(na);
		var place = Array.FindAll(flares, f => Array.IndexOf(order, f) < Array.IndexOf(order, p)).Length;
		return At((north ? (float[])[90f, 180f, 270f] : [0f, 90f, 270f])[place], 18.5f);
	}

	private static StratScene MeteorScene(bool na, Random random)
	{
		var order = MeteorOrder(na);
		int Place(PartyPosition p) => Array.IndexOf(order, p);
		var flares = random.Shuffled(Everyone)[..3];
		Array.Sort(flares, (a, b) => Place(a).CompareTo(Place(b)));

		// The physical ranged is stuck in its limit break: the party goes there, or south when that one has a flare.
		var north = !flares.Contains(R1);
		float[] cardinals = north ? [90f, 180f, 270f] : [0f, 90f, 270f];
		float Cardinal(PartyPosition p) => cardinals[Array.IndexOf(flares, p)];
		var healer = random.Flip() ? H1 : H2;

		var bait = new StratStep("Everyone in the middle for the puddles", _ => Center).Guide("Bait", "Bait the puddles");
		var spread = new StratStep("To your spot: caster limit break, two hits on everyone", p => MeteorSpots[Place(p)]).Guide("Spread", "Spread here");
		var again = new StratStep("Physical ranged limit break from the north, a healer in the middle", p => p == healer ? Center : MeteorSpots[Place(p)]).Guide("Again", p => p == healer ? null : "Stay spread").Rest(p => p == healer);
		var split = new StratStep($"Flares to the wall, the others stack {(north ? "north" : "south")}", p => MeteorEnd(na, p, flares)).Guide("Flares", p => flares.Contains(p) ? "Flare: to the wall" : "Stack");
		foreach (var step in (StratStep[])[spread, again])
		{
			step.Draw(Marker(StratTone.Object, At(90f, 18f), "Meteor"), Marker(StratTone.Object, At(270f, 18f), "Meteor"));
			foreach (var p in Everyone)
			{
				step.AddOn(StratTone.Spread, p, 5f);
			}
		}

		spread.Draw(Circle(StratTone.Danger, Center, 10f) with { When = StratWhen.Before });
		foreach (var step in (StratStep[])[bait, spread, again])
		{
			step.Script(Scripts + "P6_MultiScript", (me, m) =>
			{
				foreach (var p in Everyone)
				{
					m.Add(Ring(0xFF0000, p, 5f) with { Fill = 0.15f });
				}

				m.Add(ClockSpot(Place(me)));
			});
		}

		foreach (var p in flares)
		{
			split.Has[p] = "Flare";
			split.AddOn(StratTone.Danger, p, 8f);
		}

		split.Draw(Circle(StratTone.Stack, north ? Off(0f, -15f) : Off(0f, 14.5f), 6f));
		split.Script(Scripts + "Cosmo_Meteor_Adjuster", (me, m) =>
		{
			var at = !flares.Contains(me) ? north ? new Vector2(100f, 85.32f) : new Vector2(100f, 115.1f) : Cardinal(me) switch
			{
				0f => new Vector2(100f, 80.36f),
				90f => new Vector2(119.46f, 99.96f),
				180f => new Vector2(100f, 119.56f),
				_ => new Vector2(80.56f, 99.96f),
			};
			m.Add(Ring(GreenRed, at, 0.3f).Led() with { Thick = 15f });
		});
		foreach (var step in (StratStep[])[bait, spread, again, split])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
		}

		return new StratScene("P6 Cosmo Meteor", [bait, spread, again, split])
			.Case("Your spot", p => Around[Place(p)])
			.Case("You", p => flares.Contains(p) ? $"Flare, {Around[(int)(Cardinal(p) / 45f)]}" : "No flare")
			.Case("Stack", north ? "North" : "South");
	}

	private static StratScene NumberScene(Random random)
	{
		var first = random.Flip() ? MT : OT;
		var healer = random.Flip() ? H1 : H2;
		var steps = new List<StratStep>();
		for (var i = 0; i < 2; i++)
		{
			var tank = i == 0 ? first : first == MT ? OT : MT;
			var heals = i == 0 ? healer : healer == H1 ? H2 : H1;
			var hit = new StratStep($"{(i == 0 ? "First" : "Second")} Magic Number: a tank's limit break", p => At(180f, 3f)).Rest();
			hit.Has[tank] = "Limit break";
			hit.Script(Scripts + "P6_MultiScript", (me, m) =>
			{
				if (IsTank(me))
				{
					m.Add(Reminder(me));
				}
			});
			var heal = new StratStep("A healer's limit break takes the debuff off", p => At(180f, 3f)).Rest();
			heal.Has[heals] = "Limit break";
			foreach (var p in Everyone)
			{
				heal.Give(p, MagicNumber, 6);
			}

			heal.Script(Scripts + "P6_MultiScript", (me, m) =>
			{
				if (IsHealer(me))
				{
					m.Add(Reminder(me));
				}
			});
			steps.Add(hit);
			steps.Add(heal);
		}

		foreach (var step in steps)
		{
			step.Draw(Marker(StratTone.Boss, Center, "Omega"));
		}

		return new StratScene("P6 Magic Number", steps);

		static StratMark Reminder(PartyPosition me) => Words(me, "LB", 0x35FF00, 5f) with { Dim = 0.79f };
	}
}
