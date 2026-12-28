// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using Newtonsoft.Json.Linq;
using Alxaal.Strats;
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// P5: Omega.
internal static partial class TopStrats
{
	// Both regions go to Omega-M's wall for sword and staff; the script's own spot is the one next to Omega-F.
	private static ScriptValuesWant OmegaDodges() =>
		Want("P5 Dynamis Omega", "P5_Dynamis_Omega_Safe_Guide", "P5_Dynamis_Omega_Safe_Guide.cs", "Sword and staff: at the wall next to Omega-M",
			new JObject { ["SwordStaffSpot"] = 1 });

	// The safe cardinal between the cones on Omega-F's side, and the opposite one on Omega-M's. Female: where she stands, he is
	// opposite. Vertical: the cones go north and south.
	private static float OmegaSafe(float female, bool sword, bool staff, bool vertical)
	{
		var toward = sword && !staff ? female : female + 180f;
		foreach (var side in (float[])[-45f, 45f])
		{
			if (MathF.Round((toward + side) / 90f) % 2f == 0f != vertical)
			{
				return (toward + side + 360f) % 360f;
			}
		}

		return toward;
	}

	private static Vector2 OmegaDodge(float safe, bool sword, bool staff) => At(safe, !staff ? 2.5f : sword ? 17f : 10f);

	private static string OmegaDodgeWords(bool sword, bool staff) => $"Safe: {(!staff ? "close" : sword ? "at the wall" : "halfway")}";

	private static StratScene OmegaScene(Random random)
	{
		// Two pairs on the two diagonals. No pair of weapons comes twice.
		var diagonal = 45f + (random.Next(4) * 90f);
		float[] females = [diagonal, diagonal + (random.Flip() ? 90f : 270f)];
		var first = random.Next(4);
		int[] weapons = [first, (first + 1 + random.Next(3)) % 4];
		bool Sword(int set) => (weapons[set] & 1) == 0;
		bool Staff(int set) => (weapons[set] & 2) == 0;

		// The cones: to the north and south first, or to the east and west.
		var front = random.Flip();
		bool Vertical(int set) => front == (set == 0);

		float Safe(int set) => OmegaSafe(females[set], Sword(set), Staff(set), Vertical(set));

		string Callout(int set) => $"{Letters[(int)MathF.Round(Safe(set) / 45f) % 8]}{(!Staff(set) ? " Inside" : Sword(set) ? " Outside" : string.Empty)}";
		Vector2 Spot(int set) => OmegaDodge(Safe(set), Sword(set), Staff(set));

		// With legs it stands a little closer to the one you dodge to.
		Vector2 ScriptSpot(int set)
		{
			if (Staff(set))
			{
				return At(Safe(set), Sword(set) ? 19f : 10f);
			}

			var toward = Sword(set) ? females[set] : females[set] + 180f;
			var off = (((toward - Safe(set)) % 360f) + 540f) % 360f - 180f;
			return At(Safe(set) + (MathF.Sign(off) * 12.5f), 5f);
		}

		string Name(int set) => $"{(Sword(set) ? "sword" : "shield")} and {(Staff(set) ? "staff" : "legs")}";
		string Call(int set) => !Staff(set) ? "close" : Sword(set) ? "far" : "mid";
		var steps = new List<StratStep>();
		for (var i = 0; i < 2; i++)
		{
			var set = i;
			var step = new StratStep($"{(set == 0 ? "First" : "Second")} pair, {Name(set)}: {Call(set)} {Letters[(int)MathF.Round(Safe(set) / 45f) % 8]}", _ => Spot(set))
				.Guide(Places[set], OmegaDodgeWords(Sword(set), Staff(set)));
			var female = At(females[set], 10f);
			var male = At(females[set] + 180f, 10f);
			var axis = females[set];
			Vector2 Beside(Vector2 at, float bearing, float yalms) => at + (At(bearing, yalms) - Center);
			step.Draw(Sword(set) ? Circle(StratTone.Danger, male, 10f) : Donut(StratTone.Danger, male, 10f, 40f));
			if (Staff(set))
			{
				step.Draw(Line(StratTone.Danger, At(axis, 30f), At(axis + 180f, 30f), 5f), Line(StratTone.Danger, Beside(female, axis + 90f, 30f), Beside(female, axis - 90f, 30f), 5f));
			}
			else
			{
				foreach (var side in (float[])[90f, -90f])
				{
					step.Draw(Line(StratTone.Danger, Beside(At(axis, 30f), axis + side, 16f), Beside(At(axis + 180f, 30f), axis + side, 16f), 12f));
				}
			}

			foreach (var half in (float[])[0f, 180f])
			{
				step.Draw(Fan(StratTone.Cone, Center, half + (Vertical(set) ? 0f : 90f), 120f, 20f));
			}

			step.Draw(Marker(StratTone.Boss, male, "M"), Marker(StratTone.Boss, female, "F"), Marker(StratTone.Boss, Center, "Final"));
			if (set == 0)
			{
				step.Draw(Marker(StratTone.Shown, At(females[1] + 180f, 10f), "M"), Marker(StratTone.Shown, At(females[1], 10f), "F"));
			}

			step.Layout($"P5 D3 - M/F {(set == 0 ? "1st" : "2nd")} clones attacks", (_, m) =>
			{
				m.Add(Sword(set) ? Ring(0xFF0000, male, 10.2f) with { Fill = 0.47f, Thick = 3f } : Band(0xFF0000, male, 10f, 30f) with { Thick = 4f, Fill = Filled });
				if (Staff(set))
				{
					m.Add(Strip(0xFF0000, At(axis, 50f), At(axis + 180f, 30f), 5.2f, 0.39f));
					m.Add(Strip(0xFF0000, Beside(female, axis + 90f, 40f), Beside(female, axis - 90f, 40f), 5.2f, 0.39f));
					return;
				}

				foreach (var side in (float[])[90f, -90f])
				{
					m.Add(Strip(0xFF0000, Beside(At(axis, 50f), axis + side, 16f), Beside(At(axis + 180f, 30f), axis + side, 16f), 12f, 0.39f));
				}
			});
			step.Layout("P5 D3 Diffuse Wave Cannon", (_, m) =>
			{
				foreach (var half in (float[])[0f, 180f])
				{
					m.Add(Wedge(0xFF0000, Center, half + (Vertical(set) ? 0f : 90f), 120f, 20f));
				}
			});
			step.Script(Scripts + "P5_Dynamis_Omega_Safe_Guide", (me, m) =>
			{
				var text = set == 0 ? $"{Callout(0)} → {Callout(1)}" : Callout(1);
				m.Add(Banner(text));
				m.Add(Words(me, text, 0xFFFFFF, 3f) with { Dim = 0.59f });
				m.Add(Ring(Attention, ScriptSpot(set), 0.5f).Led() with { Thick = 12f, Fill = 1f });
				if (set == 0)
				{
					m.Add(Ring(Attention, ScriptSpot(1), 0.5f) with { Thick = 12f, Fill = 1f });
				}
			});
			steps.Add(step);
		}

		return new StratScene("P5 Dynamis Omega", steps)
			.Case("First pair", Name(0))
			.Case("Second pair", Name(1))
			.Case("First cones", front ? "North and south" : "East and west");
	}

