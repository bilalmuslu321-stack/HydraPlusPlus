using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// FPS Unlocker, ported from Hydralum (MalumMenu FpsUnlocker): sets the target frame rate to
	// TargetFps (30-999) and turns vSync off so the cap sticks across scene loads and any
	// frame-rate the game sets itself. The game's original values are restored on disable.
	//
	// The cap stops at 999 on purpose: 1000 and anything above reads as "inf"/unlimited in the
	// engine and the number stops being a real cap.
	internal class FpsUnlocker : Module, IUpdatableFeature
	{
		public FpsUnlocker() : base("FpsUnlocker") { }

		private static FpsUnlocker Instance
		{
			get { return ModuleManager.fpsUnlocker; }
		}

		private int targetFps = 120;
		private const int MinFps = 30;
		private const int MaxFps = 999;

		// Clamped in the setter as well, so a config file that still holds 1000 or a broken slider
		// value cannot leak through
		public int TargetFps
		{
			get { return targetFps; }
			set { targetFps = Mathf.Clamp(value, MinFps, MaxFps); }
		}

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

			int target = Mathf.Clamp(TargetFps, MinFps, MaxFps);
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
