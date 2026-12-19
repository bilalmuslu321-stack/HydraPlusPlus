namespace HydraMenu.modules.logging
{
	// Logs meeting votes as they are cast (port of Hydralum's Malum "Log Votes").
	internal class LogVotes : Module
	{
		public LogVotes() : base("LogVotes") { }

		private void OnCastVote(NetworkedPlayerInfo voter, NetworkedPlayerInfo votee)
		{
			if(voter == null) return;

			string voterName = voter.PlayerName;
			string voteeName = votee != null ? votee.PlayerName : "skip";
			Hydra.Log.LogInfo($"[LogVotes] {voterName} voted for {voteeName}");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnPlayerCastVote += OnCastVote;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnPlayerCastVote -= OnCastVote;
		}
	}
}
