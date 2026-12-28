// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Marks for Limit Cut (the timeline's P2) and for Brute Justice and Cruise Chaser (its P3).
internal static partial class TeaStrats
{
	private const uint BruteJustice = 11340;
	private const uint SteamChakram = 11341;
	private const uint CruiseChaser = 11342;
	private const uint PlasmaShield = 11343;
	private const uint HawkBlaster = 18480;
	private const uint EarthMissile = 18510;
	private const uint IceMissile = 18511;
	private const uint HiddenMinefield = 18513;

	/// <summary>A player's letter out of these four statuses, 0 to 3. -1: none.</summary>
	private static int LetterOf(StratPlayer? player, uint[] statuses) => player == null ? -1 : Array.FindIndex(statuses, player.Statuses.ContainsKey);

	private static string Name(PartyPosition p) => p.ToString();

	#region Limit Cut

	// When Cruise Chaser hits 1 to 8, and when 1 2 5 6 and 3 4 7 8 go on to the next place: as an explosion there is over, and the
	// hits of their own group. The explosions land about 0.6 seconds after they go off.
	private static readonly float[] CutHits = [7.4f, 8.9f, 12.1f, 13.6f, 16.7f, 18.2f, 21.4f, 22.8f];
	private static readonly float[] FirstGoes = [0f, 4.45f, 7.2f, 8.7f, 11f, 13.2f, 16.5f, 18f, 20f];
	private static readonly float[] SecondGoes = [0f, 4.45f, 6.7f, 8.7f, 11.9f, 13.4f, 15.5f, 17.6f, 20f];

	private static List<StratLive> LiveLimitCut()
	{
		const string Phase = "P2";
		const string Cut = "P2 Limit Cut";

		static int? Number(StratWorld w) => w.Keep<int>("number", static w =>
		{
			for (var n = 1; n <= 8; n++)
			{
				if (w.MarkedOnes($"m0361trg_a{n}t", -6f).Exists(static p => p.You))
				{
					return n;
				}
			}

			return null;
		});

		// The first explosion between west and northeast; the other one is across from it.
		static float? First(StratWorld w) => w.Keep<float>("first blast", static w =>
			w.HitsFrom(HawkBlaster, -1f) is { Count: > 0 } hits ? (Eighth(Bearing(Center, hits[0])) % 180f) is var way && way >= 90f ? way + 180f : way : null);

		static StratCue? Go(StratWorld w)
		{
			if (Number(w) is not { } number || First(w) is not { } first)
			{
				return null;
			}

			var ahead = number is 1 or 2 or 5 or 6;
			var way = first + (ahead ? 0f : 180f);
			var cut = Array.FindLastIndex(ahead ? FirstGoes : SecondGoes, t => w.Clock >= t);

			// One, five and seven have to be on their own spot before he comes to them: they leave as the explosion there goes off.
			if (number is 1 or 5 or 7 && w.Clock >= number switch { 1 => 4.2f, 5 => 12.9f, _ => 17.3f } && cut < number)
			{
				cut = number;
			}

			// You go on when your own hit is over.
			if (number == 4 && w.Clock >= 12.95f && cut == 4)
			{
				cut = 5;
			}
			else if (cut > number && w.Clock < CutHits[number - 1] - 0.2f && number != 4)
			{
				cut = number;
			}

			var spots = Cuts[cut].Spots;
			var (turn, far) = (way + spots[(number - 1) * 2], spots[((number - 1) * 2) + 1]);
			var at = StratMap.At(turn, far);
			if (cut == 0)
			{
				// Between the second and the third explosion there is room to go on half the way.
				return w.Clock < 2.3f ? new(at, $"{number}: follow the explosion") : new(StratMap.At(way + 46f, far), $"{number}: follow the explosion");
			}

			if (cut != number)
			{
				return new(at, cut == 8 ? $"{number}: middle" : $"{number}: go on") { Lead = number == 4 && cut == 5 ? 0.75f : null };
			}

			if (number % 2 == 1)
			{
				return new(at, $"{number}: look clockwise") { Look = (turn + 90f) % 360f, Lead = number == 3 ? null : 0.8f };
			}

			// He comes behind the odd number: you stand behind him.
			if (w.Clock > CutHits[number - 2] - 0.9f && w.Object(CruiseChaser) is { } chaser && Vector2.Distance(chaser.At, at) < 8f && Vector2.Distance(chaser.At, Center) > 8f)
			{
				at = Ahead(chaser.At, chaser.Bearing + 180f, 3f);
				return new(at, $"{number}: behind him, face him") { Look = Bearing(at, chaser.At) };
			}

			return new(at, $"{number}: take the dash");
		}

		return
		[
			new(Cut, "Start", "P1", 106.5f, 145f, static w => LiquidIsThere(w) ? null : new(Near(Center, w.Position), "Into the middle")),
			new(Cut, "Go", Phase, 0f, 24.5f, Go),

			// An AsuMech run whose place isn't known yet: it starts at the wall, and all of these begin in the middle.
			new(Cut, "Start", string.Empty, 0f, 20f, static w => w.Practice && w.Object(CruiseChaser) != null ? new(Near(Center, w.Position), "Into the middle") : null),
		];
	}

