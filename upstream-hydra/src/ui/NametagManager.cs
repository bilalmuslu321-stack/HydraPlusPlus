using HydraMenu.features;
using HydraMenu.modules;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HydraMenu.ui
{
	// Rewrites player nametags from every enabled INametagContributor module (port of the
	// composition half of Hydralum's MalumESP.PlayerNametags). Rebuilds 10 times a second per
	// player instead of every frame to keep string allocations low, and restores plain names
	// with one cleanup pass after the last contributor is turned off.
	internal static class NametagManager
	{
		private const float Interval = 0.1f;
		private const float LinesAboveStep = 0.093f;

		private static readonly Dictionary<System.IntPtr, float> nextRebuild = new Dictionary<System.IntPtr, float>();
		private static readonly List<INametagContributor> contributors = new List<INametagContributor>();
		private static readonly StringBuilder builder = new StringBuilder(256);
		private static bool wasActive;

		public static void Render()
		{
			if(Event.current.type != EventType.Repaint) return;
			if(Hydra.modules == null || Hydra.modules.moduleList == null) return;

			contributors.Clear();
			foreach(Module module in Hydra.modules.moduleList)
			{
				if(module.Enabled && module is INametagContributor contributor)
				{
					contributors.Add(contributor);
				}
			}

			bool active = contributors.Count > 0;
			if(!active && !wasActive) return;
			wasActive = active;

			PlayerControl local = PlayerControl.LocalPlayer;
			if(local == null || local.cosmetics == null) return;
			if(PlayerControl.AllPlayerControls == null) return;

			float now = Time.unscaledTime;
			bool colorBlind = IsColorBlindMode();

			int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);
			for(int i = 0; i < count; i++)
			{
				PlayerControl player = PlayerControl.AllPlayerControls[i];
				if(player == null || player.Data == null || player.cosmetics == null) continue;

				System.IntPtr key = player.Pointer;
				if(nextRebuild.TryGetValue(key, out float next) && now < next && active) continue;
				nextRebuild[key] = now + Interval;
				if(nextRebuild.Count > 64) nextRebuild.Clear();

				try
				{
					string name = player.CurrentOutfit != null && !string.IsNullOrEmpty(player.CurrentOutfit.PlayerName)
						? player.CurrentOutfit.PlayerName
						: (player.Data.PlayerName ?? "");
					if(name.Length > 64) name = name.Substring(0, 64);

					// Streamer mode: never draw a real nickname, on screen or in a screenshot
					if(StreamerMode.Enabled) name = StreamerMode.Alias(player);

					if(ModuleManager.nameTagColors != null && ModuleManager.nameTagColors.Enabled)
					{
						string bodyHex = GetPlayerColorHex(player.Data);
						if(!string.IsNullOrEmpty(bodyHex)) name = $"<color=#{bodyHex}>{name}</color>";
					}

					builder.Clear();
					int linesAbove = 0;
					if(active)
					{
						foreach(INametagContributor contributor in contributors)
						{
							string line = contributor.GetNametagLine(player);
							if(string.IsNullOrEmpty(line)) continue;

							if(linesAbove > 0) builder.Append("\r\n");
							builder.Append(line);
							linesAbove++;
						}
					}

					if(linesAbove > 0)
					{
						builder.Append("\r\n");
						builder.Append(name);
					}
					else
					{
						builder.Append(name);
					}

					string tag = builder.ToString();
					var nameText = player.cosmetics.nameText;
					if(nameText != null && nameText.text != tag)
					{
						player.cosmetics.SetName(tag);
					}

					if(nameText != null)
					{
						float cbY = colorBlind ? 0.11f : 0f;
						nameText.transform.localPosition = new Vector3(0f, linesAbove * LinesAboveStep + cbY, 0f);
					}
				}
				catch { }
			}
		}

		// Body colour of the displayed outfit (falls back to the default outfit when the current
		// one carries an out-of-range color id, e.g. briefly on dead players).
		private static string GetPlayerColorHex(NetworkedPlayerInfo playerInfo)
		{
			try
			{
				if(Palette.PlayerColors == null) return null;

				PlayerControl pc = playerInfo.Object;
				int current = pc != null && pc.CurrentOutfit != null ? pc.CurrentOutfit.ColorId : -1;
				int fallback = playerInfo.DefaultOutfit != null ? playerInfo.DefaultOutfit.ColorId : -1;

				foreach(int colorId in new[] { current, fallback })
				{
					if(colorId >= 0 && colorId < Palette.PlayerColors.Length)
						return ColorUtility.ToHtmlStringRGB(Palette.PlayerColors[colorId]);
				}
			}
			catch { }

			return null;
		}

		private static bool IsColorBlindMode()
		{
			try
			{
				var settings = AmongUs.Data.DataManager.Settings;
				return settings != null && settings.Accessibility != null && settings.Accessibility.ColorBlindMode;
			}
			catch { return false; }
		}
	}
}
