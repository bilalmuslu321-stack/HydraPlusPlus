using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.sabotage
{
	// Auto-Fix Critical Sabotages, ported from Hydralum (MalumMenu MalumSabotageCheats.
	// AutoFixCriticalSabotages): lets a game-ending sabotage (Reactor / Oxygen) run, then
	// repairs it in the final 3 seconds so it never actually ends the game. On Airship the
	// "reactor" is HeliSabotageSystem, on Polus it is Laboratory.
	internal class AutoFixCriticalSabotages : Module, IUpdatableFeature
	{
		public AutoFixCriticalSabotages() : base("AutoFixCriticalSabotages") { }

		private static AutoFixCriticalSabotages Instance
		{
			get { return ModuleManager.autoFixCriticalSabotages; }
		}

		private const float CriticalFixThreshold = 3f;
		private float lastCriticalFix;

		public void OnUpdate()
		{
			try
			{
				ShipStatus shipStatus = ShipStatus.Instance;
				if(!Instance.Enabled || shipStatus == null || shipStatus.Systems == null) return;

				// Throttle repairs so we don't spam RPCs across the ~1s window
				if(Time.time - lastCriticalFix < 0.5f) return;

				byte mapId = (byte)Utilities.GetCurrentMap();
				var systems = shipStatus.Systems;

				switch(mapId)
				{
					case 2: // Polus: Laboratory
						if(systems.ContainsKey(SystemTypes.Laboratory))
						{
							ReactorSystemType lab = systems[SystemTypes.Laboratory].Cast<ReactorSystemType>();
							if(lab.IsActive && lab.Countdown <= CriticalFixThreshold)
							{
								shipStatus.RpcUpdateSystem(SystemTypes.Laboratory, 16);
								lastCriticalFix = Time.time;
							}
						}
						break;
					case 4: // Airship: HeliSabotage
						if(systems.ContainsKey(SystemTypes.HeliSabotage))
						{
							HeliSabotageSystem heli = systems[SystemTypes.HeliSabotage].Cast<HeliSabotageSystem>();
							if(heli.IsActive && heli.Countdown <= CriticalFixThreshold)
							{
								shipStatus.RpcUpdateSystem(SystemTypes.HeliSabotage, 16 | 0);
								shipStatus.RpcUpdateSystem(SystemTypes.HeliSabotage, 16 | 1);
								lastCriticalFix = Time.time;
							}
						}
						break;
					default:
						if(systems.ContainsKey(SystemTypes.Reactor))
						{
							ReactorSystemType reactor = systems[SystemTypes.Reactor].Cast<ReactorSystemType>();
							if(reactor.IsActive && reactor.Countdown <= CriticalFixThreshold)
							{
								shipStatus.RpcUpdateSystem(SystemTypes.Reactor, 16);
								lastCriticalFix = Time.time;
							}
						}
						break;
				}

				// Oxygen (LifeSupp)
				if(systems.ContainsKey(SystemTypes.LifeSupp))
				{
					LifeSuppSystemType oxygen = systems[SystemTypes.LifeSupp].Cast<LifeSuppSystemType>();
					if(oxygen.IsActive && oxygen.Countdown <= CriticalFixThreshold)
					{
						shipStatus.RpcUpdateSystem(SystemTypes.LifeSupp, 16);
						lastCriticalFix = Time.time;
					}
				}
			}
			catch { }
		}
	}
}
