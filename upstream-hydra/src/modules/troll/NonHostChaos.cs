using HydraMenu.assets;
using HydraMenu.features;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Non-Host Chaos: the chaos that works without being host.
	//
	// Every burst boots every player into a random vent and fires a random sabotage. The teleport
	// goes through the ventilation system (RpcBootFromVent / the Ventilation system update), not a
	// raw SnapTo to an arbitrary coordinate: the game (and therefore the host) accepts vent
	// movement from any client, while a client-authoritative snap to a random world position is
	// what the position check kicks for. That is why the scatter uses vents.
	internal class NonHostChaos : Module, IUpdatableFeature
	{
		public NonHostChaos() : base("NonHostChaos") { }

		public float Interval { get; set; } = 8f;
		public bool ScatterPlayers { get; set; } = true;
		public bool RandomSabotages { get; set; } = true;

		private readonly System.Random random = new System.Random();
		private float nextBurst;

		protected override void OnDisable()
		{
			nextBurst = 0f;
		}

		public void OnUpdate()
		{
			try
			{
				if(ShipStatus.Instance == null) return;
				if(Time.unscaledTime < nextBurst) return;

				nextBurst = Time.unscaledTime + Mathf.Clamp(Interval, 2f, 60f);

				Burst(true);
			}
			catch { }
		}

		public void Burst(bool quiet = false)
		{
			try
			{
				if(ShipStatus.Instance == null)
				{
					if(!quiet) Hydra.notifications.Send("Non-Host Chaos", "The game must have started for this to work.");

					return;
				}

				int moved = ScatterPlayers ? ScatterIntoVents() : 0;
				bool sabotaged = RandomSabotages && RandomSabotage();

				if(!quiet)
				{
					Hydra.notifications.Send("Non-Host Chaos", $"{moved} player(s) shoved into vents{(sabotaged ? ", sabotage fired" : "")}.", 5);
				}
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Chaos] non-host burst failed: {exception.Message}");
			}
		}

		// Every player is booted into a different vent. The vent ids follow the map vent list, so
		// the same ids the Players tab shows are used here.
		private int ScatterIntoVents()
		{
			int ventCount = VentCount();

			if(ventCount <= 0) return 0;

			List<int> ventIds = new List<int>(ventCount);

			for(int i = 0; i < ventCount; i++) ventIds.Add(i);

			Shuffle(ventIds);

			int moved = 0;
			int index = 0;

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player.Data == null || player.Data.Disconnected) continue;

				int ventId = ventIds[index % ventIds.Count];
				index++;

				try
				{
					Teleporter.TeleportToVent(player, ventId);
					moved++;
				}
				catch(Exception exception)
				{
					Hydra.Log?.LogWarning($"[Chaos] vent teleport for {player.Data.PlayerName} failed: {exception.Message}");
				}
			}

			return moved;
		}

		private int VentCount()
		{
			try
			{
				if(ShipStatus.Instance.AllVents != null && ShipStatus.Instance.AllVents.Length > 0) return ShipStatus.Instance.AllVents.Length;
			}
			catch { }

			try
			{
				return MapAssets.GetVents().Count;
			}
			catch
			{
				return 0;
			}
		}

		private bool RandomSabotage()
		{
			Dictionary<string, SystemTypes> sabotages = Sabotage.GetSabotages();

			if(sabotages == null || sabotages.Count == 0) return false;

			List<SystemTypes> types = new List<SystemTypes>(sabotages.Values);
			SystemTypes type = types[random.Next(types.Count)];

			try
			{
				Sabotage.SabotageSystem(type);

				return true;
			}
			catch
			{
				return false;
			}
		}

		private void Shuffle(List<int> list)
		{
			for(int i = list.Count - 1; i > 0; i--)
			{
				int j = random.Next(i + 1);
				int value = list[i];
				list[i] = list[j];
				list[j] = value;
			}
		}
	}
}
