using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using System.Text.RegularExpressions;

namespace Alxaal.Strats;

/// <summary>
/// Position calls: a party chat message that is only a position ("ot", "M2", "d3") puts who wrote it there on the party's list.
/// D1-D4 are read as M1, M2, R1, R2 and ST as OT.
/// </summary>
internal static partial class PartyPositionChat
{
	public static void Enable() => Svc.Chat.ChatMessage += OnChatMessage;

	public static void Disable() => Svc.Chat.ChatMessage -= OnChatMessage;

	private static void OnChatMessage(IHandleableChatMessage message)
	{
		try
		{
			if (message.LogKind is not (XivChatType.Party or XivChatType.CrossParty) || !Player.Available
				|| Parse(message.Message.TextValue) is not { } called)
			{
				return;
			}

			if (SenderKey(message.Sender) is { } sender)
			{
				TeamRoles.Call(sender, called);
			}
		}
		catch (Exception ex)
		{
			Svc.Log.Warning($"Party position chat: {ex.Message}");
		}
	}

	private static PartyPosition? Parse(string text)
	{
		var match = CallText().Match(text);
		if (!match.Success)
		{
			return null;
		}

		var value = match.Groups[1].Value.ToUpperInvariant();
		return value switch
		{
			"ST" => PartyPosition.OT,
			"D1" => PartyPosition.M1,
			"D2" => PartyPosition.M2,
			"D3" => PartyPosition.R1,
			"D4" => PartyPosition.R2,
			_ => Enum.TryParse<PartyPosition>(value, out var position) ? position : null,
		};
	}

	// Who wrote it, by name and world: the player link for other members, the plain text (minus the party number glyph) for yourself.
	private static string? SenderKey(SeString sender)
	{
		foreach (var payload in sender.Payloads)
		{
			if (payload is PlayerPayload player)
			{
				return $"{player.PlayerName}@{player.World.ValueNullable?.Name.ExtractText()}";
			}
		}

		var name = NameText().Replace(sender.TextValue, string.Empty).Trim();
		return Player.Object is { } self && name.Equals(self.Name.TextValue, StringComparison.OrdinalIgnoreCase) ? TeamRoles.KeyOf(self) : null;
	}

	[GeneratedRegex(@"^\s*(MT|OT|ST|H1|H2|M1|M2|R1|R2|D1|D2|D3|D4)\s*$", RegexOptions.IgnoreCase)]
	private static partial Regex CallText();

	[GeneratedRegex(@"[^\p{L}' \-]")]
	private static partial Regex NameText();
}