	#region Hello, World

	private enum OmegaRole : byte
	{
		NearHolder,
		FarHolder,
		Bind1,
		Bind2,
		Mark1,
		Mark2,
		Mark3,
		Mark4,
	}

	private static readonly string[] OmegaNames = ["Near world", "Distant world", "Bind 1", "Bind 2", "Marked 1", "Marked 2", "Marked 3", "Marked 4"];

	// First: with the monitors in the west; a mirror image when they are in the east. Second: with Beetle Omega in the north.
	private static Vector2 OmegaSpot(OmegaRole role, bool second) => role switch
	{
		OmegaRole.NearHolder => second ? new(0f, 10f) : new(10f, 0f),
		OmegaRole.FarHolder => second ? new(10f, 0f) : new(0.2f, 10f),
		OmegaRole.Bind1 => second ? new(-9.5f, -16.5f) : new(-10f, -10f),
		OmegaRole.Bind2 => second ? new(9.5f, -16.5f) : new(-10f, 10f),
		OmegaRole.Mark1 => second ? new(-19f, 0f) : new(0.2f, -19f),
		OmegaRole.Mark2 => second ? new(-4f, 19f) : new(19f, -4f),
		OmegaRole.Mark3 => second ? new(4f, 19f) : new(19f, 4f),
		_ => second ? new(19f, 0f) : new(0.2f, 19f),
	};

	/// <summary>Where to go in a round. Mirror: the first round with the monitors in the east. Beetle: where it is, for the second.</summary>
	private static Vector2 OmegaWorldSpot(OmegaRole role, bool second, bool mirror, float beetle)
	{
		var spot = OmegaSpot(role, second);
		return second ? Turn(Off(spot.X, spot.Y), beetle) : Off(mirror ? -spot.X : spot.X, spot.Y);
	}

	private static Vector2 OmegaTether(OmegaRole role, float beetle) => role is OmegaRole.Bind1 or OmegaRole.Bind2 ? Turn(Off(0f, -3f), beetle) : Center;

