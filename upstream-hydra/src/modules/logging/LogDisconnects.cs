using InnerNet;

namespace HydraMenu.modules.logging
{
	// Logs players leaving the lobby (port of Hydralum's Malum "Log Disconnects").
	internal class LogDisconnects : Module
	{
		public LogDisconnects() : base("LogDisconnects") { }

		private void OnDisconnect(ClientData data, DisconnectReasons reason)
		{
			string name = data != null ? data.PlayerName : "unknown";
			Hydra.Log.LogInfo($"[LogDisconnects] {name} left ({reason})");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnPlayerDisconnect += OnDisconnect;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnPlayerDisconnect -= OnDisconnect;
		}
	}
}
