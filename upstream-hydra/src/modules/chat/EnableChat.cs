using HarmonyLib;

namespace HydraMenu.modules.chat
{
	// Enable Chat, ported from Hydralum (MalumMenu HudManagerPatches.HudManager_Update):
	// keeps the chat window active even when the host has free chat disabled, so the chat
	// stays open and usable.
	internal class EnableChat : Module
	{
		public EnableChat() : base("EnableChat") { }

		private static EnableChat Instance
		{
			get { return ModuleManager.enableChat; }
		}

		[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
		class HudUpdatePatch
		{
			static void Postfix(HudManager __instance)
			{
				try
				{
					if(!Instance.Enabled || __instance == null) return;

					if(__instance.Chat != null && __instance.Chat.gameObject != null && !__instance.Chat.gameObject.activeSelf)
					{
						__instance.Chat.gameObject.SetActive(true);
					}
				}
				catch { }
			}
		}
	}
}
