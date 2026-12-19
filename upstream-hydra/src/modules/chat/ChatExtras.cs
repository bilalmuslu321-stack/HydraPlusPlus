using HarmonyLib;

namespace HydraMenu.modules.chat
{
	// Chat Extras, ported from Hydralum (MalumMenu Utils.GetChatExtras): appends extra tags after
	// each player's name INSIDE chat bubbles - task progress (green), votekick count (orange) and
	// friend code (royal blue). Role / Level / Platform / HOST are intentionally not duplicated
	// here (the ESP tab's See Roles / See Player Info cover those on the world nametag).
	internal class ChatExtras : Module
	{
		public ChatExtras() : base("ChatExtras") { }

		private static ChatExtras Instance
		{
			get { return ModuleManager.chatExtras; }
		}

		public bool ShowTasks { get; set; } = true;
		public bool ShowVotekickCount { get; set; } = true;
		public bool ShowFriendCode { get; set; } = false;

		public string GetExtras(NetworkedPlayerInfo playerInfo)
		{
			if(!Instance.Enabled || playerInfo == null) return "";

			string extras = "";
			try
			{
				if(Instance.ShowTasks)
				{
					int totalTasks = 0;
					int compTasks = 0;
					var tasks = playerInfo.Tasks;
					if(tasks != null)
					{
						for(int i = 0; i < tasks.Count; i++)
						{
							totalTasks++;
							if(tasks[i] != null && tasks[i].Complete) compTasks++;
						}
					}
					extras += $" <size=65%><color=#00FF00>Tasks:{compTasks}/{totalTasks}</color></size>";
				}

				if(Instance.ShowVotekickCount)
				{
					int vkCount = 0;
					if(VoteBanSystem.Instance != null && VoteBanSystem.Instance.Votes != null
						&& VoteBanSystem.Instance.Votes.ContainsKey(playerInfo.ClientId))
					{
						vkCount = VoteBanSystem.Instance.Votes[playerInfo.ClientId].Count;
					}
					extras += $" <size=65%><color=#FFA500>VK:{vkCount}/3</color></size>";
				}

				if(Instance.ShowFriendCode && !string.IsNullOrEmpty(playerInfo.FriendCode))
				{
					extras += $" <size=65%><color=#4169E1>{playerInfo.FriendCode}</color></size>";
				}
			}
			catch { }

			return extras;
		}

		// SetChatBubbleName runs once per bubble (re)assignment, so a single postfix append is stable
		[HarmonyPatch(typeof(ChatController), nameof(ChatController.SetChatBubbleName))]
		class SetChatBubbleNamePatch
		{
			// Read args positionally (__args) so this keeps working regardless of the game's
			// parameter names for SetChatBubbleName
			static void Postfix(object[] __args)
			{
				try
				{
					if(!Instance.Enabled || __args == null || __args.Length < 2) return;

					ChatBubble bubble = __args[0] as ChatBubble;
					NetworkedPlayerInfo playerInfo = __args[1] as NetworkedPlayerInfo;

					if(bubble == null || bubble.NameText == null) return;

					string extras = Instance.GetExtras(playerInfo);
					if(!string.IsNullOrEmpty(extras)) bubble.NameText.text += extras;
				}
				catch { }
			}
		}
	}
}
