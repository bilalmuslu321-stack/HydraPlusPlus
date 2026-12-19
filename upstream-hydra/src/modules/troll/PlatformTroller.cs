using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Platform Troller, ported from Hydralum (Hydra PlatformTroller routine, as a toggle module):
	// Airship only, host only - keeps snapping the moving platform between its two sides. The
	// platform is a ship system the host syncs to everyone, and a side change with nobody riding
	// it makes every client jump it straight to that side, so nobody can get on it.
	internal class PlatformTroller : Module, IUpdatableFeature
	{
		public PlatformTroller() : base("PlatformTroller") { }

		private static PlatformTroller Instance
		{
			get { return ModuleManager.platformTroller; }
		}

		public float FlipDelay { get; set; } = 0.5f;
		private float timeElapsed;

		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled) return;

				timeElapsed += Time.deltaTime;
				if(timeElapsed < FlipDelay) return;
				timeElapsed = 0f;

				if(AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost)
				{
					Hydra.notifications.Send("PlatformTroller", "Platform Troller was disabled as you are no longer the host.", 10);
					Instance.Enabled = false;
					return;
				}

				MovingPlatformBehaviour platform = GetPlatform();
				if(platform == null) return;

				// The game resets the platform for meetings, and moving it under someone riding
				// it would strand them
				if(MeetingHud.Instance != null || ExileController.Instance != null) return;
				if(platform.Target != null) return;

				// Marks the platform dirty, so the host's next ship update sends the new side
				platform.SetSide(!platform.IsLeft);
			}
			catch { }
		}

		private static MovingPlatformBehaviour GetPlatform()
		{
			if(ShipStatus.Instance == null) return null;

			AirshipStatus airship = ShipStatus.Instance.TryCast<AirshipStatus>();
			if(airship == null || airship.GapPlatform == null) return null;

			return airship.GapPlatform;
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			if(PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null || GetPlatform() == null)
			{
				Hydra.notifications.Send("PlatformTroller", "Platform Troller only works once a game on the Airship has started.", 10);
				Enabled = false;
				return;
			}

			if(!AmongUsClient.Instance.AmHost)
			{
				Hydra.notifications.Send("PlatformTroller", "Platform Troller only works if you are the host.", 10);
				Enabled = false;
				return;
			}

			timeElapsed = 0f;
		}
	}
}
