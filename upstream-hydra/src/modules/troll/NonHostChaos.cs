using HydraMenu.features;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Non-Host Chaos: the chaos that works without being host.
	//
	// Every burst scatters every player to a different spot on the map and fires a random
	// sabotage. Both are client-authored RPCs, so they work in normal lobbies; server-authoritative
	// anticheat lobbies may ignore the sabotage part (the scatter still shows for everyone who
	// accepts the SnapTo RPC).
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

				int moved = ScatterPlayers ? Scatter() : 0;
				bool sabotaged = RandomSabotages && RandomSabotage();

				if(!quiet)
				{
					Hydra.notifications.Send("Non-Host Chaos", $"{moved} player(s) scattered{(sabotaged ? ", sabotage fired" : "")}.", 5);
				}
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Chaos] non-host burst failed: {exception.Message}");
			}
		}

		// Every player goes somewhere else: distinct map locations plus a little jitter so nobody
		// lands exactly on top of somebody else.
		private int Scatter()
		{
			List<Vector2> spots = new List<Vector2>(Teleporter.GetTeleportLocations().Values);

			if(spots.Count == 0) return 0;

			Shuffle(spots);

			int moved = 0;
			int index = 0;

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player.Data == null || player.Data.Disconnected) continue;

				Vector2 spot = spots[index % spots.Count];
				index++;

				Vector2 jitter = new Vector2(NextFloat() * 1.6f, NextFloat() * 1.6f);

				Teleporter.TeleportPlayerTo(player, spot + jitter);
				moved++;
			}

			return moved;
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

		private float NextFloat()
		{
			return (float)(random.NextDouble() * 2.0 - 1.0);
		}

		private void Shuffle(List<Vector2> list)
		{
			for(int i = list.Count - 1; i > 0; i--)
			{
				int j = random.Next(i + 1);
				Vector2 value = list[i];
				list[i] = list[j];
				list[j] = value;
			}
		}
	}
}
