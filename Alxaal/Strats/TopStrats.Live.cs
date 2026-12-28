// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Alxaal's own marks in The Omega Protocol, P1 to P4, for the steps of the scenes with the same mechanic and key. The times are the
// timeline's phase clock. Checked against 8 EU and 8 NA kills.
internal static partial class TopStrats
{
	// The names of the marks on players: circle, cross, triangle and square as in Shapes, then the ones for the stacks.
	private static readonly string[] SignMarks = ["firechain_01c", "firechain_04c", "firechain_02c", "firechain_03c"];
	private const string StackMark = "com_share2i";

	// Omega-M and Omega-F, their clones, and the Optical Unit.
	private const uint OmegaP1 = 15708;
	private const uint OmegaM = 15712;
	private const uint OmegaF = 15713;
	private const uint CloneM = 15714;
	private const uint CloneF = 15715;
	private const uint OpticalUnit = 15716;
	private const uint LeftArmUnit = 15718;
	private const uint RightArmUnit = 15719;

	/// <summary>A clone that holds its other weapon: Omega-M's shield, Omega-F's legs.</summary>
	private const byte OtherWeapon = 4;

	/// <summary>The steps Alxaal marks in the fight, in the order they're asked: the first one with a spot is shown.</summary>
	public static List<StratLive> Live(TopStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		List<StratLive> steps = [.. LiveP1(na), .. LiveP2(na), .. LiveTransition(na), .. LiveP3(na), .. LiveP4(na), .. LiveDelta(na), .. LiveOmega(),
			.. LiveP6(true).ConvertAll(l => l with { If = w => PlaysNa(w, na) }), .. LiveP6(false).ConvertAll(l => l with { If = w => !PlaysNa(w, na) })];
		if (na)
		{
			steps.AddRange(LiveSigma(true));
		}
		else
		{
			// AsuMech has only one strat for this, which is NAUR's.
			AddRegions(LiveSigma, "P5 Dynamis Sigma", static w => w.Practice, Scripts + "Dynamis_Sigma");
		}

		return StratLive.InOrder(steps.ConvertAll(static l => l with { Far = Agrees, Script = ScriptOf(l.Mechanic) }));

		void AddRegions(Func<bool, List<StratLive>> live, string mechanic, Func<StratWorld, bool> onlyNa, string? script)
		{
			steps.AddRange(live(false).ConvertAll(l => l.Mechanic == mechanic ? l with { If = w => !onlyNa(w) } : l));
			steps.AddRange(live(true).FindAll(l => l.Mechanic == mechanic).ConvertAll(l => l with { If = onlyNa, WrongInPractice = script }));
		}
	}

	/// <summary>Splatoon's spot is the same as Alxaal's up to this distance. In AsuMech runs and kills the right ones were within 2 yalms.</summary>
	private const float Agrees = 5f;

	/// <summary>Where AsuMech's run of the second Wave Cannon in P6 begins.</summary>
	private const float SecondCannon = 98.5f;

	private static string? ScriptOf(string mechanic) => mechanic switch
	{
		"P1 Program Loop" => "Program_Loop_Priority",
		"P1 Wave Cannon" => "P1_Pantokrator_Priority",
		"P2 Party Synergy" => "Party_Synergy",
		"P3 Transition" => "P3_Transition",
		"P3 Oversampled Wave Cannon" => "Oversampled_Wave_Cannon",
		"P4 Blue Screen" => "BSOD_Adjuster",
		"P5 Dynamis Delta" => "Dynamis_Delta",
		"P5 Dynamis Sigma" => "Dynamis_Sigma",
		"P5 Sigma: Hello, World" => "P5_Dynamis_Sigma_Hello_World",
		"P5 Dynamis Omega" => "P5_Dynamis_Omega_Safe_Guide",
		"P5 Omega: Hello, World" => "P5_Dynamis_Omega_Hello_World",
		"P6 Cosmo Dive" or "P6 Wave Cannon" => "P6_MultiScript",
		"P6 Cosmo Meteor" => "Cosmo_Meteor_Adjuster",
		_ => null,
	} is { } script ? Scripts + script : null;

