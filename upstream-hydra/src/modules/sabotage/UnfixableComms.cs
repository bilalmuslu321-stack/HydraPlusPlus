using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.sabotage
{
	// Unfixable Comms, ported from Hydralum (MalumMenu MalumSabotageCheats.HandleComms):
	// comms has no "poison" state like the electrical switches, so it is kept down by
	// re-triggering the sabotage the instant the crew repairs it.
	internal class UnfixableComms : Module, IUpdatableFeature
	{
		public UnfixableComms() : base("UnfixableComms") { }

		private static UnfixableComms Instance
		{
			get { return ModuleManager.unfixableComms; }
		}

		public void OnUpdate()
		{
			try
			{
				ShipStatus shipStatus = ShipStatus.Instance;
				if(!Instance.Enabled || shipStatus == null || shipStatus.Systems == null) return;

				byte mapId = (byte)Utilities.GetCurrentMap();
				bool isHqHud = mapId == 1 || mapId == 5; // MiraHQ & Fungle use HqHudSystemType

				bool commsActive = isHqHud
					? shipStatus.Systems[SystemTypes.Comms].Cast<HqHudSystemType>().IsActive
					: shipStatus.Systems[SystemTypes.Comms].Cast<HudOverrideSystemType>().IsActive;

				if(!commsActive)
				{
					shipStatus.RpcUpdateSystem(SystemTypes.Comms, 128);
				}
			}
			catch { }
		}
	}
}
