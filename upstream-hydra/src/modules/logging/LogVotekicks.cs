using InnerNet;

namespace HydraMenu.modules.logging
{
	// Logs votekick attempts (port of Hydralum's Malum "Log Votekicks").
	internal class LogVotekicks : Module
	{
		public LogVotekicks() : base("LogVotekicks") { }

		private void OnVotekick(ClientData source, ClientData target)
		{
			string sourceName = source != null ? source.PlayerName : "unknown";
			string targetName = target != null ? target.PlayerName : "unknown";
			Hydra.Log.LogInfo($"[LogVotekicks] {sourceName} voted to kick {targetName}");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnPlayerVotekick += OnVotekick;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnPlayerVotekick -= OnVotekick;
		}
	}
}
