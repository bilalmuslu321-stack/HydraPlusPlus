using HydraMenu.features;
using HydraMenu.ui;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Box ESP: a rounded rectangle around every visible body, sized from the player's own screen
	// height so it follows the camera zoom instead of being a fixed pixel box.
	//
	// The box is built from the projected feet and head of the body (0.9 world units apart), and
	// drawn with four thin bars (ui/OverlayDraw) so it never covers the player inside it.
	internal class BoxEsp : Module, IEspFeature
	{
		public BoxEsp() : base("BoxEsp") { }

		private static BoxEsp Instance
		{
			get { return ModuleManager.boxEsp; }
		}

		public float Thickness { get; set; } = 1.5f;
		public bool ShowDead { get; set; } = true;
		public bool ShowName { get; set; } = true;
		public bool UseRoleColor { get; set; } = true;

		// Crewmate body box in world units: 0.88 tall (feet to hat), 0.66 wide
		private const float BodyHeight = 0.88f;
		private const float HalfWidth = 0.33f;

		// Reused between frames: a GUIStyle per player per frame is a lot of garbage
		private GUIStyle labelStyle;

		public void RenderEsp()
		{
			try
			{
				if(ShipStatus.Instance == null) return;
				if(MeetingHud.Instance != null) return;

				PlayerControl local = PlayerControl.LocalPlayer;
				Camera camera = Camera.main;

				if(local == null || camera == null || PlayerControl.AllPlayerControls == null) return;

				int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);

				for(int i = 0; i < count; i++)
				{
					PlayerControl player = PlayerControl.AllPlayerControls[i];

					if(player == null || player == local || player.Data == null || player.Data.Disconnected) continue;
					if(player.Data.IsDead && !ShowDead) continue;

					// Project both opposite corners of the body rectangle instead of guessing the
					// width from the screen height. That is what was wrong before: the guessed
					// width drifted with zoom and off-centre players, so the box did not sit on the
					// body (the "box esp bozuk" report). Corner projection is exact for an
					// orthographic camera and stays correct when zoomed.
					Vector3 feet = player.transform.position;

					Vector3 lowCorner = camera.WorldToScreenPoint(feet + new Vector3(-HalfWidth, -0.05f, 0f));
					Vector3 highCorner = camera.WorldToScreenPoint(feet + new Vector3(HalfWidth, BodyHeight, 0f));

					if(!Finite(lowCorner) || !Finite(highCorner)) continue;
					if(lowCorner.z <= 0f || highCorner.z <= 0f) continue;

					float left = Mathf.Min(lowCorner.x, highCorner.x);
					float right = Mathf.Max(lowCorner.x, highCorner.x);
					float top = Screen.height - Mathf.Max(lowCorner.y, highCorner.y);
					float bottom = Screen.height - Mathf.Min(lowCorner.y, highCorner.y);

					float width = right - left;
					float height = bottom - top;

					// Too small to be a real body on screen (far away / behind geometry): skip it
					if(width < 5f || height < 8f) continue;
					if(height > Screen.height * 0.9f) continue;

					Rect box = new Rect(left - 2f, top - 2f, width + 4f, height + 4f);

					if(!OnScreen(box)) continue;

					Color color = ColorFor(player);

					OverlayDraw.Outline(box, color, Thickness);

					if(ShowName && width >= 18f)
					{
						GUI.Label(new Rect(box.x - 40f, box.y - 18f, box.width + 80f, 16f), StreamerMode.Name(player), Label(color));
					}
				}
			}
			catch { }
		}

		private static bool Finite(Vector3 value)
		{
			return !float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) &&
				!float.IsInfinity(value.x) && !float.IsInfinity(value.y) && !float.IsInfinity(value.z);
		}

		private static bool OnScreen(Rect rect)
		{
			return rect.xMax > 0f && rect.yMax > 0f && rect.x < Screen.width && rect.y < Screen.height;
		}

		private static Color ColorFor(PlayerControl player)
		{
			if(player.Data.IsDead) return new Color(0.6f, 0.6f, 0.6f, 0.9f);

			if(!Instance.UseRoleColor)
			{
				Color body = player.Data.Color;
				body.a = 1f;

				return body;
			}

			return player.Data.Role != null && player.Data.Role.IsImpostor
				? new Color(1f, 0.25f, 0.25f, 1f)
				: new Color(0.35f, 0.8f, 1f, 1f);
		}

		private GUIStyle Label(Color color)
		{
			if(labelStyle == null)
			{
				labelStyle = new GUIStyle(GUI.skin.label)
				{
					alignment = TextAnchor.UpperCenter,
					fontSize = 11,
					richText = false
				};
			}

			labelStyle.normal.textColor = color;

			return labelStyle;
		}
	}
}
