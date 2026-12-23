using HydraMenu.features;
using HydraMenu.network;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Mimic: follow one player as a perfect copy.
	//
	// Their position is sampled every tick and pushed into a short history; the local player is
	// then snapped to the sample that is at least Delay seconds old. Replaying the path (instead of
	// snapping to where the target is right now) is what makes it look like a copy walking behind
	// them rather than two bodies glued together. 0.3 s is the default the menu uses.
	//
	// The config saver only stores public properties, so the target is a PlayerId and the resolved
	// PlayerControl stays private.
	internal class MimicPlayer : Module, IUpdatableFeature, IPlayerSpecificToggle
	{
		public MimicPlayer() : base("MimicPlayer") { }

		public byte TargetId { get; set; } = 255;
		public float Delay { get; set; } = 0.3f;
		public int UpdatesPerSecond { get; set; } = 30;

		private struct Sample
		{
			public float time;
			public Vector2 position;
		}

		private readonly List<Sample> history = new List<Sample>();
		private float lastUpdate;
		private uint lastTargetNetId;

		private PlayerControl Target
		{
			get
			{
				if(TargetId == 255) return null;
				if(PlayerControl.AllPlayerControls == null) return null;

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player != null && player.Data != null && player.PlayerId == TargetId) return player;
				}

				return null;
			}
		}

		public PlayerControl GetTarget()
		{
			return Target;
		}

		public void SetTarget(PlayerControl target)
		{
			TargetId = target != null && target.Data != null ? target.PlayerId : (byte)255;
			history.Clear();
			lastTargetNetId = 0;
			Enabled = target != null;
		}

		public string TargetName()
		{
			PlayerControl target = Target;

			return target != null && target.Data != null ? target.Data.PlayerName : "no player selected";
		}

		protected override void OnEnable()
		{
			// Enabled from a config file without a target: nothing to copy
			if(TargetId == 255)
			{
				_enabled = false;
				return;
			}

			history.Clear();
			lastTargetNetId = 0;
		}

		protected override void OnDisable()
		{
			history.Clear();
			lastUpdate = 0f;
			lastTargetNetId = 0;
		}

		public void OnUpdate()
		{
			try
			{
				if(PlayerControl.LocalPlayer == null) return;
				if(ShipStatus.Instance == null) return;

				PlayerControl target = Target;
				if(target == null) return;

				float interval = 1f / Mathf.Clamp(UpdatesPerSecond, 5, 60);
				float now = Time.unscaledTime;

				if(now - lastUpdate < interval) return;
				lastUpdate = now;

				// Fresh target: jump to them once, then start recording the path from there
				if(target.NetId != lastTargetNetId)
				{
					lastTargetNetId = target.NetId;
					history.Clear();
					Teleporter.TeleportTo(target.transform.position);
					return;
				}

				history.Add(new Sample { time = now, position = target.transform.position });

				float delay = Mathf.Clamp(Delay, 0.05f, 2f);

				// Two seconds of history is plenty for any delay the slider allows
				while(history.Count > 2 && now - history[0].time > 2f) history.RemoveAt(0);

				// Newest sample that is already `delay` seconds old
				int index = -1;
				for(int i = history.Count - 1; i >= 0; i--)
				{
					if(now - history[i].time < delay) continue;

					index = i;
					break;
				}

				if(index < 0) return;

				Teleporter.TeleportTo(history[index].position);

				// Drop the replayed samples, but always keep the newest one as an anchor
				if(index > 0) history.RemoveRange(0, index);
			}
			catch { }
		}
	}
}
