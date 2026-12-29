// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// P1: Garuda.
internal static partial class UwuStrats
{
	private static readonly Vector2 Bubble = Off(-6.8f, 6.2f);

	private static Vector2 Pull(PartyPosition p) => Center + Of(p, -1f, -3.4f, 3.2f, 0.3f, 6.5f, -0.8f, 6.5f, 0.8f, -1.5f, 3.5f, 1.5f, 3.5f, -2.5f, 4.5f, 2.5f, 4.5f);

	private static StratScene SongScene(Random random)
	{
		var healer = random.Flip() ? H1 : H2;
		var slip = new StratStep("Garuda faces north: main tank steps out of Slipstream", p => p == MT ? Off(-3.4f, 0.2f) : Pull(p));
		slip.Draw(Fan(StratTone.Danger, Center, 0f, 90f, 11.7f), Marker(StratTone.Boss, Center, "Garuda"));
		slip.Layout(Primals, (_, m) => m.Add(Wedge(0xFCEB78, Center, 0f, 90f, 12f, 0.31f) with { Thick = 5f }));

		var song = new StratStep("Mistral Song on a healer: off tank stands in front of them", p => p == healer ? Off(6.5f, 0f) : IsHealer(p) ? Off(6.5f, 1.4f) : Pull(p));
		song.Hold(p => p == healer ? "Mistral Song" : null);
		song.Draw(Line(StratTone.Cone, Center, song.Spots[OT], 2.5f), Marker(StratTone.Boss, Center, "Garuda"));

		var west = new StratStep("Great Whirlwind where the off tank stood: everyone west",
			p => Center + Of(p, -6.3f, -3.3f, -8.2f, 1.5f, -6.6f, 3.8f, -7.4f, 3.3f, -8.6f, 2.4f, -8f, 4.2f, -7.1f, 2.4f, -5.8f, 3.2f));
		west.Draw(Circle(StratTone.Danger, song.Spots[OT], 8f), Marker(StratTone.Boss, Off(-6.4f, -0.2f), "Garuda"));
		slip.Guide("Slip", p => p == MT ? "Out of Slipstream" : null);
		song.Guide("Song", p => p == OT ? $"In front of {healer}" : p == healer ? "Stay: the off tank takes it" : null);
		west.Guide("West", "West: a whirlwind where the off tank stood");
		return new StratScene("P1 Mistral Song", [slip, song, west]).Case("Marked", healer.ToString());
	}

	private static StratScene ThermalScene(Random random)
	{
		var (one, two) = random.Flip() ? (M1, M2) : (M2, M1);
		var tank = Off(0f, -3.2f);
		Vector2 Inside(PartyPosition p) => Center + Of(p, -3.8f, 3.2f, -3.6f, 5.6f, -2.8f, 5.4f, -3f, 4.6f, -4.2f, 6.6f, -4.4f, 5.2f, -3.3f, 5.8f, -3f, 6.6f);
		Vector2 Out(PartyPosition p) => Near(Off(1.6f, 4.7f), p);
		var shriek = new StratStep("Mistral Shriek: all in the bubble, off tank stays out", p => p == OT ? Off(1.5f, 3f) : Inside(p));
		var first = new StratStep("Party healed up: off tank in, that is Garuda's first charge", Inside);
		var friction = new StratStep("First Friction: off tank and both melee outside, close together",
			p => p == OT ? Off(1.4f, 4.4f) : p == M1 ? Off(1.4f, 3.7f) : p == M2 ? Off(1.8f, 5f) : Inside(p));
		var second = new StratStep("Second Friction: everyone outside, stacked", Out);
		var cleanse = new StratStep("Second charge: one melee in once the party is healed", p => p == one ? Off(-2.6f, 5.1f) : p == MT ? tank : Out(p));
		var last = new StratStep("Third charge: the other melee in", p => p == two ? Off(-2.6f, 4.4f) : p == one ? Off(-2.4f, 5.6f) : p == MT ? tank : Out(p));
		foreach (var step in (StratStep[])[shriek, first, friction, second, cleanse, last])
			step.Draw(Circle(StratTone.Safe, Bubble, 6.5f), Marker(StratTone.Boss, Center, "Garuda"));

		shriek.Give(OT, ThermalLow).Hold(p => p == OT ? "2 stacks" : null);
		first.Give(OT, ThermalLow).Hold(p => p == OT ? "2 stacks" : null);
		friction.Draw(Circle(StratTone.Stack, Off(1.5f, 4.4f), 2.5f));
		second.Draw(Circle(StratTone.Stack, Off(1.6f, 4.7f), 2.5f));
		foreach (var p in (PartyPosition[])[OT, M1, M2])
		{
			second.Give(p, ThermalLow);
			cleanse.Give(p, ThermalLow);
			if (p != one)
				last.Give(p, ThermalLow);
		}

		foreach (var p in (PartyPosition[])[MT, H1, H2, R1, R2])
		{
			cleanse.Give(p, ThermalLow);
			last.Give(p, ThermalLow);
		}

		string? Stacks(PartyPosition p) => p is OT or M1 or M2 ? "2 stacks" : "1 stack";
		cleanse.Hold(Stacks);
		last.Hold(p => p == one ? null : Stacks(p));
		shriek.Guide("Shriek", p => p == OT ? "Stay out of the bubble" : "Out of the Spiny Plume's storm");
		first.Guide("First", p => p == OT ? "Into the bubble: cleanse" : "Stay in the bubble");
		friction.Guide("Friction", p => p is OT or M1 or M2 ? "Out: Friction together" : "Stay in the bubble");
		second.Guide("Second", "Everyone out: Friction together");
		cleanse.Guide("Cleanse", p => p == one ? "Your turn: into the bubble" : p == MT ? null : "Stay out of the bubble");
		last.Guide("Last", p => p == two ? "Your turn: into the bubble" : p == MT ? null : "Stay out of the bubble");
		return new StratScene("P1 Thermal Low", [shriek, first, friction, second, cleanse, last]).Case("First melee in", one.ToString());
	}

