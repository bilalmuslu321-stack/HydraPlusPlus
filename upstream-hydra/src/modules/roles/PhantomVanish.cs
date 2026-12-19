using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Phantom vanish tweaks, ported from Hydralum's Hydra-main PhantomVanish module (same repo
	// family, GPL-3.0):
	//   EndlessDuration - freezes the client's own reappear countdown so the vanish never ends.
	//     Nothing is sent to the server, so no CheckVanish/CheckAppear ban condition is touched.
	//   NoCooldown - zeroes the local vanish cooldown. Pressing vanish while the server still
	//     thinks you are in cooldown would send CheckVanish and get you banned, so the raw
	//     Vanish/Appear RPCs are used instead (same path NoKillChecks already uses for
	//     Kill As Phantom).
	internal class PhantomVanish : Module
	{
		public PhantomVanish() : base("PhantomVanish") { }

		private static PhantomVanish Instance
		{
			get { return ModuleManager.phantomVanish; }
		}

		public bool EndlessDuration { get; set; } = false;
		public bool NoCooldown { get; set; } = false;

		[HarmonyPatch(typeof(PhantomRole), nameof(PhantomRole.FixedUpdate))]
		class PhantomTweaks
		{
			static void Postfix(PhantomRole __instance)
			{
				if(__instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				if(Instance.Enabled && Instance.EndlessDuration && __instance.isInvisible)
				{
					// Never let the local reappear countdown reach zero, so we never trigger an Appear
					__instance.durationSecondsRemaining = float.MaxValue;
				}

				if(Instance.Enabled && Instance.NoCooldown)
				{
					__instance.cooldownSecondsRemaining = 0f;

					if(HudManager.InstanceExists && HudManager.Instance.AbilityButton != null)
					{
						HudManager.Instance.AbilityButton.ResetCoolDown();
						HudManager.Instance.AbilityButton.SetCooldownFill(0f);
					}
				}
			}
		}

		// Route vanish through the raw Vanish RPC while NoCooldown is on so the server never sees
		// a CheckVanish with a violated cooldown. Chains after NoKillChecks' own bypass.
		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdCheckVanish))]
		class VanishBypass
		{
			static bool Prefix(PlayerControl __instance)
			{
				if(!Instance.Enabled || !Instance.NoCooldown) return true;

				HydraMenu.network.BatchedMessage batch = new HydraMenu.network.BatchedMessage();
				batch.QueueVanish(__instance);
				batch.FinishBatch();
				return false;
			}
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdCheckAppear))]
		class AppearBypass
		{
			static bool Prefix(PlayerControl __instance, bool shouldAnimate)
			{
				if(!Instance.Enabled || !Instance.NoCooldown) return true;

				HydraMenu.network.BatchedMessage batch = new HydraMenu.network.BatchedMessage();
				batch.QueueAppear(__instance, shouldAnimate);
				batch.FinishBatch();
				return false;
			}
		}
	}
}
