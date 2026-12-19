using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Show Clock, ported from Hydralum (MalumMenu clock overlay): local time at the bottom
	// left of the screen, refreshed once per second. Use12Hour switches between h:mm tt and HH:mm.
	internal class ShowClock : Module, IEspFeature
	{
		public ShowClock() : base("ShowClock") { }

		public bool Use12Hour { get; set; } = false;

		private long clockSecond = -1;
		private string clockText;
		private string clockFmt;
		private GUIStyle style;

		public void RenderEsp()
		{
			try
			{
				string fmt = Use12Hour ? "h:mm tt" : "HH:mm";
				System.DateTime nowTime = System.DateTime.Now;
				long second = nowTime.Ticks / System.TimeSpan.TicksPerSecond;
				if(second != clockSecond || fmt != clockFmt || clockText == null)
				{
					clockSecond = second;
					clockFmt = fmt;
					clockText = nowTime.ToString(fmt);
				}

				if(style == null)
				{
					int font = Mathf.RoundToInt(16f * Mathf.Max(1f, Screen.height / 1080f));
					style = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.LowerLeft,
						fontSize = font,
						fontStyle = FontStyle.Bold,
						richText = false
					};
					style.normal.textColor = Color.white;
				}

				float dpi = Mathf.Max(1f, Screen.height / 1080f);
				float pad = 10f * dpi;
				float height = 26f * dpi;
				Rect rect = new Rect(pad, Screen.height - height - pad, Screen.width, height);

				GUI.color = new Color(0f, 0f, 0f, 0.8f);
				GUI.Label(new Rect(rect.x + 1.5f * dpi, rect.y + 1.5f * dpi, rect.width, rect.height), clockText, style);
				GUI.color = Color.white;
				GUI.Label(rect, clockText, style);
			}
			catch { }
		}
	}
}
