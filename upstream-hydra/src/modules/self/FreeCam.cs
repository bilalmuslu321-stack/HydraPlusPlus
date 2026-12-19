using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Freecam, ported from Hydralum (MalumMenu MalumESP.FreecamCheat): detaches the camera from
	// the local player while enabled so WASD moves the camera only; the player cannot move.
	// FollowerCamera and movement are restored when disabled.
	internal class FreeCam : Module, IUpdatableFeature
	{
		public FreeCam() : base("FreeCam") { }

		private static FreeCam Instance
		{
			get { return ModuleManager.freeCam; }
		}

		private bool freecamActive;

		public void OnUpdate()
		{
			try
			{
				if(Instance.Enabled)
				{
					if(Camera.main == null || PlayerControl.LocalPlayer == null) return;

					// Disable FollowerCamera once freecam is enabled
					if(!freecamActive)
					{
						FollowerCamera folCam = Camera.main.gameObject.GetComponent<FollowerCamera>();
						if(folCam != null)
						{
							folCam.enabled = false;
							folCam.Target = null;
						}

						freecamActive = true;
					}

					// Prevent the player from moving while in freecam
					PlayerControl.LocalPlayer.moveable = false;

					Vector3 movement = new Vector3(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"), 0.0f);
					Camera.main.transform.position = Camera.main.transform.position + movement * 10f * Time.deltaTime;
				}
				else
				{
					// Re-enable FollowerCamera & movement once freecam is disabled
					if(!freecamActive) return;
					Restore();
				}
			}
			catch { }
		}

		protected override void OnDisable()
		{
			try { Restore(); } catch { }
		}

		private void Restore()
		{
			if(PlayerControl.LocalPlayer != null) PlayerControl.LocalPlayer.moveable = true;
			if(Camera.main != null)
			{
				FollowerCamera folCam = Camera.main.gameObject.GetComponent<FollowerCamera>();
				if(folCam != null)
				{
					folCam.enabled = true;
					folCam.SetTarget(PlayerControl.LocalPlayer);
				}
			}
			freecamActive = false;
		}
	}
}
