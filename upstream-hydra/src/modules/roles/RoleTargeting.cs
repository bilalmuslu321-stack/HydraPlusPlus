using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HydraMenu.modules.roles
{
	// Target-selection helpers ported from MalumMenu's Utils.GetPlayersSortedByDistance /
	// Utils.IsValidTarget (Hydralum, GPL-3.0). Used by the role reach and kill-target modules.
	internal static class RoleTargeting
	{
		public static float GetDistanceBetween(PlayerControl source, PlayerControl target)
		{
			Vector2 vector = target.GetTruePosition() - source.GetTruePosition();
			return vector.magnitude;
		}

		// All players ordered from closest to farthest, from LocalPlayer by default
		public static List<PlayerControl> GetPlayersSortedByDistance(PlayerControl source = null)
		{
			if(source == null)
			{
				source = PlayerControl.LocalPlayer;
			}

			List<PlayerControl> outputList = new List<PlayerControl>();

			var allPlayers = GameData.Instance?.AllPlayers;
			if(allPlayers != null)
			{
				foreach(var playerInfo in allPlayers)
				{
					if(playerInfo != null && playerInfo.Object != null)
					{
						outputList.Add(playerInfo.Object);
					}
				}
			}

			if(source != null)
			{
				outputList = outputList.OrderBy(target => GetDistanceBetween(source, target)).ToList();
			}

			return outputList;
		}

		// Whether a player can be targeted by a kill-style ability. When allowInvalid is set
		// (Kill Anyone) the dead/vent/moving-platform/CanBeKilled requirements are skipped.
		public static bool IsValidKillTarget(NetworkedPlayerInfo target, bool allowInvalid)
		{
			if(target == null || target.Disconnected || target.Object == null || target.Role == null || PlayerControl.LocalPlayer == null)
				return false;

			if(target.PlayerId == PlayerControl.LocalPlayer.PlayerId || !target.Object.Visible)
				return false;

			bool fullRequirements = !target.IsDead && !target.Object.inVent && !target.Object.inMovingPlat && target.Role.CanBeKilled;

			return allowInvalid ? true : fullRequirements;
		}
	}
}
