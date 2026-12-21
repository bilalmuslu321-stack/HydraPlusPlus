using HydraMenu.features;
using HydraMenu.ui;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Camera Zoom Out, ported from Hydralum (MalumMenu MalumESP.ZoomOut): while enabled the
	// scroll wheel changes the orthographic size of the main and UI cameras (never below the
	// default 3f), and the cameras are reset to 3f when disabled. Screen space is re-synced
	// through ResolutionManager::ResolutionChanged after every change.
	internal class CameraZoomOut : Module, IUpdatableFeature
	{
		public CameraZoomOut() : base("CameraZoomOut") { }

		private static CameraZoomOut Instance
		{
			get { return ModuleManager.cameraZoomOut; }
		}

		private bool resolutionChangeNeeded;

		// Adjustable zoom (vanilla orthographic size is 3)
		public float ZoomStep { get; set; } = 1f;     // how much one scroll notch changes the zoom
		public float MaxZoom { get; set; } = 20f;     // upper limit for the orthographic size
		public float TargetZoom { get; set; } = 3f;   // live zoom value, also settable from the menu

		// Applies an exact zoom level to both cameras (used by the menu slider and the scroll wheel)
		public void SetZoom(float size)
		{
			try
			{
				Camera mainCamera = Camera.main;
				HudManager hudManager = HudManager.Instance;
				if(mainCamera == null || hudManager == null || hudManager.UICamera == null) return;

				size = Mathf.Clamp(size, 3f, Mathf.Max(3f, MaxZoom));
				TargetZoom = size;

				mainCamera.orthographicSize = size;
				hudManager.UICamera.orthographicSize = size;

				resolutionChangeNeeded = true;

				AdjustResolution();
			}
			catch { }
		}

		public void ResetZoom()
		{
			SetZoom(3f);
		}

		public void OnUpdate()
		{
			try
			{
				Camera mainCamera = Camera.main;
				HudManager hudManager = HudManager.Instance;
				if(mainCamera == null || hudManager == null || hudManager.UICamera == null) return;

				if(Instance.Enabled)
				{
					// Don't zoom while typing in chat, hovering our menu, or in wardrobe/lobby panes
					if(IsBusy(hudManager)) return;

					resolutionChangeNeeded = true;

					float size = mainCamera.orthographicSize;

					if(Input.GetAxis("Mouse ScrollWheel") < 0f)
					{
						size = Mathf.Clamp(mainCamera.orthographicSize + Instance.ZoomStep, 3f, Mathf.Max(3f, Instance.MaxZoom));

						mainCamera.orthographicSize = size;
						hudManager.UICamera.orthographicSize = size;
						Instance.TargetZoom = size;
						AdjustResolution();
					}
					else if(Input.GetAxis("Mouse ScrollWheel") > 0f)
					{
						// Never go below the default orthographicSize: 3f
						if(!(mainCamera.orthographicSize > 3f)) return;

						size = Mathf.Clamp(mainCamera.orthographicSize - Instance.ZoomStep, 3f, Mathf.Max(3f, Instance.MaxZoom));

						mainCamera.orthographicSize = size;
						hudManager.UICamera.orthographicSize = size;
						Instance.TargetZoom = size;
						AdjustResolution();
					}
				}
				else
				{
					if(mainCamera.orthographicSize == 3f && hudManager.UICamera.orthographicSize == 3f) return;

					mainCamera.orthographicSize = 3f;
					hudManager.UICamera.orthographicSize = 3f;
					Instance.TargetZoom = 3f;

					if(resolutionChangeNeeded)
					{
						AdjustResolution();
						resolutionChangeNeeded = false;
					}
				}
			}
			catch { }
		}

		protected override void OnDisable()
		{
			try
			{
				Camera mainCamera = Camera.main;
				HudManager hudManager = HudManager.Instance;
				if(mainCamera == null || hudManager == null || hudManager.UICamera == null) return;

				mainCamera.orthographicSize = 3f;
				hudManager.UICamera.orthographicSize = 3f;

				if(resolutionChangeNeeded)
				{
					AdjustResolution();
					resolutionChangeNeeded = false;
				}
			}
			catch { }
		}

		private static bool IsBusy(HudManager hudManager)
		{
			if(hudManager.Chat != null && hudManager.Chat.IsOpenOrOpening) return true;
			if(PlayerCustomizationMenu.Instance != null && PlayerCustomizationMenu.Instance.gameObject != null && PlayerCustomizationMenu.Instance.gameObject.activeInHierarchy) return true;

			// Hovering our own menu window
			if(Hydra.mainUI != null && Hydra.mainUI.visible)
			{
				Vector3 mousePos = Input.mousePosition;
				Vector2 guiPos = new Vector2(mousePos.x, Screen.height - mousePos.y);
				if(guiPos.x >= MainUI.windowPosition.x && guiPos.x <= MainUI.windowPosition.x + MainUI.WindowSize.x
					&& guiPos.y >= MainUI.windowPosition.y && guiPos.y <= MainUI.windowPosition.y + MainUI.WindowSize.y)
				{
					return true;
				}
			}

			return false;
		}

		private static void AdjustResolution()
		{
			if(Screen.height <= 0) return;
			ResolutionManager.ResolutionChanged.Invoke((float)Screen.width / Screen.height, Screen.width, Screen.height, Screen.fullScreen);
		}
	}
}
