// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// Marks for P2: Ifrit.
internal static partial class UwuStrats
{
	// He dashes from one wall while two of the four walls get a plume: the safe one is beside his way.
	private static StratCue? PlumeWall(StratWorld w) => w.Keep<float>("plumes", static w =>
	{
		if (w.Cast(11103) is not { } dash)
			return null;

		var along = Quarter(Bearing(Center, dash.At));
		foreach (var side in (float[])[along + 90f, along + 270f])
		{
			var wall = At(side, 18f);
			if (w.Casts.Exists(c => c.Action == 11105 && Vector2.Distance(c.At, wall) < 3f))
				return side + 180f;
		}

		return null;
	}) is { } safe ? new(Near(At(safe, 17f), w.Position), "To the wall without a plume") : null;

	// Whoever has him stands south of him, everyone else north.
	private static Vector2? InMiddle(StratWorld w) => HasBoss(w, Ifrit) ? Off(0f, 5f) : Near(Off(0f, -4.6f), w.Position);

	// Which way the nails stand: always the same picture, turned to one of four sides.
	private static float? NailsWay(StratWorld w) => w.Keep<float>("nails", static w =>
	{
		// Later his four clones come from the same four places, and an AsuMech run can begin there.
		foreach (var (id, near, far) in ((uint, float, float)[])[(InfernalNail, 8f, 12f), (Ifrit, 18f, 21f)])
		{
			var at = w.Objects.FindAll(o => o.Id == id && Vector2.Distance(o.At, Center) is var d && d > near && d < far).ConvertAll(static o => Eighth(Bearing(Center, o.At)));
			if (at.Count < 4)
				continue;

			for (var way = 0f; way < 360f; way += 90f)
			{
				if (Array.TrueForAll(Nails(way), n => at.Contains(n % 360f)))
					return way;
			}
		}

		return null;
	});

	private static readonly float[] Counterclockwise = [60f, 26.5f, -7f, -40.5f];
	private static readonly float[] Clockwise = [160f, 193.5f, 227f, 260.5f];
	private static readonly float[] ToParty = [100f, 66.5f, 33f, -0.5f];

