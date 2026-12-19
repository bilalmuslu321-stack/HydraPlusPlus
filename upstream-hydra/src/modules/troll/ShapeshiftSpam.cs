using HydraMenu.features;
using HydraMenu.network;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Shapeshift Spam, ported from Hydralum (Hydra ShapeshiftSpam routine, as a toggle module):
	// the local player keeps shapeshifting into different random players, with no animation.
	// Never the same look twice in a row. Host only: asking the host this fast as a non-host
	// Shapeshifter gets you kicked, so the shapeshift ratelimit bypass is switched on while
	// this runs and put back how it was afterwards.
	internal class ShapeshiftSpam : Module, IUpdatableFeature
	{
		public ShapeshiftSpam() : base("ShapeshiftSpam") { }

		private static ShapeshiftSpam Instance
		{
			get { return ModuleManager.shapeshiftSpam; }
		}

		private const float DELAY = 0.1f;
		// One shapeshift per tick keeps the message rate at ~10/s, well under the "Hacking" kick threshold
		private float timeElapsed;
		private int lastTargetId = -1;
		private bool turnedOnBypass;

		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled) return;

				if(PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null || ShipStatus.Instance == null) return;
				if(!AmongUsClient.Instance.AmHost)
				{
					Instance.Enabled = false;
					return;
				}
				// The game turns everyone back for meetings anyway
				if(MeetingHud.Instance != null || ExileController.Instance != null) return;

				timeElapsed += Time.deltaTime;
				if(timeElapsed < DELAY) return;
				timeElapsed = 0f;

				PlayerControl local = PlayerControl.LocalPlayer;
				if(local.inVent || local.Data == null || local.Data.IsDead) return;

				PlayerControl target = RandomPlayer(local, lastTargetId);
				if(target == null) return;

				BatchedMessage batch = new BatchedMessage();
				batch.QueueShapeshift(local, target, false);
				batch.FinishBatch();

				lastTargetId = target.PlayerId;
			}
			catch { }
		}

		// A random living player other than `local`, preferring someone other than `excludeId`
		private static PlayerControl RandomPlayer(PlayerControl local, int excludeId)
		{
			PlayerControl fallback = null;
			PlayerControl preferred = null;

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player.Data == null || player.Data.Disconnected || player.Data.IsDead) continue;
				if(player == local) continue;

				if(player.PlayerId != excludeId) preferred = player;
				fallback = player;
			}

			return preferred != null ? preferred : fallback;
		}

		private void OnDisconnect()
		{
			Enabled = false;
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			if(PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null || ShipStatus.Instance == null)
			{
				Hydra.notifications.Send("ShapeshiftSpam", "Shapeshift Spam can only be used once the game has started.", 10);
				Enabled = false;
				return;
			}

			if(!AmongUsClient.Instance.AmHost)
			{
				Hydra.notifications.Send("ShapeshiftSpam", "Shapeshift Spam only works when you are the host.", 10);
				Enabled = false;
				return;
			}

			// The server enforces the Shapeshifter cooldown even on the host; the ratelimit bypass
			// makes the server see a 0s cooldown, so switch it on while this runs
			if(!ModuleManager.bypassShapeshiftRatelimits.Enabled)
			{
				ModuleManager.bypassShapeshiftRatelimits.Enabled = true;
				turnedOnBypass = true;
			}

			timeElapsed = DELAY; // first shapeshift right away
			lastTargetId = -1;
			EventCoordinator.OnDisconnect += OnDisconnect;
		}

		protected override void OnDisable()
		{
			EventCoordinator.OnDisconnect -= OnDisconnect;

			// Turn the local player back into themselves if we shifted them
			try
			{
				if(turnedOnBypass && AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost && PlayerControl.LocalPlayer != null)
				{
					BatchedMessage batch = new BatchedMessage();
					batch.QueueShapeshift(PlayerControl.LocalPlayer, PlayerControl.LocalPlayer, false);
					batch.FinishBatch();
				}
			}
			catch { }

			// After turning back, so that shapeshift still gets the bypass
			if(turnedOnBypass)
			{
				turnedOnBypass = false;
				ModuleManager.bypassShapeshiftRatelimits.Enabled = false;
			}
		}
	}
}
