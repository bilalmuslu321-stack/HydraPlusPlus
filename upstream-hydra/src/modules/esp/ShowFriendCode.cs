using HydraMenu.features;

namespace HydraMenu.modules.esp
{
	// See Friend Code, ported from Hydralum (MalumMenu Utils.GetFriendCodeTag): stacks each
	// player's friend code (when they have one) above their nametag, in royal blue.
	internal class ShowFriendCode : Module, INametagContributor
	{
		public ShowFriendCode() : base("ShowFriendCode") { }

		private static ShowFriendCode Instance
		{
			get { return ModuleManager.showFriendCode; }
		}

		public string GetNametagLine(PlayerControl player)
		{
			if(!Instance.Enabled || player == null || player.Data == null || string.IsNullOrEmpty(player.Data.FriendCode)) return "";

			return $"<size=55%><color=#4169E1>{player.Data.FriendCode}</color></size>";
		}
	}
}
