using HarmonyLib;
using AmongUs.GameOptions;
using UnityEngine;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleShapeshifterCheats, noShapeshiftCooldown):
	// zero the client-side shapeshift cooldown each tick. CmdCheckShapeshift carries no timing
	// field for the server to validate against, so zeroing it is safe.
	internal class NoShapeshiftCooldown : Module
	{
		public NoShapeshiftCooldown() : base("NoShapeshiftCooldown") { }

		private static NoShapeshiftCooldown Instance
		{
			get { return ModuleManager.noShapeshiftCooldown; }
		}

		[HarmonyPatch(typeof(ShapeshifterRole), nameof(ShapeshifterRole.FixedUpdate))]
		class ShapeshifterFixedUpdate
		{
			static void Postfix(ShapeshifterRole __instance)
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
	}
}
