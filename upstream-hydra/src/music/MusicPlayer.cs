using BepInEx;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace HydraMenu.music
{
	// Local music player. It looks for a "HydraMusic" folder in several places (next to the
	// plugin DLL first) and plays .mp3 / .ogg / .wav files through a dedicated 2D AudioSource
	// that survives scene changes.
	//
	// Folder resolution is deliberately forgiving, because "the player finds no songs" is
	// almost always a path problem:
	//   1. <BepInEx>/plugins/HydraMusic            (created automatically, this is the default)
	//   2. <folder containing HydraMenu.dll>/HydraMusic
	//   3. <BepInEx>/config/HydraMusic
	//   4. <game root>/HydraMusic
	// If none of them has any audio file, the whole plugins tree is scanned once as a last
	// resort, so dropping songs anywhere under BepInEx/plugins also works.
	//
	// Files are decoded through UnityWebRequestMultimedia (file:// URL), so no external
	// decoder or extra DLL is needed - Unity's own audio pipeline handles the formats.
	//
	// Tick() is called from MainUI.OnGUI (frame-guarded), so playback and the HUD overlay keep
	// working while the menu is closed and even in the main menu.
	internal static class MusicPlayer
	{
		public static readonly List<string> Tracks = new List<string>();

		// Options (kept for the session; the panel has all the controls)
		public static float Volume = 0.6f;
		public static bool Loop = true;
		public static bool Shuffle = false;
		public static bool ShowHud = true;
		public static bool NotifyOnSwitch = false;

		private const string FolderName = "HydraMusic";
		private const int MaxTracks = 500;

		private static AudioSource source;
		private static UnityWebRequest request;
		private static int index = -1;
		private static bool paused;
		private static bool pendingAutoplay;
		private static float loadedAt;
		private static float lastScan = -1f;
		private static int lastTickFrame = -1;
		private static string folder;
		private static readonly Dictionary<string, AudioType> typeCache = new Dictionary<string, AudioType>(StringComparer.OrdinalIgnoreCase);
		private static int skippedFiles;
		private static string skippedExample;
		private static string status = "no track loaded";
		private static GUIStyle hudStyle;

		// ------------------------------------------------------------------ folders

		// Extension first, file content second. Lots of downloaded songs have no extension at
		// all (Telegram, Discord, browser temp files), so the header bytes decide those.
		private static AudioType? DetectType(string path)
		{
			string extension = Path.GetExtension(path);

			if(!string.IsNullOrEmpty(extension))
			{
				switch(extension.ToLowerInvariant())
				{
					case ".mp3": return AudioType.MPEG;
					case ".ogg": return AudioType.OGGVORBIS;
					case ".wav": return AudioType.WAV;
					case ".m4a":
					case ".m4b":
					case ".aac":
					case ".mp4":
						return AudioType.ACC;
					case ".aiff":
					case ".aif":
						return AudioType.AIFF;
					case ".flac":
						return null; // Unity cannot decode FLAC at runtime
				}
			}

			return SniffType(path);
		}

		// Reads the first bytes of a file and matches the well-known audio container headers
		private static AudioType? SniffType(string path)
		{
			try
			{
				using(FileStream stream = File.OpenRead(path))
				{
					byte[] header = new byte[12];
					int read = stream.Read(header, 0, header.Length);

					if(read < 4) return null;

					// "ID3" tag or an MPEG frame sync (0xFF 0xEx/0xFx)
					if(header[0] == (byte)'I' && header[1] == (byte)'D' && header[2] == (byte)'3') return AudioType.MPEG;
					if(header[0] == 0xFF && (header[1] & 0xE0) == 0xE0) return AudioType.MPEG;

					// "OggS"
					if(header[0] == (byte)'O' && header[1] == (byte)'g' && header[2] == (byte)'g' && header[3] == (byte)'S') return AudioType.OGGVORBIS;

					// "RIFF" ... "WAVE"
					if(header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F') return AudioType.WAV;

					// MP4 / M4A: "....ftyp"
					if(read >= 8 && header[4] == (byte)'f' && header[5] == (byte)'t' && header[6] == (byte)'y' && header[7] == (byte)'p') return AudioType.ACC;

					// "fLaC": not decodable at runtime
					if(header[0] == (byte)'f' && header[1] == (byte)'L' && header[2] == (byte)'a' && header[3] == (byte)'C') return null;
				}
			}
			catch { }

			return null;
		}

		private static bool IsAudio(string path)
		{
			return DetectType(path).HasValue;
		}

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

		// The first candidate folder that actually contains audio files, otherwise the default
		// one (which is then created so the user has somewhere to drop files).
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
						if(IsAudio(file)) return candidate;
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

		private static void ScanFolder(string root, List<string> into, bool recursive, ref int scanned)
		{
			try
			{
				if(string.IsNullOrEmpty(root) || !Directory.Exists(root)) return;

				string[] files = Directory.GetFiles(root, "*", recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);

				foreach(string file in files)
				{
					if(into.Count >= MaxTracks) return;

					scanned++;

					AudioType? type = DetectType(file);

					if(!type.HasValue)
					{
						skippedFiles++;
						if(skippedExample == null) skippedExample = Path.GetFileName(file);

						if(skippedFiles <= 10)
						{
							Hydra.Log?.LogInfo($"[Music] skipped (not audio): {Path.GetFileName(file)}");
						}

						continue;
					}

					if(into.Contains(file)) continue;

					typeCache[file] = type.Value;
					into.Add(file);

					Hydra.Log?.LogInfo($"[Music] found {Path.GetFileName(file)} -> {type.Value}");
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

				// Create the default folder even when nothing was found, so "Open folder" has
				// somewhere to point at
				try
				{
					if(!Directory.Exists(folder)) Directory.CreateDirectory(folder);
				}
				catch { }

				int scanned = 0;
				ScanFolder(folder, Tracks, true, ref scanned);

				// Last resort: the whole plugins tree (a single level of subfolders usually)
				if(Tracks.Count == 0)
				{
					string plugins = PluginsRoot();

					if(!string.IsNullOrEmpty(plugins) && plugins != folder) ScanFolder(plugins, Tracks, true, ref scanned);
				}

				Tracks.Sort(StringComparer.OrdinalIgnoreCase);

				status = Tracks.Count == 0
					? $"no decodable audio found ({skippedFiles} file(s) skipped) - use mp3/ogg/wav/m4a"
					: $"{Tracks.Count} track(s) found";

				Hydra.Log?.LogInfo($"[Music] folder={folder} plugins={PluginsRoot()} tracks={Tracks.Count}");

				if(Tracks.Count > 0)
				{
					Hydra.Log?.LogInfo($"[Music] first track: {Path.GetFileName(Tracks[0])}");
				}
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

				string url = "file:///" + Folder.Replace("\\", "/").Replace(" ", "%20");
				Application.OpenURL(url);
			}
			catch(Exception exception)
			{
				status = $"cannot open folder: {exception.Message}";
			}
		}

		// ------------------------------------------------------------------ info

		public static string Status { get { return status; } }
		public static string SkippedExample { get { return skippedExample ?? ""; } }
		public static bool Loading { get { return request != null; } }
		public static bool HasTrack { get { return index >= 0 && index < Tracks.Count; } }
		public static bool IsPaused { get { return paused; } }

		public static bool IsPlaying
		{
			get { return source != null && source.clip != null && source.isPlaying; }
		}

		public static string CurrentTitle
		{
			get { return HasTrack ? Path.GetFileNameWithoutExtension(Tracks[index]) : ""; }
		}

		public static float CurrentTime
		{
			get { return source != null && source.clip != null ? source.time : 0f; }
		}

		public static float Duration
		{
			get { return source != null && source.clip != null ? source.clip.length : 0f; }
		}

		public static string FormatTime(float seconds)
		{
			if(seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) seconds = 0f;

			int total = Mathf.FloorToInt(seconds);
			return $"{total / 60}:{total % 60:00}";
		}

		// ------------------------------------------------------------------ transport

		public static void Play()
		{
			if(Tracks.Count == 0) Refresh();
			if(Tracks.Count == 0) return;

			if(source != null && source.clip != null && paused)
			{
				source.UnPause();
				paused = false;
				return;
			}

			if(source != null && source.clip != null && !source.isPlaying)
			{
				source.Play();
				paused = false;
				return;
			}

			if(HasTrack && Loading) return;

			LoadTrack(index < 0 ? 0 : index, true);
		}

		public static void TogglePause()
		{
			if(source == null || source.clip == null)
			{
				Play();
				return;
			}

			if(paused)
			{
				source.UnPause();
				paused = false;
			}
			else
			{
				source.Pause();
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

			LoadTrack(target, true);
		}

		public static void Previous()
		{
			if(Tracks.Count == 0) Refresh();
			if(Tracks.Count == 0) return;

			int target = index - 1;
			if(target < 0) target = Tracks.Count - 1;

			LoadTrack(target, true);
		}

		public static void PlayIndex(int target)
		{
			if(target < 0 || target >= Tracks.Count) return;

			LoadTrack(target, true);
		}

		public static void Stop()
		{
			if(source != null)
			{
				source.Stop();
				source.clip = null;
			}

			paused = false;
			status = "stopped";
		}

		public static void Seek(float seconds)
		{
			if(source == null || source.clip == null) return;

			float target = Mathf.Clamp(seconds, 0f, Mathf.Max(0f, Duration - 0.05f));
			source.time = target;
		}

		// ------------------------------------------------------------------ internals

		private static AudioType TypeFor(string path)
		{
			if(typeCache.TryGetValue(path, out AudioType cached)) return cached;

			AudioType? detected = DetectType(path);

			return detected ?? AudioType.MPEG;
		}

		private static AudioSource EnsureSource()
		{
			if(source != null) return source;

			try
			{
				GameObject holder = new GameObject("HydraMusicPlayer");
				UnityEngine.Object.DontDestroyOnLoad(holder);

				source = holder.AddComponent<AudioSource>();
				source.playOnAwake = false;
				source.loop = false;
				source.spatialBlend = 0f; // pure 2D
				source.volume = Mathf.Clamp01(Volume);

				Hydra.Log?.LogInfo("[Music] audio source created");
			}
			catch(Exception exception)
			{
				status = $"audio init failed: {exception.Message}";
				Hydra.Log?.LogError($"[Music] audio source failed: {exception}");
			}

			return source;
		}

		private static void ReleaseRequest()
		{
			if(request == null) return;

			try
			{
				request.Dispose();
			}
			catch { }

			request = null;
		}

		private static void LoadTrack(int target, bool autoplay)
		{
			if(target < 0 || target >= Tracks.Count) return;
			if(EnsureSource() == null) return;

			index = target;
			pendingAutoplay = autoplay;
			paused = false;
			ReleaseRequest();

			try
			{
				status = $"loading {Path.GetFileName(Tracks[index])}";
				Hydra.Log?.LogInfo($"[Music] loading {Tracks[index]}");

				request = UnityWebRequestMultimedia.GetAudioClip(new Uri(Tracks[index]).AbsoluteUri, TypeFor(Tracks[index]));
				request.SendWebRequest();
			}
			catch(Exception exception)
			{
				status = $"load failed: {exception.Message}";
				Hydra.Log?.LogError($"[Music] load failed: {exception}");
				ReleaseRequest();
			}
		}

		private static void FinishLoad()
		{
			if(request == null || !request.isDone) return;

			bool success = request.result == UnityWebRequest.Result.Success;

			if(success)
			{
				try
				{
					AudioClip loaded = DownloadHandlerAudioClip.GetContent(request);

					if(loaded != null && source != null)
					{
						source.Stop();
						source.clip = loaded;
						loadedAt = Time.unscaledTime;
						status = $"playing {Path.GetFileName(Tracks[index])}";

						if(pendingAutoplay)
						{
							source.Play();
							paused = false;
						}

						if(NotifyOnSwitch && Hydra.notifications != null)
						{
							Hydra.notifications.Send("Music", Path.GetFileNameWithoutExtension(Tracks[index]), 3);
						}

						Hydra.Log?.LogInfo($"[Music] decoded {Path.GetFileName(Tracks[index])} ({loaded.length:F1}s)");
					}
					else
					{
						status = "could not decode this file";
						Hydra.Log?.LogWarning("[Music] decoded clip was null");
					}
				}
				catch(Exception exception)
				{
					status = $"decode failed: {exception.Message}";
					Hydra.Log?.LogError($"[Music] decode failed: {exception}");
				}
			}
			else
			{
				status = $"load failed: {request.error}";
				Hydra.Log?.LogWarning($"[Music] request error: {request.error}");
			}

			ReleaseRequest();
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
				LoadTrack(index + 1, true);
				return;
			}

			source.Stop();
			paused = true;
			status = "playlist finished";
		}

		// Called every frame from MainUI.OnGUI, whether the menu is open or not
		public static void Tick()
		{
			try
			{
				// Called from OnGUI, which fires several times per frame
				if(Time.frameCount == lastTickFrame) return;
				lastTickFrame = Time.frameCount;

				FinishLoad();

				// Keep scanning while nothing was found, so dropping files in while the game
				// runs works without pressing Refresh. Back off when the last scan had to walk
				// the whole plugins tree (hundreds of files) so we do not do that every second.
				float scanInterval = skippedFiles > 40 ? 15f : 2f;

				if(Tracks.Count == 0 && Time.unscaledTime - lastScan > scanInterval)
				{
					lastScan = Time.unscaledTime;
					Refresh();
				}

				if(source == null) return;

				source.volume = Mathf.Clamp01(Volume);

				// Track ended on its own (not paused, clip assigned, nothing playing)
				if(!paused && source.clip != null && !source.isPlaying && Time.unscaledTime - loadedAt > 0.5f)
				{
					HandleTrackEnd();
				}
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
