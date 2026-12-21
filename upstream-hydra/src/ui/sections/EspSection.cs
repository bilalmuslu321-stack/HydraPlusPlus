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
			GUILayout.Label("  Draw tracers to:");
			ModuleManager.playerTracers.Crew = GUILayout.Toggle(ModuleManager.playerTracers.Crew, "    Crewmates");
			ModuleManager.playerTracers.Impostors = GUILayout.Toggle(ModuleManager.playerTracers.Impostors, "    Impostors");
			ModuleManager.playerTracers.Ghosts = GUILayout.Toggle(ModuleManager.playerTracers.Ghosts, "    Ghosts");
			ModuleManager.playerTracers.Bodies = GUILayout.Toggle(ModuleManager.playerTracers.Bodies, "    Dead bodies");
			ModuleManager.playerTracers.ColorBased = GUILayout.Toggle(ModuleManager.playerTracers.ColorBased, "    Use player colours");
			ModuleManager.playerTracers.DistanceBased = GUILayout.Toggle(ModuleManager.playerTracers.DistanceBased, "    Colour by distance");
			ModuleManager.playerTracers.HideInLobby = GUILayout.Toggle(ModuleManager.playerTracers.HideInLobby, "    Hide in lobby");
			GUILayout.Label($"  Tracer width: {ModuleManager.playerTracers.LineWidth:F2}");
			ModuleManager.playerTracers.LineWidth = Mathf.Round(GUILayout.HorizontalSlider(ModuleManager.playerTracers.LineWidth, 0.02f, 0.3f) * 100f) / 100f;
			Controls.FeatureToggle(ModuleManager.taskArrows, "Task Arrows");
			Controls.FeatureToggle(ModuleManager.ventEsp, "Vent ESP");
			Controls.FeatureToggle(ModuleManager.visionRangeEsp, "Vision Range ESP");
			Controls.FeatureToggle(ModuleManager.playerRadar, "Player Radar");
			Controls.FeatureToggle(ModuleManager.revealVotes, "Reveal Votes");

			GUILayout.Space(5);
			GUILayout.Label("Dead Bodies:");
			Controls.FeatureToggle(ModuleManager.bodyEsp, "Dead Body ESP (bodies only)");
			ModuleManager.bodyEsp.ShowName = GUILayout.Toggle(ModuleManager.bodyEsp.ShowName, "  Show victim name");
			ModuleManager.bodyEsp.ShowDistance = GUILayout.Toggle(ModuleManager.bodyEsp.ShowDistance, "  Show distance");

			GUILayout.Space(5);
			GUILayout.Label("HUD:");
			Controls.FeatureToggle(ModuleManager.showFps, "Show FPS");
			Controls.FeatureToggle(ModuleManager.showPing, "Show Ping");
			Controls.FeatureToggle(ModuleManager.showClock, "Show Clock");
			Controls.FeatureToggle(ModuleManager.extraHud, "Extra HUD (bottom-right)");
			ModuleManager.extraHud.ShowCoordinates = GUILayout.Toggle(ModuleManager.extraHud.ShowCoordinates, "  Show coordinates");
			ModuleManager.extraHud.ShowSpeed = GUILayout.Toggle(ModuleManager.extraHud.ShowSpeed, "  Show speed");
			ModuleManager.extraHud.ShowPlayerCounts = GUILayout.Toggle(ModuleManager.extraHud.ShowPlayerCounts, "  Show player counts");
			ModuleManager.extraHud.ShowMapName = GUILayout.Toggle(ModuleManager.extraHud.ShowMapName, "  Show map name");
			GUILayout.Label($"  Font size: {ModuleManager.extraHud.FontSize}");
			ModuleManager.extraHud.FontSize = (int)GUILayout.HorizontalSlider(ModuleManager.extraHud.FontSize, 10, 26);

			GUILayout.Space(5);
			GUILayout.Label("Trolling:");
			Controls.FeatureToggle(ModuleManager.schizoColors, "Schizo Colors (host)");
		}
	}
}
