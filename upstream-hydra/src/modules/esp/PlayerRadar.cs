using HydraMenu.features;
using HydraMenu.ui;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Player Radar: bottom-left HUD panel with two modes.
	//
	//  - Whole map (default): the room rectangles of the live ship are drawn from ShipMap and
	//    every player/dead body is placed with an absolute world -> panel projection, so you see
	//    the real map instead of a blank circle (V2).
	//  - Follow (Whole map off): the old range view - local player in the centre, everybody
	//    clamped to the range circle.
	//
	// Interactive parts (from SickoMenu/Malum radar):
	//  - right-click inside the panel teleports the local player to that spot (in map mode the
	//    click is converted through the same projection, so it lands where you clicked),
	//  - the panel can be dragged with the left mouse button when Position locked is off.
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

		public int Size { get; set; } = 220;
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

		// V2: real map rendering
		public bool ShowMap { get; set; } = true;
		public bool WholeMap { get; set; } = true;
		public bool ShowNames { get; set; } = false;

		private GUIStyle dotStyle;
		private GUIStyle titleStyle;
		private GUIStyle nameStyle;
		private bool dragging;

		private Rect PanelRect()
		{
			float size = Mathf.Clamp(Size, 60, 500);
			float x = Mathf.Clamp(OffsetX, 0, Mathf.Max(0, Screen.width - size));
			float y = Mathf.Clamp(Screen.height - size - OffsetY, 0f, Mathf.Max(0f, Screen.height - size));

			return new Rect(x, y, size, size);
		}

		// True when the panel is showing the whole map (and the projection is usable)
		private bool MapMode(Rect panel, out MapProjection projection)
		{
			projection = new MapProjection();

			if(!ShowMap || !WholeMap) return false;

			try
			{
				ShipMap.Ensure(ShipStatus.Instance);

				if(!ShipMap.Available) return false;

				projection = MapView.Projection(panel);

				return projection.Valid;
			}
			catch
			{
				projection = new MapProjection();

				return false;
			}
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

				Vector3 localPosition = PlayerControl.LocalPlayer.transform.position;

				MapProjection projection;
				bool mapMode = MapMode(panel, out projection);

				Vector2 target;

				if(mapMode)
				{
					// The click is inside the drawn map, so the inverse projection lands exactly
					// on the spot the user pointed at
					target = projection.ScreenToWorld(mouse);
				}
				else
				{
					float size = panel.width;
					float radius = size * 0.5f - 8f;
					if(radius <= 1f) return;

					Vector2 center = new Vector2(panel.x + size * 0.5f, panel.y + size * 0.5f);

					// Mouse offset inside the panel, in panel radii (-1..1). IMGUI Y grows downwards.
					Vector2 direction = (mouse - center) / radius;
					if(direction.magnitude > 1f) direction = direction.magnitude > 0f ? direction.normalized : Vector2.zero;

					// Dot mapping in RenderEsp is  dot = center + (worldDelta / range) * radius
					// with the Y axis flipped (world Y up, screen Y down). Inverting it means the
					// screen Y offset has to be negated again here.
					float range = Mathf.Max(5f, Range);
					Vector2 worldDelta = new Vector2(direction.x, -direction.y) * range;

					target = new Vector2(localPosition.x + worldDelta.x, localPosition.y + worldDelta.y);
				}

				// Landing inside a wall teleports you into geometry the game then pushes you out of.
				// Snap to a known room/vent position when one is close enough to the click.
				Vector2 snapped = NearestTeleportLocation(target, mapMode ? 4f : 3f);
				Teleporter.TeleportTo(new Vector3(snapped.x, snapped.y, localPosition.z));
			}
			catch { }
		}

		// Nearest premade teleport position within `maxDistance`, or the point itself
		private static Vector2 NearestTeleportLocation(Vector2 point, float maxDistance)
		{
			try
			{
				Vector2 best = point;
				float bestDistance = maxDistance;

				foreach(KeyValuePair<string, Vector2> location in Teleporter.GetTeleportLocations())
				{
					float distance = Vector2.Distance(location.Value, point);
					if(distance >= bestDistance) continue;

					bestDistance = distance;
					best = location.Value;
				}

				return best;
			}
			catch
			{
				return point;
			}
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
					nameStyle = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.MiddleCenter,
						fontSize = Mathf.Max(8, (int)size / 22),
						richText = false
					};
				}

				if(ShowBorder)
				{
					GUI.Box(panel, "");
				}
				else
				{
					OverlayDraw.Fill(panel, new Color(0.05f, 0.05f, 0.08f, 0.35f));
				}

				MapProjection projection;
				bool mapMode = MapMode(panel, out projection);

				if(mapMode)
				{
					MapView.Draw(panel, new Color(0.16f, 0.18f, 0.24f, 0.85f), new Color(0.45f, 0.5f, 0.6f, 0.55f));
				}

				GUI.Label(new Rect(panel.x, panel.y + 2f, size, 16f), $"{Utilities.GetCurrentMap()}", titleStyle);

				Vector2 center = new Vector2(panel.x + size * 0.5f, panel.y + size * 0.5f);
				float radius = size * 0.5f - 8f;
				float range = Mathf.Max(5f, Range);
				Vector2 localPos = new Vector2(local.transform.position.x, local.transform.position.y);

				if(mapMode)
				{
					// Own position marker + footer that tells the user the panel is not a range view
					DrawDot(projection.WorldToScreen(localPos), Color.white, "●");

					titleStyle.alignment = TextAnchor.LowerCenter;
					GUI.Label(new Rect(panel.x, panel.y + panel.height - 16f, size, 14f), $"map · {ShipMap.Rooms.Count} rooms", titleStyle);
					titleStyle.alignment = TextAnchor.UpperCenter;
				}
				else
				{
					// Crosshair under the dots so the centre of the panel is readable at a glance
					OverlayDraw.Fill(new Rect(center.x - 4f, center.y - 1f, 8f, 2f), new Color(1f, 1f, 1f, 0.35f));
					OverlayDraw.Fill(new Rect(center.x - 1f, center.y - 4f, 2f, 8f), new Color(1f, 1f, 1f, 0.35f));

					// Range footer: tells the user what the panel edge means before they right-click
					titleStyle.alignment = TextAnchor.LowerCenter;
					GUI.Label(new Rect(panel.x, panel.y + panel.height - 16f, size, 14f), $"range {range:F0}u", titleStyle);
					titleStyle.alignment = TextAnchor.UpperCenter;

					DrawDot(center, Color.white, "●");
				}

				int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);

				for(int i = 0; i < count; i++)
				{
					// Per-player isolation: a single bad row (null outfit, disconnected mid-load)
					// must not stop the dots of the remaining players
					try
					{
						PlayerControl player = PlayerControl.AllPlayerControls[i];

						if(player == null || player == local || player.Data == null || player.Data.Disconnected) continue;

						Vector2 dotPos = DotPosition(
							new Vector2(player.transform.position.x, player.transform.position.y),
							mapMode, projection, center, radius, range, localPos);

						if(mapMode && !panel.Contains(dotPos)) continue;

						Color color;
						string symbol;

						if(EspColors.IsDead(player))
						{
							color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
							symbol = ShowIcons ? "x" : "●";
						}
						else if(EspColors.IsImpostor(player))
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

						if(ShowNames)
						{
							nameStyle.normal.textColor = color;
							GUI.Label(new Rect(dotPos.x - 40f, dotPos.y + 7f, 80f, 12f), StreamerMode.Name(player), nameStyle);
						}
					}
					catch { }
				}

				if(ShowBodies)
				{
					GameObject[] bodyObjects = GameObject.FindGameObjectsWithTag("DeadBody");

					foreach(GameObject bodyObject in bodyObjects)
					{
						try
						{
							DeadBody deadBody = bodyObject.GetComponent<DeadBody>();
							if(deadBody == null) continue;

							Vector2 dotPos = DotPosition(
								new Vector2(deadBody.transform.position.x, deadBody.transform.position.y),
								mapMode, projection, center, radius, range, localPos);

							if(mapMode && !panel.Contains(dotPos)) continue;

							DrawDot(dotPos, Color.yellow, ShowIcons ? "✚" : "●");
						}
						catch { }
					}
				}
			}
			catch { }
		}

		// Absolute projection in map mode, range circle in follow mode
		private static Vector2 DotPosition(Vector2 world, bool mapMode, MapProjection projection, Vector2 center, float radius, float range, Vector2 localPos)
		{
			if(mapMode) return projection.WorldToScreen(world);

			Vector2 relative = new Vector2(world.x - localPos.x, world.y - localPos.y);
			Vector2 scaled = new Vector2(relative.x / range * radius, relative.y / range * radius);
			if(scaled.magnitude > radius) scaled = scaled.normalized * radius;

			// World Y up maps to screen Y down in IMGUI
			return new Vector2(center.x + scaled.x, center.y - scaled.y);
		}

		private void DrawDot(Vector2 position, Color color, string symbol)
		{
			dotStyle.normal.textColor = color;
			GUI.Label(new Rect(position.x - 8f, position.y - 8f, 16f, 16f), symbol, dotStyle);
		}
	}
}
