using HarmonyLib;
using System;
using System.Reflection;

namespace HydraMenu.modules.sabotage
{
	// Custom O2 Code (ported from Hydralum / Malum KeypadGamePatches).
	//
	// Every client makes up the code on the O2 note itself and checks the typed digits against its
	// own copy, so setting the code only changes what YOU see - other players still have the real
	// one. Both O2 keypads read the same task, so they show the same code.
	//
	// The patch is installed by hand (not through PatchAll) and wrapped in try/catch: if a future
	// game build renames KeypadGame.Begin, only this module stays off instead of taking the whole
	// mod's patch pass down with it.
	internal class CustomO2Code : Module
	{
		public CustomO2Code() : base("CustomO2Code") { }

		// 0-99999, shown with five digits
		public int Code { get; set; } = 69420;

		private static Harmony harmony;
		private static bool patchFailed;

		protected override void OnEnable()
		{
			base.OnEnable();
			Install();
		}

		protected override void OnDisable()
		{
			Remove();
		}

		public static bool PatchWorking
		{
			get { return harmony != null && !patchFailed; }
		}

		public static void RandomizeCode()
		{
			if(Hydra.modules == null) return;

			ModuleManager.customO2Code.Code = new Random().Next(0, 100000);
		}

		private static void Install()
		{
			if(harmony != null || patchFailed) return;

			try
			{
				MethodBase target = null;

				foreach(MethodInfo method in typeof(KeypadGame).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
				{
					if(method.Name != "Begin") continue;
					if(method.GetParameters().Length != 1) continue;

					target = method;
					break;
				}

				if(target == null)
				{
					patchFailed = true;
					Hydra.Log?.LogWarning("[CustomO2Code] KeypadGame.Begin(PlayerTask) was not found, module disabled.");
					return;
				}

				MethodInfo prefix = typeof(CustomO2Code).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
				if(prefix == null)
				{
					patchFailed = true;
					return;
				}

				harmony = new Harmony("hydraplusplus.customo2");
				harmony.Patch(target, new HarmonyMethod(prefix));
			}
			catch(Exception exception)
			{
				patchFailed = true;
				Hydra.Log?.LogWarning($"[CustomO2Code] patch failed: {exception.Message}");
				harmony = null;
			}
		}

		private static void Remove()
		{
			try
			{
				if(harmony == null) return;

				harmony.UnpatchSelf();
			}
			catch { }
			finally
			{
				harmony = null;
			}
		}

		private static void Prefix(PlayerTask __0)
		{
			try
			{
				if(__0 == null) return;

				NoOxyTask task = __0.TryCast<NoOxyTask>();
				if(task == null) return;

				task.targetNumber = ModuleManager.customO2Code.Code;
			}
			catch { }
		}
	}
}
