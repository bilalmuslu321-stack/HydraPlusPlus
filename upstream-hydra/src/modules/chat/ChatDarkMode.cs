using HarmonyLib;
using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.chat
{
	// Chat Dark Mode, ported from Hydralum (MalumMenu ChatControllerPatches ChatController_Update
	// restyle loop): repaints every chat bubble with a dark grey background and white text while
	// enabled, re-applying every half second so newly added bubbles pick it up too.
	internal class ChatDarkMode : Module, IUpdatableFeature
	{
		public ChatDarkMode() : base("ChatDarkMode") { }

		private static ChatDarkMode Instance
		{
			get { return ModuleManager.chatDarkMode; }
		}

		private float nextRecheck;

		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled || HudManager.Instance == null || HudManager.Instance.Chat == null) return;
				if(Time.unscaledTime < nextRecheck) return;
				nextRecheck = Time.unscaledTime + 0.5f;

				ChatController chat = HudManager.Instance.Chat;
				if(chat.scroller == null || chat.scroller.Inner == null) return;

				for(int i = 0; i < chat.scroller.Inner.childCount; i++)
				{
					Transform child = chat.scroller.Inner.GetChild(i);
					if(child == null) continue;
					ChatBubble bubble = child.GetComponent<ChatBubble>();
					if(bubble == null || bubble.Background == null || bubble.TextArea == null) continue;

					bubble.Background.color = new Color(0.25f, 0.25f, 0.25f, 1f);
					bubble.TextArea.color = Color.white;
				}
			}
			catch { }
		}
	}
}
