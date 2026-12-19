using HarmonyLib;
using System;

namespace HydraMenu.modules.spoofer
{
	// Spoof April Fools Date, ported from Hydralum (MalumMenu EOSManagerPatches): spoofs the
	// server time to April 1st, 7:01 AM UTC so April Fools content stays enabled year-round.
	internal class SpoofAprilFoolsDate : Module
	{
		public SpoofAprilFoolsDate() : base("SpoofAprilFoolsDate") { }

		private static SpoofAprilFoolsDate Instance
		{
			get { return ModuleManager.spoofAprilFoolsDate; }
		}

		[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.HasServerTimestamp), MethodType.Getter)]
		class HasServerTimestampPatch
		{
			static void Postfix(ref bool __result)
			{
				if(Instance.Enabled) __result = true;
			}
		}

		[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.ApproximateServerTime), MethodType.Getter)]
		class ApproximateServerTimePatch
		{
			static void Postfix(ref Il2CppSystem.DateTime __result)
			{
				if(!Instance.Enabled) return;

				DateTime managedDate = new DateTime(DateTime.UtcNow.Year, 4, 1, 7, 1, 0, DateTimeKind.Utc);
				__result = new Il2CppSystem.DateTime(managedDate.Ticks);
			}
		}
	}
}
