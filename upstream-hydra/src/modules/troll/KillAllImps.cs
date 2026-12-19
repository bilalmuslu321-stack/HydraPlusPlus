using HydraMenu.network;
using System;

namespace HydraMenu.modules.troll
{
	// Kill All Impostors, ported from Hydralum (MalumMenu MalumCheats.KillAllImpsCheat): kills every
	// IMPOSTOR by sending a successful MurderPlayer RPC, leaving crewmates alive. One-shot: fires
	// when enabled. Host-only when the anticheat is present.
	internal class KillAllImps : Module
	{
		public KillAllImps() : base("KillAllImps") { }

		private static KillAllImps Instance
		{
			get { return ModuleManager.killAllImps; }
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			try
			{
				if(ShipStatus.Instance == null || PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null)
				{
					Hydra.notifications.Send("KillAllImps", "Killing in lobby is disabled for being too buggy.", 10);
					return;
				}

				if(Utilities.IsAnticheatPresent() && !AmongUsClient.Instance.AmHost)
				{
					Hydra.notifications.Send("KillAllImps", "This feature can only be used if you are the host of the lobby.");
					return;
				}

				int packingLimit = AmongUsClient.Instance.GetMaxMessagePackingLimit();
				BatchedMessage batch = new BatchedMessage();
				int killed = 0;

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null || player.Data == null || player == PlayerControl.LocalPlayer) continue;

					RoleBehaviour role = player.Data.Role;
					if(role == null || role.TeamType != RoleTeamTypes.Impostor) continue;

					if(batch.msgCount >= packingLimit)
					{
						batch.FinishBatch();
						batch = new BatchedMessage();
					}

					batch.QueueMurderPlayer(PlayerControl.LocalPlayer, player, MurderResultFlags.Succeeded);
					killed++;
				}

				batch.FinishBatch();
				Hydra.notifications.Send("KillAllImps", killed > 0 ? $"Murdered {killed} impostor(s)." : "No living impostors found.");
			}
			catch(Exception e)
			{
				Hydra.Log.LogError($"KillAllImps failed: {e}");
			}
		}
	}
}
