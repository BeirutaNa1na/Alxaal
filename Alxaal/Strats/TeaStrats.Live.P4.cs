// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Marks for Perfect Alexander (the timeline's P6).
internal static partial class TeaStrats
{
	private const uint PerfectAlexander = 11349;
	private const uint FateProjection = 11350;
	private const uint FateTether = 98;
	private const uint Motion = 18558;
	private const uint Stillness = 18559;

	private static List<StratLive> LivePerfect(TeaStratPicks picks)
	{
		const string Phase = "P6";
		const string Word = "P4 Final Word";
		const string Optical = "P4 Optical Sight";
		const string Alpha = "P4 Fate Calibration α";
		const string Punish = "P4 Ordained Punishment";
		const string Beta = "P4 Fate Calibration β";
		const string Judgment = "P4 Almighty Judgment";
		var na = picks.Region == StratRegion.NA;

		// Behind him for the party, in front for who holds him.
		static Vector2? Fight(StratWorld w)
		{
			if (IsTank(w.Position))
			{
				return HoldsPerfect(w) ? Off(0.4f, -8.4f) : Off(5.4f, -8.2f);
			}

			return Center + Of(w.Position, [0f, 0f, 0f, 0f, 2.2f, 5.1f, 0.6f, 7.3f, -2f, 7.3f, -6.6f, 4.9f, -4.1f, 3.2f, -0.9f, 8.7f]);
		}

		// The three circles at once, then the big hit on one tank.
		static StratCue? Tanks(StratWorld w, float cast, bool shared)
		{
			if (!IsTank(w.Position))
			{
				return null;
			}

			var holder = w.Keep<bool>($"holds {cast}", w => w.Clock > cast + 0.5f ? HoldsPerfect(w) : null) ?? HoldsPerfect(w);
			if (w.Clock < cast + 8.3f)
			{
				return shared ? new(Off(holder ? -0.8f : 0.8f, -9.3f), "Tanks: share the three hits")
					: holder ? new(Off(0f, -9.3f), "Take all three: invulnerability") : new(Off(9.8f, -5f), "Away from the other tank");
			}

			return holder ? new(Off(-11.1f, -4.5f), "Away from the other tank") { Lead = 0.4f }
				: new(Off(shared ? 5.4f : 1.5f, shared ? -8.2f : -8.8f), "Provoke") { Lead = 0.4f };
		}

		StratLive Fighting(string mechanic, float from, float to) => StratLive.Idle(mechanic, "Fight", Phase, from, to, Fight);
		StratLive Capital(string key, float cast, bool shared) => new(Punish, key, Phase, cast - 1f, cast + 12f, w => Tanks(w, cast, shared));

		return
		[
			new(Word, "Line up", Phase, 14.9f, 25.3f, FinalWord),
			new(Word, "March", Phase, 25.3f, 32.8f, Marched),
			Fighting(Word, 0f, 39.7f),
			new(Optical, "First", Phase, 39.7f, 44.9f, w => OpticalSight(w, na, 39f, 44f)),
			new(Optical, "Second", Phase, 44.9f, 51f, w => OpticalSight(w, na, 45f, 50f)),
			Fighting(Optical, 51f, 57f),
			new(Alpha, "Watch", Phase, 62.5f, 83.4f, static w => Watch(w, 65.2f)),
			new(Alpha, "Checks", Phase, 83.4f, 102f, FateAlpha),
			Capital("First", 111.4f, true),
			Fighting(Punish, 102f, 131f),
			new(Beta, "Watch", Phase, 136.5f, 158.4f, static w => Watch(w, 139.9f)),
			new(Beta, "Before", Phase, 158.4f, 182.9f, static w => BetaOf(w) is { } part ? new(BetaBefore(part), $"{BetaName(part)}: {(part == BetaPart.LightBeacon ? "north" : "east")}") : null),
			new(Beta, "Jumps", Phase, 182.9f, 190f, BetaJumps),
			new(Beta, "Sight", Phase, 189.9f, 195.7f, BetaSight),
			new(Beta, "Under", Phase, 195.7f, 201.4f, BetaUnder),
			Capital("Second", 211.35f, false),
			Fighting(Punish, 201.4f, 232f),
			new(Judgment, "First", Phase, 230f, 250f, static w => Almighty(w, 229f)),
			Capital("Third", 257f, false),
			Fighting(Judgment, 248f, 276f),
			new(Judgment, "Second", Phase, 272.4f, 296f, static w => Almighty(w, 271f)),
			Fighting(Judgment, 290f, 306f),
			new("P4 Temporal Prison", "Jails", Phase, 306f, 360f, w => Array.IndexOf(Prisoners(na), w.Position) is >= 0 and var jail
				? new(At(45f + (45f * jail), 12f), $"{jail + 1}: your circle")
				: new(Off(0f, 4.6f), "You stay free")),
		];
	}

