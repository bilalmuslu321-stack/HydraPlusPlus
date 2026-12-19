using HarmonyLib;

namespace HydraMenu.modules.logging
{
	// Logs meeting starts and voting results (port of Hydralum's Malum "Log Meetings" /
	// "Log Votes" meeting half). Meeting start is patched directly because EventCoordinator
	// exposes no OnMeetingStart.
	internal class LogMeetings : Module
	{
		public LogMeetings() : base("LogMeetings") { }

		[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
		class MeetingStart
		{
			static void Postfix()
			{
				if(!ModuleManager.logMeetings.Enabled) return;

				Hydra.Log.LogInfo("[LogMeetings] Meeting started");
			}
		}

		private void OnVotingComplete(MeetingHud.VoterState[] states, NetworkedPlayerInfo exiled, bool tie, bool wasOverruled)
		{
			string exiledName = exiled != null ? exiled.PlayerName : "none";
			Hydra.Log.LogInfo($"[LogMeetings] Voting complete - exiled: {exiledName}, tie: {tie}, overruled: {wasOverruled}, votes: {states?.Length ?? 0}");
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			EventCoordinator.OnVotingComplete += OnVotingComplete;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnVotingComplete -= OnVotingComplete;
		}
	}
}