	private static StratScene FeatherScene(Random random)
	{
		var away = random.Next(8) * 45f;
		var jump = new StratStep("Garuda jumps away: a circle where everyone stands", p => Near(Off(0f, 1f), p));
		var move = new StratStep("A few steps together, out of them", p => Near(Center, p) + (At(away, 6f) - Center));
		Feathers(jump, jump, false);
		Feathers(move, jump, true);
		move.Guide("Move", "Move: feathers");
		return new StratScene("P1 Feather Rain", [jump, move]);
	}

	// On the way from a sister to the party, where the ring between the wheel and the storm begins.
	private static Vector2 InFront(Vector2 sister, Vector2 party)
	{
		var way = Vector2.Normalize(party - sister);
		var from = sister - Center;
		var b = Vector2.Dot(from, way);
		var root = MathF.Sqrt(MathF.Max(0f, (b * b) - from.LengthSquared() + (9.8f * 9.8f)));
		var spot = sister + (way * (-b - root));
		return Vector2.Distance(spot, party) >= 2.2f && Vector2.Distance(sister, spot) < Vector2.Distance(sister, party) ? spot : party - (way * 2.2f);
	}

	private static StratScene SistersScene(Random random)
	{
		var bearings = random.Shuffled(0f, 90f, 180f, 270f)[..2];
		Array.Sort(bearings);
		var party = Off(6.8f, 6.9f);
		var first = At(bearings[0], 19.5f);
		var second = At(bearings[1], 19.5f);
		var main = InFront(first, party);
		var off = InFront(second, party);
		var song = new StratStep("Party southeast between wheel and storm, a tank in front of each sister", p => p == MT ? main : p == OT ? off : Tight(party, p));
		song.Draw(Circle(StratTone.Danger, Center, 8.7f), Donut(StratTone.Danger, Center, 12f, 25f), Marker(StratTone.Boss, Center, "Garuda"));
		song.Draw(Line(StratTone.Cone, first, main, 2.5f), Line(StratTone.Cone, second, off, 2.5f));
		song.Draw(Marker(StratTone.Boss, first, "Sister"), Marker(StratTone.Boss, second, "Sister"));

		// A whirlwind where each tank stood, and feathers a moment later.
		var clear = Nearest(Off(2f, 0f), at => Vector2.Distance(at, main) > 9.3f && Vector2.Distance(at, off) > 9.3f && Vector2.Distance(at, party) > 4.5f);
		var feathers = new StratStep("Whirlwinds where the tanks stood, then Feather Rain: out of both", p => Near(clear, p));
		feathers.Draw(Circle(StratTone.Danger, main, 8f), Circle(StratTone.Danger, off, 8f));
		Feathers(feathers, song, true);
		song.Guide("Song", p => IsTank(p) ? "In front of your sister" : "Between the wheel and the storm");
		feathers.Guide("Feathers", "Out of the whirlwinds and feathers");
		return new StratScene("P1 Garuda's sisters", [song, feathers])
			.Case("Sisters", $"{Point(bearings[0])} and {Point(bearings[1]).ToLowerInvariant()}")
			.Case("Your sister", p => p == MT ? Point(bearings[0]) : p == OT ? Point(bearings[1]) : "None");
	}

	private static StratScene MesohighScene(StratRegion region, Random random)
	{
		// Whoever stands nearest gets them at first.
		var others = random.Shuffled(MT, H1, H2, M1, M2, R1);
		Vector2 west = At(270f, 19f), east = At(90f, 19f);

		// From kills: 10 of 12 in each region.
		var offWest = region == StratRegion.NA;
		var (offs, casters) = offWest ? (west, east) : (east, west);
		Vector2 Spot(PartyPosition p) => p == MT ? Off(0f, -3.4f) : p == OT ? Off(offWest ? -6.4f : 6.4f, 0f) : p == R2 ? Off(offWest ? 6.4f : -6.4f, 0f) : Near(Off(0f, 4.2f), p);
		var take = new StratStep($"Run through the tethers: off tank to {(offWest ? "D, caster to B" : "B, caster to D")}", Spot);
		take.Tether(west, others[0], when: StratWhen.Before);
		take.Tether(east, others[1], when: StratWhen.Before);
		take.Tether(casters, R2, when: StratWhen.After);
		take.Tether(offs, OT, when: StratWhen.After);
		var wake = new StratStep("Mesohigh cleanses them, Garuda awakens and cleaves: main tank alone in front", Spot);
		wake.Tether(casters, R2);
		wake.Tether(offs, OT);
		wake.Draw(Fan(StratTone.Danger, Center, 0f, 130f, 11.7f) with { On = MT });
		wake.AddOn(StratTone.Spread, OT, 3f);
		wake.AddOn(StratTone.Spread, R2, 3f);
		foreach (var step in (StratStep[])[take, wake])
		{
			step.Draw(Marker(StratTone.Boss, Center, "Garuda"), Marker(StratTone.Boss, west, "Sister"), Marker(StratTone.Boss, east, "Sister"));
			step.Give(OT, ThermalLow).Give(R2, ThermalLow);
			step.Hold(p => p == OT ? "2 stacks" : p == R2 ? "1 stack" : null);
		}

		take.Guide("Take", p => p == OT ? $"The {(offWest ? "west" : "east")} tether is yours" : p == R2 ? $"The {(offWest ? "east" : "west")} tether is yours" : null);
		return new StratScene("P1 Mesohigh", [take, wake]);
	}
}
