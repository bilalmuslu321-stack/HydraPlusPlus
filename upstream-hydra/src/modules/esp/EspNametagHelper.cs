using AmongUs.GameOptions;

namespace HydraMenu.modules.esp
{
	// Role display-name lookup ported from Hydralum (MalumMenu Utils.GetRoleDisplayName /
	// GetBehaviourByRoleType): reads the live RoleBehaviour NiceName and falls back to readable
	// names for roles the game will not name in this context (STRMISS placeholders).
	internal static class EspNametagHelper
	{
		public static RoleBehaviour GetBehaviourByRoleType(RoleTypes roleType)
		{
			if(RoleManager.Instance == null || RoleManager.Instance.AllRoles == null) return null;

			// Plain loop (no LINQ) so this works regardless of how AllRoles is projected by Il2Cpp
			foreach(RoleBehaviour role in RoleManager.Instance.AllRoles)
			{
				if(role != null && role.Role == roleType) return role;
			}

			return null;
		}

		public static string GetRoleDisplayName(RoleTypes roleType)
		{
			try
			{
				RoleBehaviour behaviour = GetBehaviourByRoleType(roleType);
				string nice = behaviour != null ? behaviour.NiceName : null;
				if(!string.IsNullOrWhiteSpace(nice) && !nice.StartsWith("STRMISS")) return nice;
			}
			catch { }

			switch((int)roleType)
			{
				case 19: return "Judge";
				case 21: return "Influencer"; // SpiritGuide
			}

			return roleType.ToString();
		}
	}
}
