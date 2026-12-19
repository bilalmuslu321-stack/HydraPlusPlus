namespace HydraMenu.modules.logging
{
	// Logs guardian-angel protections (port of Hydralum's Malum "Log Guardian Protect").
	internal class LogGuardianProtect : Module
	{
		public LogGuardianProtect() : base("LogGuardianProtect") { }

		private static LogGuardianProtect Instance
		{
			get { return ModuleManager.logGuardianProtect; }
		}

		[HarmonyLib.HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.ProtectPlayer))]
		class ProtectPlayerPatch
		{
			static void Postfix(PlayerControl __instance, PlayerControl target)
			{
				if(!Instance.Enabled) return;

				string guardian = __instance != null && __instance.Data != null ? __instance.Data.PlayerName : "unknown";
				string protectedName = target != null && target.Data != null ? target.Data.PlayerName : "unknown";
				Hydra.Log.LogInfo($"[LogGuardianProtect] {guardian} protected {protectedName}");
			}
		}
	}
}
