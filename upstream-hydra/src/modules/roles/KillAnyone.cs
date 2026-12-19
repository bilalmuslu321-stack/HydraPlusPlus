using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu RoleBehaviourPatches, killAnyone): drops the dead/vent/
	// moving-platform/CanBeKilled requirements so ghosts, vented and impostor players can be targeted.
	internal class KillAnyone : Module
	{
		public KillAnyone() : base("KillAnyone") { }

		private static KillAnyone Instance
		{
			get { return ModuleManager.killAnyone; }
		}

		[HarmonyPatch(typeof(ImpostorRole), nameof(ImpostorRole.IsValidTarget))]
		class IsValidTarget
		{
			static void Postfix(NetworkedPlayerInfo target, ref bool __result)
			{
				if(!Instance.Enabled) return;

				__result = RoleTargeting.IsValidKillTarget(target, true);
			}
		}
	}
}
