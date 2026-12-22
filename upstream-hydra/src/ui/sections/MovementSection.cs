using HydraMenu.modules;
using HydraMenu.modules.self;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class MovementSection : Section
	{
		public MovementSection() : base("Movement") { }

		public override void Render()
		{
			if(PlayerControl.LocalPlayer == null)
			{
				GUILayout.Label("You are not currently in a game, these options will not work.");

				// Having all possible options shown at once (even if the player isn't in a game) is nice user experience
				GUILayout.Toggle(false, "Noclip");
			}
			else
			{
				// We don't want the position that includes the player's collider from PlayerControl::GetTruePosition()
				Vector2 position = PlayerControl.LocalPlayer.transform.position;

				GUILayout.Label($"Current Map: {Utilities.GetCurrentMap()}\nCurrent Position:\nX: {position.x:F2}\nY: {position.y:F2}");

				PlayerControl.LocalPlayer.Collider.enabled = !GUILayout.Toggle(!PlayerControl.LocalPlayer.Collider.enabled, "Noclip");
			}

			GUILayout.Label($"Speed Modifier: {ModuleManager.speedModifier.Multiplier:F2}x");
			ModuleManager.speedModifier.Multiplier = GUILayout.HorizontalSlider(ModuleManager.speedModifier.Multiplier, 0f, 5f);

			Teleporter.UseSnapToRPC = GUILayout.Toggle(Teleporter.UseSnapToRPC, "Use SnapTo RPC For Teleports");
			GUILayout.Label("Teleport To Location:");

			Dictionary<string, Vector2> teleportLocations = Teleporter.GetTeleportLocations();
			Controls.DrawButtonCell(teleportLocations, HandleTeleport, 2);

			GUILayout.Space(10);
			RenderKinetic();
		}

		// ---- Kinetic: glue your body to a motion pattern around another player --------------------
		private static void RenderKinetic()
		{
			KineticMotion kinetic = ModuleManager.kineticMotion;

			GUILayout.Label("<b>Kinetic</b> (move around a selected player)");
			Controls.FeatureToggle(kinetic, "Enable Kinetic");

			List<PlayerControl> players = KineticPlayers();

			if(players.Count == 0)
			{
				GUILayout.Label("No other players in the game yet.");
			}
			else
			{
				PlayerControl selected = null;

				foreach(PlayerControl player in players)
				{
					if(player.PlayerId == kinetic.TargetId)
					{
						selected = player;
						break;
					}
				}

				if(selected == null) selected = players[0];

				GUILayout.Label($"Player: {selected.Data.PlayerName}");

				PlayerControl picked = Controls.HorizontalListSlider<PlayerControl>(players, selected);

				if(picked != null && picked.PlayerId != kinetic.TargetId) kinetic.TargetId = picked.PlayerId;
			}

			GUILayout.Label($"Motion: {kinetic.MotionName}");
			kinetic.MotionName = Controls.HorizontalListSlider<string>(KineticMotion.AllMotions, kinetic.MotionName);

			GUILayout.Label($"Radius: {kinetic.Radius:F2}");
			kinetic.Radius = GUILayout.HorizontalSlider(kinetic.Radius, 0.2f, 4f);

			GUILayout.Label($"Speed: {kinetic.Speed:F2}x");
			kinetic.Speed = GUILayout.HorizontalSlider(kinetic.Speed, 0.2f, 4f);

			GUILayout.Label($"Updates: {kinetic.UpdatesPerSecond}/s (higher = smoother, more RPCs)");
			kinetic.UpdatesPerSecond = Mathf.RoundToInt(GUILayout.HorizontalSlider(kinetic.UpdatesPerSecond, 10f, 60f));
		}

		private static List<PlayerControl> KineticPlayers()
		{
			List<PlayerControl> players = new List<PlayerControl>();

			try
			{
				if(PlayerControl.AllPlayerControls == null) return players;

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null || player.Data == null) continue;
					if(player == PlayerControl.LocalPlayer) continue;

					players.Add(player);
				}
			}
			catch { }

			return players;
		}

		private void HandleTeleport(Vector2 location)
		{
			if(PlayerControl.LocalPlayer == null)
			{
				Hydra.notifications.Send("Teleport", "This option can only be used inside of a game.");
				return;
			}

			Teleporter.TeleportTo(location);
		}
	}
}