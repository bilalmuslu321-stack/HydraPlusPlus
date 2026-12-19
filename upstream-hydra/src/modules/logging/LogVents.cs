namespace HydraMenu.modules.logging
{
	// Logs vent enters and exits (port of Hydralum's Malum "Log Vents").
	internal class LogVents : Module
	{
		public LogVents() : base("LogVents") { }

		private void OnEnterVent(PlayerControl player, byte ventId)
		{
			string name = player != null && player.Data != null ? player.Data.PlayerName : "unknown";
			Hydra.Log.LogInfo($"[LogVents] {name} entered vent {ventId}");
		}

		private void OnExitVent(PlayerControl player, byte ventId)
		{
			string name = player != null && player.Data != null ? player.Data.PlayerName : "unknown";
			Hydra.Log.LogInfo($"[LogVents] {name} exited vent {ventId}");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnPlayerEnterVent += OnEnterVent;
			EventCoordinator.OnPlayerExitVent += OnExitVent;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnPlayerEnterVent -= OnEnterVent;
			EventCoordinator.OnPlayerExitVent -= OnExitVent;
		}
	}
}
