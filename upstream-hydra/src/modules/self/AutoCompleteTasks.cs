using HydraMenu.features;
using AmongUs.GameOptions;
using InnerNet;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Auto Complete Tasks, ported from Hydralum (MalumMenu MalumCheats.CompleteMyTasksCheat):
	// after Delay seconds of game time, completes one incomplete task every Interval seconds.
	// Optionally skipped while the task bar is in Always mode so completions stay invisible.
	internal class AutoCompleteTasks : Module, IUpdatableFeature
	{
		public AutoCompleteTasks() : base("AutoCompleteTasks") { }

		private static AutoCompleteTasks Instance
		{
			get { return ModuleManager.autoCompleteTasks; }
		}

		public float Delay { get; set; } = 10f;
		public float Interval { get; set; } = 10f;
		public bool SkipWhenTaskBarAlways { get; set; } = false;

		private float lastCompleteTime;

		public void OnUpdate()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.Data == null || MeetingHud.Instance != null) return;
				if(AmongUsClient.Instance == null || AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started) return;

				if(SkipWhenTaskBarAlways && GameOptionsManager.Instance != null && GameOptionsManager.Instance.CurrentGameOptions != null)
				{
					if(GameOptionsManager.Instance.CurrentGameOptions.GetInt(Int32OptionNames.TaskBarMode) == 0)
					{
						return;
					}
				}

				float gameTimeElapsed = Time.time - GameData.TimeGameStarted;
				if(gameTimeElapsed < Delay) return;
				if(Time.time - lastCompleteTime < Interval) return;

				if(local.myTasks == null) return;
				foreach(PlayerTask task in local.myTasks)
				{
					if(task == null || task.IsComplete) continue;

					local.RpcCompleteTask(task.Id);
					lastCompleteTime = Time.time;
					break; // Only complete one task at a time
				}
			}
			catch { }
		}
	}
}
