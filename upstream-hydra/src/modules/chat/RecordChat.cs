using BepInEx;
using HarmonyLib;
using InnerNet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace HydraMenu.modules.chat
{
	// Record Chat, ported from Hydralum (MalumMenu ChatLogRecorder): records every chat message
	// (when enabled) with a snapshot of the sender's info at send time, so the log stays accurate
	// even if the player later dies/leaves/changes role. Export Chat Log (Logging section) writes
	// the buffer to a timestamped .txt under BepInEx/config/TextLogs; Clear empties it.
	internal class RecordChat : Module
	{
		public RecordChat() : base("RecordChat") { }

		private static RecordChat Instance
		{
			get { return ModuleManager.recordChat; }
		}

		// What to include in each formatted line
		public bool IncludeTimestamp { get; set; } = true;
		public bool IncludeDeadTag { get; set; } = true;
		public bool IncludeColor { get; set; } = true;
		public bool IncludeRole { get; set; } = true;
		public bool IncludeLevel { get; set; } = true;
		public bool IncludeTasks { get; set; } = true;
		public bool IncludeFriendCode { get; set; } = false;

		public class Entry
		{
			public DateTime Time;
			public string Name = "";
			public string ColorHex = "ffffff";
			public string RoleName = "";
			public string RoleColorHex = "ffffff";
			public int Level;
			public string Platform = "Unknown";
			public string FriendCode = "";
			public int TasksComplete;
			public int TasksTotal;
			public bool HasTasks;
			public int Votekick;
			public bool IsDead;
			public string Text = "";
		}

		// Keep at most this many messages in memory so a very long session can't grow without bound
		private const int MaxEntries = 5000;

		private static readonly List<Entry> entries = new List<Entry>();

		public static int Count => entries.Count;

		public static string TextLogsDir => Path.Combine(Paths.ConfigPath, "TextLogs");

		private static void EnsureFolder()
		{
			try { if(!Directory.Exists(TextLogsDir)) Directory.CreateDirectory(TextLogsDir); } catch { }
		}

		private static string StripTags(string s) => string.IsNullOrEmpty(s) ? "" : Regex.Replace(s, "<.*?>", string.Empty);

		// Called from ChatController.AddChat for every message shown
		private static void Capture(PlayerControl sourcePlayer, string rawText)
		{
			try
			{
				NetworkedPlayerInfo data = sourcePlayer != null ? sourcePlayer.Data : null;
				if(data == null) return;

				Entry e = new Entry
				{
					Time = DateTime.Now,
					Name = StripTags(data.PlayerName ?? ""),
					ColorHex = ColorUtility.ToHtmlStringRGB(data.Color),
					Level = (int)(data.PlayerLevel + 1),
					FriendCode = data.FriendCode ?? "",
					IsDead = data.IsDead || data.Disconnected,
					Text = StripTags(rawText ?? "")
				};

				try
				{
					if(data.Role != null)
					{
						e.RoleName = data.Role.Role.ToString();
						e.RoleColorHex = ColorUtility.ToHtmlStringRGB(data.Role.TeamColor);
					}
				}
				catch { }

				try
				{
					ClientData client = AmongUsClient.Instance != null ? AmongUsClient.Instance.GetClientFromPlayerInfo(data) : null;
					e.Platform = client != null ? client.PlatformData.Platform.ToString() : "Unknown";
				}
				catch { e.Platform = "Unknown"; }

				try
				{
					var tasks = data.Tasks;
					if(tasks != null)
					{
						e.HasTasks = true;
						for(int i = 0; i < tasks.Count; i++)
						{
							e.TasksTotal++;
							if(tasks[i] != null && tasks[i].Complete) e.TasksComplete++;
						}
					}
				}
				catch { }

				try
				{
					if(VoteBanSystem.Instance != null && VoteBanSystem.Instance.Votes != null
						&& VoteBanSystem.Instance.Votes.ContainsKey(data.ClientId))
					{
						e.Votekick = VoteBanSystem.Instance.Votes[data.ClientId].Count;
					}
				}
				catch { }

				entries.Add(e);
				if(entries.Count > MaxEntries) entries.RemoveRange(0, entries.Count - MaxEntries);
			}
			catch { }
		}

		public static void Clear() => entries.Clear();

		// Builds one line for an entry, honoring the include toggles. richText=true colours the
		// name/role for on-screen preview; false produces plain text for the exported .txt file.
		public static string FormatEntry(Entry e, bool richText, RecordChat cfg)
		{
			if(e == null) return "";

			StringBuilder sb = new StringBuilder();

			if(cfg.IncludeTimestamp)
				sb.Append('[').Append(e.Time.ToString("HH:mm:ss")).Append("] ");

			if(cfg.IncludeDeadTag && e.IsDead)
				sb.Append(richText ? "<color=#ff5555>[DEAD]</color> " : "[DEAD] ");

			if(richText && cfg.IncludeColor)
				sb.Append($"<color=#{e.ColorHex}>{e.Name}</color>");
			else
				sb.Append(e.Name);

			if(cfg.IncludeRole && !string.IsNullOrEmpty(e.RoleName))
				sb.Append(richText ? $" <color=#{e.RoleColorHex}>({e.RoleName})</color>" : $" ({e.RoleName})");

			if(cfg.IncludeLevel)
				sb.Append($" Lv:{e.Level}");

			if(cfg.IncludeTasks && e.HasTasks)
				sb.Append($" Tasks:{e.TasksComplete}/{e.TasksTotal}");

			if(cfg.IncludeFriendCode && !string.IsNullOrEmpty(e.FriendCode))
				sb.Append($" {e.FriendCode}");

			sb.Append(": ").Append(e.Text);
			return sb.ToString();
		}

		// Writes the whole log to a timestamped .txt in TextLogs. Returns the file path, or null
		// if there was nothing to write / an error occurred.
		public static string ExportToFile()
		{
			try
			{
				if(entries.Count == 0) return null;

				EnsureFolder();

				string path = Path.Combine(TextLogsDir, $"ChatLog_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt");

				StringBuilder sb = new StringBuilder();
				sb.AppendLine($"# Hydra Chat Log - exported {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
				sb.AppendLine($"# {entries.Count} message(s)");
				sb.AppendLine();

				RecordChat cfg = ModuleManager.recordChat;
				foreach(Entry e in entries) sb.AppendLine(FormatEntry(e, false, cfg));

				File.WriteAllText(path, sb.ToString());
				return path;
			}
			catch { return null; }
		}

		[HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
		class AddChatPatch
		{
			// Highest priority so we capture the message before ChatTimestamps appends its suffix
			[HarmonyPriority(Priority.High)]
			static void Prefix(PlayerControl sourcePlayer, string chatText)
			{
				if(!Instance.Enabled) return;
				Capture(sourcePlayer, chatText);
			}
		}
	}
}
