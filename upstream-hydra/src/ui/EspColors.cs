using UnityEngine;

namespace HydraMenu.ui
{
	// Colour + role helpers for the ESP overlays.
	//
	// `player.Data.Color` is not safe for every player: a player who has not sent an outfit yet
	// (joining, disconnected mid-load, bot rows) has a null DefaultOutfit and the property throws.
	// That single throw used to abort the whole overlay loop, which is exactly why Box ESP drew
	// one box and then stopped for the rest of the session. Everything here degrades to white.
	internal static class EspColors
	{
		public static Color Body(PlayerControl player)
		{
			try
			{
				if(player == null || player.Data == null) return Color.white;

				NetworkedPlayerInfo.PlayerOutfit outfit = player.Data.DefaultOutfit;
				if(outfit == null) return Color.white;

				int colorId = outfit.ColorId;
				if(colorId < 0 || Palette.PlayerColors == null) return Color.white;
				if(colorId >= Palette.PlayerColors.Length) return Color.white;

				Color32 color = Palette.PlayerColors[colorId];

				return new Color(color.r / 255f, color.g / 255f, color.b / 255f, 1f);
			}
			catch
			{
				return Color.white;
			}
		}

		public static bool IsImpostor(PlayerControl player)
		{
			try
			{
				if(player == null || player.Data == null) return false;

				return player.Data.Role != null && player.Data.Role.IsImpostor;
			}
			catch
			{
				return false;
			}
		}

		public static bool IsDead(PlayerControl player)
		{
			try
			{
				return player != null && player.Data != null && player.Data.IsDead;
			}
			catch
			{
				return false;
			}
		}
	}
}
