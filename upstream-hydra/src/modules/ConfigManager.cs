using BepInEx;
using HydraMenu.anticheat;
using HydraMenu.ui;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace HydraMenu.modules
{
	internal class ConfigManager
	{
		public readonly string CONFIG_PATH = Path.Combine(Paths.ConfigPath, "Hydra");

		// One copy of the config is kept here every time it is overwritten, so a bad save can be
		// rolled back to the previous session from the Menu tab
		public readonly string BACKUP_PATH = Path.Combine(Paths.ConfigPath, "Hydra", "Backups");
		private const int MaxBackupsPerConfig = 15;

		public readonly List<string> configList = new List<string>();
		public string currentConfig = "Hydra";

		public class ConfigData
		{
			public MainUI.MainUIConfig Menu { get; set; }
			public Dictionary<string, Dictionary<string, JsonElement>> Modules { get; set; }
			public Dictionary<string, Dictionary<string, JsonElement>> Routines { get; set; }
			public Anticheat.AnticheatConfigData Anticheat { get; set; }
		}

		public void Initialize()
		{
			if(!Directory.Exists(CONFIG_PATH))
			{
				Hydra.Log.LogInfo("No config folder was found, creating...");
				Directory.CreateDirectory(CONFIG_PATH);

				configList.Add(currentConfig);
				SaveConfig(currentConfig);
				return;
			}

			string[] configFiles = Directory.GetFiles(CONFIG_PATH, "*.json");
			Hydra.Log.LogInfo($"Discovered {configFiles.Length} config files");

			foreach(string file in configFiles)
			{
				configList.Add(Path.GetFileNameWithoutExtension(file));
			}

			// There should always be a config named "Hydra" present
			if(!configList.Contains(currentConfig))
			{
				configList.Add(currentConfig);
				SaveConfig(currentConfig);
				return;
			}

			// Load the default config
			LoadConfig(currentConfig);
		}

		public string GetConfigPath(string configName)
		{
			return Path.Combine(CONFIG_PATH, configName + ".json");
		}

		public void LoadConfig(string configName)
		{
			string configLocation = GetConfigPath(configName);
			if(!File.Exists(configLocation))
			{
				Hydra.Log.LogWarning($"Tried to load config {configName} when no such config exists");
				// Let's just carry on with our current config
				return;
			}

			string configString = File.ReadAllText(configLocation);

			ConfigData configData;
			try
			{
				configData = JsonSerializer.Deserialize<ConfigData>(configString);
			}
			catch
			{
				Hydra.Log.LogError($"Failed to load config at {configLocation}");
				return;
			}

			Hydra.mainUI.LoadConfigData(configData.Menu);
			Hydra.modules.LoadConfigData(configData.Modules);
			Hydra.routines.LoadConfigData(configData.Routines);
			Anticheat.LoadConfigData(configData.Anticheat);

			currentConfig = configName;
			Hydra.Log.LogInfo($"Loaded config {configName}");
		}

		public void SaveConfig(string configName)
		{
			string configLocation = GetConfigPath(configName);

			// Copy the outgoing file first: the backup is always the previous session
			BackupConfig(configName);

			ConfigData configData = new ConfigData();
			configData.Menu = Hydra.mainUI.GetConfigData();
			configData.Modules = Hydra.modules.GetConfigData();
			configData.Routines = Hydra.routines.GetConfigData();
			configData.Anticheat = Anticheat.GetConfigData();

			JsonSerializerOptions serializerOptions = new JsonSerializerOptions();
			serializerOptions.WriteIndented = true;

			string configString = JsonSerializer.Serialize(configData, serializerOptions);
			File.WriteAllText(configLocation, configString);

			Hydra.Log.LogInfo($"Config {configName} has been saved to {configLocation}");
		}

		// Keeps a timestamped copy of a config before it is overwritten. Failures are only logged:
		// a missing backup must never stop the actual save from happening.
		private void BackupConfig(string configName)
		{
			try
			{
				string source = GetConfigPath(configName);
				if(!File.Exists(source)) return;

				if(!Directory.Exists(BACKUP_PATH)) Directory.CreateDirectory(BACKUP_PATH);

				string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
				string target = Path.Combine(BACKUP_PATH, configName + "_" + stamp + ".json");

				// Two saves inside the same second would otherwise overwrite the copy we just made
				if(File.Exists(target)) target = Path.Combine(BACKUP_PATH, configName + "_" + stamp + "_" + Guid.NewGuid().ToString("N").Substring(0, 4) + ".json");

				File.Copy(source, target, true);
				PruneBackups(configName);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"Failed to back up config {configName}: {exception.Message}");
			}
		}

		private void PruneBackups(string configName)
		{
			try
			{
				string[] backups = Directory.GetFiles(BACKUP_PATH, configName + "_*.json");
				if(backups.Length <= MaxBackupsPerConfig) return;

				Array.Sort(backups);

				for(int i = 0; i < backups.Length - MaxBackupsPerConfig; i++)
				{
					File.Delete(backups[i]);
				}
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"Failed to prune backups for config {configName}: {exception.Message}");
			}
		}

		public bool HasBackup(string configName)
		{
			try
			{
				return Directory.Exists(BACKUP_PATH) && Directory.GetFiles(BACKUP_PATH, configName + "_*.json").Length > 0;
			}
			catch
			{
				return false;
			}
		}

		// Rolls the current config back to the newest backup (= the state before the last save)
		public bool RestoreLastBackup(string configName)
		{
			try
			{
				if(!Directory.Exists(BACKUP_PATH)) return false;

				string[] backups = Directory.GetFiles(BACKUP_PATH, configName + "_*.json");
				if(backups.Length == 0) return false;

				Array.Sort(backups);
				string newest = backups[backups.Length - 1];

				// Read first: backing up the current file afterwards could overwrite this very file
				string content = File.ReadAllText(newest);

				BackupConfig(configName);
				File.WriteAllText(GetConfigPath(configName), content);
				LoadConfig(configName);

				Hydra.Log.LogInfo($"Restored config {configName} from {newest}");

				return true;
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"Failed to restore backup for config {configName}: {exception.Message}");

				return false;
			}
		}

		// Full reset: every module off, menu back to its shipped look, language back to English.
		// A backup is taken first, so "Restore previous session" can undo the reset.
		public void ResetToDefaults()
		{
			try
			{
				BackupConfig(currentConfig);

				foreach(Module module in Hydra.modules.moduleList)
				{
					try { module.Enabled = false; } catch { }
				}

				Styles.primaryColor = Styles.UIColors.Azure;
				Styles.menuOpacity = 0.85f;
				MainUI.scale = 1f;
				PlusSettings.CurrentLanguage = PlusSettings.Language.English;
				PlusSettings.StreamerMode = false;
				Hydra.notifications.DisableNotifications = false;
				Styles.ClearCache();

				SaveConfig(currentConfig);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"Failed to reset settings: {exception.Message}");
			}
		}

		public string GetUnusedConfigName()
		{
			HashSet<string> configHashList = configList.ToHashSet();
			string match = null;

			// https://stackoverflow.com/a/27289807
			char[] digits = { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' };
			string baseConfigName = currentConfig.TrimEnd(digits).Trim();

			for(int i = 1; i < 255; i++)
			{
				string configName = baseConfigName + " " + i;
				if(configHashList.Contains(configName)) continue;

				match = configName;
				break;
			}

			return match;
		}

		public void CreateNewConfig(string configName)
		{
			// First save our old config
			SaveConfig(currentConfig);

			// Then create our new config
			configList.Add(configName);
			SaveConfig(configName);
			currentConfig = configName;
		}
	}
}