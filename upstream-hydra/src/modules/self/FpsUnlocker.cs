using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// FPS Unlocker, ported from Hydralum (MalumMenu FpsUnlocker): sets the target frame rate to
	// TargetFps (30-1000) and turns vSync off so the cap sticks across scene loads and any
	// frame-rate the game sets itself. The game's original values are restored on disable.
	internal class FpsUnlocker : Module, IUpdatableFeature
	{
		public FpsUnlocker() : base("FpsUnlocker") { }

		private static FpsUnlocker Instance
		{
			get { return ModuleManager.fpsUnlocker; }
		}

		public int TargetFps { get; set; } = 120;

		private bool active;
		private int originalTarget;
		private int originalVSync;

		public void OnUpdate()
		{
			if(!Instance.Enabled)
			{
				if(active)
				{
					QualitySettings.vSyncCount = originalVSync;
					Application.targetFrameRate = originalTarget;
					active = false;
				}
				return;
			}

			if(!active)
			{
				originalTarget = Application.targetFrameRate;
				originalVSync = QualitySettings.vSyncCount;
				active = true;
			}

			// vSync caps the frame rate to the display regardless of targetFrameRate
			if(QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0;

			int target = Mathf.Clamp(TargetFps, 30, 1000);
			if(Application.targetFrameRate != target) Application.targetFrameRate = target;
		}

		protected override void OnDisable()
		{
			if(active)
			{
				QualitySettings.vSyncCount = originalVSync;
				Application.targetFrameRate = originalTarget;
				active = false;
			}
		}
	}
}