	private static List<StratLive> LiveIfrit(UwuStratPicks picks)
	{
		const string Phase = "P2";
		const string Plumes = "P2 Radiant Plume";
		const string NailsStep = "P2 Infernal Nails";
		const string Corner = "P2 Crimson Cyclone 1";
		const string Dash = "P2 Crimson Cyclone 2";

		static bool Searing(StratWorld w) => w.Has(SearingWind);

		static Vector2 Rim(float way, float bearing, float far = 16.5f) => At(bearing + way - 180f, far);

		static Vector2 Spot(float way, float x, float z) => Turn(Off(x, z), way - 180f);

		// Four Eruptions two seconds apart, always where the two stand who are the furthest away.
		static StratCue? Eruptions(StratWorld w, float first, float[] rim, string text, float[]? otherRim = null)
		{
			if (NailsWay(w) is not { } way)
				return null;

			if (w.Clock > first + 6.05f)
				return (first < 60f ? AtNails(w) : InCorner(w)) is { } party ? new(party, "Back to the party") { Flows = true } : null;

			var gone = w.Clock < first ? 0 : (int)MathF.Min(3f, 1f + ((w.Clock - first) / 2f));
			return new(Rim(way, rim[gone], 16.8f), gone == 0 ? text : "On along the wall")
			{
				Flows = gone > 0,
				Other = otherRim == null ? null : (Rim(way, otherRim[gone], 16.8f), w.Position == R1 ? "R2's side" : "R1's side"),
			};
		}

		// AsuMech's R1 always goes left.
		StratCue? Nailed(StratWorld w)
		{
			if (NailsWay(w) is not { } way)
				return null;

			if (Searing(w))
				return new(Rim(way, 112.5f), "Searing Wind: away from everyone");

			if (HasBoss(w, Ifrit))
				return new(Spot(way, -9.5f, -3.5f), "Pull Ifrit between the two close nails");

			if (w.Position is not (R1 or R2) || w.Clock is not (> 32f and < 48f))
				return null;

			var left = w.Practice || picks.Nails == UwuNails.Left ? R1 : R2;
			var (mine, others) = w.Position == left ? (Counterclockwise, Clockwise) : (Clockwise, Counterclockwise);
			return Eruptions(w, 38.95f, mine, "Bait Eruptions here", others);
		}

		static Vector2? AtNails(StratWorld w) => NailsWay(w) is not { } way ? null : HasBoss(w, Ifrit) ? Spot(way, -9.5f, -3.5f) : Near(Spot(way, 1.5f, -1.5f), w.Position);

		// The corner clockwise of the last nail.
		static Vector2? InCorner(StratWorld w) => NailsWay(w) is not { } way ? null : HasBoss(w, Ifrit) ? Rim(way, 315f, 17.6f) : Near(Rim(way, 315f, 15.8f), w.Position);

		static StratCue? Cornered(StratWorld w)
		{
			if (NailsWay(w) is not { } way || InCorner(w) is not { } corner)
				return null;

			if (IsHealer(w.Position) && Searing(w))
			{
				// Two healers have it at once from the second Inferno Howl on: the later one goes one corner clockwise of the party.
				if (w.Clock > 106.9f)
					return new(Rim(way, 90f), "Searing Wind: across from the party");

				var second = w.Got(w.You, SearingWind) is { } got && got > 85f;
				return new(Rim(way, second ? 45f : 225f), "Searing Wind: a corner for yourself");
			}

			if (w.Position is R1 or R2 && w.Clock is > 69.6f and < 86f)
				return Eruptions(w, 77.65f, ToParty, "Bait Eruptions here");

			return new(corner, HasBoss(w, Ifrit) ? "Pull Ifrit into the corner" : "Corner clockwise of the last nail");
		}

		// Which of the four has awakened.
		static int? Blue(StratWorld w) => NailsWay(w) is { } way && Nails(way) is var order ? w.Keep<int>("blue", w => Array.FindIndex(order, n
			=> w.Objects.Exists(o => o.Id == Ifrit && o.State != 0 && Vector2.Distance(o.At, At(n, 19.5f)) < 3f)) is >= 0 and var i ? i : null) : null;

		// First his clones pass one after the other, and the blue one comes back as a cross two seconds after its own dash.
		static StratCue? Last(StratWorld w)
		{
			if (NailsWay(w) is not { } way)
				return null;

			// The first of the four begins right after they come, and they follow 1.4 seconds apart.
			var order = Nails(way);
			var begun = w.Keep<float>("dashes", w => w.Started(11103).Exists(s => s.Start > w.Clock - 6f && Vector2.Distance(s.At, At(order[0], 19.5f)) < 3f) ? w.Clock : null);
			var awake = Blue(w);
			var since = begun is { } b ? w.Clock - b : -1f;
			var far = awake is 1 or 3;

			// Close to where the first one passes, as the way across to the third spot is long.
			var step = since > (far ? 4.2f : 99f) ? -76f : since > 2.3f ? far ? -54f : -45f : -10f;
			var across = Searing(w) ? 180f : 0f;
			var at = At(order[3] + step + across, 16.5f);
			return new(across > 0f ? at : Tight(at, w.Position), step == -10f ? across > 0f ? "Wait across from the party" : "Wait at the last nail" : "One step counterclockwise") { Flows = step != -10f && since > 3.4f };
		}

		static bool Clones(StratWorld w) => w.Objects.FindAll(static o => o.Id == Ifrit && Vector2.Distance(o.At, Center) is > 18f and < 21f).Count >= 4;

		// How long after they came the last of them has passed: the cross of the last one is the latest. The tank has a long way back.
		static float Passed(StratWorld w) => Blue(w) is >= 0 and < 3 ? 9.9f : 11.5f;

		// They only come when he lives that long, and by then the clock can be anywhere.
		static bool Dashes(StratWorld w) => w.Keep<bool>("clones", static w => Clones(w) ? true : null) == true
			&& w.Keep<float>("clones since", static w => Clones(w) ? w.Clock : null) is { } since && w.Clock < since + Passed(w);

		// Geocrush: to the south, but out on your own side when you are north of him. The way across goes right through him.
		static Vector2 OutOfMiddle(StratWorld w) => w.Keep<Vector2>("out of the middle", static w => w.You is { At: var at } && at.Y < Center.Y - 3f
			? At(Bearing(Center, at), Math.Clamp(Vector2.Distance(at, Center), 15f, 18f)) : null) ?? Near(Off(0f, 15f), w.Position);

		// Seconds since the clones came, once their dashes are over.
		static float After(StratWorld w) => w.Keep<float>("clones since", static w => Clones(w) ? w.Clock : null) is { } since && w.Clock > since + Passed(w) ? w.Clock - since : 0f;

		// He has one more set of Eruptions if he lives through the dashes: from the south up along the east side.
		static StratCue? LastBaits(StratWorld w)
		{
			var since = After(w);
			if (w.Position is not (R1 or R2) || since is < 26.4f or > 36f || Searing(w))
				return null;

			var gone = since < 29.8f ? 0 : (int)MathF.Min(3f, 1f + ((since - 29.8f) / 2f));
			return new(At(150f - (33.5f * gone), 16.5f), gone == 0 ? "Bait Eruptions here" : "On along the wall") { Flows = gone > 0 };
		}

		return
		[
			new(Dash, "Dash", Phase, 60f, 160f, Last) { If = Dashes },
			Rest(Plumes, "Middle", Phase, 6.5f, IfritsBurst, InMiddle, "Vulcan Burst: knockback immunity on"),
			Rest(Plumes, "Middle", Phase, 0f, 27.4f, InMiddle, "North of Ifrit"),
			new(NailsStep, "Nails", Phase, 27.4f, 58f, Nailed),
			Rest(NailsStep, "Nails", Phase, 27.4f, 58.8f, AtNails, "Between the nails"),
			Rest(NailsStep, "Kill", Phase, 58.8f, 67.2f, static w => Near(Center, w.Position), "In the middle"),
			new(Corner, "Bait", Phase, 67.2f, 85f, Cornered) { If = static w => !Clones(w) },
			new(Corner, "Dash", Phase, 85f, 91f, Cornered) { If = static w => !Clones(w) },
			new(Corner, "Stack", Phase, 91f, 118f, Cornered) { If = static w => !Clones(w) && !w.Began(11517, 0f) },
			Rest(Corner, "Stack", Phase, 107.5f, 118f, static w => Clones(w) || After(w) > 0f ? null : InCorner(w), "Stay in the corner"),
			new(NailsStep, "Nails", Phase, 60f, 190f, LastBaits) { If = static w => After(w) > 0f },
			Rest(Dash, "Dash", Phase, 60f, 190f, static w => After(w) <= 0f ? null : Searing(w) ? Off(13f, 5f) : HasBoss(w, Ifrit) ? Off(-12.5f, 0f) : Near(Off(-4f, 5f), w.Position), "Behind Ifrit"),
			// AsuMech's own Titan run: he is in the middle, not to be seen yet (in the gaols on their own he was, and goes to the wall). You may still stand there from the last run, and it's a long
			// way.
			new("P3 Upheaval", "Run", string.Empty, 0.3f, 12f, static w => w.Practice
				&& w.Keep<float>("titan was there", static w => w.Object(Titan) is { Hidden: false } ? w.Clock : null) is null && w.Object(Titan) is { Hidden: true } titan && Vector2.Distance(titan.At, Center) < 4f
				&& w.Object(Garuda) is null && w.Object(Ifrit) is null && w.Object(UltimaWeapon) is null ? new(OutOfMiddle(w), "Away from the middle: Titan lands there") : null),
			Rest("P3 Upheaval", "Run", Phase, 96f, 104f, static w => w.Began(11517, 0f) ? OutOfMiddle(w) : null, "Away from the middle: Titan lands there"),
		];
	}
}
