using HydraMenu.features;
using HydraMenu.ui;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Box ESP: a rectangle around every visible body, sized from the projected corners of the body
	// rectangle (0.66 wide, 0.88 tall) so it follows the camera zoom instead of being a fixed
	// pixel box, and drawn with four thin bars (ui/OverlayDraw) so the inside stays see-through.
	//
	// Every player is drawn inside its own try/catch. Before that, one player with a missing
	// outfit (or any other bad state) threw inside the colour lookup and killed the whole loop,
	// which is why only the first player in the list ever got a box.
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
			if(ShipStatus.Instance == null) return;
			if(MeetingHud.Instance != null) return;

			PlayerControl local = PlayerControl.LocalPlayer;
			Camera camera = Camera.main;

			if(local == null || camera == null || PlayerControl.AllPlayerControls == null) return;

			int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);

			for(int i = 0; i < count; i++)
			{
				try
				{
					DrawBox(PlayerControl.AllPlayerControls[i], local, camera);
				}
				catch
				{
					// One broken player must never stop the boxes of the others
				}
			}
		}

		private void DrawBox(PlayerControl player, PlayerControl local, Camera camera)
		{
			if(player == null || player == local || player.Data == null || player.Data.Disconnected) return;

			bool dead = EspColors.IsDead(player);
			if(dead && !ShowDead) return;

			// Project both opposite corners of the body rectangle instead of guessing the width
			// from the screen height: this is exact for the game's orthographic camera and stays
			// correct when zoomed or when the player is off-centre.
			Vector3 feet = player.transform.position;

			Vector3 lowCorner = camera.WorldToScreenPoint(feet + new Vector3(-HalfWidth, -0.05f, 0f));
			Vector3 highCorner = camera.WorldToScreenPoint(feet + new Vector3(HalfWidth, BodyHeight, 0f));

			if(!Finite(lowCorner) || !Finite(highCorner)) return;
			if(lowCorner.z <= 0f || highCorner.z <= 0f) return;

			float left = Mathf.Min(lowCorner.x, highCorner.x);
			float right = Mathf.Max(lowCorner.x, highCorner.x);
			float top = Screen.height - Mathf.Max(lowCorner.y, highCorner.y);
			float bottom = Screen.height - Mathf.Min(lowCorner.y, highCorner.y);

			float width = right - left;
			float height = bottom - top;

			// Too small to be a real body on screen (far away / behind geometry): skip it
			if(width < 5f || height < 8f) return;
			if(height > Screen.height * 0.9f) return;

			Rect box = new Rect(left - 2f, top - 2f, width + 4f, height + 4f);

			if(!OnScreen(box)) return;

			Color color = ColorFor(player, dead);

			OverlayDraw.Outline(box, color, Thickness);

			if(ShowName && width >= 18f)
			{
				GUI.Label(new Rect(box.x - 40f, box.y - 18f, box.width + 80f, 16f), StreamerMode.Name(player), Label(color));
			}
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

		private static Color ColorFor(PlayerControl player, bool dead)
		{
			if(dead) return new Color(0.6f, 0.6f, 0.6f, 0.9f);

			if(!Instance.UseRoleColor) return EspColors.Body(player);

			return EspColors.IsImpostor(player)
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
