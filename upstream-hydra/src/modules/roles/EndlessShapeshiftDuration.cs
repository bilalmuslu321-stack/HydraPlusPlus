using HarmonyLib;
using AmongUs.GameOptions;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumCheats.HandleShapeshifterCheats, endlessSsDuration):
	// keeps the local shapeshift duration at float.MaxValue while enabled and restores the
	// configured duration when disabled.
	internal class EndlessShapeshiftDuration : Module
	{
		public EndlessShapeshiftDuration() : base("EndlessShapeshiftDuration") { }

		private static EndlessShapeshiftDuration Instance
		{
			get { return ModuleManager.endlessShapeshiftDuration; }
		}

		[HarmonyPatch(typeof(ShapeshifterRole), nameof(ShapeshifterRole.FixedUpdate))]
		class ShapeshifterFixedUpdate
		{
			static void Postfix(ShapeshifterRole __instance)
			{
				if(__instance == null || __instance.Player == null || !__instance.Player.AmOwner) return;

				if(Instance.Enabled)
				{
					__instance.durationSecondsRemaining = float.MaxValue;
				}
				else if(__instance.durationSecondsRemaining > GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.ShapeshifterDuration))
				{
					__instance.durationSecondsRemaining = GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.ShapeshifterDuration);
				}
			}
		}
	}
}
