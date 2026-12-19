using HarmonyLib;
using System.Collections.Generic;
using System.Linq;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu RoleBehaviourPatches, spiritGuideReach): the Spirit Guide
	// (Influencer) picks the closest living player with no distance limit.
	internal class InfiniteMessageRange : Module
	{
		public InfiniteMessageRange() : base("InfiniteMessageRange") { }

		private static InfiniteMessageRange Instance
		{
			get { return ModuleManager.infiniteMessageRange; }
		}

		[HarmonyPatch(typeof(SpiritGuideRole), nameof(SpiritGuideRole.FindClosestTarget))]
		class FindClosestTarget
		{
			static bool Prefix(ref PlayerControl __result)
			{
				if(!Instance.Enabled) return true;

				List<PlayerControl> sorted = RoleTargeting.GetPlayersSortedByDistance();
				if(sorted == null) { __result = null; return false; }

				PlayerControl local = PlayerControl.LocalPlayer;
				List<PlayerControl> playerList = sorted.Where(player => player != null && player.Data != null && !player.Data.IsDead
					&& (local == null || player != local) && player.Collider != null && player.Collider.enabled).ToList();

				__result = playerList.Count > 0 ? playerList[0] : null;
				return false;
			}
		}
	}
}
