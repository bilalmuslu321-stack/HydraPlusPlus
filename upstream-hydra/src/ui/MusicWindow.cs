using HydraMenu.music;
using UnityEngine;

namespace HydraMenu.ui
{
	// Floating music player window, opened from the "Open Music Player" button on the
	// General tab. It is drawn on its own so it keeps working while the main menu is
	// closed, and it only ever talks to MusicPlayer (no game state is touched).
	internal static class MusicWindow
	{
		private const int WindowId = 984211;

		public static bool Visible;
		private static Rect windowRect = new Rect(280f, 200f, 430f, 400f);
		private static Vector2 playlistScroll;
		private static GUIStyle titleStyle;
		private static GUIStyle smallStyle;

		public static void Open()
		{
			Visible = true;
			MusicPlayer.Refresh();
		}

		public static void Render()
		{
			if(!Visible) return;

			try
			{
				windowRect = GUI.Window(WindowId, windowRect, DrawWindow, "Hydra Music Player");
			}
			catch { }
		}

		private static void DrawWindow(int id)
		{
			try
			{
				if(titleStyle == null)
				{
					titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, richText = false };
					smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, richText = false };
				}

				GUILayout.BeginVertical();

				// --- now playing
				string title = MusicPlayer.HasTrack ? MusicPlayer.CurrentTitle : "nothing loaded";
				GUILayout.Label(MusicPlayer.Loading ? $"Loading {title}..." : title, titleStyle);

				float duration = MusicPlayer.Duration;
				float current = MusicPlayer.CurrentTime;
				GUILayout.Label($"{MusicPlayer.FormatTime(current)} / {MusicPlayer.FormatTime(duration)}");

				float seek = GUILayout.HorizontalSlider(current, 0f, Mathf.Max(1f, duration));
				if(!Mathf.Approximately(seek, current)) MusicPlayer.Seek(seek);

				// --- transport buttons
				GUILayout.BeginHorizontal();

				if(GUILayout.Button(MusicPlayer.IsPlaying ? "Pause" : "Play")) MusicPlayer.TogglePause();
				if(GUILayout.Button("Stop")) MusicPlayer.Stop();
				if(GUILayout.Button("Prev")) MusicPlayer.Previous();
				if(GUILayout.Button("Next")) MusicPlayer.Next();

				GUILayout.EndHorizontal();

				GUILayout.BeginHorizontal();

				if(GUILayout.Button("Refresh list")) MusicPlayer.Refresh();
				if(GUILayout.Button("Open folder")) MusicPlayer.OpenFolder();
				if(GUILayout.Button("Close player")) Visible = false;

				GUILayout.EndHorizontal();

				// --- options
				GUILayout.Label($"Volume: {Mathf.RoundToInt(MusicPlayer.Volume * 100f)}%");
				MusicPlayer.Volume = GUILayout.HorizontalSlider(MusicPlayer.Volume, 0f, 1f);

				MusicPlayer.Loop = GUILayout.Toggle(MusicPlayer.Loop, "Loop playlist");
				MusicPlayer.Shuffle = GUILayout.Toggle(MusicPlayer.Shuffle, "Shuffle");
				MusicPlayer.ShowHud = GUILayout.Toggle(MusicPlayer.ShowHud, "Show now-playing HUD");
				MusicPlayer.NotifyOnSwitch = GUILayout.Toggle(MusicPlayer.NotifyOnSwitch, "Notify when the track changes");

				GUILayout.Space(4);
				GUILayout.Label($"Folder: {MusicPlayer.Folder}", smallStyle);
				GUILayout.Label($"Status: {MusicPlayer.Status}", smallStyle);

				// --- playlist
				GUILayout.Space(4);
				GUILayout.Label($"Tracks ({MusicPlayer.Tracks.Count}):", smallStyle);

				playlistScroll = GUILayout.BeginScrollView(playlistScroll, GUILayout.Height(110));

				for(int i = 0; i < MusicPlayer.Tracks.Count; i++)
				{
					string label = System.IO.Path.GetFileNameWithoutExtension(MusicPlayer.Tracks[i]);
					bool isCurrent = MusicPlayer.CurrentTitle == label;

					if(GUILayout.Button(isCurrent ? $"> {label}" : label))
					{
						MusicPlayer.PlayIndex(i);
					}
				}

				GUILayout.EndScrollView();

				GUILayout.EndVertical();

				GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
			}
			catch { }
		}
	}
}