	private static bool LiquidIsThere(StratWorld w) => w.Object(LivingLiquid) is { Hp: > 0f };

	#endregion

	#region Brute Justice and Cruise Chaser

	private static List<StratLive> LiveRobots()
	{
		const string Phase = "P3";
		const string Blasters = "P2 Hawk Blasters";
		const string Nisi = "P2 Nisi";
		const string WaterOne = "P2 Water and Lightning 1";
		const string Circles = "P2 Enumerations";
		const string WaterTwo = "P2 Water and Lightning 2";
		const string Verdict = "P2 Verdict";
		const string WaterThree = "P2 Water and Lightning 3";
		const string Gavel = "P2 Gavel";
		const string Jump = "P2 Super Jump";

		static Func<StratWorld, StratCue?> Spot(float[] spots, Func<PartyPosition, string?> words) =>
			w => words(w.Position) is { } text ? Clear(w, new(Center + Of(w.Position, spots), text)) : null;

		// While anyone has a letter, nobody else may be touched on the way.
		static StratCue Clear(StratWorld w, StratCue cue, PartyPosition? except = null)
		{
			var yours = LetterOf(w.You, Decrees);
			if (!w.Party.Exists(static p => LetterOf(p, Decrees) >= 0))
			{
				return cue;
			}

			var people = new List<Vector2>();
			foreach (var player in w.Party)
			{
				if (!player.You && !player.Dead && w.PositionOf(player) != except && LetterOf(player, Decrees) != yours)
				{
					people.Add(player.At);
				}
			}

			return cue with { People = people };
		}

		// A step aside when somebody with another letter stopped right there.
		static Vector2 Beside(StratWorld w, Vector2 spot)
		{
			const float Free = 2.3f;
			var yours = LetterOf(w.You, Decrees);
			foreach (var player in w.Party)
			{
				var off = spot - player.At;
				if (!player.You && !player.Dead && LetterOf(player, Decrees) is >= 0 and var theirs && theirs != yours && off.Length() is > 0.05f and < Free)
				{
					spot = player.At + (Vector2.Normalize(off) * Free);
				}
			}

			return spot;
		}

		static PartyPosition? Holder(StratWorld w, uint status) => w.Party.Find(p => !p.Dead && p.Statuses.ContainsKey(status)) is { } one ? w.PositionOf(one) : null;

		static StratCue? Out(StratWorld w) => w.Keep<float>("chakrams", static w =>
			{
				var from = w.Objects.FindAll(static o => o.Id == SteamChakram);
				return from.Count == 2 ? Eighth(Bearing(Center, from[0].At)) % 180f : null;
			}) is { } way ? Clear(w, new(StratMap.At(BlasterWall(w.Position, way), IsMelee(w.Position) ? 17.6f : 18.2f), "Drop your circle here")) : null;

		// Touch: at the partner, from the side you come from. Done once both have the letter.
		static StratCue? Touch(StratWorld w, PartyPosition partner)
		{
			if (w.Who(partner) is not { Dead: false } other)
			{
				return null;
			}

			// The giver's own letter runs out a little later: that doesn't undo it.
			var round = w.Clock < 60f ? 1 : w.Clock < 85f ? 2 : 3;
			var (yours, theirs) = (LetterOf(w.You, Decrees), LetterOf(other, Decrees));
			if (w.Keep<bool>($"passed {round}", _ => yours >= 0 && yours == theirs ? true : null) == true || yours == theirs || (yours >= 0 && theirs >= 0))
			{
				return null;
			}

			if (IsSupport(w.Position))
			{
				return new(w.Keep($"pass {round}", static w => (Vector2?)w.You.At) ?? w.You.At, $"Wait: {Name(partner)} comes to you");
			}

			var way = w.You.At - other.At;
			return Clear(w, new(other.At + (way.Length() > 0.3f ? Vector2.Normalize(way) * 0.3f : way), $"Touch {Name(partner)}"), partner);
		}

		static StratCue? First(StratWorld w)
		{
			if (Holder(w, CompressedWater) is not { } water || Holder(w, CompressedLightning) is not { } lightning || water is not (H1 or H2))
			{
				return null;
			}

			// Spin Crusher goes where he looks as he begins it.
			if (w.Position == OT && w.Clock is > 40.7f and < 43.6f && w.Object(CruiseChaser) is { } chaser)
			{
				return Clear(w, new(Ahead(chaser.At, chaser.Bearing + 180f, 4f), "Behind him: Spin Crusher"));
			}

			return Clear(w, new(FirstWaterSpot(w.Position, water, lightning), w.Position == water ? "Water: stack here"
				: w.Position == lightning ? "Lightning: to MT" : w.Position == MT ? "Share the lightning"
				: w.Position == OT ? "Turn him south" : w.Position is H1 or H2 or R1 or R2 ? "Stack for the water" : "Stay"));
		}

		// Both mines go off under OT, one after the other.
		static StratCue? Mines(StratWorld w)
		{
			// From the west, so that OT ends next to R1.
			var mines = w.HitsFrom(HiddenMinefield, 56f);
			mines.Sort(static (a, b) => a.X.CompareTo(b.X));
			for (var i = 0; i < mines.Count; i++)
			{
				var mine = mines[i];
				if (w.Clock > 61.6f && Vector2.Distance(w.You.At, mine) < 1.2f)
				{
					_ = w.Keep($"mine {i}", static _ => (bool?)true);
				}

				if (w.Keep<bool>($"mine {i}", static _ => null) == null)
				{
					return new(mine, i == 0 ? "Set off the first mine" : "Set off the second mine");
				}
			}

			return null;
		}

		static StratCue? Share(StratWorld w)
		{
			var marked = w.MarkedOnes("alex2_robo_ballistick1t", 57f);
			var ice = w.MarkedOnes("alex2_robo_icemissile0t", 57f);
			if (marked.Count < 2 || ice.Count == 0)
			{
				return null;
			}

			var swap = marked.Exists(p => w.PositionOf(p) == M1) == marked.Exists(p => w.PositionOf(p) == M2);
			var cold = w.PositionOf(ice[0]);
			return Clear(w, new(EnumerationSpot(w.Position, swap, cold), w.Position == cold ? "Ice: at the tornado" : IsTank(w.Position) ? "Out of the circles"
				: w.Position is M2 or H1 || w.Position == (swap ? R1 : M1) ? "West circle" : "East circle") { Pools = Mined(w) });
		}

		// The mines' ground until it has gone off, and the ice.
		static List<(Vector2 At, float Radius)> Mined(StratWorld w)
		{
			List<(Vector2, float)> pools = [];
			if (w.Clock < 71f && !Popped(w))
			{
				pools.AddRange(w.HitsFrom(HiddenMinefield, 56f).ConvertAll(static m => (m, 3f)));
			}

			if (w.Clock < 75.5f)
			{
				pools.AddRange(w.HitsFrom(EarthMissile, 56f).ConvertAll(static m => (m, 5.4f)));
				pools.AddRange(w.HitsFrom(IceMissile, 60f).ConvertAll(static m => (m, 9.4f)));
			}

			return pools;
		}

		static StratCue? Second(StratWorld w)
		{
			if (Holder(w, CompressedWater) is not { } water)
			{
				return null;
			}

			var tired = w.Who(H1)?.Statuses.ContainsKey(WaterDown) == true ? H1 : H2;
			var at = SecondWaterSpot(w.Position, water, tired);

			// The ice in the northwest is still there for a while.
			if (w.Clock < 75f && w.HitsFrom(IceMissile, 60f) is { Count: > 0 } ice && Vector2.Distance(ice[0], at) < 9.5f)
			{
				at = w.Position == M1 ? Off(-2f, -4.2f) : Off(0.3f, -5.6f);
			}

			return Clear(w, new(at, w.Position == water ? "Water: stack here" : w.Position == MT ? "Lightning: stay"
				: w.Position == tired ? "Take MT's lightning" : w.Position is H1 or H2 or R1 or R2 ? "Stack for the water" : "Stay") { Pools = Mined(w) });
		}

		// Who has the letter you need, or needs the one you have, among the other four.
		static PartyPosition? Other(StratWorld w)
		{
			var mine = LetterOf(w.You, Decrees);
			var need = LetterOf(w.You, Judgments);
			if (need < 0)
			{
				return null;
			}

			foreach (var p in Everyone)
			{
				if (IsSupport(p) == IsSupport(w.Position) || w.Who(p) is not { Dead: false } other)
				{
					continue;
				}

				var theirs = LetterOf(other, Decrees);
				if (mine >= 0 ? theirs < 0 && LetterOf(other, Judgments) == mine : theirs == need)
				{
					return p;
				}
			}

			return null;
		}

		// The Plasma Shield stands until about 94 at the latest.
		static bool ShieldIsGone(StratWorld w) => w.Clock > 95f || (w.Clock > 89f && w.Object(PlasmaShield) is not { Hp: > 0f });

		static StratCue? Pass(StratWorld w)
		{
			if (!ShieldIsGone(w) || LetterOf(w.You, Judgments) < 0)
			{
				return null;
			}

			// The one you pass with stays the same once found.
			return w.Keep("pass with", static w => Other(w)) is { } other ? Touch(w, other) : null;
		}

		static StratCue? Third(StratWorld w)
		{
			if (Holder(w, CompressedWater) is not { } water || Holder(w, CompressedLightning) is not { } spark || !IsSupport(spark))
			{
				return null;
			}

			var tired = Array.FindIndex(Everyone, p => p is H1 or H2 or R1 or R2 && p != spark && p != water && w.Who(p)?.Statuses.ContainsKey(WaterDown) == true);

			// One of AsuMech's NA parties has OT go around the ice at once: Lightning then goes to the one who stays out of the water.
			if (w.Position == spark && tired >= 0 && w.Practice && w.Clock > 101.5f && w.Keep("lightning to", w => w.Who(OT) is { } tank
				? (bool?)(Vector2.Distance(tank.At, Off(-12.8f, 8.4f)) > 5f) : null) == true)
			{
				return Clear(w, new(Off(7.4f, 6.6f), $"Lightning: to {Name((PartyPosition)tired)}"), (PartyPosition)tired);
			}

			return Clear(w, new(ThirdWaterSpot(w.Position, water, spark, tired < 0 ? MT : (PartyPosition)tired), w.Position == water ? "Water: stack here"
				: w.Position == spark ? "Lightning: to OT" : w.Position == OT ? "Share the lightning" : (int)w.Position == tired ? "Stay out of the water"
				: w.Position is MT or M2 ? "Stay" : "Stack for the water"));
		}

		// Who has the letter by now stands on its place; the other one with it comes from the side and stands on them.
		static StratCue? Line(StratWorld w)
		{
			var need = LetterOf(w.You, Judgments);
			if (need < 0)
			{
				return null;
			}

			if (w.Position == OT && w.Clock < 120.4f)
			{
				// Around the ice on its far side, so that he ends right behind it.
				if (w.You.At.X < Center.X - 15f || w.Clock > 116f)
				{
					_ = w.Keep("around the ice", static _ => (bool?)true);
				}

				var around = w.Keep<bool>("around the ice", static _ => null) == true;
				return Clear(w, new(around ? Off(-17.3f, -5.6f) : Off(-17f, 4.6f), "Hold him behind the ice"));
			}

			var slot = Letter(need);
			var letter = Letters[need];
			if (w.Keep<bool>("has it", w => w.Clock < 107f ? null : LetterOf(w.You, Decrees) == need) == true)
			{
				return Clear(w, new(slot, $"In line: {letter}") { Pools = Tornadoes(w) });
			}

			var beside = slot + new Vector2(0f, need is 0 or 1 ? 3.4f : -3.4f);
			var pair = Array.FindIndex(Everyone, p => IsSupport(p) != IsSupport(w.Position) && LetterOf(w.Who(p), Judgments) == need);
			return pair >= 0 && w.Who((PartyPosition)pair) is { } other && LetterOf(other, Decrees) == need && (LetterOf(w.You, Decrees) < 0 || LetterOf(w.You, Decrees) == need)
				&& Vector2.Distance(other.At, slot) < 1.5f && Vector2.Distance(w.You.At, beside) < 4f
				? new(other.At, $"Onto {Name((PartyPosition)pair)}: {letter}")
				: Clear(w, new(beside, $"Beside the line: {letter}") { Pools = Tornadoes(w) });
		}

		static List<(Vector2 At, float Radius)> Tornadoes(StratWorld w) => [(WestTornado, 2.5f), (EastTornado, 5f)];

		return
		[
			new(Blasters, "Clock", Phase, -5f, 20f, Spot(Clock, static p => p switch { MT => "Hold Brute Justice", OT => "Hold Cruise Chaser", _ => "Clock spot, touch nobody" })),
			new(Blasters, "Out", Phase, 19.9f, 26.7f, Out),
			new(Blasters, "Back", Phase, 26.7f, 33.4f, Spot(Clock, static _ => "Back to your clock spot")),
			new(Nisi, "First", Phase, 33.4f, 40.5f, static w => Touch(w, NisiPartner(w.Position))),
			new(WaterOne, "Stack", Phase, 33.4f, 48.2f, First),
			new(Circles, "Bait", Phase, 48.2f, 56.1f, Spot(MissileSpots, static p => p is OT or R1 ? "Bait the missile" : p == MT ? "Stay" : "Your side")),
			new(Circles, "Mines", Phase, 56.1f, 58.6f, Spot(MineSpots, static p => p is OT or R1 ? "In: bait the mine" : p == MT ? "Stay" : "Your side")),
			new(Circles, "Pop", Phase, 61.3f, 71f, static w => w.Position == OT && (w.Clock > 63.3f || !w.MarkedOnes("alex2_robo_icemissile0t", 57f).Exists(static p => p.You)) ? Mines(w) : null),
			new(Circles, "Share", Phase, 58.5f, 63.3f, Share),
			new(Nisi, "Second", Phase, 63.3f, 72.5f, static w => w.Position == R1 && w.Clock < 70f && !Popped(w)
				? new(Off(10.8f, 5.2f), "Wait: OT sets off the mines") { Pools = Mined(w) } : Touch(w, NisiPartner(w.Position))),
			new(WaterTwo, "Stack", Phase, 63.3f, 77.9f, Second),
			new(WaterTwo, "Flame", Phase, 77.9f, 95f, static w => (ShieldIsGone(w) && !IsTank(w.Position)) || (w.Position == MT && w.Clock < 81f) ? null
				: w.Position == MT && w.Object(BruteJustice) is { } justice
				? Clear(w, new(w.Clock > 87f ? w.You.At : Ahead(justice.At, Bearing(justice.At, EastTornado), 2.2f), "Right at him: flame over the tornado"))
				: Clear(w, new(Beside(w, Center + Of(w.Position, FlameSpots)), w.Position == OT ? "Hold him" : w.Clock < 87.5f ? "Out of the flame" : "Break the shield"))),
			new(Verdict, "Pass", Phase, 89f, 102f, Pass),
			new(WaterThree, "Stack", Phase, 89f, 107.7f, static w => ShieldIsGone(w) ? Third(w) : null),
			new(Gavel, "Line", Phase, 107.7f, 130f, Line),
			new(Jump, "Punch", Phase, 130f, 149.4f, Spot(PunchSpots, static p => IsTank(p) ? "Tanks together" : p == R1 ? null : "Beside him")),
			new(Jump, "Far", Phase, 137f, 153.4f, Spot(JumpSpots, static p => p == R1 ? "Far east: Super Jump" : IsTank(p) ? null : "West wall")),
			new(Jump, "Ray", Phase, 153.4f, 161.2f, Spot(RaySpots, static p => p == R1 ? "Out of the ray" : IsTank(p) ? null : "West wall")),
		];

		// OT is done with both, or somebody else was there.
		static bool Popped(StratWorld w) => w.HitsFrom(18514, 60f).Count >= 2;
	}

	private static bool IsMelee(PartyPosition p) => IsTank(p) || p is M1 or M2;

	#endregion
}
