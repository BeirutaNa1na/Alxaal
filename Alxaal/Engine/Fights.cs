using ECommons.DalamudServices;
using ECommons.GameHelpers;
using Alxaal.UI;

namespace Alxaal.Engine;

/// <summary>Something a party can do in more than one way. Now and Set: which of the names is picked.</summary>
internal sealed record StratChoice<T>(string Label, UiSegment[] Names, Func<T, int> Now, Action<T, int> Set)
{
	/// <summary>Whether there is a choice at all with these picks.</summary>
	public Func<T, bool>? If { get; init; }
}

/// <summary>A fight with its strats.</summary>
internal abstract class Fight
{
	public required string Name { get; init; }

	public required uint Territory { get; init; }

	/// <summary>What NA and EU stand for here, in StratRegion's order.</summary>
	public required UiSegment[] Regions { get; init; }

	/// <summary>Whether the marks go by priority lists, so by who has which position.</summary>
	public bool ByTeam { get; init; }

	/// <summary>Something to know about the positions.</summary>
	public Func<StratRegion, string?>? Note { get; init; }

	public abstract StratPicks Picks { get; }

	/// <summary>Whose spots you take with the picks. Null: your job has no position.</summary>
	public PartyPosition? MySeat => TeamRoles.Mine() is { } listed ? Picks.Seat(listed, (uint)Player.Job, TeamRoles.JobAt(StratRoles.Partner(listed))) : null;

	/// <summary>What the strats call someone with this position on the party's list.</summary>
	public PartyPosition NameFor(PartyPosition listed, uint job, uint? partner) => Picks.NameOf(Picks.Seat(listed, job, partner));

	/// <summary>Whether the strats say which of R1 and R2 the physical ranged is, not the party's list.</summary>
	public bool PicksRanged => Picks.OtherRanged() != null;

	/// <summary>Has the physical ranged and the caster trade R1 and R2.</summary>
	public abstract void TurnRanged();

	public string Summary => $"{Picks.Region} {Regions[(int)Picks.Region].Label}";

	/// <summary>Every mechanic in fight order, played with the picks.</summary>
	public abstract List<StratMechanic> Mechanics { get; }

	/// <summary>The steps that are marked in the fight. None: only previews.</summary>
	public abstract List<StratLive> Live { get; }

	/// <summary>The choices there are with the picks: their names and which is picked.</summary>
	public abstract List<(string Label, UiSegment[] Names, int Now, Action<int> Pick)> Choices { get; }

	public abstract void SetRegion(StratRegion region);

	/// <summary>Starts from what a region usually runs, when you are in another one than last time.</summary>
	public abstract void StartFrom(StratRegion home);
}

internal sealed class Fight<T> : Fight where T : StratPicks
{
	private T? _playedWith;
	private List<StratMechanic> _mechanics = [];
	private List<StratLive> _live = [];

	public required Func<Config, T> Get { get; init; }

	public required Action<Config, T> Save { get; init; }

	/// <summary>What Party Finder usually runs in a region.</summary>
	public required Func<StratRegion, T> Usual { get; init; }

	public required Func<T, List<StratMechanic>> Play { get; init; }

	public Func<T, List<StratLive>>? Follow { get; init; }

	public StratChoice<T>[] Options { get; init; } = [];

	/// <summary>What stays when the region changes: the picks from before, then the new ones.</summary>
	public Action<T, T>? Keep { get; init; }

	private T Mine => Get(Plugin.Config);

	public override StratPicks Picks => Mine;

	public override List<StratMechanic> Mechanics
	{
		get
		{
			// Saved picks are always a new object.
			var picks = Mine;
			if (!ReferenceEquals(_playedWith, picks))
			{
				_playedWith = picks;
				_mechanics = Play(picks);
				_live = Follow?.Invoke(picks) ?? [];
			}

			return _mechanics;
		}
	}

	public override List<StratLive> Live
	{
		get
		{
			_ = Mechanics;
			return _live;
		}
	}

	public override List<(string Label, UiSegment[] Names, int Now, Action<int> Pick)> Choices =>
		new List<StratChoice<T>>(Options).FindAll(c => c.If?.Invoke(Mine) != false).ConvertAll(c => (c.Label, c.Names, c.Now(Mine), (Action<int>)(i =>
		{
			var picks = (T)Mine.Copy();
			c.Set(picks, i);
			Store(picks);
		})));

