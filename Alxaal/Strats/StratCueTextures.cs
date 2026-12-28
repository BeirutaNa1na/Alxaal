// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using ECommons.DalamudServices;
using ECommons.Logging;
using Lumina.Data.Files;

namespace Alxaal.UI;

/// <summary>
/// The game's own pictures for Alxaal's marks, in white so that they can take any colour: the reticle of the Gold Saucer's Air Force One
/// and the arrow of knockbacks. Read from the game's files the first time they are needed, in the background.
/// </summary>
internal static class StratCueTextures
{
	private const string ReticleFile = "ui/uld/RideShooting_hr1.tex";
	private const string ChevronFile = "vfx/common/texture/othr070_i.atex";

	private static readonly object Gate = new();
	private static Task<IDalamudTextureWrap?[]>? _load;

	/// <summary>The four blades with their ring. Null: not loaded.</summary>
	public static IDalamudTextureWrap? Blades => Get(0);

	/// <summary>The broken ring that turns around the middle.</summary>
	public static IDalamudTextureWrap? Ring => Get(1);

	/// <summary>An arrow head with a fading tail, to the right.</summary>
	public static IDalamudTextureWrap? Chevron => Get(2);

	public static void Dispose()
	{
		lock (Gate)
		{
			_load?.ContinueWith(static load =>
			{
				foreach (var wrap in load.Result)
				{
					wrap?.Dispose();
				}
			}, TaskContinuationOptions.OnlyOnRanToCompletion);
			_load = null;
		}
	}

	private static IDalamudTextureWrap? Get(int which)
	{
		lock (Gate)
		{
			_load ??= Task.Run(Load);
			return _load.IsCompletedSuccessfully ? _load.Result[which] : null;
		}
	}

	private static async Task<IDalamudTextureWrap?[]> Load() =>
	[
		// Only the left half is in the file.
		await Make(ReticleFile, 960, 408, 104, 216, true),
		await Make(ReticleFile, 504, 528, 136, 136, false),
		await Make(ChevronFile, 0, 0, 128, 128, false),
	];

	private static async Task<IDalamudTextureWrap?> Make(string file, int left, int top, int width, int height, bool mirrored)
	{
		try
		{
			if (Svc.Data.GetFile<TexFile>(file) is not { } tex || tex.Header.Width < left + width || tex.Header.Height < top + height)
			{
				PluginLog.Warning($"Strat marks: {file} isn't as expected, drawing without it");
				return null;
			}

			var from = tex.ImageData;
			var wide = mirrored ? width * 2 : width;
			var to = new byte[wide * height * 4];
			for (var y = 0; y < height; y++)
			{
				for (var x = 0; x < wide; x++)
				{
					var column = x < width ? x : wide - 1 - x;
					var at = ((y * wide) + x) * 4;
					to[at] = to[at + 1] = to[at + 2] = 255;
					to[at + 3] = from[((((top + y) * tex.Header.Width) + left + column) * 4) + 3];
				}
			}

			return await Svc.Texture.CreateFromRawAsync(RawImageSpecification.Rgba32(wide, height), to);
		}
		catch (Exception ex)
		{
			PluginLog.Warning($"Strat marks: {file}: {ex.Message}");
			return null;
		}
	}
}
