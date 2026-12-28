// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Alxaal.Strats;
using static Alxaal.Strats.PartyPosition;

namespace Alxaal.Strats;

/// <summary>How the party splits for P3 Apocalypse's stacks.</summary>
public enum FruApocalypse : byte
{
	/// <summary>Supports northwest, DPS southeast (NA, EU Aurelia).</summary>
	ByRole,

	/// <summary>EU only: light party 1 northwest, light party 2 southeast ("Healer Anchor").</summary>
	ByGroup,
}

/// <summary>When the P4 Crystallize Time winds take their dragon heads.</summary>
public enum FruDragon : byte
{
	/// <summary>Before the heads cross in the south ("early pop"): what PF runs in both regions.</summary>
	Fast,

	/// <summary>After they crossed.</summary>
	Slow,
}

/// <summary>The strats a Futures Rewritten party runs, as picked in the Strats window. Saved with the settings.</summary>
public sealed class FruStratPicks : StratPicks
{
	public FruApocalypse Apocalypse { get; set; }

	public FruDragon Dragon { get; set; }

	/// <summary>What PF runs in a region when it says nothing else: NAUR in NA, LPDU's plans in EU.</summary>
	public static FruStratPicks For(StratRegion region) => new() { Region = region };

	public override bool Same(StratPicks other) => other is FruStratPicks fru
		&& Region == fru.Region && Apocalypse == fru.Apocalypse && Dragon == fru.Dragon;
}

/// <summary>
/// Futures Rewritten (Ultimate) strats per region and Party Finder text, as settings for Splatoon's scripts. Splatoon has no
/// ready configurations for this fight, so every option comes from here: NA from NAUR's page and slides
/// (naurffxiv.com/ultimate/fru, wtfdig.info), EU from LPDU's raidplans (yass-xiv.co.uk/ultimates/fru; the last four letters
/// of each are in the comments), December 2026.
/// </summary>
internal static partial class FruStrats
{
	public const uint Territory = 1238;

	private const string Files = "https://github.com/PunishXIV/Splatoon/raw/main/SplatoonScripts/Duties/Dawntrail/The%20Futures%20Rewritten/";
	private const string Scripts = "SplatoonScriptsOfficial.Duties.Dawntrail.The_Futures_Rewritten@";

	#region Party Finder text

	// A mit sheet's name (FMBG, "naur mits") says nothing about the strats.
	[GeneratedRegex(@"\bnaur\b(?!\s*mit)|les\s?bin", RegexOptions.IgnoreCase)]
	private static partial Regex NaurText();

	// The authors and raidplan codes EU listings name.
	[GeneratedRegex(@"lpdu(?!\s*mit)|\bmami\b|aurelia|runytivity|\b(5axd|otdt|4u8g|tjpy|2ceq|5qih|yosn|2vz8|wkxy)\b", RegexOptions.IgnoreCase)]
	private static partial Regex LpduText();

	// "H anchor" alone is a Darklit note, so the whole word.
	[GeneratedRegex(@"healer\s*anchor|\b1fq0\b", RegexOptions.IgnoreCase)]
	private static partial Regex HealerAnchorText();

	[GeneratedRegex(@"slow\s*(dragon|drag|ct|pop)|late\s*pop", RegexOptions.IgnoreCase)]
	private static partial Regex SlowDragonText();

	[GeneratedRegex(@"fast\s*(dragon|drag|ct|pop)|early\s*pop", RegexOptions.IgnoreCase)]
	private static partial Regex FastDragonText();

	/// <summary>The strats a Party Finder text names. What it leaves out is what its region usually runs.</summary>
	/// <param name="home">The region to go by when the text doesn't tell.</param>
	/// <param name="found">The words it went by, for the player to check; empty when it names no strat.</param>
	public static FruStratPicks Read(string text, StratRegion home, out List<string> found)
	{
		found = [];
		var naur = NaurText().IsMatch(text);
		var lpdu = LpduText().IsMatch(text);
		var anchor = HealerAnchorText().IsMatch(text);
		var picks = FruStratPicks.For(naur ? StratRegion.NA : lpdu || anchor ? StratRegion.EU : home);

		if (naur)
		{
			found.Add("NAUR (NA)");
		}
		else if (lpdu)
		{
			found.Add("LPDU (EU)");
		}

		if (anchor && picks.Region == StratRegion.EU)
		{
			picks.Apocalypse = FruApocalypse.ByGroup;
			found.Add("Healer anchor Apocalypse");
		}

		if (SlowDragonText().IsMatch(text))
		{
			picks.Dragon = FruDragon.Slow;
			found.Add("Slow dragon");
		}
		else if (FastDragonText().IsMatch(text))
		{
			found.Add("Fast dragon");
		}

		return picks;
	}

