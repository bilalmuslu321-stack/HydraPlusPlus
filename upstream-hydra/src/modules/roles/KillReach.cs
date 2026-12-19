using HarmonyLib;
using System.Collections.Generic;
using System.Linq;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu RoleBehaviourPatches, killReach): the kill target is
	// chosen as the closest valid player with no distance limit.
	internal class KillReach : Module
	{
		public KillReach() : base("KillReach") { }

		private static KillReach Instance
		{
			get { return ModuleManager.killReach; }
		}

		[HarmonyPatch(typeof(ImpostorRole), nameof(ImpostorRole.FindClosestTarget))]
		class FindClosestTarget
		{
			static bool Prefix(ImpostorRole __instance, ref PlayerControl __result)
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
