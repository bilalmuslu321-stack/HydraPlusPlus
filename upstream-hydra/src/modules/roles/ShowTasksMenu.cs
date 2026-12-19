using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.roles
{
	// Show Tasks Menu, ported from Hydralum (MalumMenu TasksUI): a floating window listing the
	// local player's tasks and their completion state. Labels only; drawn on repaint.
	internal class ShowTasksMenu : Module, IEspFeature
	{
		public ShowTasksMenu() : base("ShowTasksMenu") { }

		public void RenderEsp()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.Data == null || local.myTasks == null) return;

				int count = Mathf.Min(local.myTasks.Count, 64);
				float x = Screen.width - 320f;
				float y = 80f;
				float height = 30f + count * 22f;

				GUI.Box(new Rect(x, y, 300f, height), "Tasks");

				float row = y + 26f;
				for(int i = 0; i < count; i++)
				{
					PlayerTask task = local.myTasks[i];
					if(task == null) continue;

					string status = task.IsComplete ? "[x]" : "[ ]";
					GUI.Label(new Rect(x + 10f, row, 280f, 20f), $"{status} {task.TaskType}");
					row += 22f;
				}
			}
			catch { }
		}
	}
}
