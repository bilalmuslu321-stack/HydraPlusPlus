using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Show Ping, ported from Hydralum (MalumMenu overlay + Utils.GetColoredPingText): server
	// ping centred below the FPS counter. Only shown while actually inside an online lobby or
	// game. Grey below 1ms, green below 100, yellow below 400, red above.
	internal class ShowPing : Module, IEspFeature
	{
		public ShowPing() : base("ShowPing") { }

		private int cachedPing = int.MinValue;
		private GUIStyle style;
		private Color cachedColor;

		public void RenderEsp()
		{
			try
			{
				// Ping needs an actual server connection: not the main menu and not while
				// searching for a lobby (matchmaking is OnlineGame, but neither LobbyBehaviour
				// nor ShipStatus exists yet)
				if(AmongUsClient.Instance == null || AmongUsClient.Instance.NetworkMode != NetworkModes.OnlineGame
					|| (LobbyBehaviour.Instance == null && ShipStatus.Instance == null))
				{
					return;
				}

				int ping = AmongUsClient.Instance.Ping;
				Color color = ping < 1 ? new Color(0.72f, 0.72f, 0.72f)
					: ping < 100 ? Color.green
					: ping < 400 ? Color.yellow
					: Color.red;

				if(cachedPing != ping || style == null || cachedColor != color)
				{
					cachedPing = ping;
					cachedColor = color;
					int font = Mathf.RoundToInt(18f * Mathf.Max(1f, Screen.height / 1080f));
					style = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.UpperCenter,
						fontSize = font,
						fontStyle = FontStyle.Bold,
						richText = false
					};
					style.normal.textColor = color;
				}

				float top = 6f + Mathf.RoundToInt(26f * Mathf.Max(1f, Screen.height / 1080f));
				GUI.Label(new Rect(0f, top, Screen.width, 26f), $"PING: {cachedPing} ms", style);
			}
			catch { }
		}
	}
}
