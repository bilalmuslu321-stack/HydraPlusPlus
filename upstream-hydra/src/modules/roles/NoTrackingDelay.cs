using HarmonyLib;
using AmongUs.GameOptions;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleTrackerCheats, noTrackingDelay):
	// keeps the map's tracked point delay at the configured value so the track marker never fades.
	internal class NoTrackingDelay : Module
	{
		public NoTrackingDelay() : base("NoTrackingDelay") { }

		private static NoTrackingDelay Instance
		{
			get { return ModuleManager.noTrackingDelay; }
		}

		[HarmonyPatch(typeof(TrackerRole), nameof(TrackerRole.FixedUpdate))]
		class TrackerFixedUpdate
		{
			static void Postfix(TrackerRole __instance)
			{
				if(!Instance.Enabled || __instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;
				if(MapBehaviour.Instance == null) return;

				MapBehaviour.Instance.trackedPointDelayTime = GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.TrackerDelay);
			}
		}
	}
}
