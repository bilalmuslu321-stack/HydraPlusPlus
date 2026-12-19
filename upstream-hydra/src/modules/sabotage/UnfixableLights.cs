using HarmonyLib;
using UnityEngine;

namespace HydraMenu.modules.sabotage
{
	// Unfixable Lights, ported from Hydralum (MalumMenu MalumSabotageCheats.HandleUnfixLights):
	// breaks the lights with amount 69, which the game cannot repair through the switches -
	// only repeating RpcUpdateSystem with the same amount repairs them. Sends the update once on
	// enable and once on disable.
	internal class UnfixableLights : Module
	{
		public UnfixableLights() : base("UnfixableLights") { }

		private static UnfixableLights Instance
		{
			get { return ModuleManager.unfixableLights; }
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			Apply();
		}

		protected override void OnDisable()
		{
			Apply();
		}

		private static void Apply()
		{
			try
			{
				if(ShipStatus.Instance == null || PlayerControl.LocalPlayer == null) return;

				ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Electrical, 69); // Repair or Sabotage
			}
			catch { }
		}
	}
}