	/// <summary>Around a spot, so that nobody stands on another one.</summary>
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.5f, p < M1 ? -0.4f : 0.4f);

	#region Reading the fight

	/// <summary>Whether a player comes before another one in a lineup. Null: that isn't known.</summary>
	private static bool? Before(StratWorld w, PartyPosition[] order, StratPlayer a, StratPlayer b) =>
		w.Whoever<bool>(by => Before(order, by, a, b));

	private static bool Before(PartyPosition[] order, Func<PartyPosition, StratPlayer> by, StratPlayer a, StratPlayer b) => Place(order, by, a) < Place(order, by, b);

	private static int Place(PartyPosition[] order, Func<PartyPosition, StratPlayer> by, StratPlayer player) => Array.FindIndex(order, p => by(p).Id == player.Id);

	/// <summary>A player's sign for Party Synergy and Sigma, as in <see cref="Shapes"/>.</summary>
	private static int? SignOf(StratWorld w, StratPlayer player, float since)
	{
		var sign = Array.FindIndex(SignMarks, m => w.MarkedOnes(m, since).Exists(p => p.Id == player.Id));
		return sign < 0 ? null : sign;
	}

	/// <summary>The one other player for whom this is the same as for you.</summary>
	private static StratPlayer? Fellow<T>(StratWorld w, Func<StratPlayer, T?> what) where T : struct =>
		what(w.You) is { } mine && w.Party.FindAll(p => !p.You && what(p) is { } theirs && theirs.Equals(mine)) is [var other] ? other : null;

	/// <summary>A player's number in line, from 0. Set: both mechanics of P1 give out new ones.</summary>
	private static int? Number(StratWorld w, StratPlayer player, string set) =>
		w.Keep($"{set} number {player.Id}", _ => Array.FindIndex(InLine, player.Statuses.ContainsKey) is var i and >= 0 ? i : (int?)null);

	#endregion

	#region P1

	private static List<StratLive> LiveP1(bool na)
	{
		const string Phase = "P1";
		const string Loop = "P1 Program Loop";
		const string Panto = "P1 Pantokrator";

		// The last flames hit at 101.6, a little later on AsuMech's clock.
		const float LastFlames = 102.2f;

		// Its spots jump with each flame and go with the missile: the puddles hit whoever follows them.
		const string PantoScript = Scripts + "P1_Pantokrator_Priority";
		const uint TowerId = 2013245;
		const uint FirstFlames = 31501;
		const uint NextFlames = 32368;
		const float Flames = 75.6f;

		// The missiles land after the flames that end their debuff.
		const float Late = 0.65f;

		// The two towers of a set, clockwise from the north. The last ones are still there for a moment when the next ones come.
		static (Vector2 First, Vector2 Second)? Towers(StratWorld w, int set) => w.Keep($"towers {set}", w =>
		{
			var towers = w.Objects.FindAll(static o => o.Id == TowerId);
			if (towers.Count != 2)
			{
				return ((Vector2, Vector2)?)null;
			}

			towers.Sort(static (a, b) => Quarter(Bearing(Center, a.At)).CompareTo(Quarter(Bearing(Center, b.At))));
			return (towers[0].At, towers[1].At);
		});

		// Where to step into the tether of someone who had it before. Yours, theirs: which way the two of you take them.
		static Vector2? Pickup(StratWorld w, StratPlayer other, float yours, float theirs)
		{
			var lines = new List<(Vector2 From, Vector2 To)>();
			foreach (var (_, from, to) in w.Links)
			{
				if (to != other.Id && Vector2.Distance(from, Center) < 8f && w.Party.Find(p => p.Id == to) is { } holder)
				{
					lines.Add((from, holder.At));
				}
			}

			if (lines.Count is 0 or > 2)
			{
				return null;
			}

			float Way(int line, float side) => MathF.Abs(Apart(Bearing(Center, lines[line].To), side));
			var (start, end) = lines[lines.Count == 2 && Way(1, yours) + Way(0, theirs) < Way(0, yours) + Way(1, theirs) ? 1 : 0];
			var line = end - start;
			return start + (line * Math.Clamp(Vector2.Dot(w.You.At - start, line) / MathF.Max(line.LengthSquared(), 1f), 0.4f, 0.8f));
		}

		StratCue? Loops(StratWorld w, int set)
		{
			if (Number(w, w.You, "loop") is not { } number || Fellow(w, p => Number(w, p, "loop")) is not { } other || Towers(w, set) is not var (one, two)
				|| w.Keep("loop first", w => Before(w, LoopOrder(na), w.You, other)) is not { } first)
			{
				return null;
			}

			var free = Array.FindAll([0f, 90f, 180f, 270f], side => side != Quarter(Bearing(Center, one)) && side != Quarter(Bearing(Center, two)));
			if (free.Length != 2)
			{
				return null;
			}

			var turn = (number - set + 4) % 4;
			if (turn == 2 && w.Tethers.Count == 0 && Pickup(w, other, free[first ? 0 : 1], free[first ? 1 : 0]) is { } line)
			{
				return new(line, "Pick up this tether");
			}

			// The others still walk around to their places: a long tether is taken by whoever crosses it.
			if (turn == 2 && w.Clock < 26f + (9f * set))
			{
				return new(At(free[first ? 0 : 1], 4f), "Keep the tether near the middle");
			}

			// The next one comes for it.
			if (turn == 1 && set > 0 && w.Clock < 24f + (9f * set) && w.Tethers.Count > 0 && w.Keep($"holding {set}", static w => (Vector2?)w.You.At) is { } hold)
			{
				return new(hold, "Stay until your tether is taken");
			}

			// Around the tethers in the middle.
			return new(LoopSpot(turn, first ? one : two, free[first ? 0 : 1]), LoopWords(turn)) { Around = turn switch { 2 => 0f, 3 => 5f, _ => 9f } };
		}

		// Whether you start in the north, once the numbers are out.
		bool? Northern(StratWorld w) => Fellow(w, p => Number(w, p, "missile")) is { } other ? w.Keep("missile first", w => Before(w, PantoOrder(na), w.You, other)) : null;

		// Near your group's side, until the flames show where exactly.
		Vector2 Ready(StratWorld w, bool? north) => Near(At((na ? 45f : 0f) + (north ?? Array.IndexOf(PantoOrder(na), w.Position) < 4 ? 0f : 180f), 9f), w.Position);

		// Which way the flames turn.
		static float? Spin(StratWorld w, float flames) => w.Keep("spin", w => w.Cast(NextFlames) is { } next && MathF.IEEERemainder(next.Bearing - flames, 180f) is var by && MathF.Abs(by) is > 10f and < 50f ? MathF.Sign(by) : (float?)null);

		float? Side(StratWorld w)
		{
			if (Northern(w) is not { } north
				|| w.Keep("flames", static w => w.Cast(FirstFlames)?.Bearing) is not { } flames)
			{
				return null;
			}

			// With the flames on waymark 1, NAUR groups turn clockwise. AsuMech's bots go the other way when the flames turn left, which
			// shows too late to be there for the first ones.
			if (na && w.Practice && MathF.Abs(MathF.IEEERemainder(flames - 60f, 180f)) < 10f && w.Clock > Flames && Spin(w, flames) < 0f)
			{
				north = !north;
			}

			return NorthSide(na, flames) + (north ? 0f : 180f);
		}

		StratCue? Turns(StratWorld w)
		{
			if (Side(w) is not { } side || Number(w, w.You, "missile") is not { } number || w.Keep("flames", static w => w.Cast(FirstFlames)?.Bearing) is not { } flames)
			{
				return null;
			}

			var time = w.Clock - Flames;
			if (Spin(w, flames) is not { } spin)
			{
				// Nobody has to walk yet.
				return time < 2.6f ? new(PantoSpot(side, 1f, 0f), "Stack") { Around = 6f } : null;
			}

			var missile = time - (6f * (number + 1));
			return missile switch
			{
				>= MissileIn and < -1.5f => new(MissileSpot(side, spin, number, time), "Missile: past the middle") { Flows = true, Lead = 0f },
				>= -1.5f and < 0.6f => new(MissileSpot(side, spin, number, time), MissileWords) { Flows = true, Lead = 0f },
				>= 0.6f and < MissileBack => new(MissileSpot(side, spin, number, time), "Back to your group") { Flows = true, Lead = 0f },
				_ => new(PantoSpot(side, spin, time), missile is > -11.3f and < MissileIn ? "Stack, your missile is next" : PantoWords) { Around = 6f, Lead = time > 3.5f ? 0f : null },
			};
		}

		var steps = new List<StratLive>();
		for (var i = 0; i < 4; i++)
		{
			var set = i;
			steps.Add(new(Loop, Places[set], Phase, 19.4f + (9f * set), 29.4f + (9f * set), w => Loops(w, set))
			{
				// It only starts over with a new pull, so from the second run on it waits forever.
				WrongInPractice = Scripts + "Program_Loop_Priority",
			});
		}

		steps.Add(new(Panto, "Groups", Phase, 69.3f, 75f, w => w.Keep("flames", static w => w.Cast(FirstFlames)?.Bearing) == null && Northern(w) is { } north ? new(Ready(w, north), "Your group") : null)
		{
			Wrong = PantoScript,
		});
		steps.Add(StratLive.Idle(Panto, "Groups", Phase, 58.5f, 71f, w => Ready(w, null), "Your light party"));
		steps.Add(new(Panto, "Groups", string.Empty, 0.3f, 6f, w => w.Practice && w.Object(OmegaP1) != null && w.Party.Exists(static p => Array.Exists(InLine, p.Statuses.ContainsKey)) ? null
			: w.Practice && w.Object(OmegaP1) != null ? new(Ready(w, null), "Your light party") : null));
		steps.Add(new(Panto, "Groups", Phase, 71.6f, Flames, w => Side(w) is { } side ? new(PantoSpot(side, 1f, 0f), "Your group's side") : null) { Wrong = PantoScript });
		for (var i = 0; i < 4; i++)
		{
			steps.Add(new(Panto, Places[i], Phase, i == 0 ? Flames : Flames + Late + (6f * i), i == 3 ? LastFlames : Flames + Late + 6f + (6f * i), Turns) { Wrong = PantoScript });
		}

		steps.Add(new("P1 Wave Cannon", "Beams", Phase, LastFlames, 117.4f, w => new(BeamSpot(na, w.Position), BeamWords(w.Position))));
		return steps;
	}

	#endregion

	#region P2

	private static List<StratLive> LiveP2(bool na)
	{
		const string Phase = "P2";
		const string Firewall = "P2 Firewall";
		const string Synergy = "P2 Party Synergy";

		// It has the signs' spots up while the clones still hit there, and is mirrored in AsuMech, which has the eye on the wrong side.
		const string SynergyScript = Scripts + "Party_Synergy";
		const string Limitless = "P2 Limitless Synergy";
		const uint PacketF = 3500;
		const uint PacketM = 3499;
		const uint Shield = 31525;
		const uint Sword = 31526;
		const uint Staff = 31533;
		const uint Blade = 31540;
		const uint Arrow = 31539;
		const uint Defense = 31527;
		const uint DefenseHit = 31528;
		uint[] legs = [31530, 31531, 31532];

		static bool? West(StratWorld w) => w.Has(PacketF) ? true : w.Has(PacketM) ? false : null;

		StratCue? Clones(StratWorld w)
		{
			if (w.Object(CloneF) is not { } female)
			{
				return null;
			}

			// Omega-M's is the one opposite of hers: four more of his are around.
			var side = Bearing(Center, female.At);
			var opposite = Center - (female.At - Center);
			var males = w.Objects.FindAll(o => o.Id == CloneM && Vector2.Distance(o.At, opposite) < 4f);
			if (males.Count == 0)
			{
				return null;
			}

			var staff = w.Cast(Staff) != null || (w.Cast(legs) == null && female.Form != OtherWeapon);
			var sword = w.Cast(Sword) != null || (w.Cast(Shield) == null && !males.Exists(static m => m.Form == OtherWeapon));
			return new(CloneSafe(side, sword, staff), "Safe here");
		}

		// The eye stands far outside of the floor. AsuMech has it on the wrong side.
		static float? Eye(StratWorld w) => w.Keep("eye", static w =>
			w.Objects.Find(static o => o.Id == OpticalUnit && Vector2.Distance(o.At, Center) > 30f) is { Id: not 0 } eye ? Eighth(Bearing(Center, eye.At) + (w.Practice ? 180f : 0f)) : (float?)null);

		static bool? Far(StratWorld w) => w.Keep("far", static w => w.Has(RemoteGlitch) ? true : w.Has(MidGlitch) ? false : (bool?)null);

		static int? Sign(StratWorld w, StratPlayer p) => SignOf(w, p, 27f);

		StratCue? Spread(StratWorld w)
		{
			if (Eye(w) is not { } eye || Far(w) is not { } far || Sign(w, w.You) is not { } sign || Fellow(w, p => Sign(w, p)) is not { } other
				|| Before(w, SynergyOrder(na), w.You, other) is not { } left)
			{
				return null;
			}

			return new(SignSpot(na, far, left, sign, eye), $"Your sign, {(left ? "left" : "right")}");
		}

		(bool Left, bool Swaps)? Push(StratWorld w)
		{
			var stacks = w.MarkedOnes(StackMark, 44f);
			if (stacks.Count != 2 || Eye(w) is not { } eye || Far(w) is not { } far || Sign(w, w.You) is not { } sign)
			{
				return null;
			}

			StratPlayer? Other(StratPlayer p) => w.Party.Find(o => o.Id != p.Id && Sign(w, o) == Sign(w, p));
			if (Other(w.You) is not { } mine || Other(stacks[0]) is not { } one || Other(stacks[1]) is not { } two)
			{
				return null;
			}

			return w.Keep("push", w => w.Whoever<(bool, bool)>(by =>
			{
				bool Left(StratPlayer p, StratPlayer other) => Before(SynergyOrder(na), by, p, other);
				var left = Left(w.You, mine);
				var (first, second) = (Left(stacks[0], one), Left(stacks[1], two));
				if (first != second)
				{
					return (left, false);
				}

				float Away(StratPlayer p, bool side) => Vector2.Distance(At(eye, 45f), SignSpot(na, far, side, Sign(w, p) ?? 0, eye));
				var closer = Away(stacks[0], first) < Away(stacks[1], second) ? stacks[0] : stacks[1];
				var swapper = na ? closer : closer == stacks[0] ? stacks[1] : stacks[0];
				return Sign(w, swapper) == sign ? (!left, true) : (left, false);
			}));
		}

		// Omega-F's place in the ring of five: the body that isn't one of the clones.
		static float? North(StratWorld w) => w.Keep("push north", static w =>
			w.Objects.Find(static o => o.Id is OmegaM or OmegaF && Vector2.Distance(o.At, Center) is > 10f and < 16f) is { Id: not 0 } body ? Eighth(Bearing(Center, body.At)) : (float?)null);

		StratCue? Pushed(StratWorld w, bool after) => Push(w) is var (left, swaps) && North(w) is { } north && Far(w) is { } far
			? after ? new(PushEnd(left, far, north), "Stack") : new(PushStart(left, far, north), PushWords(swaps, left)) { Throw = PushThrow(left, far, north) } : null;

		// The main tank's clone, the northern one of the two.
		static float? Clone(StratWorld w) => w.Keep("blade", static w =>
		{
			// Still on the way to the wall as their cast begins.
			var clones = w.Casts.FindAll(static c => c.Action == Blade && Vector2.Distance(c.At, Center) > 18f);
			return clones.Count == 0 ? (float?)null : Bearing(Center, clones[0].At) is var side && MathF.Abs(Apart(side, 0f)) < 90f ? side : (side + 180f) % 360f;
		});

		StratCue? Tethers(StratWorld w)
		{
			if (Clone(w) is not { } clone)
			{
				return null;
			}

			// It aims at the party until the last moment. The archer isn't at the wall yet as the cast begins.
			var arrow = w.Cast(Arrow) is { } cast && Vector2.Distance(cast.At, Center) > 18f ? w.Keep("arrow", _ => ((Vector2 At, float Line)?)(cast.At, cast.Bearing)) : null;
			if (IsTank(w.Position))
			{
				var own = w.Position == MT ? clone : clone + 180f;
				return new(arrow is var (from, line) ? BladeSpot(own, from, line) : BladeSpot(own), "Take the tether");
			}

			return arrow is { } shot ? new(w.Keep("arrow dodge", _ => (Vector2?)ArrowDodge(shot.At, shot.Line, clone)) ?? Center, "Out of the line and the cones") : null;
		}

		static float? Knight(StratWorld w) => w.Keep("knight", static w => w.Cast(Defense) is { } cast && Vector2.Distance(cast.At, Center) > 5f ? Bearing(Center, cast.At) : (float?)null);

		static StratCue? Shields(StratWorld w, bool after)
		{
			if (Knight(w) is not { } side || Clone(w) is not { } tank)
			{
				return null;
			}

			var hit = after ? w.HitOnes(DefenseHit, 100f).Exists(static p => p.You) : (bool?)null;
			return new(ShieldSpot(w.Position, side, tank, hit), ShieldWords(w.Position, hit));
		}

		return
		[
			new(Firewall, "Firewall", Phase, 2f, 8f, w => new(FirewallSpot(w.Position, West(w) ?? FirstGroup(na, w.Position), false), FirewallWords(West(w) ?? FirstGroup(na, w.Position)))),
			new(Firewall, "Solar Ray", Phase, 8f, 12.5f, w => new(FirewallSpot(w.Position, West(w) ?? FirstGroup(na, w.Position), true), IsTank(w.Position) ? "Buster: away from the party" : FirewallWords(West(w) ?? FirstGroup(na, w.Position)))),
			new(Synergy, "Clones", Phase, 33.9f, 39.2f, Clones) { Wrong = SynergyScript },
			new(Synergy, "Signs", Phase, 39.2f, 46f, Spread) { WrongInPractice = SynergyScript },
			new(Synergy, "Knockback", Phase, 46f, 52.8f, w => Pushed(w, false)) { WrongInPractice = SynergyScript },
			new(Synergy, "Stacks", Phase, 52.8f, 57.1f, w => Pushed(w, true)) { WrongInPractice = SynergyScript },
			new(Limitless, "Tethers", Phase, 87.2f, 91.2f, w => IsTank(w.Position) ? Tethers(w) : null),
			new(Limitless, "Bait", Phase, 83f, 91.2f, w => new(ArrowBait(na), IsTank(w.Position) ? "Bait, then a tether" : "Bait the line")),
			new(Limitless, "Tethers", Phase, 91.2f, 94.4f, Tethers),
			new(Limitless, "Shield", Phase, 100f, 105.4f, static w => Shields(w, false)),
			new(Limitless, "Pile Pitch", Phase, 105.4f, 108.5f, static w => Shields(w, true)),
		];
	}

	#endregion

	#region P3

	private static List<StratLive> LiveTransition(bool na)
	{
		const string Phase = "P2";
		const string Name = "P3 Transition";

		static int Kind(StratPlayer p) => p.Statuses.ContainsKey(SniperSpread) ? 2 : p.Statuses.ContainsKey(SniperStack) ? 0 : 1;

		float? Side(StratWorld w) => w.Keep("transition", w =>
		{
			// The debuffs come together: four spreads and two stacks.
			if (w.Party.FindAll(static p => Kind(p) == 2).Count != 4 || w.Party.FindAll(static p => Kind(p) == 0).Count != 2)
			{
				return (int?)null;
			}

			// The stacks and the ones with nothing fill the same two places.
			var mine = Kind(w.You);
			return w.Whoever<int>(by => Array.FindAll(TransitionOrder(na), p => Kind(by(p)) == mine) is var same ? Array.FindIndex(same, p => by(p).You) + (mine == 2 ? 2 : 0) : null);
		}) is { } place ? TransitionSide(na, place) : null;

		// The first three hands stand in the north, southeast and southwest, or the other way up.
		static bool? North(StratWorld w) => w.Keep("hands", static w =>
		{
			var hands = w.Objects.FindAll(static o => o.Id is LeftArmUnit or RightArmUnit && Vector2.Distance(o.At, Center) is > 10f and < 18f);
			return hands.Count is 0 or > 3 ? (bool?)null : MathF.Abs(MathF.IEEERemainder(Bearing(Center, hands[0].At), 120f)) < 20f;
		});

		StratCue? Cue(StratWorld w, Func<float, bool, Vector2> spot, string? words)
		{
			if (Side(w) is not { } side || North(w) is not { } north)
			{
				return null;
			}

			return new(spot(side, north), words ?? $"{(w.Has(SniperSpread) ? "Spread" : "Stack")} here") { Around = 6f };
		}

		return
		[
			StratLive.Idle(Name, "Start", Phase, 131f, 143f, static w => Center + new Vector2(w.You.Position switch
			{
				PartyPosition.R1 => -9f, PartyPosition.M1 => -6f, PartyPosition.MT => -4f, PartyPosition.H1 => -1f,
				PartyPosition.H2 => 1f, PartyPosition.OT => 4f, PartyPosition.M2 => 6f, _ => 9f,
			}, 11f), "In the south, together"),
			new(Name, "Hands", Phase, 146.3f, 151.9f, w => Cue(w, HugSpot, "Away from the hand")),
			new(Name, "Side", Phase, 143f, 149f, w => Side(w) is { } side ? new(At(side, 17.3f), $"{(w.Has(SniperSpread) ? "Spread" : "Stack")}: your side") : null),
			new(Name, "Ring", Phase, 151.9f, 154f, w => Cue(w, RingSpot, "In for the ring")),
			new(Name, "Hands", Phase, 154f, 160f, w => Cue(w, HugSpot, "Away from the hand")),
			new(Name, "Tuck", Phase, 160f, 162.5f, w => Cue(w, TuckSpot, null)),
		];
	}

	// Clockwise from north, as everyone stands before Hello, World.
	private static readonly PartyPosition[] ClockOrder =
		[PartyPosition.MT, PartyPosition.R1, PartyPosition.H2, PartyPosition.M2, PartyPosition.OT, PartyPosition.M1, PartyPosition.H1, PartyPosition.R2];

	// Omega in P3 and P4.
	private const uint OmegaFinal = 15717;

	private static List<StratLive> LiveP3(bool na)
	{
		const string Phase = "P3";
		const string Hello = "P3 Hello, World";
		const string Cannon = "P3 Oversampled Wave Cannon";
		const uint Defamation = 3525;
		const uint Stack = 3524;
		const uint RedRot = 3526;
		const uint BlueRot = 3429;
		const uint FarLive = 3530;
		const uint RedTower = 31583;
		const uint BlueTower = 31584;
		const uint Vulnerable = 2941;
		const uint VulnerableTwice = 3516;
		const float FirstHit = 33.4f;
		const float Every = 21.05f;
		(uint Status, WorldRole Role)[] roles = [(Defamation, WorldRole.Defamation), (Stack, WorldRole.Stack), (3441, WorldRole.FarTether), (FarLive, WorldRole.FarTether), (3503, WorldRole.CloseTether), (3529, WorldRole.CloseTether)];

		// Everyone already has the debuffs of the next patches too: this one's run out first.
		WorldRole? Role(StratWorld w, StratPlayer p, int patch) => w.Keep($"role {patch} {p.Id}", _ =>
		{
			var (role, soonest) = ((WorldRole?)null, 12f);
			foreach (var (status, kind) in roles)
			{
				if (p.Statuses.TryGetValue(status, out var left) && left < soonest)
				{
					(role, soonest) = (kind, left);
				}
			}

			return role;
		});

		// Between the two towers with the defamations' color.
		float? Defamations(StratWorld w, int patch) => w.Keep($"defamations {patch}", w =>
		{
			var player = w.Party.Find(p => Role(w, p, patch) == WorldRole.Defamation && (p.Statuses.ContainsKey(RedRot) || p.Statuses.ContainsKey(BlueRot)));
			var towers = player == null ? [] : w.Casts.FindAll(c => c.Action == (player.Statuses.ContainsKey(RedRot) ? RedTower : BlueTower));
			if (towers.Count != 2)
			{
				return (float?)null;
			}

			var (one, two) = (Bearing(Center, towers[0].At), Bearing(Center, towers[1].At));
			return one + (Apart(two, one) / 2f);
		});

		StratCue? Patch(StratWorld w, int patch, WorldPart part)
		{
			var hit = FirstHit + (Every * patch);
			if (Role(w, w.You, patch) is not { } role || Defamations(w, patch) is not { } side || Fellow(w, p => Role(w, p, patch)) is not { } other)
			{
				return null;
			}

			var last = patch == 3;
			var name = $"half {patch}";
			if (part == WorldPart.Towers || w.Shared(name) == null)
			{
				w.Share(name, [w.You, other], -1, HelloSpot(na, role, WorldPart.Towers, last, side, true), HelloSpot(na, role, WorldPart.Towers, last, side, false));
			}

			if (part == WorldPart.Towers && w.Clock < hit - 5f && role is WorldRole.FarTether or WorldRole.CloseTether)
			{
				return new(HelloWait(role, last, side, w.Shared(name) == 0), "Wait in the middle, away from the rots");
			}

			// The last ones too: going out breaks the tether.
			if (last && part == WorldPart.Break && role == WorldRole.FarTether && !Ready(w, patch, true))
			{
				return new(HelloSpot(na, role, WorldPart.Towers, last, side, w.Shared(name) == 0), "Wait, someone is still vulnerable");
			}

			if (part != WorldPart.Towers && part != (last ? WorldPart.Break : Now(w, role, patch)))
			{
				return null;
			}

			var words = part != WorldPart.Take || role is not (WorldRole.FarTether or WorldRole.CloseTether) || !w.Has(RedRot, BlueRot) ? HelloWords(role, part, last)
				: role == WorldRole.CloseTether && w.Party.Exists(static p => p.Statuses.ContainsKey(FarLive)) ? "Wait for the far tethers" : "Wait, someone is still vulnerable";
			return new(HelloSpot(na, role, part, last, side, w.Shared(name) == 0), words) { People = part == WorldPart.Towers && role is WorldRole.Defamation or WorldRole.Stack ? w.Party.FindAll(static p => !p.You).ConvertAll(static p => p.At) : null, Pools = [(Center, 8.5f)] };
		}

		// The far tethers break once they have the rot, the close ones after them. Each break hits everyone: not while anyone is still
		// vulnerable from the last hit when you get there, and not right before a rot runs out, which kills whoever is.
		static bool Ready(StratWorld w, int patch, bool far) => w.Keep($"break {patch}", w =>
			w.Clock > FirstHit + (Every * patch) + 0.5f && (patch == 3 || w.Has(RedRot, BlueRot)) && (far || !w.Party.Exists(static p => p.Statuses.ContainsKey(FarLive)))
			&& !w.Party.Exists(static p => Left(p, Vulnerable) > 0.6f || Left(p, VulnerableTwice) > 0.6f
				|| Left(p, RedRot) is > 0f and < 3.5f || Left(p, BlueRot) is > 0f and < 3.5f) ? true : (bool?)null) == true;

		static float Left(StratPlayer p, uint status) => p.Statuses.TryGetValue(status, out var left) ? left : 0f;

		static WorldPart Now(StratWorld w, WorldRole role, int patch) => role switch
		{
			WorldRole.FarTether or WorldRole.CloseTether => Ready(w, patch, role == WorldRole.FarTether) ? WorldPart.Break : WorldPart.Take,
			_ => w.Clock > 36f + (Every * patch) ? WorldPart.Break : WorldPart.Take,
		};

		static bool? Right(StratPlayer p) => p.Statuses.ContainsKey(3452) ? true : p.Statuses.ContainsKey(3453) ? false : null;

		StratCue? Spots(StratWorld w)
		{
			if (w.Keep("monitors east", static w => w.Began(31595, 120f) || w.Began(31638, 120f) ? true : w.Began(31596, 120f) || w.Began(31639, 120f) ? false : (bool?)null) is not { } east
				|| w.Party.FindAll(static p => Right(p) != null).Count != 3)
			{
				return null;
			}

			var monitor = Right(w.You);
			if (w.Keep("monitor place", w => w.Whoever<int>(by => Array.FindIndex(Array.FindAll(MonitorOrder(na), p => Right(by(p)) != null == (monitor != null)), p => by(p).You))) is not { } place)
			{
				return null;
			}

			return monitor is { } right
				? new(Monitor(na, east, place).Spot, "Monitor: face this way") { Look = MonitorLook(na, east, place, right) }
				: new(MonitorFree(na, east, place), "Spread here");
		}

		// Spread around him until the towers of the first patch show.
		var steps = new List<StratLive>
		{
			StratLive.Idle(Hello, "Spread out", Phase, 0f, FirstHit - 10f, static w => At(Array.IndexOf(ClockOrder, w.You.Position) is var place and >= 0 ? place * 45f : 180f, 10f), "Spread around him"),
		};
		for (var i = 0; i < 4; i++)
		{
			var patch = i;
			var hit = FirstHit + (Every * patch);
			steps.Add(new(Hello, $"{WorldPart.Towers} {patch + 1}", Phase, hit - 10f, hit - 0.4f, w => Patch(w, patch, WorldPart.Towers)));

			// Which of these two it is depends on who has the rots by now.
			foreach (var part in patch == 3 ? (WorldPart[])[WorldPart.Break] : [WorldPart.Take, WorldPart.Break])
			{
				steps.Add(new(Hello, $"{part} {patch + 1}", Phase, hit - 0.4f, hit + (patch == 3 ? 7.8f : 6f), w => Patch(w, patch, part)));
			}
		}

		steps.Add(StratLive.Idle(Cannon, "Under him", Phase, 107f, 118f, static w => At(Array.IndexOf(ClockOrder, w.You.Position) is var place and >= 0 ? place * 45f : 180f, 3f), "Under him"));

		// AsuMech's run of the monitors begins before its clock is known. The one of Hello, World has it by now.
		steps.Add(new(Cannon, "Line", string.Empty, 3.4f, 12f, w => w.Practice && w.Object(OmegaFinal) is { Form: not (4 or 11) } ? new(MonitorLine(na, w.Position), "Your place in the line") : null));
		steps.Add(new(Cannon, "Line", Phase, 118f, 129.2f, w => new(MonitorLine(na, w.Position), "Your place in the line")));
		steps.Add(new(Cannon, "Spots", Phase, 129.2f, 138.5f, Spots));
		return steps;
	}

	#endregion

	#region P4

	private static List<StratLive> LiveP4(bool na)
	{
		const string Phase = "P4";
		const string Name = "P4 Blue Screen";
		const uint StackTarget = 22393;
		const float Every = 10.2f;
		var order = ScreenOrder(na);

		bool? Left(StratWorld w, int round) => w.Keep($"left {round}", w =>
		{
			var stacks = w.HitOnes(StackTarget, 10.5f + (Every * round));
			return stacks.Count != 2 ? null : w.Whoever<bool>(by => ScreenLeft(order, [Array.Find(Everyone, p => by(p).Id == stacks[0].Id), Array.Find(Everyone, p => by(p).Id == stacks[1].Id)], w.Position));
		});

		StratCue? Stacks(StratWorld w, int round, bool duck) => Left(w, round) is not { } left ? null
			: duck ? new(ScreenDuck(order, left, w.Position), "In for the ring")
			: new(ScreenStack(left), ScreenWords(order, left, w.Position));

		return
		[
			// AsuMech's clock isn't known yet when it starts.
			new(Name, "Lines", string.Empty, 0f, 6f, w => w.Practice && w.Object(OmegaFinal) is { Form: 4 or 11 } ? new(ScreenHome(order, w.Position), "Your line") : null),
			new(Name, "Lines", Phase, 0f, 14.5f, w => new(ScreenHome(order, w.Position), "Your line")),
			new(Name, "Stacks", Phase, 14.5f, 19.4f, w => Stacks(w, 0, false)),
			new(Name, "Lines", Phase, 19.4f, 24.5f, w => new(ScreenHome(order, w.Position), "Your line")),
			new(Name, "Duck", Phase, 24.5f, 26f, w => Stacks(w, 1, true)),
			new(Name, "Stacks", Phase, 26f, 29.5f, w => Stacks(w, 1, false)),
			new(Name, "Lines", Phase, 29.5f, 34.8f, w => new(ScreenHome(order, w.Position), "Your line")),
			new(Name, "Stacks", Phase, 34.8f, 41.4f, w => Stacks(w, 2, false)),

			// The rings again, and then the last cast: everyone inside.
			new(Name, "Clump", Phase, 41.4f, 56f, w => new(ScreenClump[Array.IndexOf(order, w.Position)], "In, all together")),
		];
	}

	#endregion
}
