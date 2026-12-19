using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.sabotage
{
	// Auto Moving Switches, ported from Hydralum (MalumMenu MalumSabotageCheats.
	// HandleAutoMovingSwitches): randomly flips the electrical switches every 0.3s so the
	// lights can never be fixed by the crew. If a random walk would land every switch matching
	// the expected state (lights fixed), one extra switch is flipped so the lights stay broken.
	internal class AutoMovingSwitches : Module, IUpdatableFeature
	{
		public AutoMovingSwitches() : base("AutoMovingSwitches") { }

		private static AutoMovingSwitches Instance
		{
			get { return ModuleManager.autoMovingSwitches; }
		}

		private float lastSwitchFlip;

		public void OnUpdate()
		{
			try
			{
				ShipStatus shipStatus = ShipStatus.Instance;
				if(!Instance.Enabled || shipStatus == null || shipStatus.Systems == null) return;

				byte mapId = (byte)Utilities.GetCurrentMap();
				if(mapId == 5) // Fungle has no electrical system
				{
					lastSwitchFlip = -1f;
					return;
				}

				// Throttle so we don't flood the host every frame
				if(Time.time - lastSwitchFlip < 0.3f) return;
				lastSwitchFlip = Time.time;

				SwitchSystem elecSys = shipStatus.Systems[SystemTypes.Electrical].Cast<SwitchSystem>();
				if(elecSys == null) return;

				byte actual = (byte)(elecSys.ActualSwitches & 0x1F);
				byte expected = (byte)(elecSys.ExpectedSwitches & 0x1F);

				// Random toggle mask for the 5 switches
				byte mask = 0;
				for(int i = 0; i < 5; i++)
				{
					if(Random.value < 0.5f) mask |= (byte)(1 << i);
				}

				// Each toggle flips that switch; if the result would fix the lights, flip one
				// extra switch so they stay broken
				byte result = (byte)((actual ^ mask) & 0x1F);
				if(result == expected)
				{
					mask ^= (byte)(1 << Random.Range(0, 5));
				}

				for(int i = 0; i < 5; i++)
				{
					if((mask & (1 << i)) != 0)
					{
						shipStatus.RpcUpdateSystem(SystemTypes.Electrical, (byte)i);
					}
				}
			}
			catch { }
		}
	}
}
