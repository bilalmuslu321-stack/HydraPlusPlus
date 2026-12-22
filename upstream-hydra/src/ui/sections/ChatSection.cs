using HydraMenu.modules;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class ChatSection : Section
	{
		public ChatSection() : base("Chat") { }

		private static bool editing;

		private static void MessageInput()
		{
			Rect rect = GUILayoutUtility.GetRect(240f * MainUI.scale, 22f * MainUI.scale);

			GUI.Box(rect, GUIContent.none);

			string text = ModuleManager.chatSpam.Message ?? "";

			GUIStyle style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, richText = false };
			GUI.Label(new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height), text, style);

			if(editing)
			{
				// Simple caret
				GUI.Label(new Rect(rect.x + 6f + style.CalcSize(new GUIContent(text)).x, rect.y, 2f, rect.height), "|");
			}

			GUILayout.Label(editing ? "  typing... (Enter/Esc to stop)" : "  click the box to type");

			Event currentEvent = Event.current;
			if(currentEvent == null) return;

			if(currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition))
			{
				editing = !editing;
				currentEvent.Use();

				return;
			}

			if(!editing || currentEvent.type != EventType.KeyDown) return;

			if(currentEvent.keyCode == KeyCode.Backspace)
			{
				if(text.Length > 0) ModuleManager.chatSpam.Message = text.Substring(0, text.Length - 1);

				currentEvent.Use();
			}
			else if(currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.KeypadEnter || currentEvent.keyCode == KeyCode.Escape)
			{
				editing = false;
				currentEvent.Use();
			}
			else if(currentEvent.character >= ' ')
			{
				ModuleManager.chatSpam.Message = text + currentEvent.character;
				currentEvent.Use();
			}
		}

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
			// Every Unity text field overload ends up in GUI.DoTextField, which cannot be called
			// from IL2CPP here ("Method unstripping failed" -> unbalanced GUIClips -> the rest of
			// the menu breaks), so this is a small hand-written input box.
			MessageInput();
			GUILayout.Label($"Interval: {ModuleManager.chatSpam.Interval:F2}s");
			ModuleManager.chatSpam.Interval = GUILayout.HorizontalSlider(ModuleManager.chatSpam.Interval, 0.1f, 10f);
		}
	}
}
