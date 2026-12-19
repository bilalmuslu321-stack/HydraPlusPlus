using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleTrackerCheats, noTrackingCooldown).
	internal class NoTrackingCooldown : Module
	{
		public NoTrackingCooldown() : base("NoTrackingCooldown") { }

		private static NoTrackingCooldown Instance
		{
			get { return ModuleManager.noTrackingCooldown; }
		}

		[HarmonyPatch(typeof(TrackerRole), nameof(TrackerRole.FixedUpdate))]
		class TrackerFixedUpdate
		{
			static void Postfix(TrackerRole __instance)
			{
				if(!Instance.Enabled || __instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				__instance.cooldownSecondsRemaining = 0f;
				__instance.delaySecondsRemaining = 0f;

				if(HudManager.Instance != null && HudManager.Instance.AbilityButton != null)
				{
					HudManager.Instance.AbilityButton.ResetCoolDown();
					HudManager.Instance.AbilityButton.SetCooldownFill(0f);
				}
			}
		}
	}
}
