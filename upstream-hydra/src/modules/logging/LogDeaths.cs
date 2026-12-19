using HydraMenu.modules;

namespace HydraMenu.modules.logging
{
	// Logs every murder seen by this client (port of Hydralum's Malum "Log Deaths" console
	// feature, re-based onto this repo's EventCoordinator).
	internal class LogDeaths : Module
	{
		public LogDeaths() : base("LogDeaths") { }

		private void OnMurder(PlayerControl killer, PlayerControl victim, MurderResultFlags result)
		{
			if(victim == null || victim.Data == null) return;

			string killerName = killer != null && killer.Data != null ? killer.Data.PlayerName : "unknown";
			Hydra.Log.LogInfo($"[LogDeaths] {killerName} -> {victim.Data.PlayerName} ({result})");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnPlayerMurder += OnMurder;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnPlayerMurder -= OnMurder;
		}
	}
}
