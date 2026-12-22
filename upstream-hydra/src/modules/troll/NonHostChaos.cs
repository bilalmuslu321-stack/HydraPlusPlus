using HydraMenu.features;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Non-Host Chaos: the chaos that is safe *without* host rights.
	//
	// A non-host can only author RPCs for its own player. Sending a vent boot or a SnapTo for
	// somebody else (and firing sabotages) is exactly what gets the sender kicked, so this version
	// only moves and reshuffles the local player: vent hops + random cosmetics. The "everybody
	// into a vent" version lives in Real Chaos, where the host is allowed to do it.
	//
	// The sabotage switch is still there, but off by default and labelled as risky.
	internal class NonHostChaos : Module, IUpdatableFeature
	{
		public NonHostChaos() : base("NonHostChaos") { }

		public float Interval { get; set; } = 8f;
		public bool TeleportSelf { get; set; } = true;
		public bool RandomizeSelf { get; set; } = true;
		public bool RandomSabotages { get; set; } = false;

		private readonly System.Random random = new System.Random();
		private float nextBurst;

		protected override void OnDisable()
		{
			nextBurst = 0f;
		}

		public void OnUpdate()
		{
			try
			{
				if(ShipStatus.Instance == null) return;
				if(Time.unscaledTime < nextBurst) return;

				nextBurst = Time.unscaledTime + Mathf.Clamp(Interval, 2f, 60f);

				Burst(true);
			}
			catch { }
		}

		public void Burst(bool quiet = false)
		{
			try
			{
				if(ShipStatus.Instance == null || PlayerControl.LocalPlayer == null)
				{
					if(!quiet) Hydra.notifications.Send("Non-Host Chaos", "The game must have started for this to work.");

					return;
				}

				bool hopped = TeleportSelf && HopIntoVent();

				if(RandomizeSelf) Utilities.RandomizeCosmeticsOnly(false);

				bool sabotaged = RandomSabotages && RandomSabotage();

				if(!quiet)
				{
					Hydra.notifications.Send("Non-Host Chaos", $"{(hopped ? "Vent hop, " : "")}new look{(sabotaged ? ", sabotage fired" : "")}.", 5);
				}
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Chaos] non-host burst failed: {exception.Message}");
			}
		}

		// Only our own player: vent entry for yourself is normal gameplay traffic, so nothing
		// flags it.
		private bool HopIntoVent()
		{
			int ventCount = VentCount();

			if(ventCount <= 0) return false;

			try
			{
				int ventId = random.Next(ventCount);
				Teleporter.TeleportToVent(PlayerControl.LocalPlayer, ventId);

				return true;
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Chaos] own vent hop failed: {exception.Message}");

				return false;
			}
		}

		private int VentCount()
		{
			try
			{
				if(ShipStatus.Instance.AllVents != null && ShipStatus.Instance.AllVents.Length > 0) return ShipStatus.Instance.AllVents.Length;
			}
			catch { }

			return 0;
		}

		private bool RandomSabotage()
		{
			Dictionary<string, SystemTypes> sabotages = Sabotage.GetSabotages();

			if(sabotages == null || sabotages.Count == 0) return false;

			List<SystemTypes> types = new List<SystemTypes>(sabotages.Values);
			SystemTypes type = types[random.Next(types.Count)];

			try
			{
				Sabotage.SabotageSystem(type);

				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
