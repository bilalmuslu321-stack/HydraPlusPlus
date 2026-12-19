using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu RoleBehaviourPatches, gaInfiniteRange / gaIgnoreImpostors).
	// The shared FindClosestTarget patch lives here but honours both this module and
	// IgnoreImpostorTargets, since Harmony runs the patch regardless of module state.
	internal class InfiniteProtectRange : Module
	{
		public InfiniteProtectRange() : base("InfiniteProtectRange") { }

		private static InfiniteProtectRange Instance
		{
			get { return ModuleManager.infiniteProtectRange; }
		}

		[HarmonyPatch(typeof(GuardianAngelRole), nameof(GuardianAngelRole.FindClosestTarget))]
		class FindClosestTarget
		{
			static bool Prefix(GuardianAngelRole __instance, ref PlayerControl __result)
			{
				bool infiniteRange = Instance.Enabled;
				bool ignoreImpostors = ModuleManager.ignoreImpostorTargets != null && ModuleManager.ignoreImpostorTargets.Enabled;
				if(!infiniteRange && !ignoreImpostors) return true;

				List<PlayerControl> sorted = RoleTargeting.GetPlayersSortedByDistance();
				if(sorted == null) { __result = null; return false; }

				PlayerControl local = PlayerControl.LocalPlayer;

				// Ignore Impostors on its own keeps the role's normal reach; only Infinite Protect
				// Range removes the distance limit.
				float maxDistance = float.MaxValue;
				if(!infiniteRange && __instance != null && local != null)
				{
					try { maxDistance = __instance.GetAbilityDistance(); } catch { }
				}

				List<PlayerControl> playerList = sorted.Where(player =>
					player != null && player.Data != null && !player.Data.IsDead &&
					(local == null || player != local) &&
					player.Collider != null && player.Collider.enabled &&
					(maxDistance == float.MaxValue || RoleTargeting.GetDistanceBetween(local, player) <= maxDistance) &&
					(!ignoreImpostors || player.Data.Role == null || !player.Data.Role.IsImpostor)).ToList();

				__result = playerList.Count > 0 ? playerList[0] : null;

				return false;
			}
		}
	}
}
