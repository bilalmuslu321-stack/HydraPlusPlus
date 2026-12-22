using HydraMenu.modules;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class ChatSection : Section
	{
		public ChatSection() : base("Chat") { }

		private static float FeatureWidth { get { return 240f * MainUI.scale; } }

		public override void Render()
		{
			Controls.FeatureToggle(ModuleManager.enableChat, "Enable Chat");
			Controls.FeatureToggle(ModuleManager.unlockExtraCharacters, "Unlock Extra Characters");
			Controls.FeatureToggle(ModuleManager.unlockClipboard, "Clipboard (Ctrl+C/V/X)");
			Controls.FeatureToggle(ModuleManager.unlockEosFeatures, "Unlock EOS Features (freechat etc.)");
			Controls.FeatureToggle(ModuleManager.bypassUrlBlock, "Bypass URL Block");
			Controls.FeatureToggle(ModuleManager.lowerRateLimits, "Lower Rate Limits");
			Controls.FeatureToggle(ModuleManager.chatDarkMode, "Dark Mode");

			Controls.FeatureToggle(ModuleManager.chatTimestamps, "Timestamps");
			ModuleManager.chatTimestamps.Use12Hour = GUILayout.Toggle(ModuleManager.chatTimestamps.Use12Hour, "  12-hour format");

			Controls.FeatureToggle(ModuleManager.chatExtras, "Chat Extras (tags after names)");
			ModuleManager.chatExtras.ShowTasks = GUILayout.Toggle(ModuleManager.chatExtras.ShowTasks, "  Show task progress");
			ModuleManager.chatExtras.ShowVotekickCount = GUILayout.Toggle(ModuleManager.chatExtras.ShowVotekickCount, "  Show votekick count");
			ModuleManager.chatExtras.ShowFriendCode = GUILayout.Toggle(ModuleManager.chatExtras.ShowFriendCode, "  Show friend code");

			GUILayout.Space(5);
			GUILayout.Label("Chat Spam:");
			Controls.FeatureToggle(ModuleManager.chatSpam, "Enabled");
			GUILayout.Label($"Message: {(string.IsNullOrEmpty(ModuleManager.chatSpam.Message) ? "(empty)" : ModuleManager.chatSpam.Message)}");
			// GUILayout.TextField(text) goes through the Il2CppReferenceArray<GUILayoutOption>
			// overload, which is not usable from IL2CPP ("Method unstripping failed"), so the
			// rect based GUI.TextField is used instead.
			Rect messageRect = GUILayoutUtility.GetRect(FeatureWidth, 20f * MainUI.scale);
			ModuleManager.chatSpam.Message = GUI.TextField(messageRect, ModuleManager.chatSpam.Message ?? "");
			GUILayout.Label($"Interval: {ModuleManager.chatSpam.Interval:F2}s");
			ModuleManager.chatSpam.Interval = GUILayout.HorizontalSlider(ModuleManager.chatSpam.Interval, 0.1f, 10f);
		}
	}
}
