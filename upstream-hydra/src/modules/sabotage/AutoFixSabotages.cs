using HydraMenu.features;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.sabotage
{
	// Auto Fix Sabotages: repairs every active sabotage of the current map on its own, so a
	// Lights/Comms/Reactor/Oxygen sabotage never gets a chance to matter. Unlike
	// AutoFixCriticalSabotages (which waits for the final seconds), this one reacts almost
	// immediately - RepairDelay exists so the sabotage screen still shows up briefly.
	//
	// It only sends the vanilla repair RPCs (Sabotage.FixSabotage), never touches players.
	internal class AutoFixSabotages : Module, IUpdatableFeature
	{
		public AutoFixSabotages() : base("AutoFixSabotages") { }

		private static AutoFixSabotages Instance
		{
			get { return ModuleManager.autoFixSabotages; }
		}

		// How often active sabotages are checked/repaired. Small values react instantly,
		// larger values let the sabotage screen stay up for a moment.
		public float ReactionDelay { get; set; } = 0.5f;
		public bool FixCriticalOnly { get; set; } = false;
		public bool UnlockDoors { get; set; } = false;
		public bool Notify { get; set; } = false;

		private float nextCheck;
		private float lastNotify;


		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled) return;

				ShipStatus shipStatus = ShipStatus.Instance;
				if(shipStatus == null || shipStatus.Systems == null) return;
				if(AmongUsClient.Instance == null || AmongUsClient.Instance.GameState != InnerNet.InnerNetClient.GameStates.Started) return;
				if(MeetingHud.Instance != null) return;

				if(Time.time < nextCheck) return;
				nextCheck = Time.time + Mathf.Clamp(Instance.ReactionDelay, 0.1f, 5f);

				Dictionary<string, SystemTypes> sabotages = Sabotage.GetSabotages();
				if(sabotages == null || sabotages.Count == 0) return;

				int repaired = 0;

				foreach(SystemTypes system in sabotages.Values)
				{
					if(Instance.FixCriticalOnly && !IsCritical(system)) continue;
					if(!Sabotage.IsSabotageActive(system)) continue;

					Sabotage.FixSabotage(system);
					repaired++;
				}

				if(Instance.UnlockDoors && Sabotage.CanUnlockDoors()) Sabotage.UnlockAll();

				if(repaired > 0 && Instance.Notify && Time.unscaledTime - lastNotify > 1f)
				{
					lastNotify = Time.unscaledTime;
					Hydra.notifications.Send("Auto Fix", $"Repaired {repaired} sabotage(s).", 4);
				}
			}
			catch { }
		}

		private static bool IsCritical(SystemTypes system)
		{
			return system == SystemTypes.Reactor
				|| system == SystemTypes.LifeSupp
				|| system == SystemTypes.Laboratory
				|| system == SystemTypes.HeliSabotage;
		}
	}
}
