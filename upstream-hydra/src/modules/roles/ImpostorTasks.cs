using HarmonyLib;

namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu PlayerControlPatches / OtherPatches, impostorTasks):
	// as host, an Impostor's task completions register, and consoles accept Impostor use locally.
	internal class ImpostorTasks : Module
	{
		public ImpostorTasks() : base("ImpostorTasks") { }

		private static ImpostorTasks Instance
		{
			get { return ModuleManager.impostorTasks; }
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CompleteTask))]
		class CompleteTask
		{
			static void Prefix(PlayerControl __instance, uint idx)
			{
				if(!Instance.Enabled || AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;
				if(__instance == null || __instance.myTasks == null) return;

				try
				{
					var task = __instance.myTasks.Find((Il2CppSystem.Predicate<PlayerTask>)(p => (int)p.Id == (int)idx));
					if(task == null || !task || task.IsComplete) return;

					try { task.Complete(); } catch { }

					GameManager gameManager = GameManager.Instance;
					if(gameManager != null) { try { gameManager.CheckTaskCompletion(); } catch { } }
				}
				catch { }
			}
		}

		// Vanilla consoles reject Impostor interaction (AllowImpostor == false), so force it true
		// while enabled. Only unlocks the prompt locally; no RPC is sent.
		[HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
		class ConsoleCanUse
		{
			static void Prefix(Console __instance)
			{
				if(!Instance.Enabled || __instance == null) return;

				PlayerControl local = PlayerControl.LocalPlayer;
				if(local != null && local.myTasks != null) __instance.AllowImpostor = true;
			}
		}

		// An Impostor sending RpcCompleteTask gets kicked by the server anticheat; only let it
		// through when we are the host with this module enabled.
		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcCompleteTask))]
		class RpcCompleteTask
		{
			static bool Prefix(PlayerControl __instance, uint idx)
			{
				if(__instance != PlayerControl.LocalPlayer) return true;
				if(PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.Data == null) return true;

				if(PlayerControl.LocalPlayer.Data.Role != null && PlayerControl.LocalPlayer.Data.Role.IsImpostor)
				{
					bool hostAllowTasks = Instance.Enabled && AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
					if(!hostAllowTasks) return false;
				}

				if(PlayerControl.LocalPlayer.myTasks == null || idx >= PlayerControl.LocalPlayer.myTasks.Count)
				{
					return false;
				}

				return true;
			}
		}
	}
}