	private static string OmegaWords(OmegaRole role, bool second) => role switch
	{
		OmegaRole.NearHolder => "Near world",
		OmegaRole.FarHolder => "Distant world",
		OmegaRole.Bind1 or OmegaRole.Bind2 => second ? "Tether to the corner" : "Bait a monitor",
		OmegaRole.Mark1 or OmegaRole.Mark4 => "Bait distant world",
		_ => "Bait near world",
	};

	// The script's own spots are too close to the two debuffs, and with the monitors on the left its numbers are upside down.
	private static ScriptValuesWant OmegaWorld()
	{
		var moves = new List<SplatoonMove>();
		foreach (var (role, monitors, beetle) in ((OmegaRole, string, string)[])[(OmegaRole.NearHolder, "CloseSource", "NearSource"), (OmegaRole.FarHolder, "FarSource", "FarSource"),
			(OmegaRole.Bind1, "BaitMon1", "Tether1"), (OmegaRole.Bind2, "BaitMon2", "Tether2"), (OmegaRole.Mark1, "BaitFar1", "BaitFar1"), (OmegaRole.Mark4, "BaitFar2", "BaitFar2"),
			(OmegaRole.Mark2, "NearA", "NearA"), (OmegaRole.Mark3, "NearB", "NearB")])
		{
			// From Final Omega, who looks north: C39 for the left monitors, C38 for the right ones.
			var spot = OmegaSpot(role, false);
			moves.Add(new($"S1_C39_{monitors}", At(spot.X, -spot.Y)));
			moves.Add(new($"S1_C38_{monitors}", At(-spot.X, -spot.Y)));

			// From Beetle Omega at the wall, who looks south.
			spot = OmegaSpot(role, true);
			moves.Add(new($"S2_{beetle}", At(-spot.X, spot.Y + 20f)));
		}

		var values = new JObject { ["Spread1ResolveBaitNearWithoutMarker"] = false, ["Spread2ResolveBaitNearWithoutMarker"] = false, ["Spread2ResolveBaitTetherByStatus"] = false };
		foreach (var (set, bind) in ((int, string)[])[(1, "Monitor"), (2, "Tether")])
		{
			values[$"Spread{set}Bait{bind}1Marker"] = Bind1Sign;
			values[$"Spread{set}Bait{bind}2Marker"] = Bind2Sign;
			values[$"Spread{set}BaitFar1Marker"] = 0;
			values[$"Spread{set}BaitNear1Marker"] = 1;
			values[$"Spread{set}BaitNear2Marker"] = 2;
			values[$"Spread{set}BaitFar2Marker"] = 3;
		}

		return Want("P5 Omega: Hello, World", "P5_Dynamis_Omega_Hello_World", "P5_Dynamis_Omega_Hello_World.cs", "Binds take monitors and tethers, 1 and 4 distant world, 2 and 3 near world",
			values, "Goes by the party's auto markers.") with
		{ Moves = [.. moves] };

		static JObject At(float x, float y) => new() { ["offX"] = Math.Round(x, 2), ["offY"] = Math.Round(y, 2) };
	}

