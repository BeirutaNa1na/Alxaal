// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
namespace Alxaal.Strats;

// A step Alxaal marks in the fight. Mechanic and Key: the step it belongs to in the Strats window. Phase, From and To: when, on the timeline's clock. Cue: where to go, or null while that isn't known.
internal sealed record StratLive(string Mechanic, string Key, string Phase, float From, float To, Func<StratWorld, StratCue?> Cue)
{
	// Splatoon's spots further than this from Alxaal's are for another step, and don't take its place.
	public float Far { get; init; } = float.MaxValue;

	// A Splatoon script (with its namespace) that goes wrong here in AsuMech, as the dragons move at other times there or the run starts later. Its spot is taken down in practice.
	public string? WrongInPractice { get; init; }

	// The same for a script that goes wrong here in the real fight too.
	public string? Wrong { get; init; }

	// The Splatoon script (with its namespace) that marks this step. When its spot is further than Far from Alxaal's it is taken down, as it is late or early there or knows another strat.
	public string? Script { get; init; }

	// Where you must not stand in this step, as outlines on the floor. Drawn whoever marks the spot.
	public Func<StratWorld, List<Vector2[]>>? Danger { get; init; }

	// What you have to touch in this step, as outlines on the floor. Drawn whoever marks the spot.
	public Func<StratWorld, List<Vector2[]>>? Touch { get; init; }

	// Where to walk by itself in practice while this step has no mark for you, as in a tankbuster on someone else: everyone knows to stay behind, so nothing is drawn.
	public Func<StratWorld, Vector2?>? Walk { get; init; }

	// When this step counts at all. Null: always.
	public Func<StratWorld, bool>? If { get; init; }

	// The clock when you have to be there, where that is known: goes before StratRoom's measured time. Null: the step's end, or the measured time if that is later.
	public float? By { get; init; }

	// A place to wait at (Idle).
	public bool Waits { get; init; }

	// A fight's steps, drawn next to Splatoon's spots too. The places to wait at are asked last: any step with a spot goes before them.
	public static List<StratLive> InOrder(List<StratLive> steps) =>
		[.. steps.FindAll(static live => !live.Waits).ConvertAll(static live => live.Shown()), .. steps.FindAll(static live => live.Waits).ConvertAll(static live => live.Shown())];

	// The same step, drawn next to Splatoon's spots too.
	public StratLive Shown() => this with { Cue = w => Cue(w) is { } cue ? cue with { Always = true } : null };

	// Back to a place between mechanics. In AsuMech, where the walk goes there, it is marked until you stand on it; in a real pull it isn't, as everyone picks their own place to attack from.
	public static StratLive Idle(string mechanic, string key, string phase, float from, float to, Func<StratWorld, Vector2?> spot, string text) =>
		new(mechanic, key, phase, from, to, w => w.Practice && spot(w) is { } at && Vector2.Distance(at, w.You.At) > 1f
			? new(at, w.You.Tank ? "Your place at the boss" : text) { Free = true } : null) { Walk = spot, Waits = true };

	// Longer steps hold several mechanics: their end says nothing about the next one.
	private const float OneMechanic = 9f;

	// One short step after another: who finishes a cast first leaves too late for the next hit (StratSim with CASTS, 2026-12-28).
	private static readonly HashSet<string> AtOnce =
	[
		"P3 Ultimate Relativity", "P5 Paradise Regained",
		"P3 Four towers", "P4 Mirage Dive", "P5 Wrath of the Heavens", "P7 Exaflare's Edge",
		"P3 Flarethrowers", "P3 Hello, World", "P3 Quickmarch Trio", "P6 Wave Cannon", "P3 Black hole",
	];

