using HydraMenu.features;
using HydraMenu.ui;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Player Radar: bottom-left HUD panel showing the local player at the centre and every other
	// player as a dot at their relative world position (dead bodies in yellow).
	//
	// Interactive parts (from SickoMenu/Malum radar):
	//  - right-click inside the panel teleports the local player to that spot on the map,
	//  - the panel can be dragged with the left mouse button when Position locked is off,
	//  - the border can be switched off, and players can be drawn as role icons instead of dots.
	//
	// Input is read in OnUpdate through Input.* instead of IMGUI events: the overlay is drawn on
	// the Repaint pass only, so IMGUI would never deliver the MouseDown to it.
	internal class PlayerRadar : Module, IEspFeature, IUpdatableFeature
	{
		public PlayerRadar() : base("PlayerRadar") { }

		private static PlayerRadar Instance
		{
			get { return ModuleManager.playerRadar; }
		}

		public int Size { get; set; } = 160;
		public float Range { get; set; } = 40f;
		public bool ShowBodies { get; set; } = true;

		// Offset of the panel from the bottom-left corner (12/12 = the corner it has always used)
		public int OffsetX { get; set; } = 12;
		public int OffsetY { get; set; } = 12;

		public bool PositionLocked { get; set; } = true;
		public bool ShowBorder { get; set; } = true;
		public bool ShowIcons { get; set; } = false;
		public bool RightClickTeleport { get; set; } = true;
		public bool HideDuringMeetings { get; set; } = true;

		private GUIStyle dotStyle;
		private GUIStyle titleStyle;
		private bool dragging;

		private Rect PanelRect()
		{
			float size = Mathf.Clamp(Size, 60, 400);
			float x = Mathf.Clamp(OffsetX, 0, Mathf.Max(0, Screen.width - size));
			float y = Mathf.Clamp(Screen.height - size - OffsetY, 0f, Mathf.Max(0f, Screen.height - size));

			return new Rect(x, y, size, size);
		}

		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled) return;
				if(PlayerControl.LocalPlayer == null || ShipStatus.Instance == null) return;
				if(MeetingHud.Instance != null && HideDuringMeetings) return;

				Rect panel = PanelRect();

				// IMGUI's mouse Y starts at the top, Input.mousePosition starts at the bottom
				Vector2 mouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);

				if(!PositionLocked)
				{
					if(!dragging && Input.GetMouseButtonDown(0) && panel.Contains(mouse)) dragging = true;

					if(dragging)
					{
						if(!Input.GetMouseButton(0))
						{
							dragging = false;
						}
						else
						{
							// Keep the panel under the cursor: the offset is measured from the
							// bottom-left corner, so a downward drag reduces OffsetY
							OffsetX = Mathf.RoundToInt(mouse.x - panel.width * 0.5f);
							OffsetY = Mathf.RoundToInt(Screen.height - mouse.y - panel.height * 0.5f);
						}
					}
				}
				else
				{
					dragging = false;
				}

				if(!RightClickTeleport) return;
				if(!Input.GetMouseButtonDown(1) || !panel.Contains(mouse)) return;

				float size = panel.width;
				float radius = size * 0.5f - 8f;
				if(radius <= 1f) return;

				Vector2 center = new Vector2(panel.x + size * 0.5f, panel.y + size * 0.5f);
				Vector2 direction = (mouse - center) / radius;
				if(direction.magnitude > 1f) direction = direction.normalized;

				Vector2 worldOffset = direction * Mathf.Max(5f, Range);
				Vector3 localPosition = PlayerControl.LocalPlayer.transform.position;

				// Screen Y grows downwards, world Y grows upwards
				Teleporter.TeleportTo(new Vector3(localPosition.x + worldOffset.x, localPosition.y + worldOffset.y, localPosition.z));
			}
			catch { }
		}

		public void RenderEsp()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				Camera camera = Camera.main;

				if(local == null || local.Data == null || camera == null || ShipStatus.Instance == null) return;
				if(PlayerControl.AllPlayerControls == null) return;
				if(MeetingHud.Instance != null && HideDuringMeetings) return;

				Rect panel = PanelRect();
				float size = panel.width;

				if(dotStyle == null)
				{
					dotStyle = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.MiddleCenter,
						fontSize = Mathf.Max(10, (int)size / 14),
						richText = false
					};
					titleStyle = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.UpperCenter,
						fontSize = Mathf.Max(9, (int)size / 16),
						richText = false
					};
					titleStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f, 0.9f);
				}

				if(ShowBorder)
				{
					GUI.Box(panel, "");
				}
				else
				{
					OverlayDraw.Fill(panel, new Color(0.05f, 0.05f, 0.08f, 0.35f));
				}

				GUI.Label(new Rect(panel.x, panel.y + 2f, size, 16f), $"{Utilities.GetCurrentMap()}", titleStyle);

				Vector2 center = new Vector2(panel.x + size * 0.5f, panel.y + size * 0.5f);
				float radius = size * 0.5f - 8f;
				float range = Mathf.Max(5f, Range);
				Vector2 localPos = new Vector2(local.transform.position.x, local.transform.position.y);

				DrawDot(center, Color.white, ".");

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
					string symbol;

					if(player.Data.IsDead)
					{
						color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
						symbol = ShowIcons ? "x" : "●";
					}
					else if(player.Data.Role != null && player.Data.Role.IsImpostor)
					{
						color = new Color(1f, 0.25f, 0.25f);
						symbol = ShowIcons ? "▲" : "●";
					}
					else
					{
						color = new Color(0.3f, 0.6f, 1f);
						symbol = ShowIcons ? "■" : "●";
					}

					DrawDot(dotPos, color, symbol);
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

						DrawDot(new Vector2(center.x + scaled.x, center.y - scaled.y), Color.yellow, ShowIcons ? "✚" : "●");
					}
				}
			}
			catch { }
		}

		private void DrawDot(Vector2 position, Color color, string symbol)
		{
			dotStyle.normal.textColor = color;
			GUI.Label(new Rect(position.x - 8f, position.y - 8f, 16f, 16f), symbol, dotStyle);
		}
	}
}
