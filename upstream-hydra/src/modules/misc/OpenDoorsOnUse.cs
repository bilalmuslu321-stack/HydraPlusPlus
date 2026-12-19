using HarmonyLib;

namespace HydraMenu.modules.misc
{
	// Auto-Open Doors On Use, ported from Hydralum (MalumMenu OtherPatches DoorBreakerGame /
	// DoorCardSwipeGame / MushroomDoorSabotageMinigame): interacting with any door console opens
	// it instantly instead of running the minigame.
	internal class OpenDoorsOnUse : Module
	{
		public OpenDoorsOnUse() : base("OpenDoorsOnUse") { }

		private static OpenDoorsOnUse Instance
		{
			get { return ModuleManager.openDoorsOnUse; }
		}

		[HarmonyPatch(typeof(DoorBreakerGame), nameof(DoorBreakerGame.Start))]
		class DoorBreakerPatch
		{
			static bool Prefix(DoorBreakerGame __instance)
			{
				if(!Instance.Enabled) return true;

				OpenNow(__instance.MyDoor, () => __instance.Close());
				return false;
			}
		}

		[HarmonyPatch(typeof(DoorCardSwipeGame), nameof(DoorCardSwipeGame.Begin))]
		class DoorCardSwipePatch
		{
			static bool Prefix(DoorCardSwipeGame __instance)
			{
				if(!Instance.Enabled) return true;

				OpenNow(__instance.MyDoor, () => __instance.Close());
				return false;
			}
		}

		[HarmonyPatch(typeof(MushroomDoorSabotageMinigame), nameof(MushroomDoorSabotageMinigame.Begin))]
		class MushroomDoorPatch
		{
			static bool Prefix(MushroomDoorSabotageMinigame __instance)
			{
				if(!Instance.Enabled) return true;

				__instance.FixDoorAndCloseMinigame();
				return false;
			}
		}

		private static void OpenNow(OpenableDoor door, System.Action close)
		{
			try
			{
				if(door != null)
				{
					Sabotage.UnlockDoor(door);
					door.SetDoorway(true);
				}
			}
			catch { }

			try { close?.Invoke(); } catch { }
		}
	}
}
