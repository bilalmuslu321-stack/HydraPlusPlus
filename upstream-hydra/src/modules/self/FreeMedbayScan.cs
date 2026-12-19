using HarmonyLib;

namespace HydraMenu.modules.self
{
	// Free Medbay Scan, ported from Hydralum (MalumMenu OtherPatches, enableMedScan): lets the
	// local player start a medbay scan without owning the SubmitScan task. The system update is
	// only let through when an uncompleted SubmitScan task actually exists, and Impostors never
	// send it (the server anticheat kicks Impostors for Medbay system updates).
	internal class FreeMedbayScan : Module
	{
		public FreeMedbayScan() : base("FreeMedbayScan") { }

		private static FreeMedbayScan Instance
		{
			get { return ModuleManager.freeMedbayScan; }
		}

		[HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
		class ConsoleCanUse
		{
			static void Postfix(Console __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
			{
				if(!Instance.Enabled) return;
				if(PlayerControl.LocalPlayer == null || pc != PlayerControl.LocalPlayer.Data) return;
				if(PlayerControl.LocalPlayer.Data.IsDead) return;
				if(__instance == null || __instance.TaskTypes == null) return;

				bool isMedScan = false;
				for(int i = 0; i < __instance.TaskTypes.Length; i++)
				{
					if(__instance.TaskTypes[i] == TaskTypes.SubmitScan)
					{
						isMedScan = true;
						break;
					}
				}

				if(!isMedScan) return;

				canUse = true;
				couldUse = true;
				__result = 0f;
			}
		}

		// Block the faked scan RPC when we have no real uncompleted SubmitScan task
		[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.RpcUpdateSystem), typeof(SystemTypes), typeof(byte))]
		class RpcUpdateSystem
		{
			static bool Prefix(SystemTypes systemType, byte amount)
			{
				if(!Instance.Enabled) return true;
				if(PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.Data == null) return true;
				if(systemType != SystemTypes.MedBay) return true;

				// Block if Impostor (anticheat immediately kicks Impostors sending system updates for Medbay)
				if(PlayerControl.LocalPlayer.Data.Role != null && PlayerControl.LocalPlayer.Data.Role.IsImpostor)
				{
					return false;
				}

				bool hasRealTask = false;
				if(PlayerControl.LocalPlayer.myTasks != null)
				{
					for(int i = 0; i < PlayerControl.LocalPlayer.myTasks.Count; i++)
					{
						PlayerTask task = PlayerControl.LocalPlayer.myTasks[i];
						if(task != null && task.TaskType == TaskTypes.SubmitScan && !task.IsComplete)
						{
							hasRealTask = true;
							break;
						}
					}
				}

				return hasRealTask;
			}
		}
	}
}