	// Half a yalm or half a second is too much here: StratVary leaves these as they are (StratSim with VARY=1 against VARY=0, 2026-12-29).
	private static readonly HashSet<string> Exactly =
	[
		"P1 Feather Rain", "P1 Hyperdimensional Slash", "P1 Mesohigh", "P1 Program Loop", "P1 Twisters", "P2 Crimson Cyclone 1", "P2 Crimson Cyclone 2", "P2 Crystals", "P2 Diamond Dust",
		"P2 Gavel", "P2 Limit Cut", "P2 Mirror, Mirror", "P2 Nael's quotes", "P2 Nisi", "P2 Sanctity of the Ward 1", "P2 Strength of the Ward 1", "P2 Strength of the Ward 2", "P2 Super Jump",
		"P2 Thunderstruck", "P2 Verdict", "P2 Water and Lightning 3", "P2 towers", "P3 Apocalypse", "P3 Black hole", "P3 Blackfire Trio", "P3 Dive from Grace", "P3 Four towers",
		"P3 Granite Gaols", "P3 Heavensfall Trio", "P3 Inception orbs", "P3 Landslide", "P3 Sacrament", "P3 Slap Happy", "P3 Tenstrike Trio", "P3 Upheaval", "P3 Weight of the Land",
		"P3 Wormhole", "P4 Crystallize Time", "P4 Darklit Dragonsong", "P4 Fate Calibration β", "P4 Orbs", "P5 Death of the Heavens", "P5 Eruptions", "P5 Omega: Hello, World",
		"P5 Primal Roulette", "P5 Sigma: Hello, World", "P5 Stray Apocalypse", "P5 Ultimate Annihilation", "P5 Ultimate Suppression", "P2 Enumerations", "P2 Water and Lightning 1",
		"P2 Water and Lightning 2", "P2 Hawk Blasters",
	];

	public bool IsExact => Exactly.Contains(Mechanic);

	// Seconds there surely are to get to this step's spot: until the step or the first enemy cast ends, whichever comes first. 0: not known.
	public float TimeLeft(StratWorld world)
	{
		if (To - From > OneMechanic || AtOnce.Contains(Mechanic))
			return 0f;

		var left = (By ?? To) - world.Clock;
		foreach (var cast in world.Casts)
			left = MathF.Min(left, cast.Left);

		return left;
	}

	// Seconds until this step is over at the latest: a melee never stays at the boss longer.
	public float Ends(StratWorld world) => (By ?? To) - world.Clock;

	public bool IsNow(StratWorld world) => Phase == world.Phase && world.Clock >= From && world.Clock < To && If?.Invoke(world) != false;
}

// An enemy's cast. Bearing: the way it faces, clockwise from north in degrees. Left: seconds until it ends.
internal readonly record struct StratCast(uint Action, uint Source, Vector2 At, float Bearing, float Left)
{
	// For a cast on a place on the floor: that place.
	public Vector2 On { get; init; }
}

// An enemy or a thing on the floor. State: how it looks, for things that light up and swords that glow. OnYou: an enemy that targets you.
internal readonly record struct StratObject(uint Id, Vector2 At, float Bearing, uint State, bool OnYou)
{
	// The game's own number for it: enemies made together have them in a row.
	public ulong Key { get; init; }

	// An enemy's model state: which weapon it holds, for those that change them.
	public byte Form { get; init; }

	// An enemy's hitbox, in yalms.
	public float Radius { get; init; }

	// There, but not to be seen yet.
	public bool Hidden { get; init; }

	// An enemy's HP left, from 0 to 1.
	public float Hp { get; init; } = 1f;
}

// A party member. Statuses: with the seconds left, 0 for those that don't run out.
internal sealed record StratPlayer(bool You, bool Tank, bool Healer, bool Dead, Vector2 At, Dictionary<uint, float> Statuses)
{
	public ulong Id { get; init; }

	public bool Melee { get; init; }

	// The row of the job in the game's list, for strats that go by the tank's or the healer's job. 0: not known.
	public uint Job { get; init; }

	// Surecast, Arm's Length and Inner Strength: nothing throws you.
	public static readonly uint[] Immune = [160, 1209, 2663];

	// Healers and casters: they have Surecast, the others Arm's Length.
	public bool Magical => Healer || Job is 7 or 25 or 26 or 27 or 35 or 36 or 42;

