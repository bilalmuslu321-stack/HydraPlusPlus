using HydraMenu.features;
using HydraMenu.ui;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.sabotage
{
	// Fix Sabotages While Dead (Hydralum v2.2.7): vanilla blocks ghosts from using the sabotage
	// panels, so a dead crewmate can only watch the reactor count down. Instead of touching the
	// game's console check, this sends the same repair updates a console would send - which works
	// while dead, because the client is allowed to send them at any time.
	internal class GhostRepair : Module, IUpdatableFeature
	{
		public GhostRepair() : base("GhostRepair") { }

		private static GhostRepair Instance
		{
			get { return ModuleManager.ghostRepair; }
		}

		// Off = repair while alive too (the old auto fix already covers that, but the toggle is handy)
		public bool OnlyWhenDead { get; set; } = true;
		public float Delay { get; set; } = 0.75f;
		public bool Notify { get; set; } = true;

		private float nextCheck;

		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled) return;

				ShipStatus shipStatus = ShipStatus.Instance;
				if(shipStatus == null || shipStatus.Systems == null) return;
				if(AmongUsClient.Instance == null || AmongUsClient.Instance.GameState != InnerNet.InnerNetClient.GameStates.Started) return;
				if(MeetingHud.Instance != null) return;

				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.Data == null) return;

				if(OnlyWhenDead && !EspColors.IsDead(local)) return;
				if(Time.time < nextCheck) return;

				nextCheck = Time.time + Mathf.Clamp(Delay, 0.2f, 5f);

				Dictionary<string, SystemTypes> sabotages = Sabotage.GetSabotages();
				if(sabotages == null || sabotages.Count == 0) return;

				int repaired = 0;

				foreach(SystemTypes system in sabotages.Values)
				{
					try
					{
						if(!Sabotage.IsSabotageActive(system)) continue;

						Sabotage.FixSabotage(system);
						repaired++;
					}
					catch { }
				}

				if(repaired > 0 && Notify)
				{
					Hydra.notifications.Send("Ghost repair", $"Repaired {repaired} sabotage(s){(OnlyWhenDead ? " while dead" : "")}.", 4);
				}
			}
			catch { }
		}
	}
}
