using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleScientistCheats, endlessBattery).
	internal class EndlessBattery : Module
	{
		public EndlessBattery() : base("EndlessBattery") { }

		private static EndlessBattery Instance
		{
			get { return ModuleManager.endlessBattery; }
		}

		[HarmonyPatch(typeof(ScientistRole), nameof(ScientistRole.Update))]
		class ScientistUpdate
		{
			static void Postfix(ScientistRole __instance)
			{
				if(__instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				if(Instance.Enabled)
				{
					__instance.currentCharge = float.MaxValue;
				}
				else if(__instance.currentCharge > __instance.RoleCooldownValue)
				{
					__instance.currentCharge = __instance.RoleCooldownValue;
				}
			}
		}
	}
}
