using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleEngineerCheats, endlessVentTime).
	internal class EndlessVentTime : Module
	{
		public EndlessVentTime() : base("EndlessVentTime") { }

		private static EndlessVentTime Instance
		{
			get { return ModuleManager.endlessVentTime; }
		}

		[HarmonyPatch(typeof(EngineerRole), nameof(EngineerRole.FixedUpdate))]
		class EngineerFixedUpdate
		{
			static void Postfix(EngineerRole __instance)
			{
				if(!Instance.Enabled || __instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				__instance.inVentTimeRemaining = float.MaxValue;
			}
		}
	}
}
