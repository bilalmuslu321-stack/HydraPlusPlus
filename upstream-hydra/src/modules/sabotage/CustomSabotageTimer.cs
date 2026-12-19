using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.sabotage
{
	// Custom Sabotage Timer, ported from Hydralum (MalumMenu MalumSabotageCheats.
	// HandleCustomSabTimer): as host, sets the Reactor/Oxygen countdown to Seconds (5-999)
	// once, on the frame each sabotage becomes active, then lets it tick down normally.
	internal class CustomSabotageTimer : Module, IUpdatableFeature
	{
		public CustomSabotageTimer() : base("CustomSabotageTimer") { }

		private static CustomSabotageTimer Instance
		{
			get { return ModuleManager.customSabotageTimer; }
		}

		public float Seconds { get; set; } = 30f;

		private bool reactorTimerWasActive;
		private bool oxygenTimerWasActive;
		private bool heliTimerWasActive;

		// Runs apply only on the frame a sabotage transitions inactive -> active
		private static void SetOnStart(bool active, ref bool wasActive, System.Action apply)
		{
			if(active && !wasActive)
			{
				try { apply(); } catch { }
			}
			wasActive = active;
		}

		public void OnUpdate()
		{
			ShipStatus shipStatus = ShipStatus.Instance;
			if(!Instance.Enabled || AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost
				|| shipStatus == null || shipStatus.Systems == null)
			{
				reactorTimerWasActive = oxygenTimerWasActive = heliTimerWasActive = false;
				return;
			}

			try
			{
				var systems = shipStatus.Systems;
				float seconds = Mathf.Clamp(Seconds, 5f, 999f);
				byte mapId = (byte)Utilities.GetCurrentMap();

				if(mapId == 2)
				{
					if(systems.ContainsKey(SystemTypes.Laboratory))
					{
						ReactorSystemType sys = systems[SystemTypes.Laboratory].Cast<ReactorSystemType>();
						SetOnStart(sys != null && sys.IsActive, ref reactorTimerWasActive, () => sys.Countdown = seconds);
					}
				}
				else if(mapId == 4)
				{
					if(systems.ContainsKey(SystemTypes.HeliSabotage))
					{
						HeliSabotageSystem sys = systems[SystemTypes.HeliSabotage].Cast<HeliSabotageSystem>();
						SetOnStart(sys != null && sys.IsActive, ref heliTimerWasActive, () => sys.Countdown = seconds);
					}
				}
				else if(systems.ContainsKey(SystemTypes.Reactor))
				{
					ReactorSystemType sys = systems[SystemTypes.Reactor].Cast<ReactorSystemType>();
					SetOnStart(sys != null && sys.IsActive, ref reactorTimerWasActive, () => sys.Countdown = seconds);
				}

				if(systems.ContainsKey(SystemTypes.LifeSupp))
				{
					LifeSuppSystemType sys = systems[SystemTypes.LifeSupp].Cast<LifeSuppSystemType>();
					SetOnStart(sys != null && sys.IsActive, ref oxygenTimerWasActive, () => sys.Countdown = seconds);
				}
			}
			catch { }
		}
	}
}
