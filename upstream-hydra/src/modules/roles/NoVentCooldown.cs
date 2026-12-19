using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleEngineerCheats, noVentCooldown).
	internal class NoVentCooldown : Module
	{
		public NoVentCooldown() : base("NoVentCooldown") { }

		private static NoVentCooldown Instance
		{
			get { return ModuleManager.noVentCooldown; }
		}

		[HarmonyPatch(typeof(EngineerRole), nameof(EngineerRole.FixedUpdate))]
		class EngineerFixedUpdate
		{
			static void Postfix(EngineerRole __instance)
			{
				if(!Instance.Enabled || __instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				if(__instance.cooldownSecondsRemaining > 0f)
				{
					__instance.cooldownSecondsRemaining = 0f;

					if(HudManager.Instance != null && HudManager.Instance.AbilityButton != null)
					{
						HudManager.Instance.AbilityButton.ResetCoolDown();
						HudManager.Instance.AbilityButton.SetCooldownFill(0f);
					}
				}
			}
		}
	}
}
