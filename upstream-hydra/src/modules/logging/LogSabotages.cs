namespace HydraMenu.modules.logging
{
	// Logs sabotage and repair events (port of Hydralum's Malum "Log Sabotages").
	internal class LogSabotages : Module
	{
		public LogSabotages() : base("LogSabotages") { }

		private void OnSabotage()
		{
			Hydra.Log.LogInfo("[LogSabotages] HudOverride system sabotaged");
		}

		private void OnRepair()
		{
			Hydra.Log.LogInfo("[LogSabotages] HudOverride system repaired");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnHudOverrideSabotage += OnSabotage;
			EventCoordinator.OnHudOverrideRepair += OnRepair;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnHudOverrideSabotage -= OnSabotage;
			EventCoordinator.OnHudOverrideRepair -= OnRepair;
		}
	}
}
