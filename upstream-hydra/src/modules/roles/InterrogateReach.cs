using HarmonyLib;
using System.Collections.Generic;
using System.Linq;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu RoleBehaviourPatches, interrogateReach): infinite interrogate reach.
	internal class InterrogateReach : Module
	{
		public InterrogateReach() : base("InterrogateReach") { }

		private static InterrogateReach Instance
		{
			get { return ModuleManager.interrogateReach; }
		}

		[HarmonyPatch(typeof(DetectiveRole), nameof(DetectiveRole.FindClosestTarget))]
		class FindClosestTarget
		{
			static bool Prefix(DetectiveRole __instance, ref PlayerControl __result)
			{
				if(!Instance.Enabled) return true;

				List<PlayerControl> sorted = RoleTargeting.GetPlayersSortedByDistance();
				if(sorted == null) { __result = null; return false; }

				List<PlayerControl> playerList = sorted.Where(player => player != null && player.Data != null && __instance.IsValidTarget(player.Data) && player.Collider != null && player.Collider.enabled).ToList();

				__result = playerList.Count > 0 ? playerList[0] : null;
				return false;
			}
		}
	}
}
