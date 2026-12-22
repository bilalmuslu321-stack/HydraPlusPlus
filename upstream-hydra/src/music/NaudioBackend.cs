using NAudio.Wave;
using System;

namespace HydraMenu.music
{
	// NAudio backend: MediaFoundationReader decodes mp3 / m4a / aac / mp4 / wma / wav through
	// Windows Media Foundation, WaveOutEvent plays the decoded PCM. This is the primary backend
	// because MCI (winmm) cannot open m4a on modern Windows (no DirectShow AAC decoder).
	//
	// The class is deliberately kept separate from MusicPlayer so that a missing NAudio
	// assembly only fails here (a TypeLoadException the caller catches and falls back from),
	// instead of taking the whole plugin down.
	//
	// Needed files next to HydraMenu.dll: NAudio.Core.dll, NAudio.Wasapi.dll, NAudio.WinMM.dll
	internal static class NaudioBackend
	{
		private static IWavePlayer output;
		private static MediaFoundationReader reader;

		public static bool IsOpen { get { return reader != null; } }

		public static float Duration
		{
			get
			{
				try
				{
					return reader != null ? (float)reader.TotalTime.TotalSeconds : 0f;
				}
				catch
				{
					return 0f;
				}
			}
		}

		public static float Position
		{
			get
			{
				try
				{
					return reader != null ? (float)reader.CurrentTime.TotalSeconds : 0f;
				}
				catch
				{
					return 0f;
				}
			}
		}

		public static bool IsFinished
		{
			get { return output != null && output.PlaybackState == PlaybackState.Stopped; }
		}

		public static bool IsPaused
		{
			get { return output != null && output.PlaybackState == PlaybackState.Paused; }
		}

		public static void Open(string path, float volume)
		{
			Close();

			reader = new MediaFoundationReader(path);
			output = new WaveOutEvent();
			output.Init(reader);
			output.Volume = Math.Clamp(volume, 0f, 1f);
		}

		public static void Play()
		{
			output?.Play();
		}

		public static void Pause()
		{
			output?.Pause();
		}

		public static void Resume()
		{
			output?.Play();
		}

		public static void SetVolume(float volume)
		{
			if(output == null) return;

			output.Volume = Math.Clamp(volume, 0f, 1f);
		}

		public static void Seek(float seconds)
		{
			if(reader == null) return;

			try
			{
				TimeSpan target = TimeSpan.FromSeconds(Math.Max(0f, seconds));

				if(target > reader.TotalTime) target = reader.TotalTime;

				reader.CurrentTime = target;
			}
			catch { }
		}

		public static void Close()
		{
			try
			{
				output?.Stop();
				output?.Dispose();
			}
			catch { }

			try
			{
				reader?.Dispose();
			}
			catch { }

			output = null;
			reader = null;
		}
	}
}
