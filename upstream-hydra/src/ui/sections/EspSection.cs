using HydraMenu.modules;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class EspSection : Section
	{
		public EspSection() : base("ESP") { }

		public override void Render()
		{
			if(PlayerControl.LocalPlayer == null)
			{
				GUILayout.Label("You are not currently in a game, these options will not work.");
			}

			GUILayout.Label("Nametags:");
			Controls.FeatureToggle(ModuleManager.seeRoles, "See Roles");
			Controls.FeatureToggle(ModuleManager.seePlayerInfo, "See Player Info");
			Controls.FeatureToggle(ModuleManager.nameTagColors, "Name Tag Colors");
			Controls.FeatureToggle(ModuleManager.showFriendCode, "See Friend Code");
			Controls.FeatureToggle(ModuleManager.killCooldownEsp, "Kill Cooldown");
			Controls.FeatureToggle(ModuleManager.gaProtectCooldownEsp, "Guardian Protect Cooldown");
			Controls.FeatureToggle(ModuleManager.advancedRoleCooldownEsp, "Advanced Role Cooldown");
			Controls.FeatureToggle(ModuleManager.seeVanishedPhantom, "See Vanished Phantom");

			GUILayout.Space(5);
			GUILayout.Label("World Overlays:");
			Controls.FeatureToggle(ModuleManager.playerTracers, "Player Tracers");
			Controls.FeatureToggle(ModuleManager.taskArrows, "Task Arrows");
			Controls.FeatureToggle(ModuleManager.ventEsp, "Vent ESP");
			Controls.FeatureToggle(ModuleManager.visionRangeEsp, "Vision Range ESP");
			Controls.FeatureToggle(ModuleManager.playerRadar, "Player Radar");
			Controls.FeatureToggle(ModuleManager.revealVotes, "Reveal Votes");

			GUILayout.Space(5);
			GUILayout.Label("HUD:");
			Controls.FeatureToggle(ModuleManager.showFps, "Show FPS");
			Controls.FeatureToggle(ModuleManager.showPing, "Show Ping");
			Controls.FeatureToggle(ModuleManager.showClock, "Show Clock");

			GUILayout.Space(5);
			GUILayout.Label("Trolling:");
			Controls.FeatureToggle(ModuleManager.schizoColors, "Schizo Colors (host)");
		}
	}
}
