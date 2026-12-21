using BepInEx;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace HydraMenu.music
{
	// Local music player. It scans a folder inside the BepInEx/plugins directory
	// ("HydraMusic" by default) for .mp3 / .ogg / .wav files and plays them through a
	// dedicated 2D AudioSource that survives scene changes.
	//
	// Files are decoded through UnityWebRequestMultimedia (file:// URL), so no external
	// decoder or extra DLL is needed - Unity's own audio pipeline handles the formats.
	//
	// Tick() is called from MainUI.Update (like SecretSection.Tick), so playback and the
	// HUD overlay keep working while the menu is closed and even in the main menu.
	internal static class MusicPlayer
	{
		public static readonly List<string> Tracks = new List<string>();

		// Options (kept for the session; the window has all the controls)
		public static float Volume = 0.6f;
		public static bool Loop = true;
		public static bool Shuffle = false;
		public static bool ShowHud = true;
		public static bool NotifyOnSwitch = false;

		private const string FolderName = "HydraMusic";

		private static AudioSource source;
		private static UnityWebRequest request;
		private static int index = -1;
		private static bool paused;
		private static bool pendingAutoplay;
		private static float loadedAt;
		private static float lastScan = -1f;
		private static int lastTickFrame = -1;
		private static string folder;
		private static string status = "no track loaded";
		private static GUIStyle hudStyle;

		public static string Folder
		{
			get
			{
				if(folder == null)
				{
					try
					{
						folder = Path.Combine(Paths.PluginPath, FolderName);
					}
					catch
					{
						folder = FolderName;
					}
				}

				return folder;
			}
		}

		public static string Status { get { return status; } }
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

		// ------------------------------------------------------------------ playlist

		public static void Refresh()
		{
			Tracks.Clear();

			try
			{
				if(!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);

				string[] files = Directory.GetFiles(Folder);

				foreach(string file in files)
				{
					string extension = Path.GetExtension(file).ToLowerInvariant();

					if(extension == ".mp3" || extension == ".ogg" || extension == ".wav") Tracks.Add(file);
				}

				Tracks.Sort(StringComparer.OrdinalIgnoreCase);
				status = Tracks.Count == 0 ? "folder is empty" : $"{Tracks.Count} track(s) found";
			}
			catch(Exception exception)
			{
				status = $"scan failed: {exception.Message}";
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
			string extension = Path.GetExtension(path).ToLowerInvariant();

			if(extension == ".ogg") return AudioType.OGGVORBIS;
			if(extension == ".wav") return AudioType.WAV;

			return AudioType.MPEG;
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
			}
			catch(Exception exception)
			{
				status = $"audio init failed: {exception.Message}";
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
				request = UnityWebRequestMultimedia.GetAudioClip(new Uri(Tracks[index]).AbsoluteUri, TypeFor(Tracks[index]));
				request.SendWebRequest();
			}
			catch(Exception exception)
			{
				status = $"load failed: {exception.Message}";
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
					}
					else
					{
						status = "could not decode this file";
					}
				}
				catch(Exception exception)
				{
					status = $"decode failed: {exception.Message}";
				}
			}
			else
			{
				status = $"load failed: {request.error}";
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

		// Called every frame from MainUI.Update, whether the menu is open or not
		public static void Tick()
		{
			try
			{
				// Called from OnGUI, which fires several times per frame
				if(Time.frameCount == lastTickFrame) return;
				lastTickFrame = Time.frameCount;

				FinishLoad();

				if(source == null) return;

				source.volume = Mathf.Clamp01(Volume);

				// Auto-scan once a second for as long as the folder is empty, so dropping files in
				// while the game is running works without pressing Refresh
				if(Tracks.Count == 0 && Time.unscaledTime - lastScan > 1f)
				{
					lastScan = Time.unscaledTime;
					Refresh();
				}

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
