using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Show FPS, ported from Hydralum (MalumMenu overlay + Utils.GetFps): smoothed frame rate
	// (real frames over a half-second window, so the number doesn't jitter) shown centred at
	// the top of the screen. Green at 60+, yellow at 30+, red below.
	internal class ShowFps : Module, IEspFeature
	{
		public ShowFps() : base("ShowFps") { }

		private int fpsFrames;
		private float fpsElapsed;
		private int fpsDisplay = 60;
		private int lastFrame = -1;
		private int cachedDisplay = -1;
		private GUIStyle style;

		public void RenderEsp()
		{
			try
			{
				int frame = Time.frameCount;
				if(frame != lastFrame)
				{
					lastFrame = frame;
					fpsFrames++;
					fpsElapsed += Time.unscaledDeltaTime;

					if(fpsElapsed >= 0.5f)
					{
						fpsDisplay = Mathf.Max(1, Mathf.RoundToInt(fpsFrames / fpsElapsed));
						fpsFrames = 0;
						fpsElapsed = 0f;
					}
				}

				if(cachedDisplay != fpsDisplay || style == null)
				{
					cachedDisplay = fpsDisplay;
					int font = Mathf.RoundToInt(18f * Mathf.Max(1f, Screen.height / 1080f));
					style = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.UpperCenter,
						fontSize = font,
						fontStyle = FontStyle.Bold,
						richText = false
					};
					style.normal.textColor = fpsDisplay >= 60 ? Color.green : (fpsDisplay >= 30 ? Color.yellow : Color.red);
				}

				GUI.Label(new Rect(0f, 6f, Screen.width, 26f), $"FPS: {cachedDisplay}", style);
			}
			catch { }
		}
	}
}