	#endregion

	#region Splatoon

	// The compass in 45 degree steps, clockwise.
	private const int N = 0;
	private const int NE = 1;
	private const int E = 2;
	private const int SE = 3;
	private const int S = 4;
	private const int SW = 5;
	private const int W = 6;
	private const int NW = 7;

	private static readonly string[] Compass = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

	private static bool IsTank(PartyPosition p) => p is MT or OT;

	private static bool IsHealer(PartyPosition p) => p is H1 or H2;

	private static bool IsSupport(PartyPosition p) => IsTank(p) || IsHealer(p);

	private static bool IsMelee(PartyPosition p) => p is M1 or M2;

	/// <summary>Light party 1: red and purple waymarks. Light party 2 has yellow and blue.</summary>
	private static bool IsGroup1(PartyPosition p) => p is MT or H1 or M1 or R1;

	// A position's own cardinal and intercardinal, on the two waymarks of its colour. The same in both regions.
	private static (int Cardinal, int Intercardinal) Spots(PartyPosition p) => p switch
	{
		MT or R1 => (N, NW),
		OT or R2 => (E, NE),
		H1 or M1 => (W, SW),
		_ => (S, SE),
	};

	private static int Role(PartyPosition p) => p switch
	{
		MT => 1000,
		OT => 1001,
		H1 => 2000,
		H2 => 2001,
		M1 => 3000,
		M2 => 3001,
		R1 => 3002,
		_ => 3003,
	};

	// A Splatoon priority list by role, in this order.
	private static JObject Order(params PartyPosition[] order)
	{
		var list = new JArray();
		foreach (var p in order)
		{
			list.Add(new JObject { ["Name"] = "", ["Jobs"] = new JArray(), ["Role"] = Role(p) });
		}

		return new JObject { ["PriorityLists"] = new JArray { new JObject { ["List"] = list, ["IsRole"] = true } } };
	}

	private static ScriptValuesWant Want(string title, string script, string file, string shown, JObject values, string? note = null) =>
		new(title, Scripts + script, values, shown, note, Files + file);

	/// <summary>The Splatoon settings for these strats on this position.</summary>
	public static List<SplatoonWant> Wants(FruStratPicks picks, PartyPosition position, SplatoonHas has)
	{
		var na = picks.Region == StratRegion.NA;
		var wants = new List<SplatoonWant> { UtopianSky(na, position), FallOfFaith(na, has) };

		// The towers are for the other six: on a tank the script has no place for the player and stops with an error.
		if (!IsTank(position))
		{
			wants.Add(Towers(na));
		}

		wants.Add(DiamondDust(na, position));
		wants.Add(MirrorMirror(position));
		wants.Add(LightRampant(na, position));
		wants.Add(UltimateRelativity(na));
		wants.Add(Apocalypse(na, picks.Apocalypse, position));
		wants.Add(Darklit(na, position));
		wants.Add(CrystallizeTime(picks.Dragon, position));
		wants.Add(ParadiseRegained(position));
		return wants;
	}

	// 5AxD / NAUR P1. OT and R2 swap clock spots here, so the tanks stand next to each other.
	private static ScriptValuesWant UtopianSky(bool na, PartyPosition p)
	{
		var start = p switch
		{
			OT => NE,
			R2 => E,
			R1 or M1 or M2 => Spots(p).Intercardinal,
			_ => Spots(p).Cardinal,
		};

		// Lightning spread in the safe slice, looking at the middle: melee left, ranged right. EU tanks stand behind their
		// healer, NA tanks in front.
		const int Front = 0;
		const int Back = 1;
		var spread = IsMelee(p) ? 2 : !IsSupport(p) ? 3 : IsTank(p) == na ? Front : Back;

		int[] slices = IsGroup1(p) ? [N, NW, W, SW] : [NE, E, SE, S];
		var values = new JObject
		{
			["PrismaticSpreadDirection"] = start * 45,
			["PrismaticBlueSpread"] = spread,

			// Fire stacks: EU light party 1 north, NA supports north. With both on one side, the script sends the north list's
			// last tethered player south (the south list's first one north) and the other side's adjuster takes the place.
			["CircleNorthGroup"] = na ? Order(H2, H1, OT, MT) : Order(H1, R1, M1, MT),
			["CircleSouthGroup"] = na ? Order(M1, M2, R1, R2) : Order(OT, M2, R2, H2),
			["CircleNorthGroupAdjuster"] = Order(MT),
			["CircleSouthGroupAdjuster"] = na ? Order(M1) : Order(OT),
		};
		for (var i = 0; i < slices.Length; i++)
		{
			values[$"PrismaticGroupDirection{i + 1}"] = slices[i] * 45;
		}

		var side = spread switch { Front => "close", Back => "far", 2 => "left", _ => "right" };
		return Want("P1 Utopian Sky", "P1_Utopian_Sky", "P1_Utopian_Sky.cs",
			$"Start {Compass[start]}, spread {side}, stacks {((na ? IsSupport(p) : IsGroup1(p)) ? "north" : "south")}", values,
			na ? "If your party plays fixed tethers: a short tether goes south and a long one north, whatever Splatoon shows." : null);
	}

