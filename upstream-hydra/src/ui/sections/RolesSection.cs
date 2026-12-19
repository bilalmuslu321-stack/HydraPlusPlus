using AmongUs.GameOptions;
using HydraMenu.modules;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class RolesSection : Section
	{
		public RolesSection() : base("Roles") { }

		private RoleTypes selectedRole = RoleTypes.Crewmate;

		public override void Render()
		{
			Controls.FeatureToggle(ModuleManager.ventAsCrewmate, "Vent As Crewmate");
			Controls.FeatureToggle(ModuleManager.moveInVents, "Move In Vents");

			ModuleManager.unlockSabotageButton.SabotageAsCrewmate = GUILayout.Toggle(ModuleManager.unlockSabotageButton.SabotageAsCrewmate, "Sabotage As Crewmate");
			ModuleManager.unlockSabotageButton.SabotageInVents = GUILayout.Toggle(ModuleManager.unlockSabotageButton.SabotageInVents, "Allow Sabotaging In Vents As Imposter");
			Controls.FeatureToggle(ModuleManager.noSabotageCooldown, "No Sabotage Cooldown");

			Controls.FeatureToggle(ModuleManager.noPhantomAnimation, "No Phantom Animation");
			Controls.FeatureToggle(ModuleManager.noShapeshiftAnimation, "No Shapeshift Animation");
			Controls.FeatureToggle(ModuleManager.fakeShapeshiftBubble, "Fake Shapeshift Bubble");

			GUILayout.Space(5);
			GUILayout.Label("Role Tweaks:");
			Controls.FeatureToggle(ModuleManager.endlessBattery, "Endless Battery");
			Controls.FeatureToggle(ModuleManager.endlessShapeshiftDuration, "Endless Shapeshift Duration");
			Controls.FeatureToggle(ModuleManager.endlessTracking, "Endless Tracking");
			Controls.FeatureToggle(ModuleManager.endlessVentTime, "Endless Vent Time");
			Controls.FeatureToggle(ModuleManager.ignoreImpostorTargets, "Ignore Impostor Targets");
			Controls.FeatureToggle(ModuleManager.impostorTasks, "Impostor Tasks (do consoles)");
			Controls.FeatureToggle(ModuleManager.infiniteMessageRange, "Infinite Message Range");
			Controls.FeatureToggle(ModuleManager.infiniteProtectRange, "Infinite Protect Range");
			Controls.FeatureToggle(ModuleManager.interrogateReach, "Interrogate Reach");
			Controls.FeatureToggle(ModuleManager.judgeImmune, "Judge Immune (can't be judged)");
			Controls.FeatureToggle(ModuleManager.judgeNoTasks, "Judge: Skip Task Phase");
			Controls.FeatureToggle(ModuleManager.killAnyone, "Kill Anyone");
			Controls.FeatureToggle(ModuleManager.killReach, "Kill Reach");
			Controls.FeatureToggle(ModuleManager.noInterrogateCooldown, "No Interrogate Cooldown");
			Controls.FeatureToggle(ModuleManager.noProtectCooldown, "No Protect Cooldown");
			Controls.FeatureToggle(ModuleManager.noShapeshiftCooldown, "No Shapeshift Cooldown");
			Controls.FeatureToggle(ModuleManager.noTrackingCooldown, "No Tracking Cooldown");
			Controls.FeatureToggle(ModuleManager.noTrackingDelay, "No Tracking Delay");
			Controls.FeatureToggle(ModuleManager.noVentCooldown, "No Vent Cooldown");
			Controls.FeatureToggle(ModuleManager.noVitalsCooldown, "No Vitals Cooldown");
			Controls.FeatureToggle(ModuleManager.phantomVanish, "Phantom Vanish");
			Controls.FeatureToggle(ModuleManager.showTasksMenu, "Show Tasks Menu (Tab)");
			Controls.FeatureToggle(ModuleManager.trackReach, "Track Reach");
			GUILayout.Space(5);
			GUILayout.Label($"No Kill Checks:");
			Controls.FeatureToggle(ModuleManager.noKillChecks, "Enabled");
			ModuleManager.noKillChecks.KillOtherImpostors = GUILayout.Toggle(ModuleManager.noKillChecks.KillOtherImpostors, "Kill Other Impostors");
			ModuleManager.noKillChecks.KillAsPhantom = GUILayout.Toggle(ModuleManager.noKillChecks.KillAsPhantom, "Kill While Vanished");
			ModuleManager.noKillChecks.KillVentedPlayers = GUILayout.Toggle(ModuleManager.noKillChecks.KillVentedPlayers, "Kill Players In Vents (Host-only)");
			ModuleManager.noKillChecks.KillGhosts = GUILayout.Toggle(ModuleManager.noKillChecks.KillGhosts, "Kill Ghosts (Host-only)");
			ModuleManager.noKillChecks.NoKillCooldown = GUILayout.Toggle(ModuleManager.noKillChecks.NoKillCooldown, "No Kill Cooldown (Host-only)");

			GUILayout.Label($"Change role to: {selectedRole}");
			GUILayout.BeginHorizontal();
			selectedRole = Controls.HorizontalRoleSlider(selectedRole);

			if(GUILayout.Button("Apply Role" + (AmongUsClient.Instance.AmHost ? "" : " (Local)")))
			{
				UpdateRole(selectedRole);
			}

			GUILayout.EndHorizontal();
		}

		public static void UpdateRole(RoleTypes role)
		{
			Hydra.Log.LogInfo($"Updating role to {role}");

			bool isGhost = RoleManager.IsGhostRole(role);

			// When a player turns into the ghost, the PlayerControl::CoSetRole function hides the report button. This function then calls the RoleManager::SetRole function we call here
			// This means when we are changing between normal or ghost roles, the report button will not properly be added/removed, so we have to reimplement it here
			// We also cannot use PlayerControl::CoSetRole directly as it prevents in-game roles being overriden by non-ghosts ones (we could just patch it and disable overriding, however a blackout occurs when the game starts)
			HudManager.Instance.ReportButton.gameObject.SetActive(!isGhost);

			RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, role);

			if(AmongUsClient.Instance.AmHost)
			{
				Hydra.Log.LogInfo("Since we are host, we can send the SetRole RPC to sync the new role to the server");
				PlayerControl.LocalPlayer.RpcSetRole(role, true);
			}

			Hydra.notifications.Send("Update Role", $"Your role has been updated to {role}.");
		}
	}
}