	// The party's marker over the head, in the game's order: 0 to 4 attack, 5 to 7 bind, 8 and 9 ignore. -1: none.
	public int Sign { get; init; } = -1;

	// From the party's list (TeamRoles). Null: not known.
	public PartyPosition? Position { get; init; }

	// How many stacks of a status, for those that count them.
	public Dictionary<uint, int> Stacks { get; init; } = [];

	// The statuses this player has twice at once.
	public HashSet<uint> Twice { get; init; } = [];
}

// A tether from an enemy to a player. Id: what kind.
internal readonly record struct StratTie(uint Id, ulong To);

// The fight as it is now, for Alxaal's marks: nothing in here knows the game, so recorded pulls can be played against it. It remembers what was seen since the phase began.
internal sealed class StratWorld
{
	// The state of a thing on the floor that is lit up.
	public const uint Lit = 64;

	// Seconds that marks and hits outlive a change of phase.
	private const float Before = 5f;

	private readonly Dictionary<string, object> _memory = [];
	private readonly List<(string Path, float Clock, ulong On, Vector2 At)> _marks = [];
	private readonly List<(uint Action, float Clock, ulong[] On)> _hits = [];
	private readonly List<(uint Action, float Clock, ulong At)> _thrown = [];
	private readonly List<(uint Action, float Clock, Vector2 From)> _hitsFrom = [];
	private readonly List<(uint Action, Vector2 At, Vector2 On, float Start, float End)> _started = [];

	// Seconds a cast counts as still going on after its end.
	private const float StillShown = 0.1f;
	private readonly List<(uint Place, uint State, float Clock)> _effects = [];
	private readonly List<(uint Row, float Clock)> _said = [];
	private readonly List<(StratTie Tie, float Clock)> _tied = [];
	private readonly List<StratTie> _tiedNow = [];
	private readonly List<(uint Id, ulong Key, uint State, float Clock)> _looks = [];
	private readonly Dictionary<(ulong Player, uint Status), float> _got = [];
	private HashSet<(ulong Player, uint Status)> _has = [];
	private HashSet<(ulong Player, uint Status)> _had = [];

	public string Phase { get; private set; } = string.Empty;

	// Seconds on the timeline's phase clock.
	public float Clock { get; private set; }

	public PartyPosition Position { get; set; }

	// An AsuMech run: its party always shares spots out in the same order.
	public bool Practice { get; set; }

	public StratPlayer You { get; set; } = new(true, false, false, false, StratMap.Center, []);

	public List<StratPlayer> Party { get; } = [];

	public List<StratCast> Casts { get; } = [];

	public List<StratObject> Objects { get; } = [];

	// Where the tethers on you come from.
	public List<Vector2> Tethers { get; } = [];

	// The tethers from enemies to anyone.
	public List<StratTie> Ties { get; } = [];

	// The same tethers with where they come from now.
	public List<(uint Id, Vector2 From, ulong To)> Links { get; } = [];

	// The tethers between two players.
	public List<(uint Id, ulong From, ulong To)> Pairs { get; } = [];

	// The clock at that new start: an AsuMech run can begin in the middle of a phase.
	public float Start { get; private set; }

	// Moves the clock. A new phase, or the clock going back, is a new start.
	public void Tick(string phase, float clock)
	{
		if (phase != Phase || clock < Clock - 5f)
		{
			// What happened right before a phase still belongs to it: its first marks and hits come before the clock knows of it.
			var (was, changed) = (Clock, phase != Phase);
			var marks = _marks.FindAll(m => changed && was - m.Clock < Before).ConvertAll(m => m with { Clock = clock - (was - m.Clock) });
			var from = _hitsFrom.FindAll(h => changed && was - h.Clock < Before).ConvertAll(h => h with { Clock = clock - (was - h.Clock) });
			Forget();
			_marks.AddRange(marks);
			_hitsFrom.AddRange(from);
			Start = clock;
		}

		(Phase, Clock) = (phase, clock);
	}

