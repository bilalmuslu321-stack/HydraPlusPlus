using System;
using System.Diagnostics;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class MenuSection : Section
	{
		public MenuSection() : base("Menu") { }

		private byte configIndex = 0;
		private bool resetArmed = false;

		public override void Render()
		{
			// Build line: answers "did I actually install the new DLL?" at a glance
			GUILayout.Label($"<color=#9a9a9a>HydraPlusPlus 1.7 · {Hydra.modules.moduleList.Length} modules · {Keybinds.BoundCount} keybind(s) · build 3.0 · V2</color>");

			// Global feature search, right at the top where it is found first
			MenuSearch.Render();
			GUILayout.Space(8);

			GUILayout.Label($"{PlusSettings.T("Language")}: {PlusSettings.LanguageName(PlusSettings.CurrentLanguage)}");

			// Five languages per row, as many rows as needed
			PlusSettings.Language[] languages = PlusSettings.Languages;
			int languageRows = Mathf.CeilToInt(languages.Length / 5f);
			for(int row = 0; row < languageRows; row++)
			{
				GUILayout.BeginHorizontal();
				for(int column = 0; column < 5 && row * 5 + column < languages.Length; column++)
				{
					PlusSettings.Language language = languages[row * 5 + column];

					GUIStyle style = language == PlusSettings.CurrentLanguage ? Styles.SectionBoxActive : Styles.SectionBox;
					if(GUILayout.Button(PlusSettings.LanguageName(language), style))
					{
						PlusSettings.CurrentLanguage = language;
					}
				}
				GUILayout.EndHorizontal();
			}

			Hydra.notifications.DisableNotifications = GUILayout.Toggle(Hydra.notifications.DisableNotifications, PlusSettings.T("Disable Notifications"));

			// Hides every player name the mod draws (nametags, Players tab, chat log)
			StreamerMode.Enabled = GUILayout.Toggle(StreamerMode.Enabled, "Streamer Mode (hide player names)");

			GUILayout.Label($"{PlusSettings.T("Primary Color")}: {Styles.primaryColor}");
			Styles.primaryColor = (Styles.UIColors)GUILayout.HorizontalSlider((float)Styles.primaryColor, 0, Styles.ColorValues.Count - 1);

			GUILayout.Label($"{PlusSettings.T("Menu Opacity")}: {Styles.menuOpacity * 100:F0}%");
			Styles.menuOpacity = (float)Math.Round(GUILayout.HorizontalSlider(Styles.menuOpacity, 0, 1), 4);

			GUILayout.Label($"{PlusSettings.T("UI Scale")}: {MainUI.scale:F2}x");
			MainUI.scale = (float)Math.Round(GUILayout.HorizontalSlider(MainUI.scale, 0.5f, 2.0f), 2);

			if(GUILayout.Button(PlusSettings.T("Apply Changes")))
			{
				Styles.ClearCache();
			}

			GUILayout.Space(6);
			GUILayout.Label("<b>─── Theme ───</b>");
			GUILayout.Label($"Style: {Themes.ModeName(Themes.Current)}");

			if(GUILayout.Button("Cycle theme (solid / gradient / RGB)"))
			{
				Themes.Next();
				Styles.ClearCache();
			}

			if(Themes.Current != Themes.Mode.Solid)
			{
				GUILayout.Label($"Speed: {Themes.Speed:F2}");
				Themes.Speed = Mathf.Round(GUILayout.HorizontalSlider(Themes.Speed, 0.05f, 1f) * 100f) / 100f;
			}

			if(Themes.Current == Themes.Mode.Gradient)
			{
				GUILayout.Label($"Second colour: {Themes.Secondary}");
				Themes.Secondary = (Styles.UIColors)GUILayout.HorizontalSlider((float)Themes.Secondary, 0, Styles.ColorValues.Count - 1);
			}

			GUILayout.Space(6);
			GUILayout.Label("<b>─── Notifications ───</b>");
			GUILayout.Label($"Position: {NotificationManager.Alignment}");
			NotificationManager.Alignment = (ToastAlignment)GUILayout.HorizontalSlider((float)NotificationManager.Alignment, 0, 3);

			string maxToasts = NotificationManager.MaxOnScreen == 0 ? "auto" : NotificationManager.MaxOnScreen.ToString();
			GUILayout.Label($"Max on screen: {maxToasts}");
			NotificationManager.MaxOnScreen = Mathf.RoundToInt(GUILayout.HorizontalSlider(NotificationManager.MaxOnScreen, 0, 12));

			if(GUILayout.Button("Test notification"))
			{
				Hydra.notifications.Send("Test", $"Toasts now stack from {NotificationManager.Alignment}.");
			}

			if(GUILayout.Button(PlusSettings.T("Eject")))
			{
				Hydra.Eject();
			}

			GUILayout.Space(5);
			GUILayout.Label($"Config:\nCurrent Config: {Hydra.config.currentConfig}");

			GUILayout.Label($"Selected Config: {Hydra.config.configList[configIndex]}");
			configIndex = (byte)GUILayout.HorizontalSlider(configIndex, 0, Hydra.config.configList.Count - 1);

			GUILayout.BeginHorizontal();
			if(GUILayout.Button(PlusSettings.T("Save")))
			{
				Hydra.config.SaveConfig(Hydra.config.configList[configIndex]);
			}

			if(GUILayout.Button(PlusSettings.T("Load")))
			{
				Hydra.config.LoadConfig(Hydra.config.configList[configIndex]);
			}
			GUILayout.EndHorizontal();

			GUILayout.BeginHorizontal();
			if(GUILayout.Button(PlusSettings.T("New Config")))
			{
				string configName = Hydra.config.GetUnusedConfigName();
				// I doubt anyone will actually have 255 configs with the pattern of "Hydra [1-255]", but just in case...
				if(configName == null)
				{
					Hydra.notifications.Send("Config", "Failed to find an unused config name.");
					return;
				}

				Hydra.config.CreateNewConfig(configName);
			}

			if(GUILayout.Button(PlusSettings.T("Open Config Folder")))
			{
				Process.Start("explorer.exe", Hydra.config.CONFIG_PATH);
			}
			GUILayout.EndHorizontal();

			// Save system: every save keeps the previous file in Hydra/Backups, so a broken session
			// can be rolled back, and the whole menu can be reset to its defaults
			GUILayout.BeginHorizontal();

			if(GUILayout.Button("Restore Previous Session"))
			{
				resetArmed = false;

				if(Hydra.config.RestoreLastBackup(Hydra.config.currentConfig))
				{
					Hydra.notifications.Send("Config", "The previous session's settings have been restored.");
				}
				else
				{
					Hydra.notifications.Send("Config", "No backup of this config exists yet. Save again and a copy of the old state is kept.");
				}
			}

			if(GUILayout.Button(resetArmed ? "Click again to confirm reset" : "Reset All Settings"))
			{
				if(!resetArmed)
				{
					resetArmed = true;
				}
				else
				{
					resetArmed = false;
					Hydra.config.ResetToDefaults();
					Hydra.notifications.Send("Config", "Every setting is back to its default (a backup of the old state was kept).");
				}
			}

			GUILayout.EndHorizontal();

			// Cosmetics live here now instead of in a tab of their own
			GUILayout.Space(10);
			GUILayout.Label("<b>─── Cosmetics ───</b>");
			CosmeticsSection.RenderBody();
		}
	}
}