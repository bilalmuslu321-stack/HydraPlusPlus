using HarmonyLib;
using System;

namespace HydraMenu.modules.chat
{
	// Chat Timestamps, ported from Hydralum (MalumMenu ChatControllerPatches.ChatController_AddChat):
	// prepends a small grey timestamp to every message. Your own messages get it bottom-left,
	// everyone else's bottom-right (opposite the avatar). 12-hour format when Use12Hour is set.
	internal class ChatTimestamps : Module
	{
		public ChatTimestamps() : base("ChatTimestamps") { }

		private static ChatTimestamps Instance
		{
			get { return ModuleManager.chatTimestamps; }
		}

		public bool Use12Hour { get; set; } = false;

		[HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
		class AddChatPatch
		{
			static void Prefix(PlayerControl sourcePlayer, ref string chatText)
			{
				if(!Instance.Enabled || string.IsNullOrEmpty(chatText)) return;

				// DateTime.Now is the PC's local time; Use12Hour picks 12 vs 24-hour display
				string timeStr = DateTime.Now.ToString(Instance.Use12Hour ? "h:mm:ss tt" : "HH:mm:ss");
				string tsAlign = (sourcePlayer != null && sourcePlayer.AmOwner) ? "left" : "right";
				chatText = $"{chatText}\n<align=\"{tsAlign}\"><color=#aaaaaa><size=60%>[{timeStr}]</size></color></align>";
			}
		}
	}
}
