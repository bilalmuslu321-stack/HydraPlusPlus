using HarmonyLib;

namespace HydraMenu.modules.sabotage
{
	// Vote During Discussion, ported from Hydralum (MalumMenu MeetingHudPatches): lets you cast
	// your vote before the discussion timer ends. Select temporarily pushes the discussion timer
	// past any setting, Confirm moves the meeting state on to NotVoted so the vote is actually
	// sent, and Update keeps the state machine consistent so voting still begins normally.
	internal class VoteDuringDiscussion : Module
	{
		public VoteDuringDiscussion() : base("VoteDuringDiscussion") { }

		private static VoteDuringDiscussion Instance
		{
			get { return ModuleManager.voteDuringDiscussion; }
		}

		[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Select))]
		class SelectPatch
		{
			static void Prefix(MeetingHud __instance, out float __state)
			{
				__state = float.NaN;
				if(!Instance.Enabled || __instance == null) return;
				__state = __instance.discussionTimer;
				__instance.discussionTimer = 100000f; // past any Discussion Time setting
			}

			static void Postfix(MeetingHud __instance, float __state)
			{
				if(!float.IsNaN(__state) && __instance != null) __instance.discussionTimer = __state;
			}
		}

		// Confirm only sends the vote when the meeting is already in the voting stage (NotVoted);
		// during Discussion it just closes the confirm buttons. Moving the state on to NotVoted
		// first lets Confirm mark the vote as cast and send it to the host as usual.
		[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Confirm))]
		class ConfirmPatch
		{
			// Set when we voted during discussion in this meeting; cleared by MeetingHud.Start
			// and once voting begins.
			public static bool votedEarly;

			static void Prefix(MeetingHud __instance)
			{
				if(!Instance.Enabled || __instance == null) return;
				if(__instance.state == MeetingHud.MeetingStates.Discussion)
				{
					__instance.state = MeetingHud.MeetingStates.NotVoted;
					votedEarly = true;
				}
			}
		}

		// After an early vote the state is Voted, so MeetingHud.Update never runs its "discussion
		// is over" step. While discussion would still be running, Update sees the state as
		// Discussion again and runs that step itself when the timer ends; afterwards the state
		// goes back to Voted, so you still can't vote twice.
		[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
		class UpdatePatch
		{
			static void Prefix(MeetingHud __instance, out bool __state)
			{
				__state = false;
				if(!ConfirmPatch.votedEarly || __instance == null) return;
				if(__instance.state != MeetingHud.MeetingStates.Voted) return;
				__instance.state = MeetingHud.MeetingStates.Discussion;
				__state = true;
			}

			static void Postfix(MeetingHud __instance, bool __state)
			{
				if(!__state || __instance == null) return;
				if(__instance.state == MeetingHud.MeetingStates.NotVoted)
				{
					ConfirmPatch.votedEarly = false; // the voting stage has begun
					__instance.state = MeetingHud.MeetingStates.Voted;
				}
				else if(__instance.state == MeetingHud.MeetingStates.Discussion)
				{
					__instance.state = MeetingHud.MeetingStates.Voted;
				}
				// Anything else (Results / Proceeding) was set by the game during this Update
			}
		}

		[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
		class MeetingStart
		{
			static void Postfix()
			{
				ConfirmPatch.votedEarly = false;
			}
		}
	}
}
