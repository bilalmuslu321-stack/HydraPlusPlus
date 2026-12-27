using HydraMenu.assets;
using HydraMenu.features;
using HydraMenu.ui;
using InnerNet;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Target HUD (V2): a small top-left panel with the players closest to you, closest first.
	// Each row carries the body colour, the name, the distance, and optionally the level, role,
	// platform, friend code and a [DEAD] marker - the same information Polonium's proximity
	// widget shows, but built only from data the client already has (read-only, kick safe).
	internal class TargetHud : Module, IEspFeature
	{
		public TargetHud() : base("TargetHud") { }

		private static TargetHud Instance
		{
			get { return ModuleManager.targetHud; }
		}

		public int MaxRows { get; set; } = 5;
		public float MaxDistance { get; set; } = 30f;
		public bool ShowLevel { get; set; } = true;
		public bool ShowRole { get; set; } = true;
		public bool ShowPlatform { get; set; } = false;
		public bool ShowFriendCode { get; set; } = false;
		public bool ShowDead { get; set; } = true;
		public bool HideDuringMeetings { get; set; } = true;
		public int FontSize { get; set; } = 12;

		private GUIStyle rowStyle;
		private GUIStyle titleStyle;
		private int cachedFont = -1;

		private readonly List<PlayerControl> targets = new List<PlayerControl>();
		private readonly List<float> distances = new List<float>();
		private readonly StringBuilder builder = new StringBuilder(160);

		public void RenderEsp()
		{
			try
			{
				if(!Instance.Enabled) return;
				if(MeetingHud.Instance != null && HideDuringMeetings) return;

				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.Data == null || PlayerControl.AllPlayerControls == null) return;

				Collect(local);

				int rows = targets.Count;
				if(rows == 0) return;

				int font = Mathf.Clamp(FontSize, 9, 22);
				EnsureStyles(font);

				float rowHeight = font + 6f;
				float width = 240f;
				float height = 20f + rows * rowHeight + 4f;

				Rect panel = new Rect(12f, 12f, width, height);

				OverlayDraw.Fill(panel, new Color(0.04f, 0.05f, 0.08f, 0.6f));
				OverlayDraw.Outline(panel, new Color(0.5f, 0.5f, 0.5f, 0.5f), 1f);
				GUI.Label(new Rect(panel.x + 8f, panel.y + 2f, width - 16f, 16f), "Nearby players", titleStyle);

				for(int i = 0; i < rows; i++)
				{
					try
					{
						PlayerControl player = targets[i];
						if(player == null || player.Data == null) continue;

						float y = panel.y + 20f + i * rowHeight;

						OverlayDraw.Fill(new Rect(panel.x + 8f, y + rowHeight * 0.5f - 4f, 8f, 8f), EspColors.Body(player));

						rowStyle.normal.textColor = EspColors.IsDead(player) ? new Color(0.72f, 0.72f, 0.72f, 0.95f) : Color.white;
						GUI.Label(new Rect(panel.x + 20f, y, width - 28f, rowHeight), BuildRow(player, distances[i]), rowStyle);
					}
					catch { }
				}
			}
			catch { }
		}

		// Nearest players first, capped to MaxRows
		private void Collect(PlayerControl local)
		{
			targets.Clear();
			distances.Clear();

			float limit = Mathf.Max(2f, MaxDistance);
			int keep = Mathf.Clamp(MaxRows, 1, 12);
			Vector2 localPosition = local.transform.position;
			int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);

			for(int i = 0; i < count; i++)
			{
				try
				{
					PlayerControl player = PlayerControl.AllPlayerControls[i];

					if(player == null || player == local || player.Data == null || player.Data.Disconnected) continue;

					float distance = Vector2.Distance(localPosition, player.transform.position);
					if(float.IsNaN(distance) || distance > limit) continue;

					int insert = targets.Count;
					while(insert > 0 && distances[insert - 1] > distance) insert--;

					targets.Insert(insert, player);
					distances.Insert(insert, distance);

					while(targets.Count > keep)
					{
						targets.RemoveAt(targets.Count - 1);
						distances.RemoveAt(distances.Count - 1);
					}
				}
				catch { }
			}
		}

		private string BuildRow(PlayerControl player, float distance)
		{
			builder.Length = 0;

			builder.Append(StreamerMode.Name(player));
			builder.Append("  ").Append(distance.ToString("F0")).Append("u");

			if(ShowLevel) builder.Append("  Lv").Append(player.Data.PlayerLevel + 1);

			if(ShowRole)
			{
				try
				{
					if(player.Data.Role != null) builder.Append("  ").Append(EspNametagHelper.GetRoleDisplayName(player.Data.RoleType));
				}
				catch { }
			}

			if(ShowPlatform)
			{
				try
				{
					if(AmongUsClient.Instance != null)
					{
						ClientData client = AmongUsClient.Instance.GetClientFromPlayerInfo(player.Data);
						if(client != null && client.PlatformData != null) builder.Append("  ").Append(GameAssets.GetPlatformName(client.PlatformData.Platform));
					}
				}
				catch { }
			}

			if(ShowFriendCode)
			{
				try
				{
					if(!string.IsNullOrEmpty(player.Data.FriendCode)) builder.Append("  ").Append(player.Data.FriendCode);
				}
				catch { }
			}

			if(ShowDead && EspColors.IsDead(player)) builder.Append("  [DEAD]");

			return builder.ToString();
		}

		private void EnsureStyles(int font)
		{
			if(rowStyle != null && cachedFont == font) return;

			cachedFont = font;

			rowStyle = new GUIStyle(GUI.skin.label)
			{
				alignment = TextAnchor.MiddleLeft,
				fontSize = font,
				richText = false,
				clipping = TextClipping.Clip
			};
			rowStyle.normal.textColor = Color.white;

			titleStyle = new GUIStyle(GUI.skin.label)
			{
				alignment = TextAnchor.UpperLeft,
				fontSize = Mathf.Max(9, font - 1),
				fontStyle = FontStyle.Bold,
				richText = false
			};
			titleStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f, 0.95f);
		}
	}
}