	private static StratScene OmegaWorldScene(Random random)
	{
		// The monitors, to Omega's left (west) or right.
		var left = random.Flip();
		var side = left ? 1f : -1f;
		var beetle = random.Next(4) * 90f;

		// Four debuffs from the start; the auto marker goes by the stacks, and marks again for the second round.
		var players = random.Shuffled(Everyone);
		var others = random.Shuffled(players[2..]);
		PartyPosition[] one = [players[0], players[1], .. others];
		PartyPosition[] rest = random.Shuffled([.. players[..2], .. players[4..]]);
		PartyPosition[] two = [players[2], players[3], .. rest];
		OmegaRole Role(PartyPosition p, bool second) => (OmegaRole)Array.IndexOf(second ? two : one, p);
		Vector2 Spot(OmegaRole role, bool second) => OmegaWorldSpot(role, second, !left, beetle);

		var spread = new StratStep($"Monitors in the {(left ? "west" : "east")}: binds there, 1 north, 4 south, 2 and 3 {(left ? "east" : "west")}", p => Spot(Role(p, false), false))
			.Guide("First", p => OmegaWords(Role(p, false), false));
		var tethers = new StratStep($"Beetle Omega {Around[(int)(beetle / 45f)]}: binds take the tethers in the middle", p => OmegaTether(Role(p, true), beetle))
			.Guide("Tethers", p => Role(p, true) is OmegaRole.Bind1 or OmegaRole.Bind2 ? "Take a tether" : "Middle");
		var end = new StratStep("Binds to the corners next to Beetle Omega, 1 and 4 at the sides, 2 and 3 opposite", p => Spot(Role(p, true), true)).Guide("Second", p => OmegaWords(Role(p, true), true));

		foreach (var step in (StratStep[])[spread, tethers, end])
		{
			var second = step != spread;
			step.Hold(p => OmegaNames[(int)Role(p, second)]);
			if (!second)
			{
				step.Give(players[0], InLine[0]).Give(players[0], NearWorld, 1).Give(players[1], InLine[0]).Give(players[1], DistantWorld, 1);
			}

			var left2 = step == spread ? 18 : step == tethers ? 10 : 1;
			step.Give(players[2], InLine[1]).Give(players[2], NearWorld, left2).Give(players[3], InLine[1]).Give(players[3], DistantWorld, left2);
			if (step != tethers)
			{
				var now = second ? two : one;
				Worlds(step, now[0], now[1], now[4..]);
			}

			WorldCheck(step, "P5 D3 Hello near/far world distance check", players[second ? 2 : 0], players[second ? 3 : 1], step != tethers);
			step.Script(Scripts + "P5_Dynamis_Omega_Hello_World", (me, m) =>
			{
				if (!second)
				{
					m.Add(Separator());
				}

				m.Add(Goal(Spot(Role(me, second), second), 0.5f));
			});
		}

		spread.Draw(Marker(StratTone.Boss, Center, "Final"), Line(StratTone.Cone, Off(-10f * side, -20.5f), Off(-10f * side, 20.5f), 10f));
		spread.AddOn(StratTone.Danger, one[2], 7f);
		spread.AddOn(StratTone.Danger, one[3], 7f);
		spread.Layout("P5 D3 Final spots Sausage", (_, m) =>
		{
			m.Add(WorldSpot(Off(2f * side, 11f), "FAR DEBUFF", 0x00AB9A, 0x00766D));
			m.Add(FarBaiter(Off(2f * side, -19f), "NORTH FAR BAITER"));
			m.Add(WorldSpot(Off(10.96f * side, 0f), left ? "CLOSE SOURCE" : "CLOSE DEBUFF", 0x0D8B00, 0x007600));
			m.Add(FarBaiter(Off(2f * side, 18.5f), "SOUTH FAR BAITER"));
			m.Add(WorldSpot(Off(18.18f * side, 3.68f), "NEAR BAITER", 0xB6B900, 0xADB400, 0));
			m.Add(WorldSpot(Off(18f * side, -2.56f), "NEAR BAITER", 0xB6B900, 0xADB400, 0));
			foreach (var z in (float[])[-9f, 9f])
			{
				m.Add(WorldSpot(Off(-9f * side, z), "MONITOR BAITER", 0xFF0000, 0xFF0000, 0));
			}

			m.Add(Separator());
		});

		var boss = At(beetle, 20f);
		foreach (var step in (StratStep[])[tethers, end])
		{
			step.Draw(Marker(StratTone.Boss, boss, "Beetle"));
			foreach (var p in two[2..4])
			{
				step.Tether(boss, p);
				if (step == end)
				{
					step.AddOn(StratTone.Danger, p, 15f);
				}
			}

			step.Layout("P5 D3 Final spots 2 Sausage", (_, m) =>
			{
				Vector2 From(float x, float y) => Facing(boss, beetle + 180f, x, y);
				m.Add(WorldSpot(From(-8.5f, 20f), "FAR SOURCE", 0x00AB9A, 0x00766D));
				m.Add(FarBaiter(From(19f, 20f), "NORTH FAR BAITER"));
				m.Add(WorldSpot(From(0f, 30.34f), "NEAR SOURCE", 0x0D8B00, 0x007600));
				m.Add(FarBaiter(From(-19f, 20f), "SOUTH FAR BAITER"));
				m.Add(WorldSpot(From(-2.86f, 38.22f), "NEAR BAITER", 0xB6B900, 0xADB400, 0));
				m.Add(WorldSpot(From(4.76f, 38f), "SOUTH BAITER", 0xB6B900, 0xADB400, 0));
				m.Add(WorldSpot(From(-11f, 5.25f), "TETHER BAIT", 0xFF0000, 0xFF0000, 0));
				m.Add(WorldSpot(From(11f, 5.25f), "TETHER BAIT", 0xFF0000, 0xFF0000, 0));
			});
		}

		return new StratScene("P5 Omega: Hello, World", [spread, tethers, end])
			.Case("First", p => OmegaNames[(int)Role(p, false)])
			.Case("Second", p => OmegaNames[(int)Role(p, true)])
			.Case("Monitors", left ? "West" : "East")
			.Case("Beetle Omega", Around[(int)(beetle / 45f)]);

		static StratMark Separator() => Strip(0xFFFFFF, Off(0f, -20f), Off(0f, 20f)) with { Thick = 5f, Text = "MONITOR BAITER", Ink = 0, Paper = 0xFF0000, Dim = 1f };
	}

	#endregion
}
