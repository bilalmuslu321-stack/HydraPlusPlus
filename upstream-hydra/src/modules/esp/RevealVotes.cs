using HarmonyLib;

namespace HydraMenu.modules.esp
{
	// Reveal Votes, ported from Hydralum (MalumMenu LogicOptionsPatches, revealVotes): forces
	// anonymous votes off on this client so the meeting shows who voted for whom.
	internal class RevealVotes : Module
	{
		public RevealVotes() : base("RevealVotes") { }

		private static RevealVotes Instance
		{
			get { return ModuleManager.revealVotes; }
		}

		[HarmonyPatch(typeof(LogicOptions), nameof(LogicOptions.GetAnonymousVotes))]
		class GetAnonymousVotes
		{
			static void Postfix(ref bool __result)
			{
				if(Instance.Enabled) __result = false;
			}
		}

		[HarmonyPatch(typeof(LogicOptionsNormal), nameof(LogicOptionsNormal.GetAnonymousVotes))]
		class GetAnonymousVotesNormal
		{
			static void Postfix(ref bool __result)
			{
				if(Instance.Enabled) __result = false;
			}
		}
	}
}
