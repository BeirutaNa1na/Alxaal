// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using static Alxaal.Strats.PartyPosition;
using static Alxaal.Strats.StratMap;

namespace Alxaal.Strats;

// Alxaal's marks for P5.
internal static partial class FruStrats
{
	private static List<StratLive> LiveP5()
	{
		const string Phase = "P5";

		// Where the blades stand is seen before their lines are cast, which pair goes first only then.
		static List<StratLive> Lines(float start)
		{
			const string Fulgent = "P5 Fulgent Blade";
			const uint Blade = 0x1EBBF7;
			const float FirstHit = 22.4f;
			const float Every = 2.05f;

			// As everywhere: the next spot a little before the hit it waits for.
			const float Early = 0.45f;

			Blades? Read(StratWorld w) => w.Keep($"blades {start}", w =>
			{
				var from = w.Started(40118).FindAll(s => s.Start > start + 9f).ConvertAll(static s => s.At);
				return from.Count > 1 ? ReadBlades(from[0], from[1]) : null;
			});

			Vector2? Pocket(StratWorld w) => w.Keep($"blade pocket {start}", static w => w.Objects.FindAll(static o => o.Id == Blade) is { Count: >= 4 } blades
				? BladePocket(blades.ConvertAll(static b => b.At)) : null);

			var all = new List<StratLive>
			{
				new(Fulgent, "Safe part", Phase, start + 9f, start + FirstHit + Every - Early, w => Read(w) is { } read ? new(read.Spot(0), "Lines: here")
					: Pocket(w) is { } pocket ? new(pocket, "Lines: here") : null),
			};
			for (var i = 1; i < 6; i++)
			{
				var step = i;
				all.Add(new(Fulgent, $"Dodge {step}", Phase, start + FirstHit + (Every * step) - Early, start + (step == 5 ? 35.2f : FirstHit + (Every * (step + 1)) - Early),
					w => Read(w) is { } read ? new(read.Spot(step), "Dodge") : null));
			}

			return all;
		}

		// The last paths still cross her front for a few seconds after the cast starts.
		static StratLive Morn(float from) => new("P5 Fulgent Blade", "Akh Morn", Phase, from, from + 11f, w =>
			w.Keep($"pandora {from}", static w => w.Cast(40310)?.Bearing) is { } front && w.Clock > from + 5f
				? new(PandoraSpot(w.Position, front), PandoraWords(w.Position))
				: null);

		// The first tower comes up northwest, northeast or south, the cast that tells light from dark 2s later. Everyone moves on once the first
		// bait has been hit, a second after the tower.
		static StratLive Paradise(float first, bool second) => new("P5 Paradise Regained", second ? "Safe part" : "First tower", Phase,
			second ? first + 0.4f : first - 9.5f, second ? first + 7f : first + 0.4f, w =>
		{
			if (w.Effect(Appears, 51, 53, first - 15f) is not { } tower)
			{
				return null;
			}

			var way = tower switch { 51 => 300f, 52 => 60f, _ => 180f };
			return Which(w, first - 15f, 40313, 40233) is { } light ? new(ParadisePlace(w.Position, way, light, second), ParadiseText(w.Position, light, second))
				: IsTank(w.Position) ? null
				: new(ParadisePlace(w.Position, way, true, false), ParadiseText(w.Position, true, false));
		});

		static List<StratLive> Strikes(float first)
		{
			// Four hits, each with a second one two seconds later. Each step comes a little before the hit it waits for, else there's no time.
			const float Early = 0.4f;
			const float Again = 2.05f;
			float[] hits = [first, first + 4.6f, first + 9.25f, first + 13.9f];
			var all = new List<StratLive>();
			for (var i = 0; i < 4; i++)
			{
				var round = i;
				StratLive Step(bool again, float from, float to) => new("P5 Polarizing Strikes", $"{(again ? "Out" : "Hit")} {round + 1}", Phase, from, to,
					w => new(StrikesSpot(w.Position, round, again), StrikesWords(w.Position, round, again)));
				all.Add(Step(false, i == 0 ? first - 7.5f : hits[i - 1] + Again - Early, hits[i] - Early));
				all.Add(Step(true, hits[i] - Early, hits[i] + Again - (i == 3 ? 0f : Early)));
			}

			return all;
		}

		return
		[
			.. Lines(0f), .. Lines(113.1f), .. Lines(203.6f),
			Morn(30.2f), Morn(143.2f), Morn(233.8f),
			Paradise(57f, false), Paradise(57f, true), Paradise(174.2f, false), Paradise(174.2f, true),
			.. Strikes(78.45f), .. Strikes(190.3f),
		];
	}
}
