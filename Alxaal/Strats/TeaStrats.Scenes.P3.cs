// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P3: Temporal Stasis, Inception and what follows the Wormhole.
internal static partial class TeaStrats
{
	private const string StasisWords = "P3 Alexander Intermission Debuffs";
	private const string StasisScript = Scripts + "TEA_P2_Temporal_Stasis";

	private static StratScene StasisScene(TeaStratPicks picks, Random random)
	{
		// Each debuff goes to a healer or tank and to a DPS.
		var supports = random.Shuffled(MT, OT, H1, H2);
		var dps = random.Shuffled(M1, M2, R1, R2);
		var chaserEast = random.Flip();
		var side = chaserEast ? 1f : -1f;
		var red = picks.Christmas == TeaSide.Right ? 1f : -1f;
		var na = picks.Region == StratRegion.NA;
		int Debuff(PartyPosition p) => Array.IndexOf(IsSupport(p) ? supports : dps, p);
		string Name(PartyPosition p) => Debuff(p) switch { 0 => "House Arrest", 1 => "No debuff", 2 => "Aggravated Assault", _ => "Restraining Order" };
		var read = new StratStep("Read your debuff in the middle", p => Near(Off(0f, 3f), p));
		var frozen = new StratStep("Go before time stops: House Arrest and no debuff at a boss each, Aggravated Assault behind Brute Justice, Restraining Order far apart", p =>
		{
			var south = IsSupport(p) ? -2f : 2.2f;
			var west = FarWest(na, p) ? -1f : 1f;
			return Debuff(p) switch
			{
				0 => Off(6f * red, south),
				1 => Off(-6f * red, south),
				2 => Off(-18.4f * side, IsSupport(p) ? -1.3f : 1.3f),
				_ => Off(west * (west == side ? 13.75f : 18.6f), 0f),
			};
		});
		foreach (var step in (StratStep[])[read, frozen])
		{
			foreach (var p in Everyone)
			{
				if (Debuff(p) != 1)
				{
					step.Give(p, Debuff(p) switch { 0 => HouseArrest, 2 => AggravatedAssault, _ => RestrainingOrder });
				}
			}

			step.Draw(Marker(StratTone.Boss, Off(-7f * side, 0f), "BJ"), Marker(StratTone.Boss, Off(7f * side, 0f), "CC"));
			step.Layout(StasisWords, (me, m) => m.Add(Words(me, Debuff(me) switch { 0 => "Christmas", 1 => "No Debuff", 2 => "Aggravated Assault", _ => "Restraining Order" }, size: 1.5f)));
			step.Script(StasisScript, (me, m) =>
			{
				var south = IsSupport(me) ? -2f : 2f;
				var west = FarWest(na, me);
				m.Add(Ring(0xFFFFFF, Debuff(me) switch
				{
					0 => Off(6f * red, south),
					1 => Off(-6f * red, south),
					2 => Off(-18f * side, 0f),

					// Not to the wall behind Cruise Chaser, so that he still swings at them.
					_ => west ? Off(chaserEast ? -18f : -13f, 0f) : Off(chaserEast ? 13f : 18f, 0f),
				}, 0.35f, "Go Here").Led() with { Size = 2f, Fill = Filled });
			});
		}

		// Brute Justice burns the two closest to him, Cruise Chaser swings at the three closest.
		foreach (var way in (float[])[0f, 180f])
		{
			frozen.Draw(Fan(StratTone.Danger, Off(-7f * side, way == 0f ? -2.6f : 2.8f), way, 80f, 16f), Fan(StratTone.Danger, Off(7f * side, way == 0f ? -2.6f : 2.8f), way, 80f, 16f));
		}

		frozen.Draw(Fan(StratTone.Danger, Off(14.4f * side, 0f), chaserEast ? 90f : 270f, 90f, 8f));
		return new StratScene("P3 Temporal Stasis", [read, frozen])
			.Case("Your debuff", Name)
			.Case("Cruise Chaser", chaserEast ? "East" : "West");
	}

