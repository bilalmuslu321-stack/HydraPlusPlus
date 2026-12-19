using HydraMenu.features;
using HydraMenu.network;
using Hazel;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Schizo Colors, ported from Hydralum (Hydra SchizoColorsRoutine, as a toggle module): when
	// switched on, every player is shown a DIFFERENT, random color on each OTHER client
	// (addressed per receiving client), so nobody sees the real colors and no two clients agree.
	// The scramble is applied ONCE on enable - there is nothing to maintain - and it never
	// touches the host's authoritative colors, so disabling broadcasts the real colors back.
	// Host-authoritative: vanilla clients obey; it no-ops as a non-host.
	internal class SchizoColors : Module, IUpdatableFeature
	{
		public SchizoColors() : base("SchizoColors") { }

		private static SchizoColors Instance
		{
			get { return ModuleManager.schizoColors; }
		}

		private bool appliedOnce;
		private readonly System.Random rnd = new System.Random();

		public void OnUpdate()
		{
			if(!Instance.Enabled) return;
			TryApplyScramble();
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			if(PlayerControl.LocalPlayer == null)
			{
				Hydra.notifications.Send("SchizoColors", "Schizo Colors can only be used inside of a game.", 10);
				Enabled = false;
				return;
			}

			if(Utilities.IsAnticheatPresent() && (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost))
			{
				Hydra.notifications.Send("SchizoColors", "Schizo Colors can only be used if you are the host of the lobby.", 10);
				Enabled = false;
				return;
			}

			appliedOnce = false;
		}

		protected override void OnDisable()
		{
			// Put everyone's real colors back for all clients
			RestoreColors();
		}

		public void TryApplyScramble()
		{
			if(appliedOnce) return;
			if(AmongUsClient.Instance == null || PlayerControl.AllPlayerControls == null) return;

			appliedOnce = true;

			foreach(PlayerControl receiver in PlayerControl.AllPlayerControls)
			{
				if(receiver == null || receiver.Data == null) continue;

				int receiverClientId = AmongUsClient.Instance.GetClientIdFromCharacter(receiver);

				foreach(PlayerControl pc in PlayerControl.AllPlayerControls)
				{
					if(pc == null || pc.Data == null) continue;

					byte color = (byte)rnd.Next(0, 18);

					// Same wire format as BatchedMessage.QueueSetColor (Data.NetId + color),
					// addressed to one receiver at a time so each client applies a different table
					MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(pc.NetId, (byte)RpcCalls.SetColor, SendOption.Reliable, receiverClientId);
					writer.Write(pc.Data.NetId);
					writer.Write(color);
					AmongUsClient.Instance.FinishRpcImmediately(writer);
				}
			}
		}

		// Broadcast every player's REAL color (still held in authoritative GameData) to everyone
		private void RestoreColors()
		{
			if(!appliedOnce) return;
			appliedOnce = false;

			try
			{
				if(AmongUsClient.Instance == null || PlayerControl.LocalPlayer == null || PlayerControl.AllPlayerControls == null) return;

				int packingLimit = AmongUsClient.Instance.GetMaxMessagePackingLimit();
				BatchedMessage batch = new BatchedMessage();

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null || player.Data == null || player.Data.DefaultOutfit == null) continue;

					if(batch.msgCount >= packingLimit)
					{
						batch.FinishBatch();
						batch = new BatchedMessage();
					}

					batch.QueueSetColor(player, (byte)player.Data.DefaultOutfit.ColorId);
				}

				batch.FinishBatch();
			}
			catch { }
		}
	}
}