	public void Forget()
	{
		_memory.Clear();
		_marks.Clear();
		_hits.Clear();
		_thrown.Clear();
		_hitsFrom.Clear();
		_started.Clear();
		_effects.Clear();
		_said.Clear();
		_tied.Clear();
		_tiedNow.Clear();
		_looks.Clear();
		_got.Clear();
		_has.Clear();
		Clock = 0f;
	}

	// Remembers the casts, tethers, looks and statuses that are new, once the lists are filled for this moment.
	public void Remember()
	{
		foreach (var thing in Objects)
		{
			// Things on the floor have no number of their own.
			if (thing.Key != 0 && _looks.FindLast(l => l.Key == thing.Key).State != thing.State)
				_looks.Add((thing.Id, thing.Key, thing.State, Clock));
		}

		(_had, _has) = (_has, _had);
		_has.Clear();
		foreach (var player in Party)
		{
			foreach (var status in player.Statuses.Keys)
			{
				var one = (player.Id, status);
				_has.Add(one);
				if (!_had.Contains(one))
					_got[one] = Clock;
			}
		}

		foreach (var tie in Ties)
		{
			if (!_tiedNow.Contains(tie))
				_tied.Add((tie, Clock));
		}

		_tiedNow.Clear();
		_tiedNow.AddRange(Ties);
		// A boss can show a cast that is done for seconds, until it does something else. That isn't another one.
		Casts.RemoveAll(c => c.Left <= 0f && _started.Exists(s => s.Action == c.Action && s.End < Clock - StillShown && Vector2.Distance(s.At, c.At) < 1f));
		foreach (var cast in Casts)
		{
			var end = Clock + cast.Left;
			if (!_started.Exists(s => s.Action == cast.Action && MathF.Abs(s.End - end) < 1f && Vector2.Distance(s.At, cast.At) < 1f))
				_started.Add((cast.Action, cast.At, cast.On, Clock, end));
		}
	}

	// How this enemy looked (StratObject.State) at that time on the phase's clock. 0: as usual, or not seen.
	public uint LookedAt(uint enemy, float clock) => _looks.FindLast(l => l.Id == enemy && l.Clock <= clock).State;

	// When a player got a status, on the phase's clock. Null: not in this phase.
	public float? Got(StratPlayer player, uint status) => _got.TryGetValue((player.Id, status), out var clock) ? clock : null;

	// Where this was cast from in the phase so far, and when it began, in order.
	public List<(Vector2 At, float Start)> Started(uint action) =>
		_started.FindAll(s => s.Action == action).ConvertAll(static s => (s.At, s.Start));

	// The places on the floor that enemies cast this on, and when, in order.
	public List<(Vector2 On, float Start)> Aimed(uint action) =>
		_started.FindAll(s => s.Action == action).ConvertAll(static s => (s.On, s.Start));

	// Whether an enemy began to cast this since then on the phase's clock, also when it's done by now.
	public bool Began(uint action, float since) => _started.Exists(s => s.Action == action && s.Start >= since);

	// The tethers of these kinds that came since then on the phase's clock, in order.
	public List<StratTie> Tied(float since, params uint[] ids) =>
		_tied.FindAll(t => t.Clock >= since && ids.Contains(t.Tie.Id)).ConvertAll(static t => t.Tie);

	// --- Who is who

	// The player on a position. Null: not known.
	public StratPlayer? Who(PartyPosition p) => p == Position ? You : Party.Find(x => !x.You && x.Position == p);

	// A player's position; for those not known, the first of their role.
	public PartyPosition PositionOf(StratPlayer player) => player.You ? Position
		: player.Position ?? Array.Find(StratMap.Everyone, p => IsRole(p, player));

	// Which of these spots is yours when a group shares them without a fixed order: with the least way to walk for all together, and by position while they stand in one place. The last pick stays
	// unless another one is clearly better. Null: you're not in the group.
	public int? Share(string name, List<StratPlayer> group, params ReadOnlySpan<Vector2> spots) => Share(name, group, false, null, spots);

