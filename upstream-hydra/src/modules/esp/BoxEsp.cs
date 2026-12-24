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

		private const float BodyHeight = 0.9f;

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

					Vector3 feet = player.transform.position;
					Vector3 head = feet + new Vector3(0f, BodyHeight, 0f);

					Vector3 feetScreen = camera.WorldToScreenPoint(feet);
					Vector3 headScreen = camera.WorldToScreenPoint(head);

					if(!Finite(feetScreen) || !Finite(headScreen)) continue;
					if(feetScreen.z <= 0f || headScreen.z <= 0f) continue;

					float top = Screen.height - headScreen.y;
					float bottom = Screen.height - feetScreen.y;

					float height = Mathf.Abs(bottom - top);
					if(height < 8f) height = 18f;
					if(height > Screen.height) continue;

					float width = height * 0.62f;
					Rect box = new Rect(headScreen.x - width * 0.5f, top, width, height);

					if(!OnScreen(box)) continue;

					Color color = ColorFor(player);

					OverlayDraw.Outline(box, color, Thickness);

					if(ShowName && width >= 24f)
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
