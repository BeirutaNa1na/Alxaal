using Dalamud.Interface.Textures;
using ECommons.DalamudServices;

namespace Alxaal.UI;

// The Position chip's look: the game's role icon and the role colour. A Fake melee keeps the caster icon.
internal static class PositionChip
{
	private static readonly Vector4 Tank = new(0.25f, 0.45f, 0.95f, 1f);
	private static readonly Vector4 Healer = new(0.25f, 0.70f, 0.30f, 1f);
	private static readonly Vector4 Dps = new(0.85f, 0.27f, 0.27f, 1f);

	private static (uint Icon, Vector4 Color) Role(PartyPosition position, bool fakeMelee) => position switch
	{
		_ when fakeMelee => (62587, Dps),
		PartyPosition.MT or PartyPosition.OT => (62581, Tank),
		PartyPosition.H1 or PartyPosition.H2 => (62582, Healer),
		PartyPosition.M1 or PartyPosition.M2 => (62584, Dps),
		PartyPosition.R1 => (62586, Dps),
		_ => (62587, Dps),
	};

	private static float PadX => Ui.Space2;

	private static float IconSize(float height) => height * 0.8f;

	public static float Width(PartyPosition position, float height) =>
		(PadX * 2f) + IconSize(height) + Ui.Space1 + ImGui.CalcTextSize(position.ToString()).X;

	/// <summary>Draws the chip; returns its right edge.</summary>
	/// <param name="called">What the strats call the position, when that is another name.</param>
	public static float Paint(ImDrawListPtr drawList, Vector2 min, float height, PartyPosition position, bool fakeMelee = false,
		bool hovered = false, PartyPosition? called = null)
	{
		var (icon, color) = Role(position, fakeMelee);
		var max = min + new Vector2(Width(position, height), height);
		// The game's toggle tile in the role colour, so it reads over a bright scene in the light theme too.
		UiWidgets.ToggleTile(drawList, min, max, true, color, hovered, false, true);

		var size = IconSize(height);
		var iconMin = new Vector2(min.X + PadX, min.Y + ((height - size) * 0.5f));
		if (Svc.Texture.GetFromGameIcon(new GameIconLookup(icon)).GetWrapOrDefault() is { } texture)
		{
			drawList.AddImage(texture.Handle, iconMin, iconMin + new Vector2(size, size));
		}

		var text = (called ?? position).ToString();
		drawList.AddText(new Vector2(iconMin.X + size + Ui.Space1, min.Y + ((height - ImGui.CalcTextSize(text).Y) * 0.5f)),
			Ui.U32(UiWidgets.ToggleInk(true, color, true)), text);
		return max.X;
	}
}
