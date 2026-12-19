using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu MalumJudge, judgeImmune): cancels an overrule verdict that
	// would exile the local player. Client-side only; it edits the VotingComplete this client applies.
	internal class JudgeImmune : Module
	{
		public JudgeImmune() : base("JudgeImmune") { }

		private static JudgeImmune Instance
		{
			get { return ModuleManager.judgeImmune; }
		}

		[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.VotingComplete))]
		class VotingComplete
		{
			static void Prefix(ref NetworkedPlayerInfo exiled, ref bool wasOverruled)
			{
				if(!Instance.Enabled) return;

				if(wasOverruled && exiled != null && PlayerControl.LocalPlayer != null
					&& exiled.PlayerId == PlayerControl.LocalPlayer.PlayerId)
				{
					exiled = null;
					wasOverruled = false;
				}
			}
		}
	}
}
