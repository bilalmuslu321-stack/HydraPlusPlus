using HydraMenu.modules;
using HydraMenu.modules.sabotage;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class SabotageSection : Section
	{
		public SabotageSection() : base("Sabotage") { }

		public override void Render()
		{
			if(ShipStatus.Instance == null)
			{
				GUILayout.Label("You are not currently in a game, or the game has not started yet. These options will not work.");
			}

			Sabotage.UpdateSystemsDirectly = GUILayout.Toggle(Sabotage.UpdateSystemsDirectly, "Update Sabotage Systems Directly");

			Dictionary<string, SystemTypes> sabotages = Sabotage.GetSabotages();
			Dictionary<string, SystemTypes> doors = Sabotage.GetDoors();

			GUILayout.BeginHorizontal();
			if(GUILayout.Button("Sabotage All"))
			{
				Sabotage.SabotageAll();
				Hydra.notifications.Send("Sabotage", "All sabotages have been enabled.", 5);
			}

			if(GUILayout.Button("Close All Doors"))
			{
				Sabotage.LockAll();
				Hydra.notifications.Send("Sabotage", "All doors have been closed.", 5);
			}
			GUILayout.EndHorizontal();

			GUILayout.BeginHorizontal();
			if(GUILayout.Button("Fix All Sabotages"))
			{
				Sabotage.FixAllSabotages();
				Hydra.notifications.Send("Sabotage", "All sabotages have been repaired.", 5);
			}

			if(GUILayout.Button("Unlock All Doors"))
			{
				if(Sabotage.CanUnlockDoors())
				{
					Sabotage.UnlockAll();
					Hydra.notifications.Send("Sabotage", "All doors have been unlocked.", 5);
				}
				else
				{
					Hydra.notifications.Send("Sabotage", "The map you are currently on does not support unlocking doors.", 10);
				}
			}
			GUILayout.EndHorizontal();

			GUILayout.Space(5);
			GUILayout.Label("Sabotages:");
			foreach(var (key, value) in sabotages)
			{
				if(GUILayout.Button(key))
				{
					HandleSabotage(value);
				}
			}

			GUILayout.Label("Close Doors:");
			if(doors.Count == 0)
			{
				GUILayout.Label("This map has no doors that can be closed.");
			}
			else
			{
				Controls.DrawButtonCell(doors, HandleCloseDoor, 2);
			}

			GUILayout.Space(5);
			GUILayout.Label("Sabotage Toggles:");
			Controls.FeatureToggle(ModuleManager.voteDuringDiscussion, "Vote During Discussion");
			Controls.FeatureToggle(ModuleManager.unfixableLights, "Unfixable Lights");
			Controls.FeatureToggle(ModuleManager.unfixableComms, "Unfixable Comms");
			Controls.FeatureToggle(ModuleManager.autoMovingSwitches, "Auto Moving Switches (lights never fixed)");
			Controls.FeatureToggle(ModuleManager.autoFixCriticalSabotages, "Auto-Fix Critical Sabotages");
			Controls.FeatureToggle(ModuleManager.autoFixSabotages, "Auto Fix Sabotages (all)");
			GUILayout.Label($"  Reaction delay: {ModuleManager.autoFixSabotages.ReactionDelay:F1}s");
			ModuleManager.autoFixSabotages.ReactionDelay = Mathf.Round(GUILayout.HorizontalSlider(ModuleManager.autoFixSabotages.ReactionDelay, 0.1f, 5f) * 10f) / 10f;
			ModuleManager.autoFixSabotages.FixCriticalOnly = GUILayout.Toggle(ModuleManager.autoFixSabotages.FixCriticalOnly, "  Only reactor/oxygen");
			ModuleManager.autoFixSabotages.UnlockDoors = GUILayout.Toggle(ModuleManager.autoFixSabotages.UnlockDoors, "  Also unlock doors");
			ModuleManager.autoFixSabotages.Notify = GUILayout.Toggle(ModuleManager.autoFixSabotages.Notify, "  Notify when repairing");

			Controls.FeatureToggle(ModuleManager.ghostRepair, "Fix sabotages while dead (ghost repair)");
			ModuleManager.ghostRepair.OnlyWhenDead = GUILayout.Toggle(ModuleManager.ghostRepair.OnlyWhenDead, "  Only while dead");
			ModuleManager.ghostRepair.Notify = GUILayout.Toggle(ModuleManager.ghostRepair.Notify, "  Notify when repairing");
			GUILayout.Label($"  Delay: {ModuleManager.ghostRepair.Delay:F1}s");
			ModuleManager.ghostRepair.Delay = Mathf.Round(GUILayout.HorizontalSlider(ModuleManager.ghostRepair.Delay, 0.2f, 5f) * 10f) / 10f;

			GUILayout.Space(5);
			GUILayout.Label("Custom O2 code (only you see it):");
			Controls.FeatureToggle(ModuleManager.customO2Code, "Custom O2 code");
			GUILayout.Label($"  Code: {ModuleManager.customO2Code.Code:D5}");
			ModuleManager.customO2Code.Code = Mathf.RoundToInt(GUILayout.HorizontalSlider(ModuleManager.customO2Code.Code, 0f, 99999f));
			GUILayout.BeginHorizontal();
			if(GUILayout.Button("12345")) ModuleManager.customO2Code.Code = 12345;
			if(GUILayout.Button("00000")) ModuleManager.customO2Code.Code = 0;
			if(GUILayout.Button("Random")) CustomO2Code.RandomizeCode();
			GUILayout.EndHorizontal();
			Controls.FeatureToggle(ModuleManager.customSabotageTimer, "Custom Sabotage Timer (host)");
			GUILayout.Label($"  Timer: {ModuleManager.customSabotageTimer.Seconds:F0}s");
			ModuleManager.customSabotageTimer.Seconds = GUILayout.HorizontalSlider(ModuleManager.customSabotageTimer.Seconds, 5f, 120f);
			Controls.FeatureToggle(ModuleManager.ventRange, "Vent Interaction Range");
			GUILayout.Label($"  Range multiplier: {ModuleManager.ventRange.Multiplier:F1}x");
			ModuleManager.ventRange.Multiplier = GUILayout.HorizontalSlider(ModuleManager.ventRange.Multiplier, 1f, 10f);
		}

		private void HandleSabotage(SystemTypes system)
		{
			if(PlayerControl.LocalPlayer == null)
			{
				Hydra.notifications.Send("Sabotage", "This option can only be used inside of a game.");
				return;
			}

			if(ShipStatus.Instance == null)
			{
				Hydra.notifications.Send("Sabotage", "There must be an instance of ShipStatus for this feature to work.");
				return;
			}

			Event currentEvent = Event.current;

			if(currentEvent.button == 0)
			{
				Sabotage.SabotageSystem(system);
				Hydra.notifications.Send("Sabotage", $"{system} has been sabotaged.", 5);
			}
			else if(currentEvent.button == 1)
			{
				Sabotage.FixSabotage(system);
				Hydra.notifications.Send("Sabotage", $"{system} has been fixed.", 5);
			}
		}

		private void HandleCloseDoor(SystemTypes door)
		{
			if(PlayerControl.LocalPlayer == null)
			{
				Hydra.notifications.Send("Sabotage", "This option can only be used inside of a game.");
				return;
			}

			if(ShipStatus.Instance == null)
			{
				Hydra.notifications.Send("Sabotage", "There must be an instance of ShipStatus for this feature to work.");
				return;
			}

			Event currentEvent = Event.current;

			if(currentEvent.button == 0)
			{
				Sabotage.LockDoor(door);
				return;
			}

			if(!Sabotage.CanUnlockDoors())
			{
				Hydra.notifications.Send("Sabotage", "You can only unlock doors if you are the host or if the map is Polus, Airship, or Fungle.");
				return;
			}

			Sabotage.UnlockDoor(door);
		}
	}
}