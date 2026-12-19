using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Invert Controls, ported from Hydralum (MalumMenu PlayerPhysics_LateUpdate): negates the
	// local player's Speed and GhostSpeed every frame while enabled and restores the positive
	// values when disabled.
	internal class InvertControls : Module, IUpdatableFeature
	{
		public InvertControls() : base("InvertControls") { }

		private static InvertControls Instance
		{
			get { return ModuleManager.invertControls; }
		}

		public void OnUpdate()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.MyPhysics == null) return;

				local.MyPhysics.Speed = -Mathf.Abs(local.MyPhysics.Speed);
				local.MyPhysics.GhostSpeed = -Mathf.Abs(local.MyPhysics.GhostSpeed);
			}
			catch { }
		}

		protected override void OnDisable()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.MyPhysics == null) return;

				local.MyPhysics.Speed = Mathf.Abs(local.MyPhysics.Speed);
				local.MyPhysics.GhostSpeed = Mathf.Abs(local.MyPhysics.GhostSpeed);
			}
			catch { }
		}
	}
}
