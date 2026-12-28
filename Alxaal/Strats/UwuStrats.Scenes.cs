// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;
using static Alxaal.Strats.StratMark;
using static Alxaal.Strats.StratMarks;

namespace Alxaal.Strats;

// The mechanics of The Weapon's Refrain for the Strats window and its preview, in fight order. Spots come from NAUR's guide and from
// the AsuMech simulator, which plays it (December 2026).
internal static partial class UwuStrats
{
	private const string Page = "https://github.com/PunishXIV/Splatoon/blob/main/Presets/Stormblood/Duties/Ultimate%20-%20The%20Weapon's%20Refrain.md";

	private const string Primals = "绝神兵";
	private const string FeatherRain = Scripts + "UWU_Feather_Rain";

	private const uint ThermalLow = 1525;
	private const uint SearingWind = 1578;
	private const uint Fetters = 377;

	private static readonly float[] Marks = [0f, -6.7f, 6.7f, 0f, 0f, 6.7f, -6.7f, 0f, 7.3f, 7.3f, 0f, -19f, 0f, 0f, -13f, -13f];

	/// <summary>Every mechanic, played with these strats.</summary>
	public static List<StratMechanic> Mechanics(UwuStratPicks picks)
	{
		var whole = StratArena.Of(false, 19.5f, Marks);

		// Titan breaks the edge off twice.
		var smaller = whole with { Radius = 15f };
		var smallest = whole with { Radius = 11.5f };
		return
		[
			At(1, "P1 Mistral Song", SongScene, Primals),
			At(1, "P1 Thermal Low", ThermalScene),
			At(1, "P1 Feather Rain", FeatherScene, script: true),
			At(1, "P1 Garuda's sisters", SistersScene, script: true),
			At(1, "P1 Mesohigh", MesohighScene),
			At(2, "P2 Radiant Plume", PlumeScene, Primals),
			At(2, "P2 Infernal Nails", NailScene, Primals),
			At(2, "P2 Crimson Cyclone 1", CornerScene, Primals),
			At(2, "P2 Crimson Cyclone 2", DashScene, Primals),
			At(3, "P3 Upheaval", UpheavalScene, "UWU Titan Upheaval") with { Arena = smaller },
			At(3, "P3 Granite Gaols", GaolScene, "UWU Titan Gaols") with { Arena = smaller },
			At(3, "P3 Landslide", LandslideScene, Primals) with { Arena = smaller },
			At(3, "P3 Weight of the Land", WeightScene) with { Arena = smallest },
			At(4, "P4 Limit breaks", BitScene),
			At(5, "P5 Ultimate Predation", PredationScene, "UWU Predation"),
			At(5, "P5 Eruptions", EruptionScene, Primals),
			At(5, "P5 Ultimate Annihilation", random => AnnihilationScene(picks.Orbs, random), Primals),
			At(5, "P5 Ultimate Suppression", SuppressionScene, "UWU Suppression Border"),
			At(5, "P5 Aetheric Boom", _ => BoomScene(picks.Boom)),
			At(5, "P5 Primal Roulette", RouletteScene, Primals),
		];

		StratMechanic At(int phase, string title, Func<Random, StratScene> make, string? layout = null, bool script = false) => new($"P{phase}", title, make)
		{
			Arena = whole,
			Layout = layout,
			Script = script ? FeatherRain : null,
			Url = layout is null && !script ? null : Page,
		};
	}

	#region What several phases share

	private static readonly string[] Points = ["North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];

	private static string Point(float bearing) => Points[(int)MathF.Round((((bearing % 360f) + 360f) % 360f) / 45f) % 8];

	/// <summary>Everyone in one spot, a little apart so nobody is hidden.</summary>
	private static Vector2 Near(Vector2 spot, PartyPosition p) => spot + new Vector2((((int)p % 4) - 1.5f) * 0.5f, p < M1 ? -0.4f : 0.4f);

	/// <summary>The same, closer together.</summary>
	private static Vector2 Tight(Vector2 spot, PartyPosition p) => spot + ((Near(Center, p) - Center) * 0.4f);

	/// <summary>A line through the middle, from wall to wall.</summary>
	private static StratShape Through(float bearing, float half) => Line(StratTone.Danger, At(bearing, 20f), At(bearing + 180f, 20f), half);

	// Titan's five lines: to his front, beside it and behind him.
	private static readonly float[] FirstLines = [0f, 45f, -45f, 135f, -135f];

	// The untold second hit goes through the gaps of the first.
	private static readonly float[] SecondLines = [22.5f, -22.5f, 90f, -90f, 180f];

	private static readonly float[] UltimaLines = [0f, 45f, -45f];

	private static void Landslide(StratStep step, Vector2 titan, float facing, ReadOnlySpan<float> lines)
	{
		foreach (var line in lines)
		{
			step.Draw(Line(StratTone.Danger, titan, titan + (At(facing + line, 45f) - Center), 3f));
		}
	}

	// Splatoon only looks at the lines beside Titan's own, so the one to his front is missing.
	private static void LandslideMarks(StratStep step, Vector2 titan, float facing, bool second = false) => step.Layout(Primals, (_, m) =>
	{
		foreach (var line in second ? SecondLines : FirstLines)
		{
			if (line != 0f)
			{
				m.Add(Strip(0xF77575, titan, titan + (At(facing + line, 40f) - Center), 3f, 0.24f));
			}
		}
	});

	private static void CycloneMarks(StratStep step, params float[] bearings) => step.Layout(Primals, (_, m) =>
	{
		foreach (var bearing in bearings)
		{
			m.Add(Strip(0xF69393, At(bearing, 19.5f), At(bearing + 180f, 20.5f), 9f, 0.31f) with { Thick = 0f });
		}
	});

	private static void SearingMarks(StratStep step, params PartyPosition[] healers) => step.Layout(Primals, (_, m) =>
	{
		foreach (var healer in healers)
		{
			m.Add(Ring(0xEBFF00, healer, 15f) with { Thick = 5f, Fill = Filled });
		}
	});

	/// <summary>Feather Rain where everyone stands or stood, and Splatoon's circles on it.</summary>
	private static void Feathers(StratStep step, StratStep from, bool landing)
	{
		var spots = Array.ConvertAll(Everyone, p => from.Spots[p]);
		foreach (var spot in spots)
		{
			step.Draw(Circle(StratTone.Danger, spot, 3f) with { When = landing ? StratWhen.Always : StratWhen.Before });
		}

		step.Script(FeatherRain, (_, m) =>
		{
			foreach (var spot in spots)
			{
				m.Add(Ring(0xFF0000, spot, 3f) with { Fill = Filled });
			}
		});
	}

	#endregion
}
