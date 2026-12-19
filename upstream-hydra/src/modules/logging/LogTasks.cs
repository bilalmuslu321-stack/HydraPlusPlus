using HarmonyLib;

namespace HydraMenu.modules.logging
{
	// Logs task completions sent by the local player (port of Hydralum's Malum "Log Tasks").
	internal class LogTasks : Module
	{
		public LogTasks() : base("LogTasks") { }

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcCompleteTask))]
		class RpcCompleteTask
		{
			static void Prefix(PlayerControl __instance, uint idx)
			{
				if(!ModuleManager.logTasks.Enabled) return;
				if(__instance != PlayerControl.LocalPlayer) return;

				Hydra.Log.LogInfo($"[LogTasks] Completing task {idx}");
			}
		}
	}
}
