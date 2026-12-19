using HarmonyLib;

namespace HydraMenu.modules.self
{
	// Moonwalk, ported from Hydralum (MalumMenu PlayerPhysics_HandleAnimation): disables the
	// local player's walking animation (client-side only) while enabled.
	internal class MoonWalk : Module
	{
		public MoonWalk() : base("MoonWalk") { }

		private static MoonWalk Instance
		{
			get { return ModuleManager.moonWalk; }
		}

		[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.HandleAnimation))]
		class HandleAnimation
		{
			static bool Prefix(PlayerPhysics __instance)
			{
				if(!Instance.Enabled || __instance == null || !__instance.AmOwner) return true;

				__instance.ResetAnimState();
				return false;
			}
		}
	}
}