	// 5AxD / NAUR P1. Splatoon has two scripts for it; the one already installed is set, else the one with the exact spots.
	private const string ExactFaith = "P1_Fall_of_Faith_EN";
	private const string SidesFaith = "P1_Fall_of_Faith";
	private const string FaithFire = "Fire pair ";
	private const string FaithLightning = "Lightning spread ";

	/// <summary>Whether the script that only shows the sides is the one in use.</summary>
	public static bool FaithSides(SplatoonHas has) => !has.Script(Scripts + ExactFaith) && has.Script(Scripts + SidesFaith);

	private static ScriptValuesWant FallOfFaith(bool na, SplatoonHas has)
	{
		var order = na ? Order(R1, H1, M1, MT, OT, M2, H2, R2) : Order(H1, H2, MT, OT, M1, M2, R1, R2);
		var shown = na ? "West / east, R1 H1 M1 MT OT M2 H2 R2" : "North / south, H1 H2 MT OT M1 M2 R1 R2";
		if (!FaithSides(has))
		{
			return Want("P1 Fall of Faith", ExactFaith, "P1%20Fall%20of%20Faith%20EN.cs", shown, new JObject
			{
				["Priority"] = order,
				["IsWest"] = na,
				["PrioLightningSpread"] = true,
				["PrioLightningSpreadInverse"] = false,
			});
		}

		// This script counts N, E, S, W.
		var first = na ? 3 : 0;
		var second = na ? 1 : 2;
		return Want("P1 Fall of Faith", SidesFaith, "P1%20Fall%20of%20Faith.cs", $"{shown}, its spot hidden", new JObject
		{
			["PriorityData"] = order,
			["Tether1Direction"] = first,
			["Tether2Direction"] = second,
			["Tether3Direction"] = first,
			["Tether4Direction"] = second,
			["NoTether12Direction"] = first,
			["NoTether34Direction"] = second,

			// Its own words are only Japanese. It puts the tether's number right behind them.
			["RedTetherText"] = new JObject { ["En"] = FaithFire },
			["BlueTetherText"] = new JObject { ["En"] = FaithLightning },
		}, "It still numbers the tethers. Its spot is hidden: it's only the side, 8 to 10y from where you stand. Alxaal marks the real one.")
			with { Hides = ["Bait"] };
	}

	// H1, R2, H2 hold north to south. EU fills from the tower next to you, NA from north to south.
	private static ScriptValuesWant Towers(bool na) =>
		Want("P1 Towers", "P1_Burn_Strike_Tower", "P1%20Burn%20Strike%20Tower.cs",
			$"H1, R2, H2 stay; {(na ? "M1, M2, R1" : "M1, R1, M2")} fill, its spot hidden", new JObject
			{
				["PriorityData"] = Order(H1, H2, M1, M2, R1, R2),
				["FixEnabled"] = true,
				["FirstFixRole"] = Role(H1),
				["SecondFixRole"] = Role(R2),
				["ThirdFixRole"] = Role(H2),
				["FlexEnabled"] = !na,
				["FirstFlexRole"] = Role(M1),
				["SecondFlexRole"] = Role(R1),
				["ThirdFlexRole"] = Role(M2),
			}, "Its spot is hidden: it sends you to your tower before the line and the knockback are over. Alxaal marks each of them in turn.")
			with { Hides = ["Bait"] };

