using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// NoClip, ported from Hydralum (MalumMenu MalumCheats.NoClipCheat): disables the local
	// player's collider every frame while enabled (the game re-enables it on ladders, which is
	// why onLadder is folded into the same condition) and restores it when disabled.
	internal class NoClip : Module, IUpdatableFeature
	{
		public NoClip() : base("NoClip") { }

		private static NoClip Instance
		{
			get { return ModuleManager.noClip; }
		}

		public void OnUpdate()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.Collider == null) return;

				local.Collider.enabled = !(Instance.Enabled || local.onLadder);
			}
			catch { }
		}

		protected override void OnDisable()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local != null && local.Collider != null) local.Collider.enabled = true;
			}
			catch { }
		}
	}
}
