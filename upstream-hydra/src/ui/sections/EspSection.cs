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

			// Visibility diagnostics: the frame counter proves the overlay pass runs, and the error
			// line names the feature that threw (one bad feature used to kill every overlay after it)
			string overlayError = EspRenderer.LastError.Length == 0 ? "none" : EspRenderer.LastError;
			GUILayout.Label($"<color=#9a9a9a>Overlay pass: {EspRenderer.Frames} frames · last error: {overlayError}</color>");
			EspRenderer.OverlayTest = GUILayout.Toggle(EspRenderer.OverlayTest, "Overlay test rectangle (top-left)");

			GUILayout.Space(5);
			GUILayout.Label("Box ESP:");
			Controls.FeatureToggle(ModuleManager.boxEsp, "Box ESP (rectangle around players)");
			ModuleManager.boxEsp.ShowName = GUILayout.Toggle(ModuleManager.boxEsp.ShowName, "  Show name above box");
			ModuleManager.boxEsp.ShowDead = GUILayout.Toggle(ModuleManager.boxEsp.ShowDead, "  Include dead players");
			ModuleManager.boxEsp.UseRoleColor = GUILayout.Toggle(ModuleManager.boxEsp.UseRoleColor, "  Role colours (red = impostor)");
			GUILayout.Label($"  Thickness: {ModuleManager.boxEsp.Thickness:F1}");
			ModuleManager.boxEsp.Thickness = Mathf.Round(GUILayout.HorizontalSlider(ModuleManager.boxEsp.Thickness, 1f, 4f) * 10f) / 10f;

			GUILayout.Space(5);
			GUILayout.Label("Radar:");
			Controls.FeatureToggle(ModuleManager.playerRadar, "Player Radar (bottom-left panel)");
			ModuleManager.playerRadar.RightClickTeleport = GUILayout.Toggle(ModuleManager.playerRadar.RightClickTeleport, "  Right-click to teleport");
			ModuleManager.playerRadar.PositionLocked = GUILayout.Toggle(ModuleManager.playerRadar.PositionLocked, "  Position locked (off = drag with left mouse)");
			ModuleManager.playerRadar.ShowBorder = GUILayout.Toggle(ModuleManager.playerRadar.ShowBorder, "  Show border");
			ModuleManager.playerRadar.ShowIcons = GUILayout.Toggle(ModuleManager.playerRadar.ShowIcons, "  Role icons instead of dots");
			ModuleManager.playerRadar.HideDuringMeetings = GUILayout.Toggle(ModuleManager.playerRadar.HideDuringMeetings, "  Hide during meetings");
			ModuleManager.playerRadar.ShowBodies = GUILayout.Toggle(ModuleManager.playerRadar.ShowBodies, "  Show dead bodies");
			ModuleManager.playerRadar.ShowMap = GUILayout.Toggle(ModuleManager.playerRadar.ShowMap, "  Draw the real ship map");
			ModuleManager.playerRadar.WholeMap = GUILayout.Toggle(ModuleManager.playerRadar.WholeMap, "  Whole map (off = follow me circle)");
			ModuleManager.playerRadar.ShowNames = GUILayout.Toggle(ModuleManager.playerRadar.ShowNames, "  Show names next to dots");
			GUILayout.Label($"  Size: {ModuleManager.playerRadar.Size}px, range: {ModuleManager.playerRadar.Range:F0}u");
			ModuleManager.playerRadar.Size = Mathf.RoundToInt(GUILayout.HorizontalSlider(ModuleManager.playerRadar.Size, 60, 400));
			ModuleManager.playerRadar.Range = Mathf.Round(GUILayout.HorizontalSlider(ModuleManager.playerRadar.Range, 10f, 120f));
			if(GUILayout.Button("Reset radar position")) 
			{
				ModuleManager.playerRadar.OffsetX = 12;
				ModuleManager.playerRadar.OffsetY = 12;
			}

			GUILayout.Space(5);
			GUILayout.Label("Target HUD (closest players):");
			Controls.FeatureToggle(ModuleManager.targetHud, "Target HUD (top-left panel)");
			ModuleManager.targetHud.ShowLevel = GUILayout.Toggle(ModuleManager.targetHud.ShowLevel, "  Show level");
			ModuleManager.targetHud.ShowRole = GUILayout.Toggle(ModuleManager.targetHud.ShowRole, "  Show role");
			ModuleManager.targetHud.ShowPlatform = GUILayout.Toggle(ModuleManager.targetHud.ShowPlatform, "  Show platform");
			ModuleManager.targetHud.ShowFriendCode = GUILayout.Toggle(ModuleManager.targetHud.ShowFriendCode, "  Show friend code");
			ModuleManager.targetHud.ShowDead = GUILayout.Toggle(ModuleManager.targetHud.ShowDead, "  Mark dead players");
			ModuleManager.targetHud.HideDuringMeetings = GUILayout.Toggle(ModuleManager.targetHud.HideDuringMeetings, "  Hide during meetings");
			GUILayout.Label($"  Rows: {ModuleManager.targetHud.MaxRows}, range: {ModuleManager.targetHud.MaxDistance:F0}u, font: {ModuleManager.targetHud.FontSize}");
			ModuleManager.targetHud.MaxRows = Mathf.RoundToInt(GUILayout.HorizontalSlider(ModuleManager.targetHud.MaxRows, 1, 12));
			ModuleManager.targetHud.MaxDistance = Mathf.Round(GUILayout.HorizontalSlider(ModuleManager.targetHud.MaxDistance, 5f, 60f));
			ModuleManager.targetHud.FontSize = Mathf.RoundToInt(GUILayout.HorizontalSlider(ModuleManager.targetHud.FontSize, 9, 22));

			GUILayout.Space(5);
			GUILayout.Label("Replay:");
			Controls.FeatureToggle(ModuleManager.replayRecorder, "Replay panel (trails of where players went)");
			GUILayout.Label($"  Last {ModuleManager.replayRecorder.Seconds}s, panel {ModuleManager.replayRecorder.PanelSize}px");
			ModuleManager.replayRecorder.Seconds = Mathf.RoundToInt(GUILayout.HorizontalSlider(ModuleManager.replayRecorder.Seconds, 5, 30));
			ModuleManager.replayRecorder.PanelSize = Mathf.RoundToInt(GUILayout.HorizontalSlider(ModuleManager.replayRecorder.PanelSize, 140, 380));
			ModuleManager.replayRecorder.ClearAfterMeeting = GUILayout.Toggle(ModuleManager.replayRecorder.ClearAfterMeeting, "  Clear after meetings");
			ModuleManager.replayRecorder.HideDuringMeetings = GUILayout.Toggle(ModuleManager.replayRecorder.HideDuringMeetings, "  Hide during meetings");
			ModuleManager.replayRecorder.ShowGhosts = GUILayout.Toggle(ModuleManager.replayRecorder.ShowGhosts, "  Track dead players");
			ModuleManager.replayRecorder.UseRoleColor = GUILayout.Toggle(ModuleManager.replayRecorder.UseRoleColor, "  Red trails for impostors");
			if(GUILayout.Button("Clear replay")) ModuleManager.replayRecorder.Clear();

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
