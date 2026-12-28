// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's marks for P2 and the crystals after it.
internal static partial class FruStrats
{
	/// <summary>The lock-on mark of Frigid Stone.</summary>
	private const string FrigidStone = "tag_ae5m_8s_0v";

	private const uint HolyPuddle = 0x1EBC4F;
	private const string RayMark = "share_laser_5sec_0t";

	/// <summary>Your part in Light Rampant. Tower: which one, -1 for the puddles. First: from the north (NA west).</summary>
	private readonly record struct RampantPlace(int Tower, bool First);

	private readonly record struct RedMirrors(float One, float Two);

	/// <summary>A slide over the ice, and when the way is free on the phase's clock.</summary>
	private readonly record struct SlideWay(Vector2 To, float Go);

	private static List<StratLive> LiveP2(bool na)
	{
		const string Phase = "P2";
		const string Slap = "P2 Quadruple Slap";
		const string Dust = "P2 Diamond Dust";
		const string Mirror = "P2 Mirror, Mirror";
		const string Rampant = "P2 Light Rampant";
		const string Crystals = "P2 Crystals";

		static StratCue? Buster(StratWorld w) => IsTank(w.Position) && w.Holds(ShivaP2) ? new(SlapSpot, "Tankbuster") : null;

		// The line of the first two icicles, clockwise from north; and whether the supports are marked with the stones.
		static float? Axis(StratWorld w) => w.Keep<float>("icicles", static w => w.Started(40198) is [var first, ..] ? Eighth(Bearing(Center, first.At)) % 180f : null);
		static bool? SupportsMarked(StratWorld w) => w.Keep<bool>("stones", static w =>
			w.MarkedOnes(FrigidStone, 33f) is [var one, ..] ? one.Tank || one.Healer : null);
		static bool? Axe(StratWorld w) => w.Keep("kick", static w => Which(w, 33f, 40202, 40203));

		static StratCue? Kick(StratWorld w, bool drop)
		{
			if (Axis(w) is not { } axis || SupportsMarked(w) is not { } supports || Axe(w) is not { } axe)
			{
				return null;
			}

			var marked = IsSupport(w.Position) == supports;
			var at = At(DustWay(w.Position, marked, axis), drop ? DustDrop(axe, marked) : DustKick(axe, marked));
			return new(at, drop ? marked ? "Drop the puddle" : "Out of the icicles" : axe ? "Out" : "In");
		}

		// Which way the knockback takes you. The needles come from where the stones fell; until that is known, from where they should fall.
		static float? Thrown(StratWorld w)
		{
			if (Axis(w) is not { } axis || SupportsMarked(w) is not { } supports || Axe(w) is not { } axe)
			{
				return null;
			}

			var stars = w.HitsFrom(40199, 41f);
			if (stars.Count < 4)
			{
				stars = [];
				foreach (var p in Everyone)
				{
					if (IsSupport(p) == supports)
					{
						stars.Add(At(DustWay(p, true, axis), DustDrop(axe, true)));
					}
				}
			}

			return ClearOfNeedles(DustSide(w.Position, axis), stars);
		}

		// Your light party's way around the arena, from its end of the icicles' line.
		(float Start, float Turn)? Run(StratWorld w)
		{
			if (w.Started(40208) is not [var holy, ..])
			{
				return null;
			}

			_ = Puddles(w, 0f);
			var start = Axis(w) is { } axis ? DustSide(w.Position, axis)
				: w.Keep("holy start", static w => w.Clock > 50.2f && Vector2.Distance(w.You.At, Center) > 9f ? Eighth(Bearing(Center, w.You.At)) : (float?)null);
			if (start is not { } from)
			{
				return null;
			}

			// AsuMech's NA party sets off a little further on when she is on your own line.
			var turn = HolyTurn(na, from, Eighth(Bearing(Center, holy.At)));
			return (na && w.Practice && turn > 120f ? from + 15f : from, turn);
		}

		// Holy's puddles that are still there at that time. Each lasts for 10.8s; the first look at one is kept.
		static List<Vector2> Puddles(StratWorld w, float at)
		{
			var there = new List<Vector2>();
			foreach (var thing in w.Objects)
			{
				if (thing.Id == HolyPuddle && w.Keep($"puddle {thing.At.X:F0} {thing.At.Y:F0}", static w => (float?)w.Clock) is { } since && since + 10.9f > at)
				{
					there.Add(thing.At);
				}
			}

			return there;
		}

		StratCue? Holy(StratWorld w) => Run(w) is var (start, turn)
			? new(HolySpot(start, turn, Passed(w, 51.5f, 53.1f, 54.7f, 56.2f)), HolyWords(turn)) { Around = 14f }
			: null;

		StratCue? Gaze(StratWorld w)
		{
			if (Run(w) is not var (start, turn))
			{
				return null;
			}

			var at = HolySpot(start, turn, 4);
			return new(at, "Look away")
			{
				Look = w.Object(ShivaP2) is { } shiva && Vector2.Distance(shiva.At, Center) > 14f ? (Bearing(at, shiva.At) + 180f) % 360f : null,
			};
		}

		// Next to her reflection, or with a puddle in the way, no slide takes you behind it: first over to where one does.
		static StratCue? Cross(StratWorld w)
		{
			if (w.Started(40208) is not [var holy, ..])
			{
				return null;
			}

			var shiva = Bearing(Center, holy.At);
			var from = w.Keep("ice start", static w => (Vector2?)w.You.At) ?? w.You.At;
			return w.Keep("cross", w =>
			{
				if (SlideSpot(from, shiva, true, Puddles(w, 65f)) != null)
				{
					return null;
				}

				for (var go = w.Clock + 0.7f; go < 61.6f; go += 0.1f)
				{
					if (SlideSpot(from, shiva, false, Puddles(w, go), Puddles(w, 65f), true) is { } to)
					{
						return new SlideWay(to, go);
					}
				}

				return (SlideWay?)null;
			}) is { } way ? new(way.To, "Slide over here") { Slides = true, Lead = MathF.Max(way.Go - w.Clock, 0.7f) } : null;
		}

		// Her reflection's two cleaves, from where you are on the ice: front first is only safe behind her. A way that a puddle still
		// covers is shown with the time to wait for it.
		static StratCue? Slide(StratWorld w, bool second)
		{
			_ = Puddles(w, 0f);
			if (w.Keep("cleave", static w => w.Cast(40193, 40194)) is not { } cleave)
			{
				return null;
			}

			var from = w.Keep($"ice {second}", static w => (Vector2?)w.You.At) ?? w.You.At;
			if (w.Keep($"slide {second}", w =>
			{
				var (shiva, behind) = (Bearing(Center, cleave.At), cleave.Action == 40193 != second);
				foreach (var sure in (ReadOnlySpan<bool>)[true, false])
				{
					for (var go = w.Clock + (second ? 0.4f : 0.7f); go < (second ? 67.6f : 65.4f); go += 0.1f)
					{
						if (SlideSpot(from, shiva, behind, Puddles(w, go), second || !sure ? null : Puddles(w, 67.3f)) is { } to)
						{
							return new SlideWay(to, go);
						}
					}
				}

				return SlideSpot(from, shiva, behind) is { } any ? new SlideWay(any, w.Clock) : (SlideWay?)null;
			}) is not { } way)
			{
				return null;
			}

			var wait = way.Go - w.Clock;
			return new(way.To, SlideWords(from, way.To)) { Slides = true, Lead = MathF.Max(wait, second ? 0.4f : 0.7f) };
		}

		// In a line behind the marked player: where the others go.
		static StratCue? Ray(StratWorld w)
		{
			// AsuMech's party comes to you when you're the marked one, else it stacks in the north.
			if (w.Practice)
			{
				return w.Keep("ray", static w => w.MarkedOnes(RayMark, 71f).Exists(static p => p.You) ? w.You.At : (Vector2?)null) is { } mine
					? new(mine, "Stay, they stack on you")
					: new(At(0f, 4f), "Stack in one line");
			}

			var way = Vector2.Zero;
			foreach (var p in w.Party)
			{
				if (!p.Dead && Vector2.Distance(p.At, Center) > 1f)
				{
					way += Vector2.Normalize(p.At - Center);
				}
			}

			return way.Length() > 3f ? new(At(Bearing(Center, Center + way), 6f), "Stack in one line") : null;
		}

		static float? Blue(StratWorld w) => w.Effect(Appears, 1, 8, 80f) is { } place ? (place - 1) * 45f : null;

		StratCue? First(StratWorld w)
		{
			if (Blue(w) is not { } blue)
			{
				return null;
			}

			// She casts where she stands; until then her spot is the one she's pulled to.
			var shiva = w.Cast(40203) is { } kick && Vector2.Distance(kick.At, Center) > 3f ? kick.At : At(blue + 180f, 8f);
			return new(AtShiva(w.Position)
				? MirrorSpot(na, w.Position, shiva, blue + 180f)
				: MirrorSpot(na, w.Position, At(blue, 20f), blue), MirrorWords(w.Position));
		}

		static RedMirrors? Reds(StratWorld w) => w.Keep("reds", static w =>
		{
			var reds = w.Started(40205);
			return reds.Count > 1 ? new RedMirrors(Eighth(Bearing(Center, reds[0].At)), Eighth(Bearing(Center, reds[1].At))) : (RedMirrors?)null;
		});

		// Whether the healers' and ranged players' red mirror is clockwise of the other one.
		static bool Clockwise(float blue, RedMirrors reds) =>
			MathF.IEEERemainder(RedMirror(H1, blue, reds.One, reds.Two) - RedMirror(MT, blue, reds.One, reds.Two), 360f) > 0f;

		StratCue? Second(StratWorld w) => Blue(w) is { } blue && Reds(w) is { } reds
			? new(RedMirrorSpot(na, w.Position, RedMirror(w.Position, blue, reds.One, reds.Two), Clockwise(blue, reds)), "At the red mirror")
			: null;

		StratCue? AtMirrors(StratWorld w)
		{
			if (Blue(w) is not { } blue || Reds(w) is not { } reds || Which(w, 110f, 40220, 40221) is not { } pairs)
			{
				return null;
			}

			return new(w.Practice ? PracticeAfterMirror(na, w.Position, pairs, RedMirror(MT, blue, reds.One, reds.Two), RedMirror(H1, blue, reds.One, reds.Two))
				: AfterMirrorSpot(na, w.Position, pairs, RedMirror(w.Position, blue, reds.One, reds.Two), Clockwise(blue, reds)), BanishWords(pairs));
		}

		// Your tower, or your side for the puddles if you're one of the two without a chain.
		RampantPlace? Rampage(StratWorld w) => w.Keep<RampantPlace>("rampant place", w =>
		{
			static bool Chained(StratPlayer p) => p.Statuses.ContainsKey(LightChains[0]) || p.Statuses.ContainsKey(LightChains[1]);
			return w.Party.FindAll(Chained).Count != 6 ? null : w.Whoever<RampantPlace>(who =>
			{
				var free = Array.FindAll(Everyone, p => !Chained(who(p)));
				if (free is not [var one, var two])
				{
					return null;
				}

				return w.Position == one || w.Position == two
					? new RampantPlace(-1, DropsFirst(na, w.Position, w.Position == one ? two : one))
					: new RampantPlace(Tethered(one, two).IndexOf(w.Position), false);
			});
		});

		// All of them in one run; the next spot comes right after each hit has picked its place.
		StratCue? Hammers(StratWorld w)
		{
			if (Rampage(w) is not { Tower: < 0 } mine)
			{
				return null;
			}

			var down = Passed(w, 136.4f, 138f, 139.55f, 141.1f);
			return new(PuddlePath(na, mine.First)[down], down == 0 ? "First puddle here" : down == 4 ? "Last puddle here" : "Next puddle here") { Around = down == 0 ? 0f : 0.1f };
		}

		StratCue? LightTower(StratWorld w) => Rampage(w) is { Tower: >= 0 } mine ? new(RampantTowers[mine.Tower], "Your tower") : null;

		// As in kills: a moment on the start spot so that everyone can see who has no chain, then halfway to the tower, and in once the first
		// puddles are down. The towers in the north and south have no such spot: the puddles begin there.
		StratCue? RampantWait(StratWorld w) => new StratCue(RampantStart(w.Position), Rampage(w) is not { } mine ? "Your start spot"
			: mine.Tower < 0 ? "Wait, then the puddles" : $"Wait, then tower {Compass[(int)(Eighth(Bearing(Center, RampantTowers[mine.Tower])) / 45f) % 8]}");

		StratCue? Halfway(StratWorld w) => Rampage(w) is not { Tower: >= 0 } mine ? null
			: MathF.Abs(RampantTowers[mine.Tower].X - Center.X) < 1f ? LightTower(w)
			: new(At(Bearing(Center, RampantTowers[mine.Tower]), 7.5f), "Wait for your tower");

		// Everyone stays in the half they end up in.
		float? Half(StratWorld w) => Rampage(w) is { } mine ? (mine.Tower >= 0 ? RampantTowers[mine.Tower] : PuddlePath(na, mine.First)[^1]).Y : PlaceAt(w, "stack side", 143.8f)?.Y;

		// The stack, then clear of the first three orbs, then of the other three.
		static List<(Vector2 At, float Radius)> LightPools(StratWorld w) =>
			w.Objects.FindAll(static o => o.Id == HolyPuddle && Vector2.Distance(o.At, Center) > 1f).ConvertAll(static o => (o.At, 6.6f));

		StratCue? Orbs(StratWorld w, int step)
		{
			// Whoever drops the puddles has one more to go.
			if (Half(w) is not { } half || (w.Clock < 142.65f && Rampage(w) is not { Tower: >= 0 }))
			{
				return null;
			}

			var northFirst = w.Keep("orbs", static w => w.Cast(40219) is { } orb ? MathF.Abs(MathF.IEEERemainder(Bearing(Center, orb.At), 120f)) < 25f : (bool?)null);
			return step == 0 || northFirst != null ? new(OrbSpot(half < 100f, northFirst ?? half >= 100f, step), OrbWords(step)) { Pools = LightPools(w) } : null;
		}

		return
		[
			new(Slap, "Slap", Phase, 6.2f, 12f, Buster),
			new(Slap, "Slap again", Phase, 12f, 16.3f, Buster),
			Wait(Dust, 16.5f, 34.4f),
			new(Dust, "Kick", Phase, 34.4f, 40.2f, static w => Kick(w, false)),
			new(Dust, "Drop", Phase, 40.2f, 42.8f, static w => Kick(w, true)),
			new(Dust, "Knockback", Phase, 42.8f, 47.8f, static w => Thrown(w) is { } way ? new(At(way, 3.5f), "Knockback from here") { Throw = At(way, 15.5f) } : null),
			new(Dust, "Needles", Phase, 48f, 50.2f, static w => Thrown(w) is { } way ? new(At(way, 17.5f), "Between the needles") : null),
			new(Dust, "Run", Phase, 50.2f, 57.4f, Holy),
			new(Dust, "Gaze", Phase, 57.4f, 60f, Gaze),
			new(Dust, "Cross", Phase, 60.2f, 62.8f, Cross),
			new(Dust, "Slide", Phase, 62.8f, 66.6f, static w => Slide(w, false)),
			new(Dust, "Slide again", Phase, 66.9f, 68.8f, static w => Slide(w, true)),
			StratLive.Idle("P2 Hallowed Ray", "Wait", Phase, 71.5f, 74.5f, static _ => At(0f, 4f), "In the middle"),
			new("P2 Hallowed Ray", "Ray", Phase, 74.5f, 81f, Ray),
			Wait(Mirror, 81.5f, 94f),
			new(Mirror, "First", Phase, 94f, 104.7f, First),
			new(Mirror, "Second", Phase, 104.7f, 114.8f, Second),
			new(Mirror, "Banish", Phase, 114.8f, 120.3f, AtMirrors),
			new(Rampant, "Start", Phase, 120.3f, 131.6f, RampantWait),
			new(Rampant, "Halfway", Phase, 131.6f, 135.4f, Halfway),
			new(Rampant, "Towers", Phase, 135.4f, 139.45f, LightTower),
			new(Rampant, "Puddles", Phase, 131.6f, 142.65f, Hammers),
			new(Rampant, "Stacks", Phase, 139.45f, 145.8f, w => Orbs(w, 0)),
			new(Rampant, "Stacks", Phase, 145.8f, 148.1f, w => Orbs(w, 1)),
			new(Rampant, "Orbs", Phase, 148.1f, 151.2f, w => Orbs(w, 2)),
			new(Rampant, "Tower", Phase, 151.2f, 154.8f, static w =>
			{
				var soaks = w.You.Stacks.GetValueOrDefault(Lightsteeped) <= 2;
				return new(LightTowerSpot(w.Position, soaks), LightTowerWords(soaks)) { Around = soaks ? 0f : 4.5f };
			}),
			new(Rampant, "Banish", Phase, 154.8f, 158f, static w =>
				Which(w, 148f, 40220, 40221) is { } pairs ? new(BanishSpot(w.Position, pairs), BanishWords(pairs)) : null),
			new(Rampant, "House", Phase, 158f, 167.6f, static w => new(HouseSpot(w.Position), "Your clock spot")),
			new(Crystals, "Knockback", Phase, 184.5f, 188.6f, static w => new(ZeroSpot(w.Position), "Knockback from here") { Throw = At(Crystal(w.Position), 13.5f) }),
			new(Crystals, "Crystals", Phase, 205f, 218.1f, w => AtCrystal(w, false)),
			new(Crystals, "Other side", Phase, 218.1f, 221.5f, w => AtCrystal(w, true)),
			new(Crystals, "Crystals", Phase, 221.5f, 224.8f, w => AtCrystal(w, false)),
			new(Crystals, "Other side", Phase, 224.8f, 228.1f, w => AtCrystal(w, true)),
			new(Crystals, "Crystals", Phase, 228.1f, 229.95f, w => AtCrystal(w, false)),

			// By now the crystals fall in a real pull; AsuMech lets them stand for two more puddles.
			StratLive.Idle(Crystals, "Veil", Phase, 229.95f, 234.8f, static w => AtVeil(w, false), "At the veil"),
			StratLive.Idle(Crystals, "Veil", Phase, 234.8f, 238.2f, static w => AtVeil(w, true), "Out of the puddle"),
			StratLive.Idle(Crystals, "Veil", Phase, 238.2f, 245f, static w => AtVeil(w, false), "At the veil"),
		];

		// Between mechanics she stands in the middle, with everyone around her.
		static StratLive Wait(string mechanic, float from, float to) => StratLive.Idle(mechanic, "Wait", Phase, from, to, static w => At(Clock(w.Position), 4f), "Your clock spot");

		static Vector2? AtVeil(StratWorld w, bool past) => AtShiva(w.Position) ? At(Crystal(w.Position) + (past ? 180f : 0f), past ? 1f : 7f) : null;

		StratCue? AtCrystal(StratWorld w, bool second) => new(CrystalSpot(na, w.Position, second), CrystalWords(w.Position, second));
	}
}
