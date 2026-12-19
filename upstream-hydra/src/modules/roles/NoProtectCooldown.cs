using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu RoleBehaviourPatches, gaNoCooldown): zero the local Guardian
	// Angel protect cooldown each tick. Purely client-side: GuardianAngelRole.cooldownSecondsRemaining
	// is a local field and RpcProtectPlayer is not cooldown-validated by the server. Re-shielding a
	// player who is still shielded is blocked so the target's stale expiry timer cannot strip the
	// new shield early.
	internal class NoProtectCooldown : Module
	{
		public NoProtectCooldown() : base("NoProtectCooldown") { }

		private static NoProtectCooldown Instance
		{
			get { return ModuleManager.noProtectCooldown; }
		}

		private static bool TargetStillShielded(GuardianAngelRole ga)
		{
			if(!Instance.Enabled || ga == null) return false;
			PlayerControl target = ga.currentTarget;
			return target != null && target.protectedByGuardianId != -1;
		}

		[HarmonyPatch(typeof(GuardianAngelRole), nameof(GuardianAngelRole.FixedUpdate))]
		class GuardianFixedUpdate
		{
			static void Postfix(GuardianAngelRole __instance)
			{
				if(!Instance.Enabled) return;

				try
				{
					if(__instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

					__instance.cooldownSecondsRemaining = 0f;

					if(HudManager.Instance != null && HudManager.Instance.AbilityButton != null)
					{
						HudManager.Instance.AbilityButton.ResetCoolDown();
						HudManager.Instance.AbilityButton.SetCooldownFill(0f);
					}
				}
				catch { }
			}
		}

		[HarmonyPatch(typeof(GuardianAngelRole), nameof(GuardianAngelRole.UseAbility))]
		class GuardianUseAbility
		{
			static bool Prefix(GuardianAngelRole __instance)
			{
				try { return !TargetStillShielded(__instance); }
				catch { return true; }
			}
		}

		// Grey out the protect button while the target is still shielded
		[HarmonyPatch(typeof(GuardianAngelRole), nameof(GuardianAngelRole.SetPlayerTarget))]
		class GuardianSetPlayerTarget
		{
			static void Postfix(GuardianAngelRole __instance)
			{
				try
				{
					if(__instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;
					if(!TargetStillShielded(__instance)) return;

					if(HudManager.Instance != null && HudManager.Instance.AbilityButton != null) HudManager.Instance.AbilityButton.SetDisabled();
				}
				catch { }
			}
		}
	}
}
