// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's marks for P3.
internal static partial class FruStrats
{
	private const uint DarkFire = 2455;
	private const uint DarkIce = 2462;
	private const uint Quicken = 134;
	private const uint Hourglass = 17832;

	/// <summary>Your place in Ultimate Relativity. Lane: which one, from the yellow side. Way: the same from north.</summary>
	private readonly record struct RelativityPlace(float Lane, float Way);

	private readonly record struct WaterPlace(bool Left, int Slot);

	/// <summary>How Apocalypse goes: its first two explosions' line, clockwise from north, and which way the rest go from it.</summary>
	private readonly record struct Blasts(float Line, bool Clockwise);

	private static List<StratLive> LiveP3(bool na, bool groups)
	{
		const string Phase = "P3";
		const string Relativity = "P3 Ultimate Relativity";
		const string Apocalypse = "P3 Apocalypse";

		// Your lane, clockwise from the yellow side as in the scene, by the fires and the ice. The first look at them all is kept.
		float? Lane(StratWorld w) => w.Keep<float>("relativity lane", w =>
		{
			static int Fire(StratPlayer p) => p.Statuses.TryGetValue(DarkFire, out var left) ? left < 14f ? 1 : left < 24f ? 2 : 3 : 0;
			static bool Knows(StratPlayer p) => p.Statuses.ContainsKey(DarkFire) || p.Statuses.ContainsKey(DarkIce);
			if (w.Clock > 29f || w.Party.Count < 8 || !w.Party.TrueForAll(Knows))
			{
				return null;
			}

			// The ice stands for the fire that is missing: a support's first or a DPS's last.
			var support = w.You.Tank || w.You.Healer;
			var fire = Fire(w.You);
			if (fire == 0 || (fire == 1 && support) || (fire == 3 && !support))
			{
				return support ? 180f : 0f;
			}

			if (fire == 2)
			{
				return support ? 90f : 270f;
			}

			// One of two: whoever is earlier on the list goes first.
			return w.Whoever<float>(who =>
			{
				foreach (var p in RelativityOrder(na))
				{
					if (IsSupport(p) == support && Fire(who(p)) == fire)
					{
						return (p == w.Position, support) switch { (true, true) => 135f, (true, false) => 45f, (false, true) => 225f, _ => 315f };
					}
				}

				return null;
			});
		});

		// The yellow side: opposite of it stands the hourglass between the two others with a tether of that color.
		static float? Yellow(StratWorld w) => w.Keep<float>("yellow side", static w =>
		{
			var ways = w.Links.FindAll(static l => l.Id == Quicken).ConvertAll(static l => Eighth(Bearing(Center, l.From)));
			return ways.Count < 3 ? null : ways.Find(way => ways.TrueForAll(other => other == way || MathF.Abs(MathF.IEEERemainder(other - way, 360f)) > 100f));
		});

		RelativityPlace? Standing(StratWorld w) => Lane(w) is { } lane && Yellow(w) is { } yellow ? new RelativityPlace(lane, (lane + yellow) % 360f) : null;

		StratCue? Fires(StratWorld w, params float[] outside)
		{
			_ = Return(w);
			return Standing(w) is not { } mine ? null
				: outside.Contains(mine.Lane) && w.Has(DarkFire) ? new StratCue(At(mine.Way, FireFar), "Out with the fire")
				: new(At(mine.Way, 1.2f), "Stack in the middle");
		}

		StratCue? Glasses(StratWorld w, params float[] baited)
		{
			_ = Return(w);
			if (Standing(w) is not { } mine)
			{
				return null;
			}

			if (!baited.Contains(mine.Lane))
			{
				// The first returns come with the first hourglasses, those of the eyes with the second.
				// Not all the way out as in Splatoon's: next to the last hourglass its laser still hits at the end. 8 yalms in kills too.
				var far = baited.Contains(0f) ? MathF.Min(ReturnFar(mine.Lane), 8f) : 1f;
				return new(At(mine.Way, far), baited.Contains(90f) ? "In the middle" : "Your return spot");
			}

			// Which way it turns shows a second before you have to be there; until then, right behind it.
			var glass = w.Objects.Find(o => o.Id == Hourglass && MathF.Abs(MathF.IEEERemainder(Bearing(Center, o.At) - mine.Way, 360f)) < 10f);
			return new(glass.State is 0x15C or 0x10D ? GlassSpot(mine.Way, glass.State == 0x15C) : At(mine.Way, 11f), "Bait the hourglass");
		}

		// AsuMech's party always has the supports on one side and the DPS on the other.
		bool ByGroup(StratWorld w) => groups && !w.Practice;

		static Vector2? Return(StratWorld w) => w.Keep("return", static w => w.Has(ReturnPlaced) ? w.You.At : (Vector2?)null);

		static StratCue? Halo(StratWorld w)
		{
			var takes = IsTank(w.Position) && w.Holds(GaiaP3);
			return HaloWords(takes) is { } words ? new(HaloSpot(w.Position, takes), words) : null;
		}

		// Which of the waters a player has: they run out about 10, 29 and 38 seconds after they came.
		static int Water(StratPlayer p) => !p.Statuses.TryGetValue(DarkWater, out var left) ? 0 : left < 18f ? 1 : left < 33f ? 2 : 3;

		// All six come at once; a look in between would miss some.
		static bool Watered(StratWorld w) => w.Party.FindAll(static p => Water(p) > 0).Count == 6;

		// Your side is clear by the roles alone; your place there only for those who stay, or when everyone's position is known.
		bool? Left(StratWorld w) => w.Keep("water side", w => Watered(w) ? w.Whoever<bool>(who => WaterPlaces(ByGroup(w), p => Water(who(p)))[w.Position].Left) : null);
		WaterPlace? Place(StratWorld w) => w.Keep("water place", w => Watered(w)
			? w.Whoever<WaterPlace>(who => WaterPlaces(ByGroup(w), p => Water(who(p)), w.Practice)[w.Position] is var (left, slot) ? new(left, slot) : null)
			: null);

		// The OT baits Darkest Dance on their own side. In AsuMech's EU party the MT does, on the other one.
		bool MainBaits(StratWorld w) => !na && w.Practice;

		bool Baits(StratWorld w) => w.Position == (MainBaits(w) ? MT : OT);

		float DanceWay(StratWorld w, Blasts blasts) =>
			DanceSide(SafeSide(BaitLeft(w) ?? true, blasts.Line, blasts.Clockwise), blasts.Clockwise) + (MainBaits(w) ? 180f : 0f);

		bool? BaitLeft(StratWorld w) => w.Keep("bait side", w => Watered(w) ? w.Whoever<bool>(who => WaterPlaces(ByGroup(w), p => Water(who(p)))[MainBaits(w) ? MT : OT].Left) : null);

		StratCue? First(StratWorld w)
		{
			_ = Place(w);
			_ = BaitLeft(w);
			return Left(w) is { } left ? new(WaterStack(na, left), WaterWords(left, left != HomePlace(ByGroup(w), w.Position).Left)) : null;
		}

		// Whoever swaps goes right away, but everyone stands apart in their own place until all have swapped: that shows who is where.
		StratCue? Swaps(StratWorld w)
		{
			var stack = First(w);
			var home = HomePlace(ByGroup(w), w.Position);
			return Left(w) is not { } left ? null
				: left == home.Left ? new(TakerSpot(na, home), "Stay apart, then stack")
				: Place(w) is { } mine ? new(TakerSpot(na, (mine.Left, mine.Slot)), $"Swap {(left ? "left" : "right")}, stay apart")
				: stack;
		}

		static Blasts? Explosions(StratWorld w) => w.Keep("blasts", static w =>
		{
			float? line = null;
			bool? clockwise = null;
			foreach (var light in w.Objects)
			{
				if (light.Id != ApocalypseLight)
				{
					continue;
				}

				if (Vector2.Distance(light.At, Center) < 2f)
				{
					line = Eighth(light.Bearing) % 180f;
				}
				else
				{
					// The others face along the ring, the way the explosions go.
					clockwise = MathF.IEEERemainder(light.Bearing - Bearing(Center, light.At), 360f) > 0f;
				}
			}

			return line is { } first && clockwise is { } way ? new Blasts(first, way) : (Blasts?)null;
		});

		StratCue? Spread(StratWorld w, bool gather)
		{
			// NA spreads by role, without the swaps.
			var place = na ? HomePlace(ByGroup(w), w.Position) is var (left, slot) ? new WaterPlace(left, slot) : null : Place(w);
			return place is { } mine && Explosions(w) is { } blasts
				? SafeSide(mine.Left, blasts.Line, blasts.Clockwise) is var side && gather
					? new(At(side, mine.Slot > 1 ? 14f : 4.5f), "Into the safe line")
					: new(SpreadSpot(mine.Slot, side, blasts.Clockwise), "Spread")
				: null;
		}

		// Everyone back to the middle of the side that is safe, by the waters again.
		StratCue? Second(StratWorld w)
		{
			if (Left(w) is not { } left || Explosions(w) is not { } blasts)
			{
				return null;
			}

			// Whoever comes from close by must first be out of the explosions; those from the wall are on their way.
			if (w.Clock < 125.3f && Spread(w, true) is { } gather && Vector2.Distance(gather.At, Center) < 6f)
			{
				return gather;
			}

			// The one who baits Darkest Dance has the shortest way out from the edge of the stack.
			var spot = Baits(w) && w.Clock > 127.8f ? MainBaits(w) ? At(DanceWay(w, blasts) + 180f, 2.3f) : At(DanceWay(w, blasts), 3.3f) : At(SafeSide(left, blasts.Line, blasts.Clockwise), 4f);
			return new(spot, $"Stack {(left ? "left" : "right")}");
		}

		// She lands on the one who baited her and throws everyone 21 yalms away; the last stacks are on both sides of the way to her.
		StratCue? Last(StratWorld w, bool thrown)
		{
			if (Left(w) is not { } left || Explosions(w) is not { } blasts)
			{
				return null;
			}

			var gaia = w.Object(GaiaP3) is { } boss && w.Clock > 133.7f && Vector2.Distance(boss.At, Center) > 6f ? boss.At
				: At(DanceWay(w, blasts), 12f);
			var way = Bearing(Center, gaia);
			var (ahead, beside) = !thrown ? (Vector2.Distance(gaia, Center) - 3.5f, 2f) : w.Practice ? (Vector2.Distance(gaia, Center) - 2f, 4f) : (3f, 5f);
			var outward = At(way, 1f) - Center;
			var spot = Center + (outward * ahead) + (new Vector2(-outward.Y, outward.X) * (left ? -beside : beside));
			return new(spot, thrown ? "Last stack" : "Knockback from here") { Throw = thrown ? null : Push(gaia, spot, 21f) };
		}

		StratCue? Dance(StratWorld w)
		{
			if (Left(w) is not { } left || Explosions(w) is not { } blasts)
			{
				return null;
			}

			var safe = SafeSide(left, blasts.Line, blasts.Clockwise);
			var baits = Baits(w);
			return new(baits ? At(DanceWay(w, blasts), 17f) : At(safe, 2f), DanceWords(baits))
			{
				// She picks who is farthest at 132.4 and hits 8 yalms around them: a slow start isn't enough to be clear of the others.
				Lead = baits ? 0.7f : null,
				Pools = baits ? [(At(safe, 14f), 9.3f), (At(safe + 180f, 14f), 9.3f)] : null,
			};
		}

		return
		[
			StratLive.Idle(Relativity, "Wait", Phase, 9f, 22.4f, static _ => Center, "In the middle"),
			new(Relativity, "Fire 1", Phase, 22.4f, 30.3f, w => Fires(w, 45f, 180f, 315f)),
			new(Relativity, "Glass 1", Phase, 30.3f, 35.4f, w => Glasses(w, 0f, 135f, 225f)),
			new(Relativity, "Fire 2", Phase, 35.4f, 40.3f, w => Fires(w, 90f, 270f)),
			new(Relativity, "Glass 2", Phase, 40.3f, 45.45f, w => Glasses(w, 45f, 180f, 315f)),
			new(Relativity, "Fire 3", Phase, 45.45f, 50.3f, w => Fires(w, 0f, 135f, 225f)),
			new(Relativity, "Glass 3", Phase, 50.3f, 56.45f, w => Glasses(w, 90f, 270f)),
			new(Relativity, "Return", Phase, 56.45f, 62.6f, w =>
				Standing(w) is { } mine ? new StratCue(At(mine.Way, 1.2f), "Look away from the middle") { Look = mine.Way }
				: Return(w) is { } at ? new(at, "Look away from the middle") { Look = Bearing(Center, at) } : null),
			new(Relativity, "Stack", Phase, 62.6f, 66.8f, static _ => new(Center, "Stack in the middle")),
			StratLive.Idle(Relativity, "Wait", Phase, 66.8f, 77.9f, static _ => Center, "In the middle"),
			new("P3 Black Halo", "Halo", Phase, 77.9f, 84f, Halo),
			StratLive.Idle("P3 Black Halo", "Wait", Phase, 77.9f, 84f, static w => Halo(w) == null ? HaloSpot(w.Position, false) : null),
			StratLive.Idle(Apocalypse, "Wait", Phase, 84f, 100f, w => TakerSpot(na, HomePlace(ByGroup(w), w.Position)), "Your side"),
			new(Apocalypse, "Waters", Phase, 100f, 105.8f, Swaps),
			new(Apocalypse, "First stacks", Phase, 105.8f, 110.9f, First),
			new(Apocalypse, "Spirit Taker", Phase, 110.9f, 113.3f, w => Place(w) is { } mine ? new(TakerSpot(na, (mine.Left, mine.Slot)), "Spread") : null),
			new(Apocalypse, "Spread", Phase, 113.3f, 123.65f, w => Spread(w, false)),
			new(Apocalypse, "Second", Phase, 123.65f, 124.75f, w => Spread(w, true)),
			new(Apocalypse, "Second", Phase, 124.75f, 129.7f, Second),
			new(Apocalypse, "Dance", Phase, 129.7f, 132.4f, Dance),
			new(Apocalypse, "Knockback", Phase, 132.4f, 135.3f, w => Last(w, false)),
			new(Apocalypse, "Last stacks", Phase, 135.3f, 139.2f, w => Last(w, true)),
			StratLive.Idle(Apocalypse, "Wait", Phase, 139.2f, 158f, static w => At(Clock(w.Position), 5f), "Your clock spot"),
		];
	}
}
