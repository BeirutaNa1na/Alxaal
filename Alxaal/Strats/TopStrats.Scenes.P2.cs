// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P2.
internal static partial class TopStrats
{
	private const uint MidGlitch = 3427;
	private const uint RemoteGlitch = 3428;

	// The game's own PlayStation signs, and the colors Splatoon gives them: in its layouts, and in the script.
	private static readonly string[] Signs = ["\ue04a", "\ue04c", "\ue04d", "\ue04b"];
	private static readonly uint[] SignInks = [0xB30000, 0x0077FF, 0x0CB500, 0xC200C2];
	private static readonly uint[] SpotInks = [0xFF0000, 0x00FFFF, 0x00FF00, 0xFF00FF];

	// NAUR's caster is in the first group, LPDU's physical ranged.
	private static bool FirstGroup(bool na, PartyPosition p) => p is MT or H1 or M1 || p == (na ? R2 : R1);

	// Omega-M in the west, Omega-F in the east, side by side in the middle. Buster: the tanks go away from the party.
	private static Vector2 FirewallSpot(PartyPosition p, bool west, bool buster)
	{
		var (x, z) = p switch
		{
			MT or OT => (3.7f, buster ? -5.9f : -3.5f),
			H1 or H2 => (7.6f, 0.8f),
			M1 or M2 => (6.5f, 3.9f),
			_ => (6f, 5.6f),
		};
		return Off(west ? -x : x, z);
	}

	private static StratScene FirewallScene(bool na, Random random)
	{
		var m = Off(-3f, 0f);
		var f = Off(3f, 0f);
		bool FirstGroup(PartyPosition p) => TopStrats.FirstGroup(na, p);
		var split = new StratStep("Firewall: a group on each boss", p => FirewallSpot(p, FirstGroup(p), false)).Guide("Firewall", p => FirewallWords(FirstGroup(p)));
		var busters = new StratStep("Solar Ray: tanks away from the party", p => FirewallSpot(p, FirstGroup(p), true))
			.Guide("Solar Ray", p => IsTank(p) ? "Buster: away from the party" : FirewallWords(FirstGroup(p)));
		foreach (var step in (StratStep[])[split, busters])
		{
			step.Draw(Marker(StratTone.Boss, m, "M"), Marker(StratTone.Boss, f, "F"));
			step.Hold(p => FirstGroup(p) ? "Hits Omega-M" : "Hits Omega-F");
			foreach (var p in Everyone)
			{
				// It names the one you can't hurt.
				step.Give(p, FirstGroup(p) ? 3500u : 3499u);
			}

			step.Script(Scripts + "MF_Target_Enforcer", (_, _) => { });
		}

		busters.AddOn(StratTone.Danger, MT, 5f);
		busters.AddOn(StratTone.Danger, OT, 5f);
		return new StratScene("P2 Firewall", [split, busters]).Case("You hit", p => FirstGroup(p) ? "Omega-M" : "Omega-F");
	}

	private static string FirewallWords(bool west) => west ? "On Omega-M" : "On Omega-F";

	// Legs: safe in front of and behind her. Staff: a cross. Sword: away from him; shield: close to him. Female: where she stands,
	// he is opposite.
	private static Vector2 CloneSafe(float female, bool sword, bool staff) =>
		staff ? At(female + 225f, sword ? 17f : 10f) : sword ? At(female, 7f) : At(female + 180f, 7f);

	/// <summary>A sign's spot on the arena. Eye: where the Optical Unit is.</summary>
	private static Vector2 SignSpot(bool na, bool far, bool left, int shape, float eye)
	{
		var (x, y) = SynergySpot(na, far, left, shape);
		return Facing(At(eye, 45f), eye + 180f, x, y);
	}

	// The knockback as seen with Omega-F in the north: to the west, or to the south (close tethers) and east (far ones).
	private static Vector2 PushStart(bool left, bool far, float north) => Turn(left ? Off(-2.5f, 0f) : far ? Off(2.5f, 0f) : Off(0f, 2.5f), north);

	/// <summary>13 yalms on from there.</summary>
	private static Vector2 PushThrow(bool left, bool far, float north) => Push(Center, PushStart(left, far, north), 13f);

	private static Vector2 PushEnd(bool left, bool far, float north) => Turn(left ? Off(far ? -19f : -15.5f, 0f) : far ? Off(19f, 0f) : Off(0f, 15.5f), north);

	private static string PushWords(bool swaps, bool left) => $"{(swaps ? "Swap: k" : "K")}nockback {(left ? "left" : "right")}";

