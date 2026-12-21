using BepInEx;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace HydraMenu.music
{
	// Local music player for Windows. Songs are read from a "HydraMusic" folder inside
	// BepInEx/plugins (see Folder) and played through the Windows MCI media interface
	// (winmm.dll), NOT through Unity.
	//
	// Why MCI: Unity's runtime audio loading needs UnityWebRequestMultimedia + the
	// DownloadHandlerAudioClip(string, AudioType) constructor, and that constructor is not
	// present in the Among Us interop assemblies ("Method not found" at runtime). MCI is part
	// of every Windows install, decodes mp3 / m4a / mp4 audio / wav / wma through the system
	// codecs, and gives us position/length queries for the time display.
	//
	// Everything runs on the main thread from Tick() (called by MainUI.OnGUI), so no threads
	// and no coroutines are involved.
	internal static class MusicPlayer
	{
		private enum AudioFormat
		{
			Unknown,
			Mp3,
			Ogg,
			Wav,
			DirectShow, // m4a / mp4 / aac / wma
			Flac
		}

		private const string Alias = "hydramusic";
		private const string FolderName = "HydraMusic";
		private const int MaxTracks = 500;

		// Options (kept for the session; the panel has all the controls)
		public static float Volume = 0.6f;
		public static bool Loop = true;
		public static bool Shuffle = false;
		public static bool ShowHud = true;
		public static bool NotifyOnSwitch = false;

		public static readonly List<string> Tracks = new List<string>();

		private static readonly Dictionary<string, AudioFormat> typeCache = new Dictionary<string, AudioFormat>(StringComparer.OrdinalIgnoreCase);

		private static string folder;
		private static string status = "no track loaded";
		private static string skippedExample;
		private static int index = -1;
		private static int skippedFiles;
		private static int lastTickFrame = -1;
		private static int volumeApplied = -1;
		private static bool opened;
		private static bool paused;
		private static bool started;
		private static bool volumeUnsupported;
		private static float startedAt;
		private static float lastScan = -1f;
		private static float lastPositionQuery = -1f;
		private static float lastModeQuery = -1f;
		private static int lengthMs;
		private static int positionMs;
		private static GUIStyle hudStyle;

		// ------------------------------------------------------------------ winmm

		[DllImport("winmm.dll", EntryPoint = "mciSendStringW", CharSet = CharSet.Unicode)]
		private static extern int mciSendString(string command, StringBuilder returnString, int returnLength, IntPtr callback);

		[DllImport("winmm.dll", EntryPoint = "mciGetErrorStringW", CharSet = CharSet.Unicode)]
		private static extern bool mciGetErrorString(int errorCode, StringBuilder buffer, int bufferSize);

		private static int Send(string command)
		{
			string ignored;
			return Send(command, out ignored);
		}

		private static int Send(string command, out string response)
		{
			response = "";

			try
			{
				StringBuilder buffer = new StringBuilder(256);
				int code = mciSendString(command, buffer, buffer.Capacity, IntPtr.Zero);
				response = buffer.ToString();

				if(code != 0)
				{
					Hydra.Log?.LogWarning($"[Music] mci '{command}' -> {code} ({ErrorText(code)})");
				}

				return code;
			}
			catch(Exception exception)
			{
				status = $"mci unavailable: {exception.Message}";
				Hydra.Log?.LogError($"[Music] mci call failed: {exception}");
				return -1;
			}
		}

		private static string ErrorText(int code)
		{
			try
			{
				StringBuilder buffer = new StringBuilder(256);
				if(mciGetErrorString(code, buffer, buffer.Capacity)) return buffer.ToString();
			}
			catch { }

			return $"error {code}";
		}

		private static int QueryInt(string command)
		{
			string response;

			if(Send(command, out response) != 0) return -1;

			if(int.TryParse(response.Trim(), out int value)) return value;

			return -1;
		}

		private static string QueryString(string command)
		{
			string response;
			Send(command, out response);

			return response.Trim().ToLowerInvariant();
		}

		// ------------------------------------------------------------------ folders

		private static string TryCombine(string root, string name)
		{
			try
			{
				if(string.IsNullOrEmpty(root)) return null;

				return Path.Combine(root, name);
			}
			catch
			{
				return null;
			}
		}

		// Every place we are willing to look, in priority order
		private static List<string> CandidateFolders()
		{
			List<string> candidates = new List<string>();

			void Add(string path)
			{
				if(string.IsNullOrEmpty(path)) return;
				if(candidates.Contains(path)) return;

				candidates.Add(path);
			}

			try
			{
				Add(TryCombine(Paths.PluginPath, FolderName));
			}
			catch { }

			try
			{
				Add(TryCombine(Path.GetDirectoryName(typeof(MusicPlayer).Assembly.Location), FolderName));
			}
			catch { }

			try
			{
				Add(TryCombine(Paths.ConfigPath, FolderName));
			}
			catch { }

			try
			{
				Add(TryCombine(Paths.GameRootPath, FolderName));
			}
			catch { }

			Add(FolderName); // last resort: relative to the game's working directory

			return candidates;
		}

		private static string PluginsRoot()
		{
			try
			{
				return Paths.PluginPath;
			}
			catch
			{
				try
				{
					return Path.GetDirectoryName(typeof(MusicPlayer).Assembly.Location);
				}
				catch
				{
					return null;
				}
			}
		}

		public static string Folder
		{
			get
			{
				if(folder == null) folder = ResolveFolder();

				return folder;
			}
		}

		private static string ResolveFolder()
		{
			List<string> candidates = CandidateFolders();

			foreach(string candidate in candidates)
			{
				try
				{
					if(!Directory.Exists(candidate)) continue;

					string[] files = Directory.GetFiles(candidate, "*", SearchOption.AllDirectories);

					foreach(string file in files)
					{
						if(DetectType(file) != AudioFormat.Unknown) return candidate;
					}
				}
				catch { }
			}

			foreach(string candidate in candidates)
			{
				try
				{
					if(Directory.Exists(candidate)) return candidate;
				}
				catch { }
			}

			return candidates.Count > 0 ? candidates[0] : FolderName;
		}

		// ------------------------------------------------------------------ detection

		// Extension first, file content second: downloaded songs often have no extension at all
		private static AudioFormat DetectType(string path)
		{
			string extension = Path.GetExtension(path);

			if(!string.IsNullOrEmpty(extension))
			{
				switch(extension.ToLowerInvariant())
				{
					case ".mp3": return AudioFormat.Mp3;
					case ".ogg": return AudioFormat.Ogg;
					case ".wav": return AudioFormat.Wav;
					case ".m4a":
					case ".m4b":
					case ".aac":
					case ".mp4":
					case ".wma":
						return AudioFormat.DirectShow;
					case ".flac":
						return AudioFormat.Flac;
				}
			}

			return SniffType(path);
		}

		private static AudioFormat SniffType(string path)
		{
			try
			{
				using(FileStream stream = File.OpenRead(path))
				{
					byte[] header = new byte[12];
					int read = stream.Read(header, 0, header.Length);

					if(read < 4) return AudioFormat.Unknown;

					if(header[0] == (byte)'I' && header[1] == (byte)'D' && header[2] == (byte)'3') return AudioFormat.Mp3;
					if(header[0] == 0xFF && (header[1] & 0xE0) == 0xE0) return AudioFormat.Mp3;

					if(header[0] == (byte)'O' && header[1] == (byte)'g' && header[2] == (byte)'g' && header[3] == (byte)'S') return AudioFormat.Ogg;

					if(header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F') return AudioFormat.Wav;

					if(read >= 8 && header[4] == (byte)'f' && header[5] == (byte)'t' && header[6] == (byte)'y' && header[7] == (byte)'p') return AudioFormat.DirectShow;

					if(header[0] == (byte)'f' && header[1] == (byte)'L' && header[2] == (byte)'a' && header[3] == (byte)'C') return AudioFormat.Flac;
				}
			}
			catch { }

			return AudioFormat.Unknown;
		}

		private static string MciTypeFor(AudioFormat format)
		{
			// waveaudio is the plain wave device; everything else goes through DirectShow
			return format == AudioFormat.Wav ? "type waveaudio" : "type mpegvideo";
		}

		// ------------------------------------------------------------------ scan

		private static void ScanFolder(string root, bool recursive, ref int scanned)
		{
			try
			{
				if(string.IsNullOrEmpty(root) || !Directory.Exists(root)) return;

				string[] files = Directory.GetFiles(root, "*", recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);

				foreach(string file in files)
				{
					if(Tracks.Count >= MaxTracks) return;

					scanned++;

					AudioFormat format = DetectType(file);

					if(format == AudioFormat.Unknown || format == AudioFormat.Flac)
					{
						skippedFiles++;

						if(skippedExample == null) skippedExample = Path.GetFileName(file);
						if(skippedFiles <= 10) Hydra.Log?.LogInfo($"[Music] skipped (not supported): {Path.GetFileName(file)}");

						continue;
					}

					if(Tracks.Contains(file)) continue;

					typeCache[file] = format;
					Tracks.Add(file);

					Hydra.Log?.LogInfo($"[Music] found {Path.GetFileName(file)} -> {format}");
				}
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Music] scan of {root} failed: {exception.Message}");
			}
		}

		public static void Refresh()
		{
			Tracks.Clear();
			typeCache.Clear();
			skippedFiles = 0;
			skippedExample = null;

			try
			{
				folder = ResolveFolder();

				try
				{
					if(!Directory.Exists(folder)) Directory.CreateDirectory(folder);
				}
				catch { }

				int scanned = 0;
				ScanFolder(folder, true, ref scanned);

				// Last resort: the whole plugins tree
				if(Tracks.Count == 0)
				{
					string plugins = PluginsRoot();

					if(!string.IsNullOrEmpty(plugins) && plugins != folder) ScanFolder(plugins, true, ref scanned);
				}

				Tracks.Sort(StringComparer.OrdinalIgnoreCase);

				status = Tracks.Count == 0
					? $"no playable audio found ({skippedFiles} skipped) - mp3/m4a/wav"
					: $"{Tracks.Count} track(s) found";

				Hydra.Log?.LogInfo($"[Music] folder={folder} tracks={Tracks.Count} skipped={skippedFiles}");
			}
			catch(Exception exception)
			{
				status = $"scan failed: {exception.Message}";
				Hydra.Log?.LogError($"[Music] refresh failed: {exception}");
			}

			if(index >= Tracks.Count) index = -1;
		}

		public static void OpenFolder()
		{
			try
			{
				if(!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);

				Application.OpenURL("file:///" + Folder.Replace("\\", "/").Replace(" ", "%20"));
			}
			catch(Exception exception)
			{
				status = $"cannot open folder: {exception.Message}";
			}
		}

		// ------------------------------------------------------------------ info

		public static string Status { get { return status; } }
		public static string SkippedExample { get { return skippedExample ?? ""; } }
		public static bool Loading { get { return false; } }
		public static bool HasTrack { get { return index >= 0 && index < Tracks.Count; } }
		public static bool IsPaused { get { return paused; } }

		public static bool IsPlaying
		{
			get { return opened && started && !paused; }
		}

		public static string CurrentTitle
		{
			get { return HasTrack ? Path.GetFileNameWithoutExtension(Tracks[index]) : ""; }
		}

		public static float Duration
		{
			get { return lengthMs > 0 ? lengthMs / 1000f : 0f; }
		}

		public static float CurrentTime
		{
			get
			{
				if(!opened) return 0f;

				// MCI queries are cheap but not free: refresh at most 4 times per second
				if(Time.unscaledTime - lastPositionQuery > 0.25f)
				{
					lastPositionQuery = Time.unscaledTime;

					int position = QueryInt($"status {Alias} position");
					if(position >= 0) positionMs = position;
				}

				return positionMs / 1000f;
			}
		}

		public static string FormatTime(float seconds)
		{
			if(seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) seconds = 0f;

			int total = Mathf.FloorToInt(seconds);
			return $"{total / 60}:{total % 60:00}";
		}

		// ------------------------------------------------------------------ playback

		private static void CloseDevice()
		{
			if(!opened) return;

			Send($"close {Alias}");

			opened = false;
			started = false;
			paused = false;
			volumeApplied = -1;
			positionMs = 0;
			lengthMs = 0;
		}

		private static bool OpenTrack(int target)
		{
			if(target < 0 || target >= Tracks.Count) return false;

			CloseDevice();

			string path = Tracks[target];

			if(!typeCache.TryGetValue(path, out AudioFormat format)) format = DetectType(path);

			if(format == AudioFormat.Ogg)
			{
				status = "ogg is not supported by the Windows player - convert to mp3";
				return false;
			}

			if(format == AudioFormat.Flac)
			{
				status = "flac is not supported - convert to mp3";
				return false;
			}

			int code = Send($"open \"{path}\" {MciTypeFor(format)} alias {Alias}");

			if(code != 0)
			{
				opened = false;
				status = $"cannot open {Path.GetFileName(path)}: {ErrorText(code)}";
				return false;
			}

			index = target;
			opened = true;
			started = false;
			paused = false;
			positionMs = 0;
			lengthMs = Mathf.Max(0, QueryInt($"status {Alias} length"));

			ApplyVolume();

			status = $"ready: {Path.GetFileName(path)}";
			Hydra.Log?.LogInfo($"[Music] opened {path} ({format}, {lengthMs} ms)");

			return true;
		}

		private static void ApplyVolume()
		{
			if(!opened || volumeUnsupported) return;

			int target = Mathf.RoundToInt(Mathf.Clamp01(Volume) * 1000f);
			if(target == volumeApplied) return;

			int code = Send($"setaudio {Alias} volume to {target}");

			if(code == 0)
			{
				volumeApplied = target;
				return;
			}

			// The plain wave device has no software volume; stop trying
			volumeUnsupported = true;
			Hydra.Log?.LogInfo("[Music] volume control is not available for this device");
		}

		private static void StartPlayback()
		{
			if(!opened) return;

			int code = Send($"play {Alias}");

			if(code != 0)
			{
				status = $"play failed: {ErrorText(code)}";
				return;
			}

			started = true;
			paused = false;
			startedAt = Time.unscaledTime;
			status = $"playing {Path.GetFileName(Tracks[index])}";

			if(NotifyOnSwitch && Hydra.notifications != null)
			{
				Hydra.notifications.Send("Music", Path.GetFileNameWithoutExtension(Tracks[index]), 3);
			}
		}

		public static void Play()
		{
			if(Tracks.Count == 0) Refresh();
			if(Tracks.Count == 0) return;

			if(opened)
			{
				if(paused)
				{
					Send($"resume {Alias}");
					paused = false;
				}
				else if(!started)
				{
					StartPlayback();
				}

				return;
			}

			if(OpenTrack(index < 0 ? 0 : index)) StartPlayback();
		}

		public static void TogglePause()
		{
			if(!opened)
			{
				Play();
				return;
			}

			if(paused)
			{
				Send($"resume {Alias}");
				paused = false;
			}
			else
			{
				Send($"pause {Alias}");
				paused = true;
			}
		}

		public static void Next()
		{
			if(Tracks.Count == 0) Refresh();
			if(Tracks.Count == 0) return;

			int target;

			if(Shuffle && Tracks.Count > 1)
			{
				target = UnityEngine.Random.Range(0, Tracks.Count);
				if(target == index) target = (target + 1) % Tracks.Count;
			}
			else
			{
				target = index + 1;
				if(target >= Tracks.Count) target = 0;
			}

			if(OpenTrack(target)) StartPlayback();
		}

		public static void Previous()
		{
			if(Tracks.Count == 0) Refresh();
			if(Tracks.Count == 0) return;

			int target = index - 1;
			if(target < 0) target = Tracks.Count - 1;

			if(OpenTrack(target)) StartPlayback();
		}

		public static void PlayIndex(int target)
		{
			if(target < 0 || target >= Tracks.Count) return;

			if(OpenTrack(target)) StartPlayback();
		}

		public static void Stop()
		{
			CloseDevice();
			status = "stopped";
		}

		public static void Seek(float seconds)
		{
			if(!opened) return;

			int target = Mathf.Max(0, Mathf.RoundToInt(seconds * 1000f));

			if(Send($"seek {Alias} to {target}") != 0) return;

			positionMs = target;

			// seek pauses the device, so restart playback unless the user paused it
			if(started && !paused) Send($"play {Alias}");
		}

		private static void HandleTrackEnd()
		{
			if(Loop)
			{
				Next();
				return;
			}

			if(index + 1 < Tracks.Count)
			{
				if(OpenTrack(index + 1)) StartPlayback();
				return;
			}

			CloseDevice();
			status = "playlist finished";
		}

		// Called every frame from MainUI.OnGUI, whether the menu is open or not
		public static void Tick()
		{
			try
			{
				// OnGUI fires several times per frame
				if(Time.frameCount == lastTickFrame) return;
				lastTickFrame = Time.frameCount;

				// Keep scanning while nothing was found, so dropping files in while the game
				// runs works without pressing Refresh
				float scanInterval = skippedFiles > 40 ? 15f : 2f;

				if(Tracks.Count == 0 && Time.unscaledTime - lastScan > scanInterval)
				{
					lastScan = Time.unscaledTime;
					Refresh();
				}

				if(!opened || !started) return;

				ApplyVolume();

				if(paused) return;

				// End of track detection: MCI reports "stopped" when playback finished
				if(Time.unscaledTime - lastModeQuery < 0.5f) return;
				lastModeQuery = Time.unscaledTime;

				if(Time.unscaledTime - startedAt < 1f) return;

				string mode = QueryString($"status {Alias} mode");

				if(mode == "stopped") HandleTrackEnd();
			}
			catch { }
		}

		// Now-playing HUD line (bottom-right corner), drawn from MainUI.OnGUI
		public static void RenderHud()
		{
			try
			{
				if(!ShowHud) return;
				if(!HasTrack && !IsPlaying) return;
				if(Event.current == null || Event.current.type != EventType.Repaint) return;

				if(hudStyle == null)
				{
					int font = Mathf.RoundToInt(15f * Mathf.Max(1f, Screen.height / 1080f));

					hudStyle = new GUIStyle(GUI.skin.label)
					{
						alignment = TextAnchor.LowerRight,
						fontSize = font,
						fontStyle = FontStyle.Bold,
						richText = false
					};
					hudStyle.normal.textColor = Color.white;
				}

				float dpi = Mathf.Max(1f, Screen.height / 1080f);
				float pad = 10f * dpi;
				float height = 26f * dpi;

				string text = paused
					? $"♪ {CurrentTitle} (paused)"
					: $"♪ {CurrentTitle}  {FormatTime(CurrentTime)} / {FormatTime(Duration)}";

				Rect rect = new Rect(pad, Screen.height - height * 2f - pad, Screen.width - pad * 2f, height);

				GUI.color = new Color(0f, 0f, 0f, 0.8f);
				GUI.Label(new Rect(rect.x + 1.5f * dpi, rect.y + 1.5f * dpi, rect.width, rect.height), text, hudStyle);
				GUI.color = Color.white;
				GUI.Label(rect, text, hudStyle);
			}
			catch { }
		}
	}
}
