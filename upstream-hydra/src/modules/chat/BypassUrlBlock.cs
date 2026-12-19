using HarmonyLib;
using System.Text.RegularExpressions;

namespace HydraMenu.modules.chat
{
	// Bypass URL Block, ported from Hydralum (MalumMenu ChatControllerPatches.ChatController_SendFreeChat):
	// sends free chat through RpcSendChat with periods in URLs and email addresses replaced by
	// commas, which slips past the server's URL censorship.
	internal class BypassUrlBlock : Module
	{
		public BypassUrlBlock() : base("BypassUrlBlock") { }

		private static BypassUrlBlock Instance
		{
			get { return ModuleManager.bypassUrlBlock; }
		}

		[HarmonyPatch(typeof(ChatController), nameof(ChatController.SendFreeChat))]
		class SendFreeChatPatch
		{
			static bool Prefix(ChatController __instance)
			{
				if(!Instance.Enabled) return true;
				if(PlayerControl.LocalPlayer == null || __instance.freeChatField == null) return true;

				string text = __instance.freeChatField.Text;
				PlayerControl.LocalPlayer.RpcSendChat(CensorUrlsAndEmails(text));
				return false;
			}

			// Replace periods in URLs and email addresses with commas to avoid censorship
			private static string CensorUrlsAndEmails(string text)
			{
				string pattern = @"(http[s]?://)?([a-zA-Z0-9-]+\.)+[a-zA-Z]{2,6}(/[\w\-./?%&=]*)?|([a-zA-Z0-9_.+-]+@[a-zA-Z0-9-]+\.[a-zA-Z0-9-.]+)";
				return new Regex(pattern).Replace(text, match => match.Value.Replace('.', ','));
			}
		}
	}
}
