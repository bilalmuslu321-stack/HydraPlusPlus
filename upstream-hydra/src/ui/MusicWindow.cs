using HydraMenu.music;
using UnityEngine;

namespace HydraMenu.ui
{
	// Floating music player panel, opened from the "Open Music Player" button on the General
	// tab. Draws itself with GUI.Box + GUILayout.BeginArea instead of GUI.Window: in IL2CPP
	// the WindowFunction delegate does not accept a managed method group (CS1503), and a
	// plain panel behaves identically here. Dragging is done manually from Event.current.
	//
	// It is drawn from MainUI.OnGUI, so it keeps working while the main menu is closed, and
	// it only ever talks to MusicPlayer (no game state is touched).
	internal static class MusicWindow
	{
		public static bool Visible;

		private static Rect panelRect = new Rect(280f, 200f, 430f, 420f);
		private static Vector2 playlistScroll;
		private static GUIStyle titleStyle;
		private static GUIStyle smallStyle;
		private static GUIStyle headerStyle;
		private static bool dragging;
		private static Vector2 dragOffset;

		private const float HeaderHeight = 24f;
		private const float Padding = 8f;

		public static void Open()
		{
			Visible = true;
			MusicPlayer.Refresh();
		}

		private static void EnsureStyles()
		{
			if(titleStyle == null)
			{
				titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, richText = false };
				smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, richText = false };
				headerStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
			}
		}

		private static Rect HeaderRect()
		{
			return new Rect(panelRect.x, panelRect.y, panelRect.width, HeaderHeight);
		}

		// Manual dragging (GUI.DragWindow needs a real GUI.Window, which we cannot use)
		private static void HandleDrag()
		{
			Event currentEvent = Event.current;
			if(currentEvent == null) return;

			if(currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && HeaderRect().Contains(currentEvent.mousePosition))
			{
				dragging = true;
				dragOffset = new Vector2(currentEvent.mousePosition.x - panelRect.x, currentEvent.mousePosition.y - panelRect.y);
				currentEvent.Use();
			}

			if(dragging && currentEvent.type == EventType.MouseDrag)
			{
				panelRect.x = Mathf.Clamp(currentEvent.mousePosition.x - dragOffset.x, 0f, Mathf.Max(0f, Screen.width - panelRect.width));
				panelRect.y = Mathf.Clamp(currentEvent.mousePosition.y - dragOffset.y, 0f, Mathf.Max(0f, Screen.height - panelRect.height));
				currentEvent.Use();
			}

			if(currentEvent.type == EventType.MouseUp) dragging = false;
		}

		public static void Render()
		{
			if(!Visible) return;

			try
			{
				EnsureStyles();
				HandleDrag();

				GUI.Box(panelRect, GUIContent.none);
				GUI.Label(HeaderRect(), "Hydra Music Player", headerStyle);

				Rect content = new Rect(
					panelRect.x + Padding,
					panelRect.y + HeaderHeight + Padding * 0.5f,
					panelRect.width - Padding * 2f,
					panelRect.height - HeaderHeight - Padding * 1.5f);

				GUILayout.BeginArea(content);
				DrawContent();
				GUILayout.EndArea();
			}
			catch { }
		}

		private static void DrawContent()
		{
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
			if(GUILayout.Button("Copy path"))
			{
				GUIUtility.systemCopyBuffer = MusicPlayer.Folder;
				Hydra.notifications.Send("Music", "Folder path copied to clipboard.", 4);
			}

			GUILayout.EndHorizontal();

			GUILayout.BeginHorizontal();
			if(GUILayout.Button("Close")) Visible = false;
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

			if(MusicPlayer.Tracks.Count == 0)
			{
				GUILayout.Label("Supported: mp3, ogg, wav, m4a/aac (also files without an extension -", smallStyle);
				GUILayout.Label("the content is checked). Put them in the folder above (subfolders work)", smallStyle);
				GUILayout.Label("and press \"Refresh list\". FLAC is not decodable by Unity - convert it.", smallStyle);

				if(MusicPlayer.SkippedExample.Length > 0)
				{
					GUILayout.Label($"Skipped example: {MusicPlayer.SkippedExample}", smallStyle);
				}
			}

			// --- playlist
			GUILayout.Space(4);
			GUILayout.Label($"Tracks ({MusicPlayer.Tracks.Count}):", smallStyle);

			playlistScroll = GUILayout.BeginScrollView(playlistScroll, GUILayout.Height(110));

			string currentTitle = MusicPlayer.CurrentTitle;

			for(int i = 0; i < MusicPlayer.Tracks.Count; i++)
			{
				string label = System.IO.Path.GetFileNameWithoutExtension(MusicPlayer.Tracks[i]);
				bool isCurrent = currentTitle == label;

				if(GUILayout.Button(isCurrent ? $"> {label}" : label))
				{
					MusicPlayer.PlayIndex(i);
				}
			}

			GUILayout.EndScrollView();
		}
	}
}
