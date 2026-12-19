using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleScientistCheats, noVitalsCooldown).
	internal class NoVitalsCooldown : Module
	{
		public NoVitalsCooldown() : base("NoVitalsCooldown") { }

		private static NoVitalsCooldown Instance
		{
			get { return ModuleManager.noVitalsCooldown; }
		}

		[HarmonyPatch(typeof(ScientistRole), nameof(ScientistRole.Update))]
		class ScientistUpdate
		{
			static void Postfix(ScientistRole __instance)
			{
				if(!Instance.Enabled || __instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				__instance.currentCooldown = 0f;
			}
		}
	}
}