	// OTDT / NAUR P2. The first circles land on cardinals or intercardinals: marked players go to the other kind.
	private static ScriptValuesWant DiamondDust(bool na, PartyPosition p)
	{
		var (cardinal, intercardinal) = Spots(p);
		var values = new JObject
		{
			["KnockbackDirections"] = IsGroup1(p) ? new JArray(N, NW, W, SW) : new JArray(NE, E, SE, S),

			// EU always turns clockwise unless Shiva is right there, which is the script's rule. NA turns away from her.
			["ResolveBaitDirection"] = !na,
		};
		foreach (var kick in (string[])["Circle", "Donut"])
		{
			foreach (var (first, onCardinals) in ((string, bool)[])[("North", true), ("East", true), ("NorthEast", false), ("SouthEast", false)])
			{
				values[$"MoveDirectionWhen{first}IcicleImpact{kick}HasAoe"] = onCardinals ? intercardinal : cardinal;
				values[$"MoveDirectionWhen{first}IcicleImpact{kick}HasNoAoe"] = onCardinals ? cardinal : intercardinal;
			}
		}

		return Want("P2 Diamond Dust", "P2_Diamond_Dust", "P2%20Diamond%20Dust.cs",
			$"{Compass[cardinal]} and {Compass[intercardinal]}, light party {(IsGroup1(p) ? "1 (red / purple)" : "2 (yellow / blue)")}", values);
	}

	// Tanks and melee start at the boss, the others at the blue mirror; then each group has the closer red mirror, or the clockwise
	// one when they're as far. Only the script's guess, by where Shiva's tank stands, finds that one in every case.
	private static ScriptValuesWant MirrorMirror(PartyPosition p)
	{
		var close = IsTank(p) || IsMelee(p);
		return Want("P2 Mirror, Mirror", "P2_Mirror_Mirror", "P2%20Mirror%20Mirror.cs",
			close ? "Shiva first, then your red mirror" : "Blue mirror first, then your red mirror", new JObject
			{
				["FirstAction"] = close ? 0 : 1,
				["Clockwise"] = 5,
			});
	}

	// 4u8G / NAUR P2. The towers are the same (Splatoon's own page); puddles go north / south in EU, east / west in NA.
	private static ScriptValuesWant LightRampant(bool na, PartyPosition p) =>
		Want("P2 Light Rampant", "P2_Light_Rampant", "P2%20Light%20Rampant.cs",
			$"Supports north, puddles {(na ? "west / east" : IsSupport(p) ? "north" : "south")}", new JObject
			{
				["Priority"] = Order(H1, H2, MT, OT, M2, M1, R2, R1),
				["NorthSwap"] = true,
				["PsychopathMode"] = na,
				["IsPuddleCW"] = true,

				// Both puddles in one half: the first goes north (NA west). One each: EU stays on its side, NA looks at the other.
				["AoePriority"] = IsSupport(p) ? Order(H1, H2, MT, OT) : Order(R1, R2, M1, M2),
				["IsDefaultNorth"] = na ? !IsTank(p) && !IsMelee(p) : IsSupport(p),
				["GuessDefault"] = na,
			});

	// 2cEQ / NAUR P3. Yellow Y is north; the list is west to east for the doubled 10s and 30s fires.
	private static ScriptValuesWant UltimateRelativity(bool na) =>
		Want("P3 Ultimate Relativity", "P3_Ultimate_Relativity", "P3%20Ultimate%20Relativity.cs",
			$"West to east: {(na ? "H2 H1 MT OT, R2 R1 M1 M2" : "H1 MT OT H2, R1 M1 M2 R2")}", new JObject
			{
				["Mode"] = 1,
				["BaseOrientationIsNorth"] = false,
				["PriorityList"] = na ? Order(H2, H1, MT, OT, R2, R1, M1, M2) : Order(H1, MT, OT, H2, R1, M1, M2, R2),
			});