	private static StratScene SynergyScene(bool na, Random random)
	{
		var far = random.Flip();
		var sword = random.Flip();
		var staff = random.Flip();

		// The clones stand opposite each other between two of the eight directions, and look at each other.
		var axis = (random.Next(8) * 45f) + 22.5f;
		var female = At(axis, 10f);
		var male = At(axis + 180f, 10f);
		var eye = random.Next(8) * 45f;
		var north = random.Next(8) * 45f;

		var order = SynergyOrder(na);
		var players = random.Shuffled(Everyone);
		int Shape(PartyPosition p) => Array.IndexOf(players, p) / 2;
		PartyPosition Partner(PartyPosition p) => players[Array.IndexOf(players, p) ^ 1];
		bool Left(PartyPosition p) => Array.IndexOf(order, p) < Array.IndexOf(order, Partner(p));
		Vector2 Spot(bool left, int shape) => SignSpot(na, far, left, shape, eye);

		void Debuffs(StratStep step, int seconds)
		{
			step.Hold(p => $"{Shapes[Shape(p)]}, {(far ? "far" : "close")} tether");
			foreach (var p in Everyone)
			{
				step.Give(p, far ? RemoteGlitch : MidGlitch, seconds);
			}

			for (var i = 0; i < Shapes.Length; i++)
			{
				var shape = i;
				step.Layout($"P2 - Playstation Partner {Signs[i]}", (me, m) =>
				{
					if (Shape(me) == shape)
					{
						m.Add(Words(Partner(me), Signs[shape], SignInks[shape], 3f).Led() with { Thick = 4f, Dim = 0f });
					}
				});
			}

			step.Layout("P2 - glitch type reminder", (me, m) => m.Add(far
				? Words(me, "<<< FAR >>>", 0x000000, 1.5f) with { Paper = 0xFF0000, Dim = 1f }
				: Words(me, ">>> CLOSE <<<", 0x000000, 1.5f) with { Paper = 0x0AFF00, Dim = 1f }));
		}

		void ScriptSpots(PartyPosition me, List<StratMark> m)
		{
			foreach (var left in (bool[])[true, false])
			{
				for (var shape = 0; shape < Shapes.Length; shape++)
				{
					var mark = Ring(SpotInks[shape], Spot(left, shape), 1f, Signs[shape]) with { Ink = SpotInks[shape], Size = 2f, Thick = 5f, Dim = 0f, Fill = far ? Filled : 0f };
					m.Add(Shape(me) == shape && Left(me) == left ? mark.Led() with { Color = GreenRed, Thick = 15f } : mark);
				}
			}
		}

		var safe = CloneSafe(axis, sword, staff);
		var clones = new StratStep($"{(sword ? "Sword" : "Shield")} and {(staff ? "staff" : "legs")}", _ => safe).Guide("Clones", "Safe here");
		Debuffs(clones, 20);
		clones.Draw(sword ? Circle(StratTone.Danger, male, 10f) : Donut(StratTone.Danger, male, 10f, 40f));
		if (staff)
		{
			clones.Draw(Line(StratTone.Danger, At(axis, 30f), At(axis + 180f, 30f), 5f));
			clones.Draw(Line(StratTone.Danger, female + (At(axis + 90f, 30f) - Center), female + (At(axis - 90f, 30f) - Center), 5f));
		}
		else
		{
			foreach (var side in (float[])[90f, -90f])
			{
				clones.Draw(Line(StratTone.Danger, At(axis, 30f) + (At(axis + side, 16f) - Center), At(axis + 180f, 30f) + (At(axis + side, 16f) - Center), 12f));
			}
		}

		clones.Draw(Marker(StratTone.Boss, male, "M"), Marker(StratTone.Boss, female, "F"));
		clones.Layout("P2 - M/F clones attacks", (_, m) =>
		{
			m.Add(sword ? Ring(0xFF0000, male, 10.2f) with { Fill = 0.47f, Thick = 3f } : Band(0xFF0000, male, 10f, 30f) with { Thick = 4f, Fill = Filled });
			if (staff)
			{
				m.Add(Strip(0xFF0000, At(axis, 50f), At(axis + 180f, 30f), 5.2f, 0.39f));
				m.Add(Strip(0xFF0000, female + (At(axis + 90f, 40f) - Center), female + (At(axis - 90f, 40f) - Center), 5.2f, 0.39f));
			}
			else
			{
				foreach (var side in (float[])[90f, -90f])
				{
					m.Add(Strip(0xFF0000, At(axis, 50f) + (At(axis + side, 16f) - Center), At(axis + 180f, 30f) + (At(axis + side, 16f) - Center), 12f, 0.39f));
				}
			}
		});
		clones.Layout("P2 - Playstation Extender", (_, m) =>
		{
			foreach (var p in Everyone)
			{
				m.Add(Words(p, Signs[Shape(p)], SignInks[Shape(p)], 3f) with { Dim = 0f });
			}
		});

		// Its spots for the signs are up already, where the sword or the staff hits.
		clones.Aside(Scripts + "Party_Synergy").Script(Scripts + "Party_Synergy", ScriptSpots);

		var spread = new StratStep($"Your sign's spot, eye {Around[(int)(eye / 45f)]}", p => Spot(Left(p), Shape(p))).Guide("Signs", p => $"Your sign, {(Left(p) ? "left" : "right")}");
		Debuffs(spread, 13);
		spread.Draw(Line(StratTone.Danger, At(eye, 21f), At(eye + 180f, 21f), 8f), Marker(StratTone.Boss, At(eye, 21f), "Eye"));
		foreach (var p in Everyone)
		{
			spread.AddOn(StratTone.Spread, p, 7f);
		}

		spread.Script(Scripts + "Party_Synergy", ScriptSpots);
		spread.Layout("P2 - Optmized Fire III", (me, m) => m.Add(Ring(0xE1FF00, me, 7f) with { Fill = 0.27f }));
		spread.Layout("P2 Optical unit finder - line", (_, m) =>
		{
			m.Add(Strip(0x00FFFF, At(eye, 10f), At(eye + 180f, 20f), 8f, 0.31f) with { Thick = 5f, Text = "EYE", Ink = 0x000000, Size = 7f, Dim = 0f });
			m.Add(Strip(0xFF0000, At(eye, 45f), At(eye, 10f), 8f, 0.31f) with { Thick = 5f, Text = "EYE", Ink = 0x000000, Size = 7f, Dim = 0f });
		});

		// Both stacks on one side: one of them changes places with the player who has the same sign.
		var stacks = random.Shuffled(Everyone)[..2];
		var swap = Left(stacks[0]) == Left(stacks[1]);
		Array.Sort(stacks, (a, b) => Vector2.Distance(At(eye, 45f), spread.Spots[a]).CompareTo(Vector2.Distance(At(eye, 45f), spread.Spots[b])));
		var swapper = stacks[na ? 0 : 1];
		bool Swaps(PartyPosition p) => swap && (p == swapper || p == Partner(swapper));
		bool GoesLeft(PartyPosition p) => Left(p) != Swaps(p);

		var blades = new List<StratShape> { Circle(StratTone.Danger, At(north, 13f), 10f) };
		foreach (var turn in (float[])[45f, 135f, 225f, 315f])
		{
			blades.Add(Circle(StratTone.Danger, At(north + turn, 13f), 10f));
		}

		var push = new StratStep(swap ? $"{stacks[na ? 0 : 1]} and {Partner(swapper)} swap, then the knockback" : "No swap, then the knockback", p => PushStart(GoesLeft(p), far, north))
			.Guide("Knockback", p => PushWords(Swaps(p), GoesLeft(p)))
			.Throw(p => PushThrow(GoesLeft(p), far, north));
		push.Draw(Arrow(StratTone.Shown, Center, Turn(Off(-13f, 0f), north)), Arrow(StratTone.Shown, Center, Turn(far ? Off(13f, 0f) : Off(0f, 13f), north)));
		var end = new StratStep(far ? "Stacks at the wall" : "Stacks", p => PushEnd(GoesLeft(p), far, north)).Guide("Stacks", "Stack");
		end.Draw([.. blades]);
		foreach (var step in (StratStep[])[push, end])
		{
			Debuffs(step, step == push ? 6 : 2);
			step.Draw(Marker(StratTone.Boss, At(north, 13f), "F"));
			foreach (var turn in (float[])[45f, 135f, 225f, 315f])
			{
				step.Draw(Marker(StratTone.Boss, At(north + turn, 13f), "M"));
			}

			foreach (var p in stacks)
			{
				step.Has[p] = $"Stack, {step.Has[p]}";
				if (step == end)
				{
					step.AddOn(StratTone.Stack, p, 6f);
				}
			}

			step.Script(Scripts + "Party_Synergy", (me, m) =>
			{
				if (Swaps(me))
				{
					m.Add(Banner(($"Stack swap position!\n\n  {swapper} \n  {Partner(swapper)}\n Go {(GoesLeft(me) ? "Left" : "Right")}", 0xFF0000)));
				}

				var male = At(north, 13f);
				var left = Ring(0xFB00FF, Facing(male, north + 180f, 2.5f, 13f), 1f, "Left") with { Ink = 0xFB00FF, Thick = 5f, Fill = 0.39f, Dim = 1f };
				var right = Ring(0xFFFF00, far ? Facing(male, north + 180f, -2.5f, 13f) : Facing(male, north + 180f, 0f, 15.5f), 1f, "Right") with { Ink = 0xFFF100, Thick = 5f, Fill = Filled, Dim = 1f };
				m.Add(GoesLeft(me) ? left.Led() with { Color = GreenRed, Thick = 15f } : left);
				m.Add(GoesLeft(me) ? right : right.Led() with { Color = GreenRed, Thick = 15f });
			});
			step.Layout(far ? "P2 - KB spots far" : "P2 - KB spots close", (_, m) =>
			{
				var male = At(north, 13f);
				m.Add(Ring(0xFF0000, Facing(male, north + 180f, 2.5f, 13f), 1f, "Left") with { Ink = 0xFF0000, Thick = 5f, Dim = 1f });
				m.Add(Ring(0xFFFF00, far ? Facing(male, north + 180f, -2.5f, 13f) : Facing(male, north + 180f, 0f, 15.5f), 1f, "Right") with { Ink = 0xFFF100, Thick = 5f, Dim = 1f });
			});
			step.Layout("P2 - Omega-M aoe", (_, m) =>
			{
				foreach (var turn in (float[])[45f, 135f, 225f, 315f])
				{
					m.Add(Ring(0xFF9400, At(north + turn, 13f), 10f) with { Fill = 0.31f, Thick = 5f });
				}

				m.Add(Ring(0xFF0000, At(north, 13f), 10f, "NORTH") with { Fill = 0.39f, Thick = 5f, Ink = 0xFF0000, Size = 3f, Dim = 1f });
			});
		}

		return new StratScene("P2 Party Synergy", [clones, spread, push, end])
			.Case("Tether", far ? "Far" : "Close")
			.Case("Your sign", p => Shapes[Shape(p)])
			.Case("Your side", p => Left(p) ? "Left" : "Right")
			.Case("Omega-M", sword ? "Sword" : "Shield")
			.Case("Omega-F", staff ? "Staff" : "Legs")
			.Case("Stacks", swap ? "On one side" : "One on each side")
			.Case("You", p => Swaps(p) ? "You swap" : stacks.Contains(p) ? "Stack, no swap" : "No swap");
	}