	private static StratScene OrbScene(Random random)
	{
		// The orbs always come in the west and in the east; Alexander in the south or in the north.
		var north = random.Flip();
		var flip = north ? -1f : 1f;
		var alexander = Off(0f, 21.5f * flip);
		var tied = random.Shuffled(Everyone)[..4];
		(float X, float Z)[] spawns = [(-19.1f, 10.08f), (-20.63f, 6.38f), (19.1f, -10.08f), (20.63f, -6.38f)];
		Vector2 Dot(int orb)
		{
			// Across the arena; the orb closer to Alexander goes to the side, the other to the corner next to him.
			var twin = orb ^ 1;
			var east = spawns[orb].X < 0f ? 1f : -1f;
			var closer = Vector2.Distance(Off(spawns[orb].X, spawns[orb].Z), alexander) < Vector2.Distance(Off(spawns[twin].X, spawns[twin].Z), alexander);
			return closer ? Off(18f * east, -0.2f * flip) : Off(13f * east, 12.9f * flip);
		}

		PartyPosition[] crystals = Array.FindAll((PartyPosition[])[MT, OT, M1, M2, H1, H2, R1, R2], p => !tied.Contains(p));
		Vector2 Box(int i) => i switch { 0 => Off(5.4f, -17.4f * flip), 1 => Off(-5.4f, -17.4f * flip), 2 => Off(-5.2f, -7f * flip), _ => Off(5.2f, -7f * flip) };
		var place = new StratStep("With a tether: across from your orb, on a dot. Without: a box of four crystals away from Alexander",
			p => tied.Contains(p) ? Dot(Array.IndexOf(tied, p)) : Box(Array.IndexOf(crystals, p)));
		var run = new StratStep("Yours is down: run to Alexander, away from the crystals", p => Near(Off(0f, 14.4f * flip), p));
		foreach (var step in (StratStep[])[place, run])
		{
			step.Draw(Marker(StratTone.Boss, Off(0f, 19.4f * flip), "Alex"));
		}

		for (var i = 0; i < 4; i++)
		{
			var spawn = Off(spawns[i].X * 0.93f, spawns[i].Z * 0.93f);
			place.Draw(Marker(StratTone.Lightning, spawn, "Orb"));
			place.Tether(spawn, tied[i], StratTone.Lightning);
			place.Draw(Circle(StratTone.Spread, place.Spots[crystals[i]], 5f) with { On = crystals[i], When = StratWhen.After });
			run.Draw(Circle(StratTone.Danger, Dot(i), 6f), Circle(StratTone.Object, Box(i), 1.5f));
		}

		foreach (var step in (StratStep[])[place, run])
		{
			step.Layout("P3 Inception Initial Baits", (_, m) =>
			{
				foreach (var (x, z, turn) in ((float, float, float)[])[(12.76f, -8.66f, 180f), (-12.92f, -8.66f, 180.4f), (-18.12f, -21.5f, 99.8f), (18.06f, -21.54f, 260.4f)])
				{
					m.Add(Ring(0xFF0000, Facing(alexander, (north ? 180f : 0f) + turn, x, z), 1f, "Bait Orb") with { Thick = 5.6f, Fill = Filled });
				}

				foreach (var (x, z, turn) in ((float, float, float)[])[(3.94f, -28.46f, 177.2f), (-7.2f, -28.46f, 173.8f), (4f, -38.24f, 192.9f), (-6.9f, -38.34f, 162.6f)])
				{
					m.Add(Ring(0x0033FF, Facing(alexander, (north ? 180f : 0f) + turn, x, z), 1f, "AOE Explosion") with { Thick = 5.6f, Fill = 0.78f });
				}
			});
		}

		return new StratScene("P3 Inception orbs", [place, run])
			.Case("Alexander", north ? "North" : "South")
			.Case("You", p => tied.Contains(p) ? "Orb" : "Crystal");
	}

