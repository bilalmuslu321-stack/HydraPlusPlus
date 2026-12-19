using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Door Spam, ported from Hydralum (MalumMenu MalumSabotageCheats.HandleDoors spam open/close):
	// keeps re-opening (or re-closing) every door on the map every 0.35 seconds while enabled.
	// Close = true spams shut, false spams open.
	internal class DoorSpam : Module, IUpdatableFeature
	{
		public DoorSpam() : base("DoorSpam") { }

		private static DoorSpam Instance
		{
			get { return ModuleManager.doorSpam; }
		}

		public bool Close { get; set; } = true;

		private float lastSpam;

		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled || ShipStatus.Instance == null) return;
				if(Time.time - lastSpam < 0.35f) return;

				if(Close)
				{
					Sabotage.LockAll();
				}
				else
				{
					Sabotage.UnlockAll();
				}

				lastSpam = Time.time;
			}
			catch { }
		}
	}
}
