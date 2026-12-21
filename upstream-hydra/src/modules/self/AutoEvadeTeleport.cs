using HydraMenu.features;
using InnerNet;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Auto Evade Teleport: watches the distance to the nearest LIVING impostor and, as soon as
	// one gets closer than DangerRadius, snaps the local player to the map teleport point that
	// is farthest away from that impostor. Vanilla teleport points come from Teleporter, so it
	// works on every map (Skeld/Mira/Polus/Airship/Fungle/Dleks).
	//
	// It only moves you (one SnapTo RPC), it never touches other players, and Cooldown keeps it
	// from snapping more than once every few seconds.
	internal class AutoEvadeTeleport : Module, IUpdatableFeature
	{
		public AutoEvadeTeleport() : base("AutoEvadeTeleport") { }

		private static AutoEvadeTeleport Instance
		{
			get { return ModuleManager.autoEvadeTeleport; }
		}

		public float DangerRadius { get; set; } = 4f;   // 1 .. 10 world units
		public float Cooldown { get; set; } = 2f;       // 0.5 .. 10 seconds
		public bool Notify { get; set; } = true;        // show a notification on every evade
		public bool OnlyWhenAlive { get; set; } = true; // don't evade while dead/ghost

		private float nextAllowedTime;
		private float nextScanTime;
		private const float ScanInterval = 0.1f;

		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled) return;

				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.Data == null) return;
				if(AmongUsClient.Instance == null || AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started) return;
				if(ShipStatus.Instance == null || MeetingHud.Instance != null) return;
				if(Instance.OnlyWhenAlive && local.Data.IsDead) return;

				if(Time.unscaledTime < nextScanTime) return;
				nextScanTime = Time.unscaledTime + ScanInterval;

				if(Time.unscaledTime < nextAllowedTime) return;

				Vector3 localPosition = local.transform.position;
				Vector2 localPoint = new Vector2(localPosition.x, localPosition.y);

				PlayerControl nearestImpostor = null;
				float nearestDistance = float.MaxValue;

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null || player == local || player.Data == null) continue;
					if(player.Data.IsDead || player.Data.Disconnected) continue;
					if(player.Data.Role == null || !player.Data.Role.IsImpostor) continue;

					Vector3 position = player.transform.position;
					float distance = Vector2.Distance(localPoint, new Vector2(position.x, position.y));

					if(distance < nearestDistance)
					{
						nearestDistance = distance;
						nearestImpostor = player;
					}
				}

				if(nearestImpostor == null || nearestDistance > Instance.DangerRadius) return;

				Dictionary<string, Vector2> locations = Teleporter.GetTeleportLocations();
				if(locations == null || locations.Count == 0) return;

				Vector3 impostorPosition = nearestImpostor.transform.position;
				Vector2 impostorPoint = new Vector2(impostorPosition.x, impostorPosition.y);

				Vector2 bestPoint = localPoint;
				float bestDistance = -1f;

				foreach(KeyValuePair<string, Vector2> location in locations)
				{
					float distance = Vector2.Distance(location.Value, impostorPoint);

					if(distance > bestDistance)
					{
						bestDistance = distance;
						bestPoint = location.Value;
					}
				}

				// Don't teleport if the farthest point is no better than where we already are
				if(bestDistance <= nearestDistance) return;

				Teleporter.TeleportTo(bestPoint);
				nextAllowedTime = Time.unscaledTime + Instance.Cooldown;

				if(Instance.Notify)
				{
					Hydra.notifications.Send("Auto Evade", $"Impostor within {nearestDistance:F1}u - teleported to the farthest point.", 4);
				}
			}
			catch { }
		}
	}
}