	private static StratScene FlameScene(TeaStratPicks picks, Random random)
	{
		var flip = random.Flip() ? -1f : 1f;
		var (first, second) = Flames(picks);
		var justice = Off(-20.3f, 0f);
		Vector2 Party(PartyPosition p) => Off(-14.6f, 9.4f * flip) + ((Near(Center, p) - Center) * 0.9f);
		StratStep At(string title, Vector2 one, Vector2 two, PartyPosition aim)
		{
			var step = new StratStep(title, p => p == first ? one : p == second ? two : Party(p));
			step.Draw(Cone(StratTone.Cone, justice, step.Spots[aim], 90f, 34f), Marker(StratTone.Boss, Off(-19.2f, 0f), "BJ"));
			return step;
		}

		return new StratScene("P3 Flarethrowers",
			[
				At($"The closest one gets it. {first} goes first, right at Brute Justice; {second} waits in the middle", Off(-17.7f, -4.3f * flip), Off(-7f, 0.6f * flip), first),
				At($"{first} leaves and {second} takes the second", Off(-10.6f, -13.6f * flip), Off(-15.1f, 0.1f * flip), second),
				At("The party shares the third", Off(-10.6f, -13.6f * flip), Off(-6f, -5.5f * flip), H1),
			])
			.Case("Alexander", flip > 0f ? "South" : "North");
	}

	private static StratScene SacramentScene(TeaStratPicks picks, Random random)
	{
		// The True Heart flies to one of eight spots at the wall, and Alexander's cross comes from there.
		var way = 22.5f + (random.Next(8) * 45f);
		var tanks = way + (picks.Tanks == TeaSide.Left ? -90f : 90f);
		var party = tanks + 180f;
		var dps = random.Shuffled(M1, M2, R1, R2);
		var (shared, far) = (dps[0], dps[1]);
		var farTank = random.Flip() ? MT : OT;
		string Name(PartyPosition p) => p == shared ? "Shared Sentence" : p == far || p == farTank ? "Restraining Order" : p == dps[2] || p == dps[3] ? "Aggravated Assault" : "No debuff";
		var wait = new StratStep("Read your debuff. Watch where the True Heart flies: that is north now", p => Near(Center, p));
		var split = new StratStep($"Tanks and Shared Sentence {(picks.Tanks == TeaSide.Left ? "left" : "right")} of it at the wall, everyone else across from them", p =>
			p == MT ? At(tanks - 4f, 17.8f)
			: p == OT ? At(tanks + 4f, 17.8f)
			: p == shared ? At(tanks, 16.2f)
			: p == far ? At(party, 18.2f)
			: p == dps[2] ? At(party - 6f, 17.4f)
			: p == dps[3] ? At(party + 6f, 17.4f)
			: At(party + (p == H1 ? -3f : 3f), 15.8f));
		foreach (var step in (StratStep[])[wait, split])
		{
			step.Give(shared, SharedSentence).Give(far, RestrainingOrder).Give(farTank, RestrainingOrder).Give(dps[2], AggravatedAssault).Give(dps[3], AggravatedAssault);
		}

		wait.Draw(Arrow(StratTone.Object, Center, At(way, 17f)));
		split.Draw(Marker(StratTone.Object, At(way, 18.6f), "Heart"),
			Line(StratTone.Danger, At(way, 21.5f), At(way + 180f, 25f), 8f),
			Line(StratTone.Danger, At(way, 21.5f) + (At(way + 90f, 30f) - Center), At(way, 21.5f) + (At(way - 90f, 30f) - Center), 8f),
			Line(StratTone.Tether, split.Spots[farTank], split.Spots[far]));
		split.AddOn(StratTone.Stack, shared, 4f);
		split.Layout("P3 - Heart Line AOE", (_, m) => m.Add(Strip(0xFF0000, At(way, 21.5f), At(way + 180f, 26.5f), 10.01f) with { Thick = 0f }));
		return new StratScene("P3 Sacrament", [wait, split])
			.Case("True Heart", Compass(way))
			.Case("Your debuff", Name);
	}

	// Halfway between two of the eight directions.
	private static string Compass(float way) => (int)(way / 45f) switch
	{
		0 => "North-northeast",
		1 => "East-northeast",
		2 => "East-southeast",
		3 => "South-southeast",
		4 => "South-southwest",
		5 => "West-southwest",
		6 => "West-northwest",
		_ => "North-northwest",
	};

