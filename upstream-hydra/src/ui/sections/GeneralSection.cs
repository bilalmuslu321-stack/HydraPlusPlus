using HydraMenu.modules;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class GeneralSection : Section
	{
		public const string DiscordInvite = "https://discord.gg/S4CtykDc2";
		public const string OriginalHydraRepo = "https://github.com/MrDiamond64/Hydra";

		public GeneralSection() : base("General") { }

		public override void Render()
		{
			GUILayout.Label("<b>hydra menu plus cool</b>");

			GUILayout.Label("Discord:");
			GUILayout.BeginHorizontal();
			if(GUILayout.Button(DiscordInvite)) Application.OpenURL(DiscordInvite);
			if(GUILayout.Button("Copy Link", GUILayout.Width(90)))
			{
				GUIUtility.systemCopyBuffer = DiscordInvite;
				Hydra.notifications.Send("Discord", "Invite link copied to clipboard.", 5);
			}
			GUILayout.EndHorizontal();
			GUILayout.Label("Join to chat, ask for help or suggest features.");

			GUILayout.Space(5);
			GUILayout.Label("Original Hydra by MrDiamond64:");
			if(GUILayout.Button("github.com/MrDiamond64/Hydra")) Application.OpenURL(OriginalHydraRepo);
			GUILayout.Label("HydraPlusPlus is a modified fork of Hydra with 101 extra features ported from Hydralum. Some of these options can be used for cheating: keep them in private lobbies and do not ruin other players' games.");
			GUILayout.Space(5);
			GUILayout.Label("Psst: a hidden tab hides behind the tiny ? in the bottom-right corner of this window (or Ctrl+Shift+S).");

			GUILayout.Space(5);

			GUILayout.Label("Music:");
			GUILayout.Label("The music player has its own tab (Music). The folder is created automatically:");
			GUILayout.Label($"  {HydraMenu.music.MusicPlayer.Folder}");

			GUILayout.Space(5);
			Controls.FeatureToggle(ModuleManager.autoRejoinGame, "Automatically rejoin lobby after game end");
			Controls.FeatureToggle(ModuleManager.chatLogger, "Log chat messages to console");
			Controls.FeatureToggle(ModuleManager.openDoorsOnUse, "Auto-Open Doors On Use");
			Controls.FeatureToggle(ModuleManager.freeCosmetics, "Free Cosmetics (own all)");
			Controls.FeatureToggle(ModuleManager.unlockAchievements, "Unlock All Achievements");
			Controls.FeatureToggle(ModuleManager.lobbyTimerEstimate, "Lobby Close Timer Estimate");

			GUILayout.Space(8);
			GUILayout.Label("<b>Anti-Bot</b> (moved here from its own tab)");
			AntiBotSection.RenderBody();

			GUILayout.Space(8);
			if(GUILayout.Button("Clear Notifications"))
			{
				Hydra.notifications.ClearNotifications();
				Hydra.notifications.Send("Notifications", "All notifications have been cleared.", 5);
			}
		}
	}
}