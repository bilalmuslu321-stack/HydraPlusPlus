using HydraMenu.features;
using HydraMenu.ui;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Replay: keeps the last N seconds of everybody's movement and draws it as trails on a small
	// map panel, so you can see where a player came from after the fact.
	//
	// Positions are sampled 10 times a second per player (SickoMenu's replay uses a similar rate)
	// and stored per PlayerId in a ring of at most Seconds * 10 points. The panel is drawn from
	// the recorded points themselves: the bounds are the min/max of everything still in memory, so
	// no map asset or ShipStatus bounds lookup is needed and it works on every map.
	internal class ReplayRecorder : Module, IEspFeature, IUpdatableFeature
	{
		public ReplayRecorder() : base("ReplayRecorder") { }

		private const float SampleInterval = 0.1f;
		private const int MaxPoints = 300;

		public int Seconds { get; set; } = 15;
		public int PanelSize { get; set; } = 220;
		public bool ClearAfterMeeting { get; set; } = true;
		public bool HideDuringMeetings { get; set; } = true;
		public bool ShowGhosts { get; set; } = true;
		public bool UseRoleColor { get; set; } = false;

		private class Track
		{
			public readonly List<Vector2> points = new List<Vector2>();
			public Color color = Color.white;
			public bool dead;
			public float lastSeen;
		}

		private readonly Dictionary<byte, Track> tracks = new Dictionary<byte, Track>();
		private readonly List<byte> stale = new List<byte>();
		private float lastSample;
		private GUIStyle titleStyle;

		private int PointLimit
		{
			get { return Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(Seconds, 5, 30) * 10f), 50, MaxPoints); }
		}

		public void Clear()
		{
			tracks.Clear();
		}

		public void OnUpdate()
		{
			try
			{
				if(!Enabled) return;
				if(PlayerControl.LocalPlayer == null || ShipStatus.Instance == null) return;
				if(PlayerControl.AllPlayerControls == null) return;

				// Meetings reset the trails: everyone is teleported back to the table, which would
				// draw a long line across the whole map
				if(MeetingHud.Instance != null)
				{
					if(ClearAfterMeeting) tracks.Clear();

					return;
				}

				float now = Time.unscaledTime;
				if(now - lastSample < SampleInterval) return;

				lastSample = now;

				int limit = PointLimit;
				int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);

				for(int i = 0; i < count; i++)
				{
					PlayerControl player = PlayerControl.AllPlayerControls[i];

					if(player == null || player.Data == null || player.Data.Disconnected) continue;
					if(player.Data.IsDead && !ShowGhosts && player != PlayerControl.LocalPlayer) continue;

					Vector2 position = player.transform.position;
					if(!Finite(position)) continue;

					if(!tracks.TryGetValue(player.PlayerId, out Track track))
					{
						track = new Track();
						tracks[player.PlayerId] = track;
					}

					track.color = ColorFor(player);
					track.dead = player.Data.IsDead;
					track.lastSeen = now;
					track.points.Add(position);

					while(track.points.Count > limit) track.points.RemoveAt(0);
				}

				// Forget players that left the lobby (or stopped reporting for five seconds)
				stale.Clear();

				foreach(KeyValuePair<byte, Track> entry in tracks)
				{
					if(now - entry.Value.lastSeen > 5f) stale.Add(entry.Key);
				}

				foreach(byte id in stale) tracks.Remove(id);
			}
			catch { }
		}

		public void RenderEsp()
		{
			try
			{
				if(tracks.Count == 0) return;
				if(MeetingHud.Instance != null && HideDuringMeetings) return;

				int size = Mathf.Clamp(PanelSize, 140, 380);
				float x = Screen.width - size - 12f;
				float y = 12f;
				Rect panel = new Rect(x, y, size, size);

				// Bounds of everything still recorded, padded so trails never touch the edge
				Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
				Vector2 max = new Vector2(float.MinValue, float.MinValue);

				foreach(KeyValuePair<byte, Track> entry in tracks)
				{
					foreach(Vector2 point in entry.Value.points)
					{
						if(!Finite(point)) continue;

						min = Vector2.Min(min, point);
						max = Vector2.Max(max, point);
					}
				}

				if(min.x > max.x || min.y > max.y) return;

				Vector2 span = max - min;
				float extent = Mathf.Max(6f, Mathf.Max(span.x, span.y) + 2f);
				Vector2 middle = (min + max) * 0.5f;

				OverlayDraw.Fill(panel, new Color(0.04f, 0.05f, 0.08f, 0.55f));
				OverlayDraw.Outline(panel, new Color(0.5f, 0.5f, 0.5f, 0.6f), 1f);

				if(titleStyle == null)
				{
					titleStyle = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.UpperCenter,
						fontSize = 11,
						richText = false
					};
				}

				titleStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f, 0.95f);
				GUI.Label(new Rect(panel.x, panel.y + 2f, panel.width, 16f), $"Replay ({Seconds}s)", titleStyle);

				float radius = panel.width * 0.5f - 8f;
				Vector2 center = new Vector2(panel.x + panel.width * 0.5f, panel.y + panel.height * 0.5f);

				foreach(KeyValuePair<byte, Track> entry in tracks)
				{
					Track track = entry.Value;
					if(track.points.Count == 0) continue;

					for(int i = 1; i < track.points.Count; i++)
					{
						Vector2 from = ToPanel(track.points[i - 1], center, radius, extent, middle);
						Vector2 to = ToPanel(track.points[i], center, radius, extent, middle);

						// Older samples fade out, so the newest part of the trail is the brightest
						float age = 1f - (float)i / track.points.Count;
						Color color = track.color;
						color.a = Mathf.Lerp(0.15f, 0.9f, age);

						OverlayDraw.Line(from, to, color, track.dead ? 1f : 1.5f);
					}

					Vector2 head = ToPanel(track.points[track.points.Count - 1], center, radius, extent, middle);
					Color headColor = track.color;
					headColor.a = 1f;

					OverlayDraw.Fill(new Rect(head.x - 2f, head.y - 2f, 4f, 4f), headColor);
				}
			}
			catch { }
		}

		private static Vector2 ToPanel(Vector2 world, Vector2 center, float radius, float extent, Vector2 middle)
		{
			Vector2 offset = (world - middle) / extent * (radius * 2f);

			// World Y grows upwards, IMGUI Y grows downwards
			return new Vector2(center.x + offset.x, center.y - offset.y);
		}

		private bool UseRoleColorFor(PlayerControl player)
		{
			return UseRoleColor && player.Data.Role != null && player.Data.Role.IsImpostor;
		}

		private Color ColorFor(PlayerControl player)
		{
			if(player.Data.IsDead) return new Color(0.6f, 0.6f, 0.6f, 1f);
			if(UseRoleColorFor(player)) return new Color(1f, 0.25f, 0.25f, 1f);

			Color color = player.Data.Color;
			color.a = 1f;

			return color;
		}

		private static bool Finite(Vector2 value)
		{
			return !float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsInfinity(value.x) && !float.IsInfinity(value.y);
		}
	}
}
