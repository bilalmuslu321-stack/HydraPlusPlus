using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Extra HUD readouts (bottom-right corner, stacked above the music line). Everything is
	// read-only information about the local player, so it never changes game state:
	//   - coordinates of the local player
	//   - current movement speed in units/second
	//   - player counts (total / alive / dead)
	//   - current map name
	internal class ExtraHud : Module, IEspFeature
	{
		public ExtraHud() : base("ExtraHud") { }

		private static ExtraHud Instance
		{
			get { return ModuleManager.extraHud; }
		}

		public bool ShowCoordinates { get; set; } = true;
		public bool ShowSpeed { get; set; } = true;
		public bool ShowPlayerCounts { get; set; } = true;
		public bool ShowMapName { get; set; } = false;
		public int FontSize { get; set; } = 14;

		private GUIStyle style;
		private int cachedFont = -1;

		private Vector3 lastPosition;
		private float lastPositionTime;
		private float cachedSpeed;
		private static readonly System.Text.StringBuilder builder = new System.Text.StringBuilder(256);

		public void RenderEsp()
		{
			if(!Instance.Enabled) return;

			try
			{
				Event currentEvent = Event.current;
				if(currentEvent == null || currentEvent.type != EventType.Repaint) return;

				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.Data == null) return;

				int font = Mathf.Clamp(FontSize, 8, 32);

				if(style == null || cachedFont != font)
				{
					cachedFont = font;
					style = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.LowerRight,
						fontSize = Mathf.RoundToInt(font * Mathf.Max(1f, Screen.height / 1080f)),
						fontStyle = FontStyle.Bold,
						richText = false
					};
					style.normal.textColor = Color.white;
				}

				builder.Clear();
				int lines = 0;

				Vector3 position = local.transform.position;
				float now = Time.unscaledTime;

				// Speed: distance moved since the previous repaint, normalised to units/second
				float delta = now - lastPositionTime;
				if(delta > 0.0001f)
				{
					cachedSpeed = Vector2.Distance(new Vector2(lastPosition.x, lastPosition.y), new Vector2(position.x, position.y)) / delta;
					lastPosition = position;
					lastPositionTime = now;
				}

				if(ShowCoordinates) { builder.Append($"X: {position.x:F1}  Y: {position.y:F1}\n"); lines++; }
				if(ShowSpeed) { builder.Append($"Speed: {cachedSpeed:F1} u/s\n"); lines++; }

				if(ShowPlayerCounts && PlayerControl.AllPlayerControls != null)
				{
					int total = PlayerControl.AllPlayerControls.Count;
					int dead = 0;

					for(int i = 0; i < total; i++)
					{
						PlayerControl player = PlayerControl.AllPlayerControls[i];
						if(player != null && player.Data != null && player.Data.IsDead) dead++;
					}

					builder.Append($"Players: {total}  alive: {total - dead}  dead: {dead}\n");
					lines++;
				}

				if(ShowMapName) { builder.Append($"{Utilities.GetCurrentMap()}\n"); lines++; }

				string text = builder.ToString().TrimEnd();
				if(text.Length == 0 || lines == 0) return;

				float dpi = Mathf.Max(1f, Screen.height / 1080f);
				float pad = 10f * dpi;
				float height = 22f * dpi * lines;

				// Music HUD sits in the bottom-right corner; keep these lines above it
				Rect rect = new Rect(pad, Screen.height - height - 40f * dpi, Screen.width - pad * 2f, height);

				GUI.color = new Color(0f, 0f, 0f, 0.8f);
				GUI.Label(new Rect(rect.x + 1.5f * dpi, rect.y + 1.5f * dpi, rect.width, rect.height), text, style);
				GUI.color = Color.white;
				GUI.Label(rect, text, style);
			}
			catch { }
		}
	}
}
