using System;
using UnityEngine;

namespace HydraMenu.ui
{
	// Screen positions are Unity bottom-left pixels; IMGUI uses top-left pixels.
	internal static class PlayerEsp
	{
		private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

		public static void Render()
		{
			if(!PlusSettings.EspEnabled || Event.current == null || Event.current.type != EventType.Repaint || ShipStatus.Instance == null || MeetingHud.Instance != null) return;

			try
			{
				RenderMarkers();
			}
			catch { }
		}

		private static void RenderMarkers()
		{
			PlayerControl local = PlayerControl.LocalPlayer;
			Camera camera = Camera.main;
			if(local == null || local.Data == null || camera == null || Screen.width <= 0 || Screen.height <= 0 || PlayerControl.AllPlayerControls == null) return;
			Vector3 localPosition = local.transform.position;
			if(!Finite(localPosition.x) || !Finite(localPosition.y) || !Finite(localPosition.z)) return;
			GUIStyle style = new GUIStyle(GUI.skin.label);
			style.fontSize = (int)PlusSettings.FontSize;
			style.alignment = TextAnchor.MiddleCenter;
			style.normal.textColor = PlusSettings.ColorValue;
			style.richText = false;
			int count = Math.Min(PlayerControl.AllPlayerControls.Count, 64);
			for(int i = 0; i < count; i++)
			{
				PlayerControl player = PlayerControl.AllPlayerControls[i];
				if(player == null || player == local || player.Data == null || player.Data.Disconnected || (player.Data.IsDead && !PlusSettings.ShowDead)) continue;

				// Optional impostor-only filter
				if(PlusSettings.OnlyImpostors && !(player.Data.Role != null && player.Data.Role.IsImpostor)) continue;
				Vector3 position = player.transform.position;
				if(!Finite(position.x) || !Finite(position.y) || !Finite(position.z)) continue;
				Vector3 screen = camera.WorldToScreenPoint(position);
				if(!Finite(screen.x) || !Finite(screen.y) || !Finite(screen.z) || screen.z <= 0 || screen.x < 0 || screen.x > Screen.width || screen.y < 0 || screen.y > Screen.height) continue;
				float distance = Vector2.Distance(new Vector2(localPosition.x, localPosition.y), new Vector2(position.x, position.y));
				if(!Finite(distance) || distance > 10000f) continue;
				string name = PlusSettings.ShowNames ? player.Data.PlayerName : "";
				if(name == null) name = "";
				if(name.Length > 64) name = name.Substring(0, 64);
				string label = "◇" + (name.Length > 0 ? " " + name : "") + (PlusSettings.ShowDistance ? $" [{distance:F1}u]" : "");
				GUI.Label(new Rect(screen.x - 100, Screen.height - screen.y - 35, 200, 25), label, style);
			}
		}
	}
}