	// The same. Usual: the spot AsuMech's party leaves you, when that isn't by position.
	public int? Share(string name, List<StratPlayer> group, int? usual, params ReadOnlySpan<Vector2> spots) => Share(name, group, false, usual, spots);

	// The same. Line: they stand in a row and keep its order, so nobody crosses another one's way.
	public int? Share(string name, List<StratPlayer> group, bool line, int? usual, params ReadOnlySpan<Vector2> spots) => Share(name, group, line, usual, null, spots);

	// The same for two pairs: the spots go by twos, and you and your partner get two that belong together.
	public int? SharePairs(string name, StratPlayer partner, List<StratPlayer> group, params ReadOnlySpan<Vector2> spots) => Share(name, group, false, -1, partner, spots);

	private int? Share(string name, List<StratPlayer> group, bool line, int? usual, StratPlayer? partner, ReadOnlySpan<Vector2> spots)
	{
		// How much longer the way for all may be before you change: from your last pick, and in practice from the spot that is always yours there. That one only goes when the others clearly play it
		// another way.
		const float Stay = 2.5f;
		const float Settled = 15f;
		var order = new List<StratPlayer>(group);
		order.Sort((a, b) => PositionOf(a).CompareTo(PositionOf(b)));
		var you = order.FindIndex(static p => p.You);
		if (you < 0 || order.Count > spots.Length)
			return null;

		var with = partner == null ? -1 : order.FindIndex(p => p.Id == partner.Id);
		var last = _memory.TryGetValue(name, out var known) ? (int)known : -1;
		var due = Practice ? usual ?? you : -1;

		// AsuMech's party goes where it wants and never makes way for you.
		var others = Practice && usual == -1 ? 3f : 1f;
		var pick = new int[order.Count];
		var (best, mine) = (float.MaxValue, 0);
		Try(spots, 0, 0f);
		_memory[name] = mine;
		return mine;

		void Try(ReadOnlySpan<Vector2> spots, int at, float cost)
		{
			if (cost >= best)
				return;

			if (at == order.Count)
			{
				(best, mine) = (cost, pick[you]);
				return;
			}

			for (var i = 0; i < spots.Length; i++)
			{
				if (Array.IndexOf(pick, i, 0, at) >= 0 || (with >= 0 && at == Math.Max(you, with) && i != (pick[Math.Min(you, with)] ^ 1)))
					continue;

				pick[at] = i;
				var way = (line ? Vector2.DistanceSquared(order[at].At, spots[i]) : Vector2.Distance(order[at].At, spots[i])) * (at == you ? 1f : others);
				var change = at != you ? 0f : Change(last, i, line ? 4.5f : Stay) + Change(due, i, Settled);
				Try(spots, at + 1, cost + way + (0.5f * MathF.Abs(i - at)) + change);
			}
		}

		float Change(int from, int to, float far) => from < 0 || from == to ? 0f : line ? far * far : far;
	}

	// Your last pick from Share under this name. Null: none so far.
	public int? Shared(string name) => _memory.TryGetValue(name, out var known) ? (int)known : null;

	// Whether everyone's position is known.
	public bool KnowsAll => Array.TrueForAll(StratMap.Everyone, p => Who(p) != null);

	// What comes out by who has which position. While those aren't known: only what is the same whoever is the first and the second of each role. Null: that isn't clear.
	public T? Whoever<T>(Func<Func<PartyPosition, StratPlayer>, T?> find) where T : struct, IEquatable<T>
	{
		if (KnowsAll)
			return find(p => Who(p) ?? You);

		var left = Party.FindAll(static p => !p.You);
		var by = new Dictionary<PartyPosition, StratPlayer> { [Position] = You };
		foreach (var p in StratMap.Everyone)
		{
			if (p != Position && left.Find(x => IsRole(p, x)) is { } player)
			{
				by[p] = player;
				left.Remove(player);
			}
		}

		if (by.Count < StratMap.Everyone.Length)
			return null;

		// Each role's two the one way and the other way round, all except yours.
		T? same = null;
		for (var i = 0; i < 16; i++)
		{
			var turned = i;
			if ((turned & (1 << ((int)Position / 2))) != 0)
				continue;

			var found = find(p => by[(turned & (1 << ((int)p / 2))) != 0 ? (PartyPosition)((int)p ^ 1) : p]);
			if (found is not { } value || (same is { } last && !last.Equals(value)))
				return null;

			same = value;
		}

		return same;
	}

