using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Trigger All Spores, ported from Hydralum (MalumMenu MalumSabotageCheats.HandleSpores):
	// triggers every spore mushroom on The Fungle at once. One-shot: fires when enabled.
	internal class TriggerAllSpores : Module
	{
		public TriggerAllSpores() : base("TriggerAllSpores") { }

		private static TriggerAllSpores Instance
		{
			get { return ModuleManager.triggerAllSpores; }
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			try
			{
				ShipStatus shipStatus = ShipStatus.Instance;
				if(shipStatus == null || PlayerControl.LocalPlayer == null)
				{
					Hydra.notifications.Send("TriggerAllSpores", "Trigger All Spores can only be used inside a game.", 10);
					return;
				}

				byte mapId = (byte)Utilities.GetCurrentMap();
				if(mapId == 5 && shipStatus.TryCast<FungleShipStatus>() is FungleShipStatus fungle)
				{
					foreach(var mushroom in fungle.sporeMushrooms.Values)
					{
						PlayerControl.LocalPlayer.CmdCheckSporeTrigger(mushroom);
					}
				}
				else
				{
					Hydra.notifications.Send("TriggerAllSpores", "Mushrooms are not present on this map.", 10);
				}
			}
			catch { }
		}
	}
}