	public override void SetRegion(StratRegion region)
	{
		var (before, picks) = (Mine, Usual(region));
		picks.Home = before.Home;
		Keep?.Invoke(before, picks);
		Store(picks);
	}

	public override void TurnRanged()
	{
		if (Mine.OtherRanged() is T picks)
		{
			Store(picks);
		}
	}

	public override void StartFrom(StratRegion home)
	{
		if (Mine.Home != home)
		{
			var picks = Usual(home);
			picks.Home = home;
			Store(picks);
		}
	}

	private void Store(T picks)
	{
		Save(Plugin.Config, picks);
		Plugin.Config.Save();
	}
}

internal static class Fights
{
	private const uint NorthAmerica = 2;
	private const uint Europe = 3;

	private static readonly UiSegment NaurNA = new("NAUR", Tooltip: "NAUR: what the North American Party Finder runs.");
	private static readonly UiSegment LpduEU = new("LPDU", Tooltip: "LPDU: what the European Party Finder runs.");

	private static readonly DmuTowers[] TowersNA = [DmuTowers.Fixed, DmuTowers.SouthAdjust];
	private static readonly DmuTowers[] TowersEU = [DmuTowers.Fixed, DmuTowers.Buddy];

	public static readonly Fight[] All =
	[
		new Fight<DmuStratPicks>
		{
			Name = "Dancing Mad",
			Territory = DmuStrats.Territory,
			Regions = [new("NAUR", Tooltip: "Kefkabin: the strats NAUR lists and the North American Party Finder runs."),
				new("LPDU", Tooltip: "Full LPDU, or buddy towers with G1 / G2 stomps. The Party Finder text says which.")],
			ByTeam = true,
			Get = static c => c.Dmu,
			Save = static (c, p) => c.Dmu = p,
			Usual = DmuStratPicks.For,
			Keep = static (before, now) => now.BlackHole = before.BlackHole,
			Play = DmuStrats.Mechanics,
			Follow = DmuStrats.Live,
			Options =
			[
				new("P2 towers",
				[
					new("Fixed (NAUR)", Tooltip: "Kroxy / Rinon: support stack left, DPS stack right. What Kefkabin uses, NAUR's strats."),
					new("South adjust", Tooltip: "Only when the text says so: the south players swap sides."),
				], static p => Array.IndexOf(TowersNA, p.Towers), static (p, i) => p.Towers = TowersNA[i]) { If = static p => p.Region == StratRegion.NA },
				new("P2 towers",
				[
					new("Fixed (LPDU)", Tooltip: "First tower: support stack left, DPS stack right."),
					new("Buddy", Tooltip: "First tower: with the stack you go where your partner goes."),
				], static p => Array.IndexOf(TowersEU, p.Towers), static (p, i) => p.Towers = TowersEU[i]) { If = static p => p.Region == StratRegion.EU },

				// NA stomps are always by light party.
				new("P3 stomps",
				[
					new("G1 / G2 (NAUR)", Tooltip: "Light party 1 left, light party 2 right, looking at Kefka. What NAUR runs, and EU groups with buddy towers."),
					new("By role (LPDU)", Tooltip: "Tanks and melee left, healers and ranged right, looking at Kefka."),
				], static p => (int)p.Stomps, static (p, i) => p.Stomps = (DmuStomps)i) { If = static p => p.Region == StratRegion.EU },
				new("P3 black hole",
				[
					new("Old BH (NAUR + LPDU)", Tooltip: "D > S > A: what both regions run."),
					new("Double tether", Tooltip: "D > S > A with double tethers. Only when the text says so."),
					new("S > D > A", Tooltip: "Supports first. Only when the text says so."),
				], static p => (int)p.BlackHole, static (p, i) => p.BlackHole = (DmuBlackHole)i),
			],
		},
		new Fight<FruStratPicks>
		{
			Name = "Futures Rewritten",
			Territory = FruStrats.Territory,
			Regions = [NaurNA, new("LPDU", Tooltip: "LPDU's plans: Aurelia Apocalypse, Mami Darklit, fast dragon.")],
			ByTeam = true,
			Get = static c => c.Fru,
			Save = static (c, p) => c.Fru = p,
			Usual = FruStratPicks.For,
			Keep = static (before, now) => now.Dragon = before.Dragon,
			Play = static p => FruStrats.Mechanics(p, false),
			Follow = FruStrats.Live,
			Options =
			[
				new("P3 Apocalypse",
				[
					new("By role (LPDU)", Tooltip: "Aurelia: supports northwest, DPS southeast."),
					new("Healer anchor (LPDU alt)", Tooltip: "LPDU's alternative. Only when the text says so: light party 1 northwest, light party 2 southeast."),
				], static p => (int)p.Apocalypse, static (p, i) => p.Apocalypse = (FruApocalypse)i) { If = static p => p.Region == StratRegion.EU },
				new("P4 dragon",
				[
					new("Fast (NAUR + LPDU)", Tooltip: "The winds take their dragon heads early (\"early pop\"). What both regions run."),
					new("Slow", Tooltip: "Only when the text says so: the winds take them after they crossed in the south."),
				], static p => (int)p.Dragon, static (p, i) => p.Dragon = (FruDragon)i),
			],
		},
		new Fight<TopStratPicks>
		{
			Name = "The Omega Protocol",
			Territory = TopStrats.Territory,
			Regions = [NaurNA, LpduEU],
			ByTeam = true,
			Note = static _ => "NAUR: the physical ranged is R2 and the caster R1. LPDU: the other way round.",
			Get = static c => c.Top,
			Save = static (c, p) => c.Top = p,
			Usual = TopStratPicks.For,
			Play = TopStrats.Mechanics,
			Follow = TopStrats.Live,
			Options =
			[
				new("Phys. ranged",
				[
					new("R1 (LPDU)", Tooltip: "Bard, Machinist and Dancer take the strat's R1 spots, the caster R2. Usual with LPDU."),
					new("R2 (NAUR)", Tooltip: "Bard, Machinist and Dancer take the strat's R2 spots, the caster R1. Usual with NAUR."),
				], static p => p.RangedIsR2 ? 1 : 0, static (p, i) => p.RangedIsR2 = i == 1),
			],
		},
		new Fight<DsrStratPicks>
		{
			Name = "Dragonsong's Reprise",
			Territory = DsrStrats.Territory,
			Regions = [NaurNA, LpduEU],
			ByTeam = true,
			Get = static c => c.Dsr,
			Save = static (c, p) => c.Dsr = p,
			Usual = DsrStratPicks.For,
			Play = DsrStrats.Mechanics,
			Follow = DsrStrats.Live,
			Options =
			[
				new("P3 arrows",
				[
					new("Westhogg (NAUR)", Tooltip: "Everyone with an arrow looks west: up arrow in the east, down arrow in the west. Usual in NA."),
					new("Easthogg (LPDU)", Tooltip: "Everyone with an arrow looks east: up arrow in the west, down arrow in the east. Usual in EU."),
				], static p => (int)p.Hogg, static (p, i) => p.Hogg = (DsrHogg)i),
				new("P7 Akh Morn",
				[
					new("6/1/1 (NAUR)", Tooltip: "3/3/2 for the first one. After it, six in one tower and a tank in each of the others. Usual in NA."),
					new("3/3/2 (LPDU)", Tooltip: "Light parties left and right and the tanks behind Thordan, every time. Usual in EU; NAUR's page lists it as an option too."),
				], static p => (int)p.AkhMorn, static (p, i) => p.AkhMorn = (DsrAkhMorn)i),
			],
		},
		new Fight<TeaStratPicks>
		{
			Name = "The Epic of Alexander",
			Territory = TeaStrats.Territory,
			Regions = [NaurNA, LpduEU],
			ByTeam = true,
			Get = static c => c.Tea,
			Save = static (c, p) => c.Tea = p,
			Usual = TeaStratPicks.For,
			Play = TeaStrats.Mechanics,
			Follow = TeaStrats.Live,
			Options =
			[
				new("P1 Dolls: H2",
				[
					new("Southeast (NAUR)", Tooltip: "With the side without a tornado as north, H2 waits southeast during the Jagd Dolls. NAUR's board and AsuMech."),
					new("With bosses", Tooltip: "With the side without a tornado as north, H2 waits southwest with both bosses. Most kills on FFLogs."),
				], static p => p.DollHealerWithBosses ? 1 : 0, static (p, i) => p.DollHealerWithBosses = i == 1),
				new("P3 Christmas",
				[
					new("Left", Tooltip: "House Arrest at the left boss, no debuff at the right one. Only when the text says so."),
					new("Right (NAUR + LPDU)", Tooltip: "House Arrest at the right boss, no debuff at the left one. Usual in both regions."),
				], static p => (int)p.Christmas, static (p, i) => p.Christmas = (TeaSide)i),
				new("P3 First flame",
				[
					new("MT (NAUR)", Tooltip: "The main tank takes the first Flarethrower, the off tank the second. Usual in NA."),
					new("OT (LPDU)", Tooltip: "The off tank takes the first Flarethrower, the main tank the second. Usual in EU."),
				], static p => p.OffTankFirst ? 1 : 0, static (p, i) => p.OffTankFirst = i == 1),
				new("P3 Tanks",
				[
					new("Left (NAUR)", Tooltip: "Looking at the True Heart: tanks and Shared Sentence left, everyone else right. Usual in NA."),
					new("Right (LPDU)", Tooltip: "Looking at the True Heart: tanks and Shared Sentence right, everyone else left. Usual in EU."),
				], static p => (int)p.Tanks, static (p, i) => p.Tanks = (TeaSide)i),
			],
		},
		new Fight<UwuStratPicks>
		{
			Name = "The Weapon's Refrain",
			Territory = UwuStrats.Territory,
			Regions = [NaurNA, new("as NAUR", Tooltip: "NAUR's spots with LPDU's P5 orbs. LPDU's own Garuda, Ifrit and Titan are different and not in here.")],
			ByTeam = true,
			Get = static c => c.Uwu,
			Save = static (c, p) => c.Uwu = p,
			Usual = UwuStratPicks.For,
			Play = UwuStrats.Mechanics,
			Follow = UwuStrats.Live,
			Options =
			[
				new("P2 Nails",
				[
					new("R1 left", Tooltip: "Stand at the two close nails and look across the middle: R1 baits Eruptions along the left wall, R2 along the right."),
					new("R1 right", Tooltip: "Stand at the two close nails and look across the middle: R1 baits Eruptions along the right wall, R2 along the left. AsuMech's bots always go R1 left, so practice runs do too."),
				], static p => (int)p.Nails, static (p, i) => p.Nails = (UwuNails)i),
				new("P5 Orbs",
				[
					new("2-2-1-1 (NAUR)", Tooltip: "Both tanks for the first two, one tank alone for the last two. Usual in NA."),
					new("3-3-1-1 (LPDU)", Tooltip: "Both tanks and a melee for the first two, one tank alone for the last two. Usual in EU."),
					new("2-2-2-2", Tooltip: "Both tanks for all four."),
				], static p => (int)p.Orbs, static (p, i) => p.Orbs = (UwuOrbs)i),
				new("P5 Party",
				[
					new("Right (NAUR + LPDU)", Tooltip: "The party goes right and the tanks left, looking at the map. Usual in both regions."),
					new("Left", Tooltip: "The party goes left and the tanks right, looking at the map. Only when the text says so."),
				], static p => (int)p.Boom, static (p, i) => p.Boom = (UwuBoom)i),
			],
		},
		new Fight<UcobStratPicks>
		{
			Name = "The Unending Coil of Bahamut",
			Territory = UcobStrats.Territory,
			Regions = [NaurNA, new("Elemental", Tooltip: "The Elemental markers: what the European Party Finder runs. In AsuMech, pick Tuufless (Elemental).")],
			ByTeam = true,
			Get = static c => c.Ucob,
			Save = static (c, p) => c.Ucob = p,
			Usual = UcobStratPicks.For,
			Play = UcobStrats.Mechanics,
			Follow = UcobStrats.Live,
		},
	];

	/// <summary>The fight you are in. Null: none with strats.</summary>
	public static Fight? Here() => Array.Find(All, static f => f.Territory == Svc.ClientState.TerritoryType);

	/// <summary>On another region's data centre than last time, its usual strats are picked.</summary>
	public static void StartFromHome(Fight fight)
	{
		StratRegion? home = Svc.Objects.LocalPlayer?.CurrentWorld.ValueNullable?.DataCenter.ValueNullable?.Region.RowId switch
		{
			NorthAmerica => StratRegion.NA,
			Europe => StratRegion.EU,
			_ => null,
		};
		if (home is { } region)
		{
			fight.StartFrom(region);
		}
	}
}
