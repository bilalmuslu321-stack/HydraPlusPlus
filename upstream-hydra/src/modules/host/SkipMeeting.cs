namespace HydraMenu.modules.host
{
	// Skip Meeting, ported from Hydralum (MalumMenu MalumCheats.SkipMeetingCheat): as host, ends
	// the current meeting for EVERYONE with no ejection by firing the vanilla CloseMeeting RPC.
	// A non-host sending this would just be an invalid host-only RPC, so it only runs as host.
	// One-shot: fires when enabled, and only again after being toggled off and on.
	internal class SkipMeeting : Module
	{
		public SkipMeeting() : base("SkipMeeting") { }

		private static SkipMeeting Instance
		{
			get { return ModuleManager.skipMeeting; }
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			try
			{
				if(AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost
					&& MeetingHud.Instance != null)
				{
					// Runs each client's own MeetingHud.Close() and returns them to gameplay.
					// Intentionally NOT RpcVotingComplete: resolving the vote spawns the exile
					// cutscene, which can leave clients stuck on a black screen.
					MeetingHud.Instance.RpcClose();
				}
				else
				{
					Hydra.notifications.Send("SkipMeeting", "Skip Meeting only works as the host while a meeting is running.", 10);
				}
			}
			catch { }
		}
	}
}
