using InnerNet;

namespace HydraMenu.modules.logging
{
	// Logs players joining the lobby (port of Hydralum's Malum "Log Joins").
	internal class LogJoins : Module
	{
		public LogJoins() : base("LogJoins") { }

		private void OnJoin(PlayerControl player, ClientData clientData)
		{
			if(clientData != null)
			{
				Hydra.Log.LogInfo($"[LogJoins] {clientData.PlayerName} joined (friendcode {clientData.FriendCode}, PUID {clientData.ProductUserId})");
			}
			else if(player != null)
			{
				Hydra.Log.LogInfo($"[LogJoins] {player.name} joined (no ClientData yet)");
			}
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnPlayerJoin += OnJoin;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnPlayerJoin -= OnJoin;
		}
	}
}