	// Side to side for Ordained Motion: only just before the check, and in strides, so it doesn't look like shaking.
	private const float Stride = 1.4f;

	private static bool Moves(StratWorld w, float check) => w.Clock > check - 1.1f && w.Clock < check + 0.25f;

	private static bool HoldsPerfect(StratWorld w)
	{
		if (w.Objects.Exists(static o => o.Id == PerfectAlexander && o.OnYou))
		{
			return true;
		}

		// Nobody's target while he casts in the middle: the last one stays.
		return w.Position == MT && !w.Objects.Exists(static o => o.Id == PerfectAlexander && Vector2.Distance(o.At, Center) < 3f);
	}

	#region The Final Word

	private static readonly uint[] FinalWords = [LightBeacon, DarkBeacon, LightFollower, DarkFollower];

	private static StratCue? FinalWord(StratWorld w)
	{
		if (w.Keep<Vector2>("final word", FinalSpot) is not { } at)
		{
			return null;
		}

		var move = w.Began(Motion, 16f) ? true : w.Began(Stillness, 16f) ? false : (bool?)null;
		var before = w.Clock < 21.6f;
		return new(at, move is { } known && before ? known ? "Keep moving" : "Stand still" : w.Has(LightBeacon, DarkBeacon) ? "Beacon: here" : "Line up")
		{
			Pace = move == true && Moves(w, 21.4f) ? new Vector2(Stride, 0f) : null,
			Still = move == false && w.Clock is > 19.8f and < 21.6f,
		};
	}

	private static Vector2? FinalSpot(StratWorld w)
	{
		var word = Array.FindIndex(FinalWords, id => w.Has(id));
		if (word < 0)
		{
			return null;
		}

		var place = 0;
		foreach (var p in Everyone)
		{
			if (p < w.Position && w.Who(p) is { } other && other.Statuses.ContainsKey(FinalWords[word]))
			{
				place++;
			}
		}

		return word switch
		{
			0 => Off(0.1f, -15.4f),
			1 => Off(0f, 14.4f),
			2 => Off((place - 1) * 0.6f, 10.4f),
			_ => Off((place - 1) * 0.6f, 12.2f),
		};
	}

	// The march takes everyone but the two beacons north, and right after it comes the other of motion and stillness.
	private static StratCue? Marched(StratWorld w)
	{
		if (w.Keep<Vector2>("final word", FinalSpot) is not { } from)
		{
			return null;
		}

		var beacon = MathF.Abs(from.Y - Center.Y) > 14f;
		var at = beacon ? from : from - new Vector2(0f, 20f);
		var move = w.Began(Stillness, 16f) && !w.Began(Stillness, 26f);
		return new(at, w.Clock < 28.5f ? beacon ? "Beacon: stay" : "The march: touch nobody" : move ? "Keep moving" : "Stand still")
		{
			Pace = move && Moves(w, 32.5f) ? new Vector2(Stride, 0f) : null,
			Still = !move && w.Clock > 30.8f,
		};
	}

	#endregion

	private static StratCue? OpticalSight(StratWorld w, bool na, float since, float marks)
	{
		if (w.Began(18570, since))
		{
			return new(Center + Of(w.Position, OpticalSpread(na)), "Spread");
		}

		var marked = w.MarkedOnes("com_share0c", marks > 45f ? marks - 5f : since);
		if (!w.Began(18571, since) || marked.Count < 2)
		{
			return null;
		}

		var (one, two) = (w.PositionOf(marked[0]), w.PositionOf(marked[1]));
		return new(OpticalStack(na, w.Position, one < two ? one : two, one < two ? two : one), "Stack: your group");
	}

