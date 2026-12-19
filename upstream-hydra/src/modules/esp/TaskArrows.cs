using HarmonyLib;
using System.Linq;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Task Arrows, ported from Hydralum (MalumMenu ArrowHandler + NormalPlayerTaskPatches):
	// keeps an arrow on each of the local player's incomplete tasks, including the special
	// step-0 console targeting and the Airship upload task. Arrows follow the game's own
	// ArrowBehaviour; when the module is off the vanilla step-0 hiding applies again.
	internal class TaskArrows : Module
	{
		public TaskArrows() : base("TaskArrows") { }

		private static TaskArrows Instance
		{
			get { return ModuleManager.taskArrows; }
		}

		private static GameObject cachedArrowTemplate;

		private static bool IsOwnedAndIncomplete(NormalPlayerTask task)
		{
			if(task.Owner == null || !task.Owner.AmOwner) return false;
			return !task.IsComplete;
		}

		// Searches through task prefabs in ShipStatus to cache first arrow GameObject found
		private static void CacheArrowFromShipStatus()
		{
			if(cachedArrowTemplate != null || ShipStatus.Instance == null) return;

			NormalPlayerTask[][] allTasksArrays = new NormalPlayerTask[][]
			{
				ShipStatus.Instance.CommonTasks,
				ShipStatus.Instance.LongTasks,
				ShipStatus.Instance.ShortTasks
			};

			foreach(var tasks in allTasksArrays)
			{
				if(tasks == null) continue;
				foreach(var task in tasks)
				{
					if(task != null && task.Arrow != null)
					{
						cachedArrowTemplate = task.Arrow.gameObject;
						return;
					}
				}
			}
		}

		private static ArrowBehaviour CreateArrowForTask(NormalPlayerTask task)
		{
			if(task == null) return null;

			CacheArrowFromShipStatus();
			if(cachedArrowTemplate == null) return null;

			// Parent the arrow to the task so it is destroyed with the task
			GameObject arrowObj = Object.Instantiate(cachedArrowTemplate, task.transform, false);

			return arrowObj != null ? arrowObj.GetComponent<ArrowBehaviour>() : null;
		}

		private static void EnsureArrowExists(NormalPlayerTask task)
		{
			if(task == null || !IsOwnedAndIncomplete(task) || task.Arrow != null) return;

			task.Arrow = CreateArrowForTask(task);
		}

		// Some tasks like ReplaceParts have logic that assumes taskStep > 0
		private static bool NeedsSpecialTarget(NormalPlayerTask task)
		{
			return task.TaskType == TaskTypes.AlignEngineOutput || task.TaskType == TaskTypes.ReplaceParts
				|| task.TaskType == TaskTypes.RoastMarshmallow || task.TaskType == TaskTypes.StartFans
				|| task.TaskType == TaskTypes.PickUpTowels;
		}

		private static void SetArrowTarget(NormalPlayerTask task, Console targetConsole)
		{
			if(targetConsole == null) return;

			task.Arrow.target = targetConsole.transform.position;
			task.StartAt = targetConsole.Room;
		}

		private static void SetArrowTargetForSpecialTasks(NormalPlayerTask task)
		{
			if(task.Arrow == null) return;

			switch(task.TaskType)
			{
				case TaskTypes.AlignEngineOutput when task.TaskStep == 0:
				{
					Il2CppSystem.Collections.Generic.List<Console> consoles = task.FindConsoles();
					if(consoles != null && consoles.Count > 0)
					{
						SetArrowTarget(task, consoles[0]);
					}
					break;
				}
				case TaskTypes.ReplaceParts when task.taskStep == 0:
				{
					Il2CppSystem.Collections.Generic.List<Console> consoles = NormalPlayerTask.PickRandomConsoles(0, TaskTypes.ReplaceParts);
					if(consoles != null && consoles.Count > 0 && task.Data != null && task.Data.Length > 0)
					{
						Console firstConsole = consoles.ToArray().FirstOrDefault(c => c.ConsoleId == task.Data[0]);
						SetArrowTarget(task, firstConsole);
					}
					break;
				}
				case TaskTypes.RoastMarshmallow when task.taskStep == 0:
				{
					Il2CppSystem.Collections.Generic.List<Console> consoles = NormalPlayerTask.PickRandomConsoles(0, TaskTypes.RoastMarshmallow);
					if(consoles != null && consoles.Count > 0 && task.Data != null && task.Data.Length > 0)
					{
						Console firstConsole = consoles.ToArray().FirstOrDefault(c => c.ConsoleId == task.Data[0]);
						SetArrowTarget(task, firstConsole);
					}
					break;
				}
				case TaskTypes.StartFans when task.taskStep == 0:
				{
					Console targetConsole = task.FindSpecialConsole((Il2CppSystem.Func<Console, bool>)((Console c) => task.ValidConsole(c) && c.ConsoleId == 0));
					SetArrowTarget(task, targetConsole);
					break;
				}
				case TaskTypes.PickUpTowels when task.TaskStep == 0:
				{
					Console targetConsole = task.FindSpecialConsole((Il2CppSystem.Func<Console, bool>)((Console c) => task.ValidConsole(c)));
					SetArrowTarget(task, targetConsole);
					break;
				}
			}
		}

		[HarmonyPatch(typeof(NormalPlayerTask), nameof(NormalPlayerTask.Initialize))]
		class TaskInitialize
		{
			static void Postfix(NormalPlayerTask __instance)
			{
				// Airship UploadData uses an Arrows[] array instead of the inherited Arrow field
				if(__instance.TaskType == TaskTypes.UploadData && Utilities.GetCurrentMap() == MapNames.Airship)
				{
					if(__instance.taskStep == 0)
					{
						AirshipUploadTask airshipTask = __instance.GetComponent<AirshipUploadTask>();
						if(airshipTask != null && airshipTask.Arrows != null)
						{
							Il2CppSystem.Collections.Generic.List<Vector3> consolePositions = airshipTask.FindValidConsolesPositions();
							if(consolePositions != null)
							{
								for(int i = 0; i < consolePositions.Count && i < airshipTask.Arrows.Length; i++)
								{
									if(airshipTask.Arrows[i] != null)
									{
										airshipTask.Arrows[i].target = consolePositions[i];
									}
								}

								airshipTask.LocationDirty = true;
							}
						}

						return;
					}
				}

				// Arrow creation runs regardless of the toggle (as in Hydralum): visibility is
				// governed by the FixedUpdate patch, and creating here lets arrows appear the
				// moment the module is enabled mid-task.
				EnsureArrowExists(__instance);
				if(!NeedsSpecialTarget(__instance))
				{
					__instance.UpdateArrowAndLocation();
				}
				else if(IsOwnedAndIncomplete(__instance))
				{
					SetArrowTargetForSpecialTasks(__instance);
				}
			}
		}

		[HarmonyPatch(typeof(NormalPlayerTask), nameof(NormalPlayerTask.FixedUpdate))]
		class TaskFixedUpdate
		{
			static void Postfix(NormalPlayerTask __instance)
			{
				if(__instance.Arrow == null) return;

				if(!Instance.Enabled)
				{
					// Hide arrows if taskStep == 0 (vanilla behavior)
					if(__instance.taskStep == 0)
					{
						__instance.Arrow.gameObject.SetActive(false);
					}

					return;
				}

				if(IsOwnedAndIncomplete(__instance))
				{
					if(NeedsSpecialTarget(__instance))
					{
						SetArrowTargetForSpecialTasks(__instance);
					}

					__instance.Arrow.gameObject.SetActive(true);
				}
			}
		}

		// AirshipUploadTask overrides NormalPlayerTask.FixedUpdate, so it needs its own patch
		[HarmonyPatch(typeof(AirshipUploadTask), nameof(AirshipUploadTask.FixedUpdate))]
		class AirshipUploadFixedUpdate
		{
			static void Postfix(AirshipUploadTask __instance)
			{
				if(__instance.Arrows == null) return;

				if(!Instance.Enabled)
				{
					if(__instance.taskStep != 0) return;

					foreach(var arrow in __instance.Arrows)
					{
						arrow.gameObject.SetActive(false);
					}

					return;
				}

				Il2CppSystem.Collections.Generic.List<Vector3> consolePositions = __instance.FindValidConsolesPositions();
				int validCount = consolePositions != null ? consolePositions.Count : 0;

				for(int i = 0; i < __instance.Arrows.Length; i++)
				{
					if(__instance.Arrows[i] != null && __instance.Arrows[i].gameObject != null)
					{
						__instance.Arrows[i].gameObject.SetActive(i < validCount && __instance.Owner != null && __instance.Owner.AmOwner);
					}
				}
			}
		}
	}
}
