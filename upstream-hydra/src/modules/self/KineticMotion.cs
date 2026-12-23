using HydraMenu.features;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Kinetic: keeps your own body glued to a moving pattern around a selected player.
	//
	// Every update recomputes a position relative to the target and snaps the local player onto
	// it, so the motion follows the target around the map instead of a fixed spot. The pattern is
	// built in a frame that is anchored when the target changes: "axis" points away from the
	// target (where you stood when it started) and "perp" is its perpendicular, which is why
	// "Back & forth" reads as thrusting and "Pendulum"/"Zigzag" swing sideways.
	//
	// The config saver only stores public properties, so everything here is a primitive.
	internal class KineticMotion : Module, IUpdatableFeature
	{
		public static readonly List<string> AllMotions = new List<string>()
		{
			"Spin",
			"Orbit (wide)",
			"Orbit (tight)",
			"f*ck",
			"Pendulum",
			"Figure 8",
			"Helix",
			"Bounce",
			"Zigzag",
			"Pulse",
			"Dizzy wobble",
			"Shoulder",
			"Above head",
			"Follow behind",
			"Glitch"
		};

		public KineticMotion() : base("KineticMotion") { }

		public string MotionName { get; set; } = "Spin";
		public float Radius { get; set; } = 1.2f;
		public float Speed { get; set; } = 1f;
		public int UpdatesPerSecond { get; set; } = 30;
		public byte TargetId { get; set; } = 255;

		private float phase;
		private float lastUpdate;
		private uint lastTargetNetId;
		private Vector2 axis = Vector2.down;
		private Vector2 perp = Vector2.right;

		// Not a property on purpose: the config saver would try to serialize a PlayerControl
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

		public string TargetName()
		{
			PlayerControl target = Target;

			return target != null && target.Data != null ? target.Data.PlayerName : "no player selected";
		}

		protected override void OnDisable()
		{
			phase = 0f;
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

				float delta = lastUpdate <= 0f ? interval : Mathf.Min(now - lastUpdate, 0.25f);
				lastUpdate = now;
				phase += delta * Mathf.Clamp(Speed, 0.1f, 5f);

				Vector2 targetPosition = target.transform.position;

				// Re-anchor the frame when we start, and whenever the target changes
				if(target.NetId != lastTargetNetId)
				{
					lastTargetNetId = target.NetId;

					Vector2 away = (Vector2)PlayerControl.LocalPlayer.transform.position - targetPosition;
					axis = away.sqrMagnitude > 0.04f ? away.normalized : Vector2.down;
					perp = new Vector2(-axis.y, axis.x);
				}

				Vector2 offset = Offset(phase);
				Teleporter.TeleportTo(targetPosition + offset);
			}
			catch { }
		}

		private Vector2 Offset(float time)
		{
			float radius = Mathf.Clamp(Radius, 0.1f, 6f);
			float wide = radius * 2f;
			float tight = radius * 0.5f;

			switch(MotionName)
			{
				case "Orbit (wide)":
					return Circle(time * 2f) * wide;

				case "Orbit (tight)":
					return Circle(time * 3f) * tight;

				case "f*ck":
					// 1 unit away, then push in and out along the anchor axis
					return axis * (radius * 0.8f + radius * 0.6f * Mathf.Sin(time * 6f));

				case "Pendulum":
					return axis * radius + perp * (radius * Mathf.Sin(time * 2.5f));

				case "Figure 8":
					return axis * (radius * 0.8f * Mathf.Sin(time * 2f)) + perp * (radius * Mathf.Sin(time));

				case "Helix":
					return Circle(time * 3f) * radius + axis * (radius * 0.6f * Mathf.Sin(time * 0.7f));

				case "Bounce":
					return axis * (radius * 0.9f) - new Vector2(0f, Mathf.Abs(Mathf.Sin(time * 5f)) * radius * 0.6f);

				case "Zigzag":
					return axis * (radius * 0.9f) + perp * (radius * 0.7f * Triangle(time * 3f));

				case "Pulse":
					return axis * (radius * (1f + 0.6f * Mathf.Sin(time * 2.5f)));

				case "Dizzy wobble":
					return new Vector2(Mathf.Sin(time * 13f), Mathf.Cos(time * 11f)) * (radius * 0.35f);

				case "Shoulder":
					return perp * (radius * 0.8f);

				case "Above head":
					return new Vector2(0f, radius * 0.7f);

				case "Follow behind":
					return axis * radius;

				case "Glitch":
					// Random jump inside the radius on every tick: the body teleports around the
					// target instead of travelling, which reads as a broken connection.
					return new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * radius;

				default:
					return Circle(time * 2f) * radius;
			}
		}

		private static Vector2 Circle(float angle)
		{
			return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
		}

		// -1 .. 1 sawtooth, for the zigzag
		private static float Triangle(float value)
		{
			return 2f * Mathf.Abs(Mathf.Repeat(value, 2f) - 1f) - 1f;
		}
	}
}