	/// <summary>Which of the eight clones is yours, in the order the game made them: that decides everything it does.</summary>
	private static int? CloneOf(StratWorld w, float since) => w.Clock < since ? null : w.Keep<int>($"clone {since}", w =>
	{
		var clones = w.Objects.FindAll(static o => o.Id == FateProjection);
		if (clones.Count < 6)
		{
			return null;
		}

		clones.Sort(static (a, b) => a.Key.CompareTo(b.Key));
		var tied = w.Links.Find(l => l.Id == FateTether && l.To == w.You.Id);
		if (tied.Id == FateTether)
		{
			return clones.FindIndex(c => Vector2.Distance(c.At, tied.From) < 0.3f) is >= 0 and var mine ? mine + 8 - clones.Count : null;
		}

		// AsuMech's tethers don't always reach the game. Its clones appear on their players.
		if (!w.Practice || w.Clock > since + 2.2f)
		{
			return null;
		}

		float Away(int i) => Vector2.Distance(clones[i].At, w.You.At);
		var (nearest, next) = (0, float.MaxValue);
		for (var i = 1; i < clones.Count; i++)
		{
			(nearest, next) = Away(i) < Away(nearest) ? (i, Away(nearest)) : (nearest, MathF.Min(next, Away(i)));
		}

		return w.Clock > since + 0.9f && Away(nearest) < 0.6f && next - Away(nearest) > 0.25f ? nearest : null;
	});

	// It has to be found while the clone is there: later marks only ask for it again.
	private static StratCue? Watch(StratWorld w, float since)
	{
		_ = CloneOf(w, since);
		return new(Near(Off(0f, 3f), w.Position), "Watch your clone");
	}

	private static StratCue? FateAlpha(StratWorld w)
	{
		if (CloneOf(w, 65.2f) is not { } clone)
		{
			return null;
		}

		// The one that shows motion or stillness is the one without Sacrament.
		var way = w.Keep<float>("safe clone", static w =>
		{
			var tells = w.Started(18584);
			tells.AddRange(w.Started(18858));
			tells.RemoveAll(static t => t.Start < 60f);
			return tells.Count > 0 ? CloneBearing(Bearing(Center, tells[0].At) is > 180f ? 1 : 2) : null;
		});
		if (way is not { } safe)
		{
			return null;
		}

		var (first, second) = (Shown(w, 19213, 19214), Shown(w, 18585, 18586));
		var card = clone switch { 7 => 1, 6 => 0, >= 3 => clone + 2, _ => clone + 2 };
		var name = clone switch { 7 => "Shared Sentence", 6 => "Defamation", >= 3 => "Aggravated Assault", _ => "Nothing" };
		var at = AlphaSpot(safe, card);

		// Along the wall, not into it. Those with Aggravated Assault stand side by side there, so they go in and out, a bit less far.
		var inward = Vector2.Normalize(Center - at);
		var pace = clone is >= 3 and < 6 ? inward * 0.9f : new Vector2(-inward.Y, inward.X) * Stride;
		var t = w.Clock;
		var now = t < 96.4f ? first : second;
		string Says(bool? move) => move switch { true => "keep moving", false => "stand still", _ => "?" };
		return new(at, t < 94f ? $"{name}: first {Says(first)}, then {Says(second)}" : t < 100.5f ? Says(now) is var says ? char.ToUpperInvariant(says[0]) + says[1..] : name : name)
		{
			Pace = now == true && (Moves(w, 96.15f) || Moves(w, 100.2f)) ? pace : null,
			Still = now == false && t is (> 94.7f and < 96.4f) or (> 98.7f and < 100.5f),
		};

		static bool? Shown(StratWorld w, uint motion, uint still) => w.HitsFrom(motion, 60f).Count > 0 ? true : w.HitsFrom(still, 60f).Count > 0 ? false : null;
	}

	#region Fate Calibration β

	private static readonly BetaPart[] BetaOrder =
		[BetaPart.LightFar, BetaPart.DarkFar, BetaPart.LightNear, BetaPart.DarkNear, BetaPart.LightShared, BetaPart.Dark, BetaPart.LightBeacon, BetaPart.DarkBeacon];

