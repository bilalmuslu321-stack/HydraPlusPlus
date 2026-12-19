using HarmonyLib;
using System.Reflection;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu JudgePatches, judgeNoTasks): the Judge can overrule
	// regardless of task completion. Patched via reflection because JudgeRole is not present in
	// the game libs this project builds against; the patch is skipped if the build has no
	// JudgeRole.IsBlockedByTasks.
	internal class JudgeNoTasks : Module
	{
		public JudgeNoTasks() : base("JudgeNoTasks") { }

		private static JudgeNoTasks Instance
		{
			get { return ModuleManager.judgeNoTasks; }
		}

		[HarmonyPatch]
		class JudgeTasksPatch
		{
			private static MethodBase target;
			private static bool resolved;

			private static MethodBase ResolveTarget()
			{
				if(resolved) return target;
				resolved = true;
				System.Type judgeType = typeof(PlayerControl).Assembly.GetType("JudgeRole");
				if(judgeType == null) return null;
				target = AccessTools.Method(judgeType, "IsBlockedByTasks")
					?? AccessTools.PropertyGetter(judgeType, "IsBlockedByTasks");
				return target;
			}

			public static bool Prepare() => ResolveTarget() != null;

			public static MethodBase TargetMethod() => ResolveTarget();

			public static void Postfix(ref bool __result)
			{
				if(Instance.Enabled) __result = false;
			}
		}
	}
}
