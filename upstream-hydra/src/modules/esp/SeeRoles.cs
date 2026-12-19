using HydraMenu.features;

namespace HydraMenu.modules.esp
{
	// See Roles, ported from Hydralum (MalumMenu Utils.GetNameTag, seeRoles): shows each
	// player's role name above their head, coloured by the role's team colour.
	internal class SeeRoles : Module, INametagContributor
	{
		public SeeRoles() : base("SeeRoles") { }

		public string GetNametagLine(PlayerControl player)
		{
			try
			{
				if(player == null || player.Data == null || player.Data.Role == null) return "";

				string roleColor = UnityEngine.ColorUtility.ToHtmlStringRGB(player.Data.Role.TeamColor);
				string roleName = EspNametagHelper.GetRoleDisplayName(player.Data.RoleType);

				return $"<color=#{roleColor}><size=70%>{roleName}</size></color>";
			}
			catch { return ""; }
		}
	}
}