	private static BetaPart? BetaOf(StratWorld w) => CloneOf(w, 139.9f) is { } clone ? BetaOrder[clone] : null;

	private static string BetaName(BetaPart part) => part switch
	{
		BetaPart.LightBeacon => "Light beacon",
		BetaPart.DarkBeacon => "Dark beacon",
		BetaPart.LightFar => "Light, Restraining Order",
		BetaPart.DarkFar => "Dark, Restraining Order",
		BetaPart.LightNear => "Light, House Arrest",
		BetaPart.DarkNear => "Dark, House Arrest",
		BetaPart.LightShared => "Light, Shared Sentence",
		_ => "Dark, nothing else",
	};

	private static StratCue? BetaJumps(StratWorld w)
	{
		if (BetaOf(w) is not { } part)
		{
			return null;
		}

		// The beacons hold still while the others march.
		if (part is BetaPart.LightBeacon or BetaPart.DarkBeacon && w.Clock < 186.9f)
		{
			return new(BetaBefore(part), "Stay while the others march");
		}

		return new(BetaJump(part), part is BetaPart.DarkBeacon or BetaPart.DarkFar or BetaPart.Dark ? "Jump: to the wall" : "Together in the north") { Lead = 0.3f };
	}

	private static StratCue? BetaSight(StratWorld w)
	{
		if (BetaOf(w) is not { } part)
		{
			return null;
		}

		var spread = w.HitsFrom(18592, 158f).Count > 0;
		return !spread && w.HitsFrom(18593, 158f).Count == 0 ? null
			: new(BetaOptical(part, spread), spread ? "Spread" : part is BetaPart.LightBeacon or BetaPart.LightFar or BetaPart.LightNear or BetaPart.LightShared ? "Lights stack" : "Darks stack");
	}

	private static StratCue? BetaUnder(StratWorld w)
	{
		if (BetaOf(w) is not { } part || w.HitsFrom(18590, 158f) is not { Count: > 0 } shown)
		{
			return null;
		}

		// The jump in the east, the south or the west: he lands where that player waited.
		var place = shown[0].X - Center.X is var x && x > 12f ? Off(18.4f, 0f) : x < -12f ? Off(-18.3f, 0.2f) : Off(-0.2f, 18.2f);
		if (w.Objects.Find(o => o.Id == PerfectAlexander && Vector2.Distance(o.At, place) < 5f) is { Id: PerfectAlexander } him)
		{
			place = him.At;
		}

		// As far in as needed: some have the whole arena to cross.
		var from = BetaOptical(part, w.HitsFrom(18592, 158f).Count > 0);
		var at = place + (Vector2.Normalize(from - place) * MathF.Min(5f, Vector2.Distance(from, place)));
		return new(at, "Under this clone") { Lead = 0.6f };
	}

	#endregion

	private static StratCue? Almighty(StratWorld w, float since)
	{
		// By his own cast: it doesn't come at the same time in every pull.
		var casts = w.Started(18574).FindAll(c => c.Start >= since);
		if (casts.Count == 0 || w.Clock - casts[^1].Start is not (< 19.5f and var t))
		{
			return null;
		}

		var cast = casts[^1].Start;
		var sets = new List<int>();
		foreach (var tile in w.HitsFrom(18575, cast))
		{
			var set = Array.FindIndex(Trines, s => Array.Exists(s, spot => Vector2.Distance(Off(spot.X, spot.Z), tile) < 2f));
			if (set >= 0 && !sets.Contains(set))
			{
				sets.Add(set);
			}
		}

		if (sets.Count < 2)
		{
			return new(Near(Off(0f, 8f), w.Position), "Wait here: watch the first two sets");
		}

		// The last set is the one that's left.
		var (start, goal) = TrineSpots(sets[0], 3 - sets[0] - sets[1]);
		return t < 13.8f ? new(Near(start, w.Position), "Only the last set hits here")
			: t < 18.4f ? new(Near(goal, w.Position), "The first set is over: here") : new(Near(goal, w.Position), "Irresistible Grace: together");
	}
}
