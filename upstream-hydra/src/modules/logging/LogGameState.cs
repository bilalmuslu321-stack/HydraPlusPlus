namespace HydraMenu.modules.logging
{
	// Logs game start, end and disconnect transitions (port of Hydralum's Malum "Log Game State").
	internal class LogGameState : Module
	{
		public LogGameState() : base("LogGameState") { }

		private void OnGameStart()
		{
			Hydra.Log.LogInfo("[LogGameState] Game starting");
		}

		private void OnGameEnd(EndGameResult result)
		{
			Hydra.Log.LogInfo($"[LogGameState] Game ended ({result.GameOverReason})");
		}

		private void OnDisconnect()
		{
			Hydra.Log.LogInfo("[LogGameState] Disconnected from lobby");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnGameStart += OnGameStart;
			EventCoordinator.OnGameEnd += OnGameEnd;
			EventCoordinator.OnDisconnect += OnDisconnect;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnGameStart -= OnGameStart;
			EventCoordinator.OnGameEnd -= OnGameEnd;
			EventCoordinator.OnDisconnect -= OnDisconnect;
		}
	}
}
