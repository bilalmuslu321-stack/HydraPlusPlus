using System;
using System.Diagnostics;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class MenuSection : Section
	{
		public MenuSection() : base("Menu") { }

		private byte configIndex = 0;

		public override void Render()
		{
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

			// Cosmetics live here now instead of in a tab of their own
			GUILayout.Space(10);
			GUILayout.Label("<b>─── Cosmetics ───</b>");
			CosmeticsSection.RenderBody();
		}
	}
}