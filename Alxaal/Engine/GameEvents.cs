using ECommons.DalamudServices;
using ECommons.EzHookManager;
using ECommons.Hooks;
using ECommons.Hooks.ActionEffectTypes;

namespace Alxaal.Engine;

/// <summary>What the marks need and the game only tells once: enemy actions going off, marks over heads and changes of the arena.</summary>
internal sealed unsafe class GameEvents : IDisposable
{
	private delegate nint VfxCreateDelegate(byte* path, nint on, nint from, float a4, byte a5, ushort a6, byte a7);

	[EzHook("40 53 55 56 57 48 81 EC ?? ?? ?? ?? 0F 29 B4 24 ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 ?? ?? ?? ?? 0F B6 AC 24 ?? ?? ?? ?? 0F 28 F3 49 8B F8", nameof(OnVfxCreate), true)]
	private readonly EzHook<VfxCreateDelegate> _vfx = null!;

	private bool _failed;

	public GameEvents()
	{
		ActionEffect.ActionEffectEvent += OnActionEffect;
		Try("marks over heads", () => EzSignatureHelper.Initialize(this));
		Try("changes of the arena", static () => MapEffect.Init(static (_, place, from, to) => StratReader.OnMapEffect(place, from, to)));
	}

	// Without one of them the other marks still work. ECommons takes its hooks down itself.
	public void Dispose() => ActionEffect.ActionEffectEvent -= OnActionEffect;

	private static void Try(string what, Action hook)
	{
		try
		{
			hook();
		}
		catch (Exception ex)
		{
			Svc.Log.Error($"Can't see {what}, so some spots will be missing: {ex}");
		}
	}

	private void OnActionEffect(ActionEffectSet set)
	{
		try
		{
			if (set.Source is IBattleNpc npc && set.Action is { } action)
			{
				FightClock.OnEnemyAbility(npc.BaseId, action.RowId);
				StratReader.OnActionEffect(set);
			}
		}
		catch (Exception ex)
		{
			Failed(ex);
		}
	}

	private nint OnVfxCreate(byte* path, nint on, nint from, float a4, byte a5, ushort a6, byte a7)
	{
		try
		{
			if (StratReader.On && path != null)
			{
				var name = Dalamud.Memory.MemoryHelper.ReadString((nint)path, System.Text.Encoding.ASCII, 256);
				if (name.StartsWith("vfx/lockon/", StringComparison.OrdinalIgnoreCase) && Svc.Objects.CreateObjectReference(on) is IBattleChara target)
				{
					StratReader.OnVfx(target, name);
				}
			}
		}
		catch (Exception ex)
		{
			Failed(ex);
		}

		return _vfx.Original(path, on, from, a4, a5, a6, a7);
	}

	private void Failed(Exception ex)
	{
		if (!_failed)
		{
			_failed = true;
			Svc.Log.Error($"Reading the fight failed: {ex}");
		}
	}
}
