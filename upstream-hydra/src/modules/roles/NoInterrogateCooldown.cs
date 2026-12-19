using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu RoleBehaviourPatches / MalumCheats.HandleDetectiveCheats,
	// noInterrogateCooldown). Interrogate is a purely client-side action with no server Check RPC,
	// so zeroing the client cooldown is safe. SetCooldown is skipped as well so the initial cooldown
	// at role assignment never applies.
	internal class NoInterrogateCooldown : Module
	{
		public NoInterrogateCooldown() : base("NoInterrogateCooldown") { }

		private static NoInterrogateCooldown Instance
		{
			get { return ModuleManager.noInterrogateCooldown; }
		}

		[HarmonyPatch(typeof(DetectiveRole), nameof(DetectiveRole.FixedUpdate))]
		class DetectiveFixedUpdate
		{
			static void Postfix(DetectiveRole __instance)
			{
				if(!Instance.Enabled || __instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				__instance.cooldownSecondsRemaining = 0f;

				if(HudManager.Instance != null && HudManager.Instance.AbilityButton != null)
				{
					HudManager.Instance.AbilityButton.ResetCoolDown();
					HudManager.Instance.AbilityButton.SetCooldownFill(0f);
				}
			}
		}

		[HarmonyPatch(typeof(DetectiveRole), nameof(DetectiveRole.SetCooldown))]
		class DetectiveSetCooldown
		{
			static bool Prefix(DetectiveRole __instance)
			{
				if(!Instance.Enabled || __instance == null || __instance.Player == null || !__instance.Player.AmOwner) return true;

				__instance.cooldownSecondsRemaining = 0f;
				return false;
			}
		}
	}
}
