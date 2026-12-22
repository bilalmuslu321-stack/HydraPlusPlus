using HydraMenu.music;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	// Music tab: the whole local music player (transport, seek, volume, playlist, folder info).
	// Playback itself lives in HydraMenu.music.MusicPlayer and keeps running while the menu is
	// closed, so this tab is only the control surface.
	internal class MusicSection : Section
	{
		public MusicSection() : base("Music") { }

		private Vector2 playlistScroll;
		private GUIStyle titleStyle;
		private GUIStyle smallStyle;

		private void EnsureStyles()
		{
			if(titleStyle == null)
			{
				titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, richText = false };
				smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, richText = false };
			}
		}

		public override void Render()
		{
			EnsureStyles();

			GUILayout.Label("<b>Hydra Music Player</b>");

			string title = MusicPlayer.HasTrack ? MusicPlayer.CurrentTitle : "nothing loaded";
			GUILayout.Label(title, titleStyle);

			float duration = MusicPlayer.Duration;
			float current = MusicPlayer.CurrentTime;
			GUILayout.Label($"{MusicPlayer.FormatTime(current)} / {MusicPlayer.FormatTime(duration)}   ({MusicPlayer.BackendName})");

			float seek = GUILayout.HorizontalSlider(current, 0f, Mathf.Max(1f, duration));
			if(!Mathf.Approximately(seek, current)) MusicPlayer.Seek(seek);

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

			GUILayout.Space(4);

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
				GUILayout.Label("Supported: mp3, m4a/mp4/aac/wma, wav, ogg, flac (files without an extension", smallStyle);
				GUILayout.Label("are detected by content). The folder is created automatically - just drop the", smallStyle);
				GUILayout.Label("files in (subfolders work), then press \"Refresh list\".", smallStyle);

				if(MusicPlayer.SkippedExample.Length > 0)
				{
					GUILayout.Label($"Skipped example: {MusicPlayer.SkippedExample}", smallStyle);
				}
			}

			GUILayout.Space(4);
			GUILayout.Label($"Tracks ({MusicPlayer.Tracks.Count}):", smallStyle);

			playlistScroll = GUILayout.BeginScrollView(playlistScroll, GUILayout.Height(150));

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

			GUILayout.Space(4);
			GUILayout.Label("Playback keeps running while the menu is closed; the now-playing line appears", smallStyle);
			GUILayout.Label("in the bottom-right corner of the screen.", smallStyle);
		}
	}
}