	private static StratScene SwordScene(bool na, Random random)
	{
		var far = random.Shuffled(M1, M2, R1, R2)[0];
		var (north, south) = na ? (H1, H2) : (H2, H1);
		PartyPosition[] rest = [MT, .. Array.FindAll((PartyPosition[])[M1, M2, R1, R2], p => p != far)];
		StratStep At(string title, float x, float z) => new(title, p =>
			p == north ? Off(0f, -2.6f)
			: p == south ? Off(0f, 2.8f)
			: p == far ? Off(-3f, 0.1f)
			: p == OT ? Off(18.4f, 0f)
			: Off(x, z) + new Vector2(Array.IndexOf(rest, p) % 2 * 1.3f, Array.IndexOf(rest, p) / 2 * 1.3f));
		var swords = At($"Only three have no Vulnerability Up: {north} north, {south} south and the DPS who had Restraining Order west of Cruise Chaser", 6.8f, -0.6f);
		var jump = At("After the third Alpha Sword step in, away from OT: Super Jump goes to the farthest one", 5f, 1f);
		foreach (var step in (StratStep[])[swords, jump])
		{
			step.Draw(Marker(StratTone.Boss, Center, "CC"));
		}

		swords.Draw(Marker(StratTone.Boss, Off(-18.8f, 0f), "BJ"), Fan(StratTone.Cone, Center, 0f, 90f, 25f), Fan(StratTone.Cone, Center, 180f, 90f, 25f), Fan(StratTone.Cone, Center, 270f, 90f, 25f));
		jump.AddOn(StratTone.Spread, OT, 10f);
		return new StratScene("P3 Alpha Sword", [swords, jump]).Case("Had Restraining Order", $"{far}");
	}

	private static StratScene LastEnumerationScene(Random random)
	{
		var dps = random.Shuffled(M1, M2, R1, R2);
		var (one, two) = dps[0] < dps[1] ? (dps[0], dps[1]) : (dps[1], dps[0]);
		var step = new StratStep("Healers west and tanks east, with one marked DPS each: the first of M1 M2 R1 R2 goes east. The other two leave", p =>
			p == one ? Off(4.4f, -0.3f)
			: p == two ? Off(-4.4f, -0.3f)
			: p switch { MT => Off(6.6f, 1.2f), OT => Off(6.6f, -1.8f), H1 => Off(-6.6f, 1.2f), H2 => Off(-6.6f, -1.8f), _ => p == dps[2] ? Off(-0.8f, -7.6f) : Off(0.8f, -9.2f) });
		step.AddOn(StratTone.Tower, one, 5f);
		step.AddOn(StratTone.Tower, two, 5f);
		return new StratScene("P3 Enumerations", [step]).Case("Circles", $"{one} and {two}");
	}

	private static StratScene JudgmentScene(Random random)
	{
		var holy = Step("Mega Holy twice: everyone together, with mitigation", -0.6f, -4.6f, 1f, -5.6f, -1.6f, 3.7f, -2.8f, 4.6f, -0.4f, 4.4f, 0.9f, 5f, -0.6f, 6.1f, -1.8f, 5.6f);
		var adds = new StratStep("Brute Justice and Cruise Chaser together, so both fall in time", p => Near(Off(1.6f, 6.2f), p));
		var last = new StratStep("Divine Judgment: a tank's limit break 3, once the cast is nearly over", p => Near(Off(0f, 3f), p));
		holy.Draw(Marker(StratTone.Boss, Center, "Alex"));
		adds.Draw(Marker(StratTone.Boss, Off(-1.6f, 1.6f), "BJ"), Marker(StratTone.Boss, Off(1.8f, 1.2f), "CC"), Marker(StratTone.Boss, Off(0f, -8f), "Alex"));
		last.Draw(Marker(StratTone.Boss, Off(0f, -8f), "Alex"));
		last.Hold(p => p is MT or OT ? "Limit break" : null);
		return new StratScene("P3 Divine Judgment", [holy, adds, last]);
	}
}
