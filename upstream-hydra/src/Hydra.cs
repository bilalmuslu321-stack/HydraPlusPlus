using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using HydraMenu.assets;
using HydraMenu.modules;
using HydraMenu.routines;
using HydraMenu.ui;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace HydraMenu;

[BepInPlugin("com.mrd.hydramenu", "Hydra", "2.3.0.0")]
[BepInProcess("Among Us.exe")]
internal class Hydra : BasePlugin
{
	internal static new ManualLogSource Log;
	private static readonly Harmony harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
	public static readonly ConfigManager config = new ConfigManager();

	public static MainUI mainUI;
	public static NotificationManager notifications;
	public static ModuleManager modules;
	public static RoutineManager routines;

	public override void Load()
	{
		Log = base.Log;

		// The music player optionally uses NAudio (Media Foundation). Resolve those assemblies
		// from the plugin folder, so HydraMenu.dll keeps working both with and without them.
		System.AppDomain.CurrentDomain.AssemblyResolve += ResolvePluginAssembly;

		mainUI = AddComponent<MainUI>();
		notifications = AddComponent<NotificationManager>();
		modules = AddComponent<ModuleManager>();
		routines = AddComponent<RoutineManager>();

		try
		{
			harmony.PatchAll();
		}
		catch
		{
			notifications.Send("Fatal Error", "Harmony patches failed to load, you are likely using an unsupported version. Check https://github.com/MrDiamond64/Hydra for more information.", 9999);
			throw;
		}

		config.Initialize();

		// Create the music folder on startup so it is always there, ready to drop songs in
		music.MusicPlayer.Initialize();

		Log.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} has loaded!");
	}

	private static Assembly ResolvePluginAssembly(object sender, System.ResolveEventArgs args)
	{
		try
		{
			string simpleName = new AssemblyName(args.Name).Name;
			if(string.IsNullOrEmpty(simpleName)) return null;
			if(!simpleName.StartsWith("NAudio")) return null;

			string fileName = simpleName + ".dll";

			// 0. embedded inside HydraMenu.dll (the normal case: nothing to copy anywhere)
			try
			{
				System.IO.Stream resource = typeof(Hydra).Assembly.GetManifestResourceStream(fileName);

				if(resource != null)
				{
					byte[] data;

					using(resource)
					{
						data = new byte[resource.Length];
						int offset = 0;

						while(offset < data.Length)
						{
							int read = resource.Read(data, offset, data.Length - offset);

							if(read <= 0) break;

							offset += read;
						}
					}

					if(data.Length > 0)
					{
						Log.LogInfo($"[Music] loading embedded {fileName}");
						return Assembly.Load(data);
					}
				}
			}
			catch { }

			// 1. next to HydraMenu.dll (the normal place)
			// 2. anywhere else inside the BepInEx tree (so dropping the DLLs in plugins or a
			//    subfolder also works - nobody has to figure out the exact spot)
			List<string> directories = new List<string>();

			try
			{
				directories.Add(Path.GetDirectoryName(typeof(Hydra).Assembly.Location));
			}
			catch { }

			string bepInExRoot = null;

			try
			{
				directories.Add(Paths.PluginPath);

				// BepInEx root = parent of the plugins folder (Path.GetDirectoryName keeps this
				// independent of the exact BepInEx.Paths members available in this version)
				string plugins = Paths.PluginPath;
				if(!string.IsNullOrEmpty(plugins)) bepInExRoot = Path.GetDirectoryName(plugins);
			}
			catch { }

			foreach(string directory in directories)
			{
				if(string.IsNullOrEmpty(directory)) continue;

				string candidate = Path.Combine(directory, fileName);
				if(File.Exists(candidate)) return Assembly.LoadFrom(candidate);
			}

			try
			{
				if(!string.IsNullOrEmpty(bepInExRoot) && Directory.Exists(bepInExRoot))
				{
					string[] matches = Directory.GetFiles(bepInExRoot, fileName, SearchOption.AllDirectories);

					if(matches.Length > 0) return Assembly.LoadFrom(matches[0]);
				}
			}
			catch { }

			return null;
		}
		catch
		{
			return null;
		}
	}

	public static void Eject()
	{
		harmony.UnpatchSelf();

		Object.Destroy(mainUI);
		Object.Destroy(notifications);
		Object.Destroy(modules);
		Object.Destroy(routines);

		ModManager.Instance.ModStamp.enabled = false;
		ModManager.Instance.gameObject.SetActive(false);
	}

	[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Awake))]
	class OnGameLoad
	{
		public static void Postfix()
		{
			int broadcastVersion = Constants.GetBroadcastVersion();

			if(!GameAssets.BroadcastVersions.ContainsKey(broadcastVersion))
			{
				Log.LogWarning($"BroadcastVersion list is missing broadcast version {broadcastVersion}");

				GameAssets.BroadcastVersions.Add(broadcastVersion, ReferenceDataManager.Instance.Refdata.userFacingVersion);
			}

			Log.LogInfo("Adding mod stamp");
			ModManager.Instance.ShowModStamp();
		}
	}
}