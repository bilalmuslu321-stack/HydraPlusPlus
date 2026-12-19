using HarmonyLib;

namespace HydraMenu.modules.chat
{
	// Lower Chat Rate Limits, ported from Hydralum (MalumMenu ChatControllerPatches.
	// ChatController_SendChat): bumps the chat cooldown by 1s right after sending, which is the
	// minimum the server accepts and still avoids anticheat kicks.
	internal class LowerRateLimits : Module
	{
		public LowerRateLimits() : base("LowerRateLimits") { }

		private static LowerRateLimits Instance
		{
			get { return ModuleManager.lowerRateLimits; }
		}

		[HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
		class SendChatPatch
		{
			static void Postfix(ChatController __instance)
			{
				if(!Instance.Enabled) return;

				if(__instance.timeSinceLastMessage == 0f)
				{
					__instance.timeSinceLastMessage += 1f;
				}
			}
		}
	}
}
