// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;
using static Alxaal.Strats.StratRoles;

namespace Alxaal.Strats;

// The mechanics of The Unending Coil of Bahamut for the Strats window and its preview, in fight order. Spots come from NAUR's guide, the AsuMech simulator and kills on FFLogs (December 2026).
internal static partial class UcobStrats
{
	private const string Multi = "Ucob multipreset / 巴哈";
	private const string TwistersPre = "Twintania Twisters Pre";
	private const string Twisters = "Twintania Twisters";
	private const string DiveTwistersPre = "Twintania Twisters Dive Pre";
	private const string DiveTwisters = "Twintania Twisters Dive";
	private const string FireStack = "Fire stack";
	private const string HypernovaCircles = "Hypernova";

	private const string Baits = Scripts + "UCOB_dragon_baits";
	private const string Quotes = Scripts + "UCOB_Nael_Quotes";
	private const string Tethers = Scripts + "UCOB_Tethers";
	private const string Shakers = Scripts + "UCOB_Earthshakers";
	private const string Marathon = Scripts + "UCOB_Grand_Octet_Marathon_Guide";
	private const string Towers = Scripts + "UCOB_Heavensfall_Trio_Towers";

	private const uint Doom = 210;
	private const uint Firescorched = 464;
	private const uint Thunderstruck = 466;

	// The towers as the script writes them, clockwise from Nael.
	private static readonly string[] TowerNames = ["Right_1", "Right_2", "Right_3", "Right_4", "Left_4", "Left_3", "Left_2", "Left_1"];

	private static readonly float[] NaMarks = [21f, -11f, 9.3f, 22f, -20f, 11.8f, 0f, 9f, 0f, -8f, -8f, 5f, 8f, 5f, 0f, 0f];
	private static readonly float[] EuMarks = [-11.5f, -16.4f, 11.5f, -16.4f, 19.3f, 5.2f, -19.3f, 5.2f, -7.6f, -4.4f, 7.6f, -4.4f, 0f, 8.75f, 0f, 0f];

	// Every mechanic, played with these strats.
	public static List<StratMechanic> Mechanics(UcobStratPicks picks)
	{
		var na = picks.Region == StratRegion.NA;
		var whole = StratArena.Of(false, 24f, na ? NaMarks : EuMarks);
		var golden = whole with { Radius = 21.8f };
		return
		[
			At(1, "P1 Twisters", random => TwisterScene(na, random)),
			At(1, "P1 Fireball", random => FireballScene(na, random)),
			At(1, "P1 Liquid Hell", random => HellScene(na, random)),
			At(1, "P1 Hatch", random => HatchScene(na, random)),
			At(2, "P2 Heavensfall", random => LandingScene(na, random)),
			At(2, "P2 Nael's quotes", random => QuoteScene(na, random)),
			At(2, "P2 Thunderstruck", random => ThunderScene(na, random)),
			At(2, "P2 Fireballs", random => FireScene(na, random)),
			At(2, "P2 Doom", random => DoomScene(na, random)),
			At(2, "P2 Dragon dives", DiveScene),
			At(2, Era, random => EraScene(na)),
			At(3, "P3 Quickmarch Trio", random => QuickmarchScene(na, random)),
			At(3, "P3 Blackfire Trio", BlackfireScene),
			At(3, "P3 Fellruin Trio", random => FellruinScene(na, random)),
			At(3, "P3 Heavensfall Trio", HeavensfallScene),
			At(3, "P3 Tenstrike Trio", random => TenstrikeScene(na, random)),
			At(3, "P3 Grand Octet", OctetScene),
			At(4, "P4 Hatch and Twisters", random => AddsScene(na, random)),
			At(4, "P4 Nael's quotes", random => TripleScene(na, random)),
			At(5, "P5 Morn Afah", MornScene),
			At(5, "P5 Akh Morn", AkhScene),
			At(5, "P5 Exaflare", ExaflareScene),
		];

		StratMechanic At(int phase, string title, Func<Random, StratScene> make) => new($"P{phase}", title, make)
		{
			Arena = phase >= 4 ? golden : whole,
		};
	}

	// --- What several phases share

