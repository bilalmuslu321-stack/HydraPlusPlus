namespace HydraMenu.modules.logging
{
	// Logs shapeshift events (port of Hydralum's Malum "Log Shapeshifts").
	internal class LogShapeshifts : Module
	{
		public LogShapeshifts() : base("LogShapeshifts") { }

		private void OnShapeshift(PlayerControl shapeshifter, PlayerControl target, bool animate)
		{
			string shapeshifterName = shapeshifter != null && shapeshifter.Data != null ? shapeshifter.Data.PlayerName : "unknown";
			string targetName = target != null && target.Data != null ? target.Data.PlayerName : "unknown";
			Hydra.Log.LogInfo($"[LogShapeshifts] {shapeshifterName} shifted into {targetName} (animate: {animate})");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnPlayerShapeshift += OnShapeshift;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnPlayerShapeshift -= OnShapeshift;
		}
	}
}