	public static bool IsRole(PartyPosition p, StratPlayer player) => p switch
	{
		PartyPosition.MT or PartyPosition.OT => player.Tank,
		PartyPosition.H1 or PartyPosition.H2 => player.Healer,
		PartyPosition.M1 or PartyPosition.M2 => player.Melee,
		_ => !player.Tank && !player.Healer && !player.Melee,
	};

	// A change of the arena. Place: which of its parts; State: into what.
	public void AddEffect(uint place, uint state) => _effects.Add((place, state, Clock));

	// An enemy said a line: its row in the game's list.
	public void AddSaid(uint row) => _said.Add((row, Clock));

	// The last line an enemy said since then on the phase's clock, and when. Null: none.
	public (uint Row, float Clock)? Said(float since) => _said.Count > 0 && _said[^1].Clock >= since ? _said[^1] : null;

	// The first of these parts of the arena, from one number to another, that changed into this since then.
	public uint? Effect(uint state, uint from, uint to, float since)
	{
		var first = _effects.FindIndex(e => e.State == state && e.Place >= from && e.Place <= to && e.Clock >= since);
		return first < 0 ? null : _effects[first].Place;
	}

	// All of these parts of the arena that appeared since then, in order. Which of two ways they appear doesn't matter.
	public List<uint> Appeared(uint from, uint to, float since) =>
		_effects.FindAll(e => (e.State & 0xFFFF) == 1 && e.Place >= from && e.Place <= to && e.Clock >= since).ConvertAll(static e => e.Place);

	// A lock-on mark that appeared on someone. At: where they stood, for those on enemies.
	public void AddMark(string path, ulong on, Vector2 at = default) => _marks.Add((path, Clock, on, at));

	// Where the enemies stood that got a mark with this in its name since then on the phase's clock.
	public List<Vector2> MarkedAt(string name, float since) =>
		_marks.FindAll(m => m.Clock >= since && m.Path.Contains(name, StringComparison.OrdinalIgnoreCase)).ConvertAll(static m => m.At);

	// An enemy action that went off, and whom it hit.
	public void AddHit(uint action, params ulong[] on) => _hits.Add((action, Clock, on));

	// An enemy action that went off without hitting anyone, and whom it was aimed at. Not a hit: a puddle you left in time is aimed at you too.
	public void AddThrown(uint action, ulong at) => _thrown.Add((action, Clock, at));

	// Whether an enemy action was aimed at you since then on the phase's clock, hit or not.
	public bool ThrownAtYou(uint action, float since) => ThrownAt(action, since).Exists(static p => p.You);

	// Whom an enemy action hit or was aimed at since then on the phase's clock. AsuMech sends some actions, like Titan's Rock Throw and Twintania's Hatch, without anyone they hit.
	public List<StratPlayer> ThrownAt(uint action, float since)
	{
		var ones = HitOnes(action, since);
		foreach (var thrown in _thrown)
		{
			if (thrown.Action == action && thrown.Clock >= since && Party.Find(p => p.Id == thrown.At) is { } player && !ones.Contains(player))
				ones.Add(player);
		}

		return ones;
	}

	// Where the enemy stood for it, also when it hit nobody.
	public void AddHitFrom(uint action, Vector2 from) => _hitsFrom.Add((action, Clock, from));

	// Where an enemy action came from since then on the phase's clock, in order.
	public List<Vector2> HitsFrom(uint action, float since) =>
		_hitsFrom.FindAll(h => h.Action == action && h.Clock >= since).ConvertAll(static h => h.From);

