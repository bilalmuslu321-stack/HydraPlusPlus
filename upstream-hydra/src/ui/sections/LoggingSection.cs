using HydraMenu.modules;
using HydraMenu.modules.chat;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class LoggingSection : Section
	{
		public LoggingSection() : base("Logging") { }

		public override void Render()
		{
			GUILayout.Label("Event Log (BepInEx console / LogOutput.log):");
			Controls.FeatureToggle(ModuleManager.logJoins, "Player Joins");
			Controls.FeatureToggle(ModuleManager.logDisconnects, "Player Disconnects");
			Controls.FeatureToggle(ModuleManager.logDeaths, "Deaths");
			Controls.FeatureToggle(ModuleManager.logMeetings, "Meetings");
			Controls.FeatureToggle(ModuleManager.logVotes, "Votes");
			Controls.FeatureToggle(ModuleManager.logVotekicks, "Votekicks");
			Controls.FeatureToggle(ModuleManager.logShapeshifts, "Shapeshifts");
			Controls.FeatureToggle(ModuleManager.logVents, "Vent Enter/Exit");
			Controls.FeatureToggle(ModuleManager.logSabotages, "Sabotages");
			Controls.FeatureToggle(ModuleManager.logTasks, "Task Completions");
			Controls.FeatureToggle(ModuleManager.logGameState, "Game State Changes");
			Controls.FeatureToggle(ModuleManager.logGuardianProtect, "Guardian Protections");

			GUILayout.Space(5);
			GUILayout.Label("Chat Log (record to file):");
			Controls.FeatureToggle(ModuleManager.recordChat, "Record Chat");
			ModuleManager.recordChat.IncludeTimestamp = GUILayout.Toggle(ModuleManager.recordChat.IncludeTimestamp, "  Timestamp");
			ModuleManager.recordChat.IncludeDeadTag = GUILayout.Toggle(ModuleManager.recordChat.IncludeDeadTag, "  [DEAD] tag");
			ModuleManager.recordChat.IncludeColor = GUILayout.Toggle(ModuleManager.recordChat.IncludeColor, "  Color name");
			ModuleManager.recordChat.IncludeRole = GUILayout.Toggle(ModuleManager.recordChat.IncludeRole, "  Role");
			ModuleManager.recordChat.IncludeLevel = GUILayout.Toggle(ModuleManager.recordChat.IncludeLevel, "  Level");
			ModuleManager.recordChat.IncludeTasks = GUILayout.Toggle(ModuleManager.recordChat.IncludeTasks, "  Tasks");
			ModuleManager.recordChat.IncludeFriendCode = GUILayout.Toggle(ModuleManager.recordChat.IncludeFriendCode, "  Friend code");

			GUILayout.Label($"Recorded messages: {RecordChat.Count}");
			GUILayout.BeginHorizontal();
			if(GUILayout.Button("Export Chat Log"))
			{
				string path = RecordChat.ExportToFile();
				Hydra.notifications.Send("RecordChat", path != null ? $"Exported to {path}" : "Nothing to export (or export failed).", 10);
			}
			if(GUILayout.Button("Clear Chat Log"))
			{
				RecordChat.Clear();
				Hydra.notifications.Send("RecordChat", "Chat log cleared.", 5);
			}
			GUILayout.EndHorizontal();
		}
	}
}