	private static readonly string[] Points = ["North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];

	private static string Point(float bearing) => Points[(int)MathF.Round((((bearing % 360f) + 360f) % 360f) / 45f) % 8];

	// Everyone in one spot, a little apart so nobody is hidden.
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.5f, p < M1 ? -0.4f : 0.4f);

	// The same, closer together.
	private static Vector2 Tight(Vector2 spot, PartyPosition p) => spot + ((Near(Center, p) - Center) * 0.4f);

	// From a spot, this far in a direction.
	private static Vector2 From(Vector2 spot, float bearing, float distance) => spot + (At(bearing, distance) - Center);

	// Twintania's neurolinks in the order she drops them.
	private static Vector2[] Links(bool na) => na
		? [Off(0.1f, -8.5f), Off(-7.7f, 5.9f), Off(9.3f, 5.5f)]
		: [Off(-7.6f, -4.4f), Off(7.6f, -4.4f), Off(0f, 8.75f)];

	// Where the main tank holds Nael in P2.
	private static Vector2 NaelSpot(bool na) => na ? Off(0f, 9f) : Off(0f, -8f);

	private static StratShape Link(Vector2 at) => Circle(StratTone.Safe, at, 2f);

	// Across the arena, this far beside the middle.
	private static StratShape Across(float bearing, float half, float beside = 0f, StratWhen when = StratWhen.Always) =>
		Line(StratTone.Danger, Turn(Off(beside, -25f), bearing), Turn(Off(beside, 25f), bearing), half) with { When = when };

	private static bool Hits(Vector2 at, Vector2 from, Vector2 aim, float half)
	{
		var way = Vector2.Normalize(aim - from);
		var to = at - from;
		return Vector2.Dot(to, way) > -1f && MathF.Abs((way.X * to.Y) - (way.Y * to.X)) < half;
	}

	// Twisters drop where these players stood. In Splatoon: yellow on everyone before, red on them after.
	private static void TwisterPre(StratStep step, bool dive = false) => step.Layout(dive ? DiveTwistersPre : TwistersPre, (_, m) =>
	{
		foreach (var p in Everyone)
			m.Add(Ring(0xFFFC00, p, 0.9f) with { Fill = 0.5f, Thick = 4f });
	});

	private static void TwisterDrop(StratStep step, StratStep from, PartyPosition[] targets, bool dive = false)
	{
		var spots = Array.ConvertAll(targets, p => from.Spots[p]);
		foreach (var spot in spots)
			step.Draw(Circle(StratTone.Danger, spot, 1.25f));

		step.Layout(dive ? DiveTwisters : Twisters, (_, m) =>
		{
			foreach (var spot in spots)
				m.Add(Ring(0xFF0000, spot, 0.9f, dive ? "dive!" : string.Empty) with { Fill = Filled });
		});
	}

	// Bahamut's Earth Shakers toward these players, from the middle.
	private static void Shake(StratStep step, params PartyPosition[] targets)
	{
		foreach (var p in targets)
			step.Draw(Fan(StratTone.Cone, Center, Bearing(Center, step.Spots[p]), 90f, 24f) with { On = p });

		step.Hold(p => Array.IndexOf(targets, p) >= 0 ? "Earth Shaker" : null);
		step.Script(Shakers, (_, m) =>
		{
			foreach (var p in targets)
				m.Add(Wedge(0xFF0000, Center, Bearing(Center, step.Spots[p]), 100f, 22f, 0.3f) with { Thick = 3f });
		});
	}

	// Bahamut's two tethers on the tanks, who take Tempest Wing.
	private static void TankTethers(StratStep step, Vector2 bahamut)
	{
		foreach (var p in (PartyPosition[])[MT, OT])
		{
			step.Tether(bahamut, p);
			step.AddOn(StratTone.Spread, p, 5f);
		}

		step.Script(Tethers, (_, m) =>
		{
			m.Add(Strip(0x1EFF00, bahamut, step.Spots[MT]) with { Thick = 5f });
			m.Add(Strip(0x1EFF00, bahamut, step.Spots[OT]) with { Thick = 5f });
		});
	}

	private static void Stack(StratStep step, Vector2 at, float radius) => step.Draw(Circle(StratTone.Stack, at, radius));
}
