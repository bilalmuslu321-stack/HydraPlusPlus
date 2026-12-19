using HydraMenu.assets;
using HydraMenu.features;
using InnerNet;

namespace HydraMenu.modules.esp
{
	// See Player Info, ported from Hydralum (MalumMenu Utils.GetNameTag, seePlayerInfo): shows
	// host marker, level and platform above each player's head.
	internal class SeePlayerInfo : Module, INametagContributor
	{
		public SeePlayerInfo() : base("SeePlayerInfo") { }

		public string GetNametagLine(PlayerControl player)
		{
			try
			{
				if(player == null || player.Data == null) return "";

				string hostString = "";
				int level = (int)player.Data.PlayerLevel + 1;
				string platform = "Unknown";

				if(AmongUsClient.Instance != null)
				{
					ClientData client = AmongUsClient.Instance.GetClientFromPlayerInfo(player.Data);
					ClientData host = AmongUsClient.Instance.GetHost();
					if(client != null && host != null && client == host) hostString = "Host - ";

					if(client != null && client.PlatformData != null)
					{
						try { platform = GameAssets.GetPlatformName(client.PlatformData.Platform); } catch { }
					}
				}

				return $"<size=70%><color=#fb0>{hostString}Lv:{level} - {platform}</color></size>";
			}
			catch { return ""; }
		}
	}
}
