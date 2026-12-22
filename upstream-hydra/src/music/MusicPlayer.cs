using BepInEx;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace HydraMenu.music
{
	// Local music player for Windows.
	//
	// Songs are read from a "HydraMusic" folder inside BepInEx/plugins (created automatically)
	// and played like this:
	//   1. AudioDecoder (NAudio) decodes the file to raw float samples on a worker thread.
	//   2. The samples are pushed into a Unity AudioClip on the main thread.
	//   3. A normal AudioSource plays that clip, so time / length / volume / seek all come from
	//      Unity itself.
	//
	// This is the OnyxMenu (Veltrix-s/OnyxMenu) approach, and it is the only one that works
	// here: Unity cannot load files at runtime in Among Us IL2CPP (DownloadHandlerAudioClip is
	// missing from the interop assemblies) and MCI/winmm cannot open m4a (no DirectShow AAC
	// decoder on modern Windows).
	//
	// Tick() is called every frame from MainUI.OnGUI.
	internal static class MusicPlayer
	{
		private enum AudioFormat
		{
			Unknown,
			Mp3,
			Ogg,
			Wav,
			MediaFoundation, // m4a / mp4 / aac / wma
			Flac
		}

		private const string FolderName = "HydraMusic";
		private const int MaxTracks = 500;

		// Options (kept for the session; the Music tab has all the controls)
		public static float Volume = 0.6f;
		public static bool Loop = true;
		public static bool Shuffle = false;
		public static bool ShowHud = true;
		public static bool NotifyOnSwitch = false;

		public static readonly List<string> Tracks = new List<string>();

		private static readonly Dictionary<string, AudioFormat> typeCache = new Dictionary<string, AudioFormat>(StringComparer.OrdinalIgnoreCase);

		private static AudioSource source;
		private static AudioClip clip;
		private static Task<AudioDecoder.Result> decode;
		private static int decodeIndex = -1;
		private static bool decodeAutoPlay;
		private static bool started;
		private static bool paused;
		private static float startedAt;
		private static int index = -1;
		private static int lastTickFrame = -1;
		private static float lastScan = -1f;
		private static string folder;
		private static string status = "no track loaded";
		private static string skippedExample;
		private static int skippedFiles;
		private static GUIStyle hudStyle;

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

			Add(FolderName);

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
						return AudioFormat.MediaFoundation;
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

					if(read >= 8 && header[4] == (byte)'f' && header[5] == (byte)'t' && header[6] == (byte)'y' && header[7] == (byte)'p') return AudioFormat.MediaFoundation;

					if(header[0] == (byte)'f' && header[1] == (byte)'L' && header[2] == (byte)'a' && header[3] == (byte)'C') return AudioFormat.Flac;
				}
			}
			catch { }

			return AudioFormat.Unknown;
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

					if(format == AudioFormat.Unknown)
					{
						skippedFiles++;

						if(skippedExample == null) skippedExample = Path.GetFileName(file);
						if(skippedFiles <= 10) Hydra.Log?.LogInfo($"[Music] skipped (not audio): {Path.GetFileName(file)}");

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

				if(Tracks.Count == 0)
				{
					string plugins = PluginsRoot();

					if(!string.IsNullOrEmpty(plugins) && plugins != folder) ScanFolder(plugins, true, ref scanned);
				}

				Tracks.Sort(StringComparer.OrdinalIgnoreCase);

				status = Tracks.Count == 0
					? $"no audio files found ({skippedFiles} skipped)"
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

		// Called once from Hydra.Load: creates the music folder (and a small README) so nobody
		// has to create it by hand, and logs where it is.
		public static void Initialize()
		{
			try
			{
				string path = Folder;

				if(!Directory.Exists(path)) Directory.CreateDirectory(path);

				string readme = Path.Combine(path, "README.txt");

				if(!File.Exists(readme))
				{
					string text =
						"HydraPlusPlus music folder\r\n" +
						"===========================\r\n\r\n" +
						"Put your songs in this folder (subfolders are fine).\r\n\r\n" +
						"Supported: mp3, wav, m4a, mp4, aac, wma, ogg, flac.\r\n" +
						"Files without an extension are detected by their content.\r\n\r\n" +
						"Then open the game menu, go to the Music tab and press \"Refresh list\".\r\n" +
						"You can delete this file, it is only created once.\r\n";

					File.WriteAllText(readme, text);
				}

				Hydra.Log?.LogInfo($"[Music] folder ready: {path}");

				// Load the embedded NAudio assemblies and prove they really work, so a broken
				// build shows up in the log instead of as a mysterious decode error later
				NaudioLoader.Preload();
				bool ready = NaudioLoader.Ready;

				if(ready)
				{
					try
					{
						Type probe = typeof(NAudio.Wave.MediaFoundationReader);
						Hydra.Log?.LogInfo($"[Music] NAudio ready ({probe.Assembly.GetName().Name})");
					}
					catch(Exception exception)
					{
						ready = false;
						Hydra.Log?.LogError($"[Music] NAudio loaded but the decoder type is missing: {exception.GetType().Name}: {exception.Message}");
					}
				}

				if(!ready) status = "NAudio yuklenemedi - DLL embed edilmemis";
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Music] folder setup failed: {exception.Message}");
			}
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
		public static bool Loading { get { return decode != null; } }
		public static bool HasTrack { get { return index >= 0 && index < Tracks.Count; } }
		public static bool IsPaused { get { return paused; } }
		public static bool IsPlaying { get { return clip != null && !paused && source != null && source.isPlaying; } }
		public static string BackendName { get { return "NAudio + AudioClip"; } }

		public static string CurrentTitle
		{
			get { return HasTrack ? Path.GetFileNameWithoutExtension(Tracks[index]) : ""; }
		}

		public static float Duration
		{
			get { return clip != null ? clip.length : 0f; }
		}

		public static float CurrentTime
		{
			get { return source != null && clip != null ? Mathf.Clamp(source.time, 0f, Duration) : 0f; }
		}

		public static string FormatTime(float seconds)
		{
			if(seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) seconds = 0f;

			int total = Mathf.FloorToInt(seconds);
			return $"{total / 60}:{total % 60:00}";
		}

		// ------------------------------------------------------------------ playback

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
				source.spatialBlend = 0f;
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

		private static void StopPlayback(bool clearClip)
		{
			if(source != null)
			{
				source.Stop();

				if(clearClip)
				{
					source.clip = null;
					clip = null;
				}
			}

			started = false;
			paused = false;
		}

		// Starts an asynchronous decode; Tick() turns the samples into an AudioClip on the main
		// thread, because AudioClip.Create may only run there.
		private static bool LoadIndex(int target, bool autoPlay)
		{
			if(target < 0 || target >= Tracks.Count) return false;

			NaudioLoader.Preload();

			if(!NaudioLoader.Ready)
			{
				status = "NAudio yuklenemedi - DLL embed edilmemis";
				Hydra.Log?.LogError("[Music] cannot play: NAudio is not loaded");

				return false;
			}

			StopPlayback(false);

			index = target;
			decodeIndex = target;
			decodeAutoPlay = autoPlay;
			status = $"decoding {Path.GetFileName(Tracks[target])}...";

			string path = Tracks[target];

			Hydra.Log?.LogInfo($"[Music] decoding {path}");

			try
			{
				decode = Task.Run(() => AudioDecoder.Decode(path));
			}
			catch(Exception exception)
			{
				decode = null;
				status = $"decode failed: {exception.GetType().Name}";
				Hydra.Log?.LogError($"[Music] decode task failed: {exception}");

				return false;
			}

			return true;
		}

		private static void FinishDecode()
		{
			if(decode == null || !decode.IsCompleted) return;

			Task<AudioDecoder.Result> finished = decode;
			decode = null;

			if(finished.IsFaulted)
			{
				Exception inner = finished.Exception != null && finished.Exception.InnerException != null
					? finished.Exception.InnerException
					: finished.Exception;

				status = $"decode failed: {inner?.GetType().Name}";
				Hydra.Log?.LogError($"[Music] decode failed: {finished.Exception}");

				return;
			}

			AudioDecoder.Result decoded = finished.Result;

			// The playlist may have been refreshed while the decode ran
			bool validIndex = decodeIndex >= 0 && decodeIndex < Tracks.Count;
			string title = validIndex ? Path.GetFileNameWithoutExtension(Tracks[decodeIndex]) : "track";

			if(decoded == null || decoded.Samples == null || decoded.Samples.Length == 0)
			{
				status = $"cannot decode {title}: {decoded?.Error}";
				Hydra.Log?.LogWarning($"[Music] decode error: {decoded?.Error}");

				return;
			}

			if(EnsureSource() == null) return;

			try
			{
				int lengthSamples = decoded.Samples.Length / Mathf.Max(1, decoded.Channels);

				AudioClip created = AudioClip.Create(
					title,
					lengthSamples,
					Mathf.Max(1, decoded.Channels),
					decoded.Frequency,
					false);

				created.SetData(decoded.Samples, 0);

				source.Stop();
				source.clip = created;
				source.volume = Mathf.Clamp01(Volume);
				source.time = 0f;

				clip = created;
				started = false;
				paused = false;

				Hydra.Log?.LogInfo($"[Music] decoded {lengthSamples} samples @ {decoded.Frequency}Hz {decoded.Channels}ch ({created.length:F1}s)");

				if(decodeAutoPlay) StartPlayback();
				else status = $"ready: {title}";
			}
			catch(Exception exception)
			{
				status = $"clip failed: {exception.GetType().Name}";
				Hydra.Log?.LogError($"[Music] AudioClip creation failed: {exception}");
			}
		}

		private static void StartPlayback()
		{
			if(source == null || clip == null) return;

			source.Play();

			started = true;
			paused = false;
			startedAt = Time.unscaledTime;
			status = $"playing {CurrentTitle}";

			if(NotifyOnSwitch && Hydra.notifications != null)
			{
				Hydra.notifications.Send("Music", CurrentTitle, 3);
			}
		}

		public static void Play()
		{
			if(Tracks.Count == 0) Refresh();
			if(Tracks.Count == 0) return;

			if(decode != null) return;

			if(clip == null)
			{
				LoadIndex(index < 0 ? 0 : index, true);

				return;
			}

			if(paused)
			{
				source.UnPause();
				paused = false;
			}
			else if(!source.isPlaying)
			{
				StartPlayback();
			}
		}

		public static void TogglePause()
		{
			if(source == null || clip == null)
			{
				Play();

				return;
			}

			if(paused || !source.isPlaying)
			{
				source.UnPause();
				source.Play();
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

			LoadIndex(target, true);
		}

		public static void Previous()
		{
			if(Tracks.Count == 0) Refresh();
			if(Tracks.Count == 0) return;

			int target = index - 1;
			if(target < 0) target = Tracks.Count - 1;

			LoadIndex(target, true);
		}

		public static void PlayIndex(int target)
		{
			if(target < 0 || target >= Tracks.Count) return;

			LoadIndex(target, true);
		}

		public static void Stop()
		{
			StopPlayback(true);
			status = "stopped";
		}

		public static void Seek(float seconds)
		{
			if(source == null || clip == null) return;

			source.time = Mathf.Clamp(seconds, 0f, Mathf.Max(0f, Duration - 0.05f));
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
				LoadIndex(index + 1, true);

				return;
			}

			StopPlayback(false);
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

				FinishDecode();

				// Keep scanning while nothing was found, so dropping files in while the game
				// runs works without pressing Refresh
				float scanInterval = skippedFiles > 40 ? 15f : 2f;

				if(Tracks.Count == 0 && Time.unscaledTime - lastScan > scanInterval)
				{
					lastScan = Time.unscaledTime;
					Refresh();
				}

				if(source == null) return;

				source.volume = Mathf.Clamp01(Volume);

				if(clip == null || !started || paused) return;
				if(Time.unscaledTime - startedAt < 1f) return;

				// Unity reports isPlaying == false once the clip has finished
				if(!source.isPlaying) HandleTrackEnd();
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
