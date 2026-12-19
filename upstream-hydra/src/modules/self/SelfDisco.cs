using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// "Disco", ported from Hydralum (MalumMenu MalumDisco): while enabled, rapidly cycles the
	// local player's color (networked, everyone sees it), then restores the color you started
	// with when disabled. Hosts can strobe up to 100 changes/sec, clients are capped at 7.
	internal class SelfDisco : Module, IUpdatableFeature
	{
		public SelfDisco() : base("SelfDisco") { }

		private static SelfDisco Instance
		{
			get { return ModuleManager.selfDisco; }
		}

		public float ChangesPerSecond { get; set; } = 6f;

		private byte originalColor;
		private bool hasOriginal;
		private bool active;
		private float nextChange;

		public void OnUpdate()
		{
			PlayerControl local = PlayerControl.LocalPlayer;
			if(local == null || local.Data == null)
			{
				active = false;
				hasOriginal = false;
				return;
			}

			if(Instance.Enabled)
			{
				active = true;
				if(Time.time >= nextChange)
				{
					ChangeColor(local);
					float maxSpeed = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost ? 100f : 7f;
					float interval = 1f / Mathf.Clamp(ChangesPerSecond, 1f, maxSpeed);
					nextChange = Time.time + interval;
				}
			}
			else if(active)
			{
				active = false;
				Restore(local);
			}
		}

		protected override void OnDisable()
		{
			PlayerControl local = PlayerControl.LocalPlayer;
			if(active && local != null) Restore(local);
			active = false;
		}

		private void ChangeColor(PlayerControl local)
		{
			if(!hasOriginal)
			{
				originalColor = (byte)local.Data.DefaultOutfit.ColorId;
				hasOriginal = true;
			}
			try { local.CmdCheckColor((byte)Utilities.GetRandomUnusedColor()); } catch { }
		}

		private void Restore(PlayerControl local)
		{
			if(local != null && hasOriginal)
			{
				try { local.CmdCheckColor(originalColor); } catch { }
			}
			hasOriginal = false;
		}
	}
}