	// Everyone baits the line there.
	private static Vector2 ArrowBait(bool na) => na ? Off(-2.8f, 5.7f) : Off(0f, 6.5f);

	// Clockwise of the clone at the wall, so that its cone goes past the middle.
	private static Vector2 BladeSpot(float clone) => At(clone + 27f, 19f);

	/// <summary>The same, and a little to the side when the baited line would go through there.</summary>
	private static Vector2 BladeSpot(float clone, Vector2 archer, float line) => Nearest(BladeSpot(clone), at => OutOfLine(at, archer, line), 19.5f);

	private static bool OutOfLine(Vector2 at, Vector2 archer, float line)
	{
		var (away, along) = (at - archer, At(line, 1f) - Center);
		return MathF.Abs((away.X * along.Y) - (away.Y * along.X)) >= 5.6f;
	}

	/// <summary>Out of the baited line, as close to the middle as it gets, and out of the two cones.</summary>
	private static Vector2 ArrowDodge(Vector2 archer, float line, float clone) =>
		Nearest(Center, at => OutOfLine(at, archer, line) && OutOfCone(at, clone) && OutOfCone(at, clone + 180f), 17f);

	private static bool OutOfCone(Vector2 at, float clone) =>
		MathF.Abs(Apart(Bearing(At(clone, 22f), at), Bearing(At(clone, 22f), BladeSpot(clone)))) >= 46.5f;

