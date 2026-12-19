using HydraMenu.network;
using System;

namespace HydraMenu.modules.troll
{
	// Kill All Crew, ported from Hydralum (MalumMenu MalumCheats.KillAllCrewCheat): kills every
	// CREWMATE by sending a successful MurderPlayer RPC, leaving impostors alive. One-shot: fires
	// when enabled (unlike the Host tab's "Kill Everyone", which murders every player).
	// MurderPlayer is host-only when the anticheat is present, so this requires being host then.
	internal class KillAllCrew : Module
	{
		public KillAllCrew() : base("KillAllCrew") { }

		private static KillAllCrew Instance
		{
			get { return ModuleManager.killAllCrew; }
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			try
			{
				if(ShipStatus.Instance == null || PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null)
				{
					Hydra.notifications.Send("KillAllCrew", "Killing in lobby is disabled for being too buggy.", 10);
					return;
				}

				if(Utilities.IsAnticheatPresent() && !AmongUsClient.Instance.AmHost)
				{
					Hydra.notifications.Send("KillAllCrew", "This feature can only be used if you are the host of the lobby.");
					return;
				}

				int packingLimit = AmongUsClient.Instance.GetMaxMessagePackingLimit();
				BatchedMessage batch = new BatchedMessage();
				int killed = 0;

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null || player.Data == null || player == PlayerControl.LocalPlayer) continue;

					RoleBehaviour role = player.Data.Role;
					if(role == null || role.TeamType != RoleTeamTypes.Crewmate) continue;

					if(batch.msgCount >= packingLimit)
					{
						batch.FinishBatch();
						batch = new BatchedMessage();
					}

					batch.QueueMurderPlayer(PlayerControl.LocalPlayer, player, MurderResultFlags.Succeeded);
					killed++;
				}

				batch.FinishBatch();
				Hydra.notifications.Send("KillAllCrew", killed > 0 ? $"Murdered {killed} crewmate(s)." : "No living crewmates found.");
			}
			catch(Exception e)
			{
				Hydra.Log.LogError($"KillAllCrew failed: {e}");
			}
		}
	}
}
