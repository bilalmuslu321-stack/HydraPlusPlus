using AmongUs.Data;
using HarmonyLib;

namespace HydraMenu.modules.misc
{
	// Free Cosmetics, ported from Hydralum (MalumMenu OtherPatches.PlayerPurchasesData_GetPurchase):
	// every cosmetic purchase check returns true, so all hats/visors/skins/pets appear owned.
	internal class FreeCosmetics : Module
	{
		public FreeCosmetics() : base("FreeCosmetics") { }

		private static FreeCosmetics Instance
		{
			get { return ModuleManager.freeCosmetics; }
		}

		[HarmonyPatch(typeof(PlayerPurchasesData), nameof(PlayerPurchasesData.GetPurchase))]
		class GetPurchasePatch
		{
			static void Postfix(ref bool __result)
			{
				if(Instance.Enabled) __result = true;
			}
		}
	}
}
