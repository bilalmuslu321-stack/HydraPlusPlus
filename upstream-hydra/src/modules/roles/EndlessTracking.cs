using HarmonyLib;
using AmongUs.GameOptions;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleTrackerCheats, endlessTracking).
	internal class EndlessTracking : Module
	{
		public EndlessTracking() : base("EndlessTracking") { }

		private static EndlessTracking Instance
		{
			get { return ModuleManager.endlessTracking; }
		}

		[HarmonyPatch(typeof(TrackerRole), nameof(TrackerRole.FixedUpdate))]
		class TrackerFixedUpdate
		{
			static void Postfix(TrackerRole __instance)
			{
				if(__instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				if(Instance.Enabled)
				{
					__instance.durationSecondsRemaining = float.MaxValue;
				}
				else if(__instance.durationSecondsRemaining > GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.TrackerDuration))
				{
					__instance.durationSecondsRemaining = GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.TrackerDuration);
				}
			}
		}
	}
}
