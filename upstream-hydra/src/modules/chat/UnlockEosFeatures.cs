using HarmonyLib;

namespace HydraMenu.modules.chat
{
	// Unlock EOS Features, ported from Hydralum (MalumMenu EOSManagerPatches): unlocks free chat,
	// the friends list, online play and removes the minor status gate on EOS-backed platforms.
	internal class UnlockEosFeatures : Module
	{
		public UnlockEosFeatures() : base("UnlockEosFeatures") { }

		private static UnlockEosFeatures Instance
		{
			get { return ModuleManager.unlockEosFeatures; }
		}

		[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.IsFreechatAllowed))]
		class FreechatPatch
		{
			static void Postfix(ref bool __result)
			{
				if(Instance.Enabled) __result = true;
			}
		}

		[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.IsFriendsListAllowed))]
		class FriendsListPatch
		{
			static void Postfix(ref bool __result)
			{
				if(Instance.Enabled) __result = true;
			}
		}

		[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.IsAllowedOnline))]
		class AllowedOnlinePatch
		{
			static void Prefix(ref bool canOnline)
			{
				if(Instance.Enabled) canOnline = true;
			}
		}

		[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.IsMinorOrWaiting))]
		class MinorPatch
		{
			static void Postfix(ref bool __result)
			{
				if(Instance.Enabled) __result = false;
			}
		}
	}
}