	// Whom an enemy action hit since then on the phase's clock, in order.
	public List<StratPlayer> HitOnes(uint action, float since)
	{
		var ones = new List<StratPlayer>();
		foreach (var hit in _hits)
		{
			if (hit.Action == action && hit.Clock >= since)
				ones.AddRange(Party.FindAll(p => hit.On.Contains(p.Id) && !ones.Contains(p)));
		}

		return ones;
	}

	// Whether a mark with this in its name appeared in the last seconds.
	public bool Marked(string name, float within) =>
		_marks.Exists(m => m.Clock >= Clock - within && m.Path.Contains(name, StringComparison.OrdinalIgnoreCase));

	// Who got a mark with this in its name since then on the phase's clock, in order.
	public List<StratPlayer> MarkedOnes(string name, float since)
	{
		var ones = new List<StratPlayer>();
		foreach (var mark in _marks)
		{
			if (mark.Clock >= since && mark.Path.Contains(name, StringComparison.OrdinalIgnoreCase)
				&& Party.Find(p => p.Id == mark.On) is { } player && !ones.Contains(player))
				ones.Add(player);
		}

		return ones;
	}

	// The last of these marks a player got since then on the phase's clock. Null: none.
	public string? LastMark(StratPlayer player, float since, params string[] names)
	{
		string? Name(string path) => Array.Find(names, n => path.Contains(n, StringComparison.OrdinalIgnoreCase));
		return _marks.FindLast(m => m.On == player.Id && m.Clock >= since && Name(m.Path) != null) is { Path: { } last } ? Name(last) : null;
	}

	public bool WasHit(uint action, float within, bool you = true) => _hits.Exists(h => h.Action == action && h.Clock >= Clock - within && (!you || h.On.Contains(You.Id)));

	// Whether you have one of these.
	public bool Has(params ReadOnlySpan<uint> statuses)
	{
		foreach (var status in statuses)
		{
			if (You.Statuses.ContainsKey(status))
				return true;
		}

		return false;
	}

	public StratObject? Object(uint id)
	{
		foreach (var thing in Objects)
		{
			if (thing.Id == id)
				return thing;
		}

		return null;
	}

	// Whether this enemy targets you; when it isn't there, whether you're the main tank.
	public bool Holds(uint enemy) => Object(enemy) is { } boss ? boss.OnYou : Position == PartyPosition.MT;

	// Whether an object is lit up now.
	public bool IsLit(uint id) => Objects.Exists(o => o.Id == id && (o.State & Lit) != 0);

	public StratCast? Cast(params ReadOnlySpan<uint> actions)
	{
		foreach (var cast in Casts)
		{
			if (actions.Contains(cast.Action))
				return cast;
		}

		return null;
	}

	// Whether a tether on you comes from close to a point.
	public bool TetheredTo(Vector2 from) => Tethers.Exists(t => Vector2.Distance(t, from) < 6f);

	// What was found first under this name in the phase: later looks can't change it, so a mark doesn't jump. Null: not known yet, and asked again.
	public T? Keep<T>(string name, Func<StratWorld, T?> find) where T : struct
	{
		if (_memory.TryGetValue(name, out var known))
			return (T)known;

		var found = find(this);
		if (found is { } value)
			_memory[name] = value;

		return found;
	}

	// The spot last found under this name for as long as it still will do, or else a new one: a way out of what's coming that doesn't change with every step you take.
	public Vector2? Hold(string name, Func<Vector2, bool> still, Func<Vector2?> find)
	{
		if (_memory.TryGetValue(name, out var known) && still((Vector2)known))
			return (Vector2)known;

		if (find() is not { } found)
		{
			_memory.Remove(name);
			return null;
		}

		_memory[name] = found;
		return found;
	}

	// Remembers this under a name, in place of what was there. See Recall.
	public void Remember<T>(string name, T value) where T : notnull => _memory[name] = value;

	// What Remember kept last under this name. Null: nothing.
	public T? Recall<T>(string name) => _memory.TryGetValue(name, out var known) ? (T)known : default;
}
