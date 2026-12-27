using HydraMenu.network;
using HydraMenu.ui;
using System;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Kill Host (ported from Hydralum v2.2.7 / Force Host).
	//
	// The vent-boot kick does not work against the host: the host is allowed to send BootFromVent,
	// so aiming it at the host only teleports us. Instead the host is flooded with CheckShapeshift
	// requests until it trips its own shapeshift rate limit and the backend removes it. The RPCs are
	// sent GameDataTo the host only, so no other client is affected.
	internal static class HostKiller
	{
		// Hydralum sends 600 requests; each message is packed right up to the game's packing limit
		// so the burst is as tight as possible
		private const int TotalRequests = 600;

		public static void KillHost()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;

				if(local == null)
				{
					Hydra.notifications.Send("Kill Host", "You are not currently in a game.");
					return;
				}

				if(AmongUsClient.Instance == null)
				{
					Hydra.notifications.Send("Kill Host", "You are not connected to a lobby.");
					return;
				}

				if(AmongUsClient.Instance.AmHost)
				{
					Hydra.notifications.Send("Kill Host", "You are already the host of this lobby.");
					return;
				}

				if(ShipStatus.Instance == null)
				{
					Hydra.notifications.Send("Kill Host", "The game must have started for this feature to work.");
					return;
				}

				if(!Utilities.IsAnticheatPresent())
				{
					Hydra.notifications.Send("Kill Host", "This only works in server-authoritative (modded protocol) lobbies.");
					return;
				}

				PlayerControl host = null;

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null) continue;
					if(player.OwnerId != AmongUsClient.Instance.HostId) continue;

					host = player;
					break;
				}

				if(host == null || host.MyPhysics == null)
				{
					Hydra.notifications.Send("Kill Host", "Could not find the current host's player object.");
					return;
				}

				int packingLimit = AmongUsClient.Instance.GetMaxMessagePackingLimit();
				int perMessage = Mathf.Clamp(packingLimit, 1, 180);
				int sent = 0;

				while(sent < TotalRequests)
				{
					int count = Mathf.Min(perMessage, TotalRequests - sent);

					BatchedMessage batch = new BatchedMessage(host.OwnerId);

					for(int i = 0; i < count; i++)
					{
						batch.QueueCheckShapeshift(local, local, false);
					}

					batch.FinishBatch();

					sent += count;
				}

				Hydra.notifications.Send("Kill Host", $"Sent {sent} shapeshift requests to {StreamerMode.Name(host)}. The host should trip its own rate limit.", 6);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[KillHost] failed: {exception.Message}");
				Hydra.notifications.Send("Kill Host", "The fight did not go as planned: " + exception.Message, 6);
			}
		}
	}
}