	/// <summary>Beyond Defense. Hit: null before it, then whether it hit you (as a tank).</summary>
	// Tank: the main tank's clone of the step before. Each tank takes the side their own one was on.
	private static Vector2 ShieldSpot(PartyPosition p, float shield, float tank, bool? hit)
	{
		var side = Apart(tank + (p == MT ? 0f : 180f), shield) < 0f ? -1f : 1f;
		return hit switch
		{
			null => IsTank(p) ? At(shield + (side * 35f), 8f) : At(shield + 180f, 1f),
			true => At(shield + (side * 110f), 9f),
			_ => At(shield, 1f),
		};
	}

	private static string ShieldWords(PartyPosition p, bool? hit) => hit switch
	{
		null => IsTank(p) ? "In front of the shield" : "Behind the tanks",
		true => "Stay out of the stack",
		_ => "Stack",
	};

	private static StratScene LimitlessScene(bool na, Random random)
	{
		// Two clones on opposite intercardinals, outside of the floor; the northern one is the main tank's.
		var ends = random.Flip() ? (OT: 225f, MT: 45f) : (OT: 135f, MT: 315f);
		var archer = At(random.Next(12) * 30f, 22f);
		var shield = random.Next(12) * 30f;
		var hit = random.Flip() ? MT : OT;
		var other = hit == MT ? OT : MT;
		var first = random.Shuffled(Everyone)[..2];
		var flares = random.Shuffled(H1, H2, M1, M2, R1, R2)[..3];
		var bait = ArrowBait(na);
		var end = archer + (Vector2.Normalize(bait - archer) * 44f);
		var dodge = ArrowDodge(archer, Bearing(archer, bait), ends.MT);

		void Clones(StratStep step, bool arrow)
		{
			step.Draw(Marker(StratTone.Boss, At(ends.MT, 22f), "M"), Marker(StratTone.Boss, At(ends.OT, 22f), "M"));
			if (arrow)
			{
				step.Draw(Line(StratTone.Danger, archer, end, 5f) with { When = step.Title.StartsWith("Bait", StringComparison.Ordinal) ? StratWhen.After : StratWhen.Always });
				step.Layout("P2 Optimized Sagittarius Arrow", (_, m) => m.Add(Strip(0xFFFF00, archer, end, 5f, 0.31f)));
			}

			step.Draw(Marker(StratTone.Boss, archer, "M"));
		}

		void Tethers(StratStep step, PartyPosition mt, PartyPosition ot)
		{
			foreach (var (from, p) in ((float, PartyPosition)[])[(ends.MT, mt), (ends.OT, ot)])
			{
				var clone = At(from, 22f);
				step.Tether(clone, p);
				step.Draw(Cone(StratTone.Danger, clone, step.Spots[p], 90f));
			}

			step.Script(Scripts + "Limitless_Synergy", (_, m) =>
			{
				foreach (var (from, p) in ((float, PartyPosition)[])[(ends.MT, mt), (ends.OT, ot)])
				{
					m.Add(Wedge(0xFF8000, At(from, 22f), Bearing(At(from, 22f), step.Spots[p]), 90f, 40f, 0.5f) with { Thick = 5f });
				}
			});
		}

		var stack = new StratStep($"Bait the line {(na ? "a little southwest" : "south")} of the middle", _ => bait).Guide("Bait", static p => IsTank(p) ? "Bait, then a tether" : "Bait the line");
		Tethers(stack, first[0], first[1]);
		Clones(stack, true);

		var cleaves = new StratStep("Tanks take the tethers and point them clockwise at the wall", p => p switch
		{
			MT => BladeSpot(ends.MT, archer, Bearing(archer, bait)),
			OT => BladeSpot(ends.OT, archer, Bearing(archer, bait)),
			_ => dodge,
		}).Guide("Tethers", static p => IsTank(p) ? "Take the tether" : "Out of the line and the cones");
		Tethers(cleaves, MT, OT);
		Clones(cleaves, true);

		var knight = At(shield, 13f);
		var jump = new StratStep("Beyond Defense: tanks in front of the shield, party in the middle", p => ShieldSpot(p, shield, ends.MT, null)).Guide("Shield", static p => ShieldWords(p, null));
		jump.Draw(Marker(StratTone.Boss, knight, "M"));
		jump.AddOn(StratTone.Spread, hit, 5f);
		var pitch = new StratStep($"Pile Pitch: {hit} stays out, {other} joins the stack", p => ShieldSpot(p, shield, ends.MT, p == hit)).Guide("Pile Pitch", p => ShieldWords(p, p == hit));
		pitch.Draw(Marker(StratTone.Boss, knight, "M"));
		pitch.AddOn(StratTone.Stack, other, 6f);
		foreach (var step in (StratStep[])[jump, pitch])
		{
			step.Hold(p => flares.Contains(p) ? "Flare" : null);

			// The script stops at the tethers.
			step.Script(Scripts + "Limitless_Synergy", (_, _) => { });
		}

		pitch.Has[hit] = "Hit by Beyond Defense";
		return new StratScene("P2 Limitless Synergy", [stack, cleaves, jump, pitch])
			.Case("Tethers", ends.MT == 45f ? "Northeast and southwest" : "Northwest and southeast")
			.Case("Shield clone", Around[(int)MathF.Round(shield / 45f) % 8])
			.Case("Beyond Defense on", hit.ToString())
			.Case("You", p => flares.Contains(p) ? "Flare" : p == hit ? "Hit by Beyond Defense" : "Nothing");
	}
}
