using UnityEngine;

namespace HydraMenu.ui
{
	// Streamer mode: every player name the mod draws is replaced by "Player N", so a stream or a
	// screenshot never leaks nicknames. The game's own streamer setting only hides friend codes
	// and PUIDs, which is why the mod needs its own switch. Toggled from the Menu tab and stored
	// in the saved config.
	internal static class StreamerMode
	{
		public static bool Enabled
		{
			get { return PlusSettings.StreamerMode; }
			set { PlusSettings.StreamerMode = value; }
		}

		// Stable per-slot alias: the same player keeps the same number for the whole lobby,
		// so callouts ("Player 4 is following me") still make sense on stream.
		public static string Alias(PlayerControl player)
		{
			int id = player != null && player.Data != null ? player.PlayerId : 0;

			return $"Player {id + 1}";
		}

		public static string Name(PlayerControl player)
		{
			if(player == null || player.Data == null) return "Player";

			return Enabled ? Alias(player) : (player.Data.PlayerName ?? "Player");
		}

		// For free text that already contains names (chat lines, log entries): swaps every known
		// player name for its alias. Longer names are replaced first so "bob" cannot eat "bobby".
		public static string Redact(string text)
		{
			if(!Enabled || string.IsNullOrEmpty(text)) return text;
			if(PlayerControl.AllPlayerControls == null) return text;

			int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);
			for(int i = 0; i < count; i++)
			{
				PlayerControl player = PlayerControl.AllPlayerControls[i];
				if(player == null || player.Data == null) continue;

				string real = player.Data.PlayerName;
				if(string.IsNullOrEmpty(real) || real.Length < 2) continue;

				text = text.Replace(real, Alias(player));
			}

			return text;
		}
	}
}
