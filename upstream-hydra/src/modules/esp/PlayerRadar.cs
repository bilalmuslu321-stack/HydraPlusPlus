using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Player Radar: a simplified port of Hydralum's Malum RadarUI (which is a full interactive
	// window with doors, right-click teleport and action buttons - not ported). This version
	// draws a north-up panel showing the local player at the centre and every other player as
	// a coloured dot at their relative world position. Props: size in pixels, range in world
	// units mapped to the panel radius, and unreported dead bodies.
	internal class PlayerRadar : Module, IEspFeature
	{
		public PlayerRadar() : base("PlayerRadar") { }

		private static PlayerRadar Instance
		{
			get { return ModuleManager.playerRadar; }
		}

		public int Size { get; set; } = 160;
		public float Range { get; set; } = 40f;
		public bool ShowBodies { get; set; } = true;

		private GUIStyle dotStyle;
		private GUIStyle titleStyle;

		public void RenderEsp()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				Camera camera = Camera.main;
				if(local == null || local.Data == null || camera == null || ShipStatus.Instance == null) return;
				if(PlayerControl.AllPlayerControls == null) return;
				if(MeetingHud.Instance != null) return;

				int size = Mathf.Clamp(Size, 60, 400);
				float range = Mathf.Max(5f, Range);
				// Bottom-left corner, like a real HUD radar
				float x = 12f;
				float y = Screen.height - size - 12f;

				if(dotStyle == null)
				{
					dotStyle = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.MiddleCenter,
						fontSize = Mathf.Max(10, size / 14),
						richText = false
					};
					titleStyle = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.UpperCenter,
						fontSize = Mathf.Max(9, size / 16),
						richText = false
					};
					titleStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f, 0.9f);
				}

				GUI.Box(new Rect(x, y, size, size), "Radar");
				GUI.Label(new Rect(x, y + 2f, size, 16f), $"{(Utilities.GetCurrentMap())}", titleStyle);

				Vector2 center = new Vector2(x + size / 2f, y + size / 2f);
				float radius = size / 2f - 8f;
				Vector2 localPos = new Vector2(local.transform.position.x, local.transform.position.y);

				// Local player at the centre
				DrawDot(center, Color.white);

				int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);
				for(int i = 0; i < count; i++)
				{
					PlayerControl player = PlayerControl.AllPlayerControls[i];
					if(player == null || player == local || player.Data == null || player.Data.Disconnected) continue;

					Vector2 relative = new Vector2(player.transform.position.x - localPos.x, player.transform.position.y - localPos.y);
					Vector2 scaled = new Vector2(relative.x / range * radius, relative.y / range * radius);
					if(scaled.magnitude > radius) scaled = scaled.normalized * radius;

					// World Y up maps to screen Y down in IMGUI
					Vector2 dotPos = new Vector2(center.x + scaled.x, center.y - scaled.y);

					Color color;
					if(player.Data.IsDead)
					{
						color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
					}
					else if(player.Data.Role != null && player.Data.Role.IsImpostor)
					{
						color = new Color(1f, 0.25f, 0.25f);
					}
					else
					{
						color = new Color(0.3f, 0.6f, 1f);
					}

					DrawDot(dotPos, color);
				}

				if(ShowBodies)
				{
					GameObject[] bodyObjects = GameObject.FindGameObjectsWithTag("DeadBody");
					foreach(GameObject bodyObject in bodyObjects)
					{
						DeadBody deadBody = bodyObject.GetComponent<DeadBody>();
						if(deadBody == null) continue;

						Vector2 relative = new Vector2(deadBody.transform.position.x - localPos.x, deadBody.transform.position.y - localPos.y);
						Vector2 scaled = new Vector2(relative.x / range * radius, relative.y / range * radius);
						if(scaled.magnitude > radius) scaled = scaled.normalized * radius;

						DrawDot(new Vector2(center.x + scaled.x, center.y - scaled.y), Color.yellow);
					}
				}
			}
			catch { }
		}

		private void DrawDot(Vector2 position, Color color)
		{
			dotStyle.normal.textColor = color;
			GUI.Label(new Rect(position.x - 8f, position.y - 8f, 16f, 16f), "●", dotStyle);
		}
	}
}
