using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.chat
{
	// Chat Spam, ported from Hydralum (MalumMenu ChatSender): repeatedly sends Message every
	// Interval seconds (clamped to 0.0001-60) using the same low-level send as the URL-bypass
	// path. Fires immediately when enabled, then repeats.
	internal class ChatSpam : Module, IUpdatableFeature
	{
		public ChatSpam() : base("ChatSpam") { }

		private static ChatSpam Instance
		{
			get { return ModuleManager.chatSpam; }
		}

		public string Message { get; set; } = "";
		public float Interval { get; set; } = 1f;

		private float lastSendTime = -999f;

		public void OnUpdate()
		{
			if(!Instance.Enabled || string.IsNullOrWhiteSpace(Message))
			{
				lastSendTime = -999f; // reset so re-enabling fires at once
				return;
			}

			float interval = Mathf.Clamp(Interval, 0.0001f, 60f);
			if(lastSendTime < 0f || Time.time - lastSendTime >= interval)
			{
				try
				{
					PlayerControl local = PlayerControl.LocalPlayer;
					if(local != null) local.RpcSendChat(Message);
				}
				catch { }

				lastSendTime = Time.time;
			}
		}

		protected override void OnDisable()
		{
			lastSendTime = -999f;
		}
	}
}
