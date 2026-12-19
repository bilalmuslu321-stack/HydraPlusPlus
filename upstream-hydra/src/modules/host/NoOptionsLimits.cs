using AmongUs.GameOptions;
using HarmonyLib;

namespace HydraMenu.modules.host
{
	// No Options Limits, ported from Hydralum (MalumMenu NumberOptionPatches + OtherPatches
	// IGameOptionsExtensions_GetAdjustedNumImpostors + PlayerControlPatches RpcSyncSettings;
	// original idea from AUnlocker's OptionsPatches). Host-only in effect:
	//  - NumberOption Increase/Decrease ignore the option's min/max so you can push values past
	//    what the game normally allows (impostor count, speeds, kill cooldowns, task counts...),
	//  - NumberOption Initialize widens every numeric option's ValidRange to -999..999,
	//  - GetAdjustedNumImpostors is short-circuited so the lobby uses your raw NumImpostors,
	//  - RpcSyncSettings is blocked, otherwise the anticheat kicks you for out-of-range settings.
	// Impostor count and player speed are excluded outside Hide n Seek, where the anticheat is
	// strict about them even for hosts.
	internal class NoOptionsLimits : Module
	{
		public NoOptionsLimits() : base("NoOptionsLimits") { }

		private static NoOptionsLimits Instance
		{
			get { return ModuleManager.noOptionsLimits; }
		}

		// Hide n Seek is where the anticheat tolerates extreme impostor count / speed values
		private static bool Blocked(NumberOption option)
		{
			try
			{
				if(GameManager.Instance != null && GameManager.Instance.IsHideAndSeek()) return false;

				StringNames title = option.Title;
				return title == StringNames.GameNumImpostors || title == StringNames.GamePlayerSpeed;
			}
			catch { return true; }
		}

		[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Increase))]
		class IncreasePatch
		{
			static bool Prefix(NumberOption __instance)
			{
				if(!Instance.Enabled || Blocked(__instance)) return true;

				__instance.Value += __instance.Increment;
				__instance.UpdateValue();
				__instance.OnValueChanged.Invoke(__instance);
				__instance.AdjustButtonsActiveState();
				return false;
			}
		}

		[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Decrease))]
		class DecreasePatch
		{
			static bool Prefix(NumberOption __instance)
			{
				if(!Instance.Enabled || Blocked(__instance)) return true;

				__instance.Value -= __instance.Increment;
				__instance.UpdateValue();
				__instance.OnValueChanged.Invoke(__instance);
				__instance.AdjustButtonsActiveState();
				return false;
			}
		}

		[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Initialize))]
		class InitializePatch
		{
			static void Postfix(NumberOption __instance)
			{
				if(!Instance.Enabled || Blocked(__instance)) return;

				__instance.ValidRange = new FloatRange(-999f, 999f);
			}
		}

		[HarmonyPatch(typeof(IGameOptionsExtensions), nameof(IGameOptionsExtensions.GetAdjustedNumImpostors))]
		class GetAdjustedNumImpostorsPatch
		{
			static bool Prefix(IGameOptions __instance, ref int __result)
			{
				if(!Instance.Enabled) return true;

				if(GameOptionsManager.Instance != null && GameOptionsManager.Instance.CurrentGameOptions != null)
				{
					__result = GameOptionsManager.Instance.CurrentGameOptions.NumImpostors;
					return false;
				}

				return true;
			}
		}

		// Without this the anticheat kicks us for syncing out-of-range settings
		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSyncSettings))]
		class RpcSyncSettingsPatch
		{
			static bool Prefix(PlayerControl __instance, byte[] optionsByteArray)
			{
				return !Instance.Enabled;
			}
		}
	}
}