	// NA by role, 5QiH by role, 1fq0 by light party. The list is who swaps first inside the player's own four.
	private static ScriptValuesWant Apocalypse(bool na, FruApocalypse strat, PartyPosition p)
	{
		var byGroup = !na && strat == FruApocalypse.ByGroup;
		var northwest = byGroup ? IsGroup1(p) : IsSupport(p);
		var order = byGroup
			? northwest ? Order(MT, M1, R1, H1) : Order(OT, M2, R2, H2)
			: northwest ? Order(MT, OT, H1, H2) : Order(M1, M2, R1, R2);
		return Want("P3 Apocalypse", "P3_Apocalypse", "P3%20Apocalypse.cs",
			$"{(northwest ? "Northwest, left of Gaia" : "Southeast, right of Gaia")}; {(na ? "spreads by role" : "spreads follow swaps")}", new JObject
			{
				["Priority"] = order,

				// The script's numbers: -4 NW, 1 N, 2 NE, 3 E, 4 SE, -1 S, -2 SW, -3 W.
				["SelectedPositions"] = northwest ? new JArray(-4, 1, -3, -2) : new JArray(2, 3, 4, -1),
				["IsDifferentSafeSpots"] = false,
				["IsLeftStack"] = northwest,
				["OriginalSpreads"] = na,
			}, "It still shows the explosions and both stacks. Its swap and safe spot circles are hidden: one circle for four players who must spread. Alxaal marks yours.")
			with { Hides = ["Adjust", "Safe"] };
	}

	// yOsn (Mami) / NAUR P4, as on Splatoon's own page. Which tank baits is only fixed in NA's slides.
	private static ScriptValuesWant Darklit(bool na, PartyPosition p)
	{
		var values = new JObject
		{
			["PriorityData"] = Order(H1, H2, MT, OT, R1, R2, M1, M2),
			["Mode"] = na ? 1 : 0,
			["BoxSwapType"] = 1,
			["HourglassSwapType"] = na ? 1 : 2,
			["GreedyCaster"] = na,
		};
		if (na)
		{
			values["GreedyCasterPrio"] = Order(R1, R2);
			values["ShowTank1stBait"] = p == MT;
			// The script's second spot is for another tank; in the kills looked at, one tank takes both.
			values["ShowTank2ndBait"] = false;
		}

		return Want("P4 Darklit Dragonsong", "P4_Darklit", "P4%20Darklit.cs", na ? "NAUR (horizontal)" : "Mami (vertical)", values,
			!na && IsTank(p) ? "Which tank baits the buster isn't set: agree on it and tick it in the script." : null);
	}

	// 2vZ8 / NAUR P4: the same list, cleanses and rewind sides.
	private static ScriptValuesWant CrystallizeTime(FruDragon dragon, PartyPosition p) =>
		Want("P4 Crystallize Time", "P4_Crystallize_Time", "P4%20Crystallize%20Time.cs",
			$"{(dragon == FruDragon.Fast ? "Fast" : "Slow")} dragon, rewind {(IsGroup1(p) ? "left" : "right")} facing the wall", new JObject
			{
				["PriorityData"] = Order(H2, H1, OT, MT, M1, M2, R1, R2),
				["PrioritizeMarker"] = false,
				["HitTiming"] = dragon == FruDragon.Fast ? 0 : 1,

				// Cleanses: Eruption west, Blizzard southwest, Water southeast, Holy east.
				["WestSentence"] = 7,
				["SouthWestSentence"] = 4,
				["SouthEastSentence"] = 6,
				["EastSentence"] = 5,
				["LPDURewind"] = true,
				["KBIRewind"] = false,
				["NukemaruRewind"] = false,
				["LpduRewindDef"] = IsGroup1(p) ? 2 : 3,
			});

	// One guide for both regions: healers in the first tower, DPS left and right by light party, MT in the second tower's
	// spot and OT at the first one for the two busters.
	private static ScriptValuesWant ParadiseRegained(PartyPosition p)
	{
		const int FirstBait = 0;
		const int SecondBait = 1;
		const int Tower = 2;
		var support = IsSupport(p);
		var values = new JObject
		{
			["SimpleMode"] = !support,
			["MoveType"] = p switch { MT => FirstBait, OT => SecondBait, _ => Tower },
		};
		string shown;
		if (IsHealer(p))
		{
			values["TowerType"] = 0;
			shown = "First tower";
		}
		else if (support)
		{
			values["FirstBaitType"] = 0;
			values["SecondBaitType"] = 1;
			shown = p == MT ? "Empty tower, then opposite the first" : "Beside the first tower";
		}
		else
		{
			values["SimpleModeTower"] = IsGroup1(p) ? 0 : 1;
			shown = $"{(IsGroup1(p) ? "Left" : "Right")} tower";
		}

		return Want("P5 Paradise Regained", "P5_Paradise_Regained", "P5%20Paradise%20Regained.cs", shown, values);
	}

	#endregion
}
