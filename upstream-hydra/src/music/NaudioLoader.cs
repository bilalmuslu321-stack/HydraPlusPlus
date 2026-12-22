using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace HydraMenu.music
{
	// Loads the NAudio assemblies that are embedded inside HydraMenu.dll.
	//
	// Why this exists: the music player decodes audio with NAudio, so the IL2CPP runtime has to
	// be able to resolve NAudio.Core / NAudio.Wasapi / NAudio.WinMM. They are packed into
	// HydraMenu.dll as manifest resources by the EmbedNAudioAssemblies item in the csproj, and
	// this class puts them into the AppDomain:
	//   * Preload() runs once at plugin load and loads every embedded NAudio*.dll eagerly, so
	//     nothing has to be resolved later from inside a worker thread.
	//   * Load(name) is the AppDomain.AssemblyResolve fallback for anything that was missed.
	//
	// Every failure is logged - a silent failure here used to look like "decode failed:
	// FileNotFoundException" with no hint at all.
	internal static class NaudioLoader
	{
		private static readonly string[] Names =
		{
			"NAudio.Core",
			"NAudio.Wasapi",
			"NAudio.WinMM"
		};

		private static readonly Dictionary<string, Assembly> cache = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
		private static bool preloaded;

		public static bool Ready { get; private set; }
		public static string Problem { get; private set; }
		public static int LoadedCount { get; private set; }

		public static void Preload()
		{
			if(preloaded) return;

			preloaded = true;

			try
			{
				LogResources();

				foreach(string name in Names) Load(name);

				Ready = LoadedCount > 0;

				if(!Ready)
				{
					Problem = "NAudio bulunamadi (HydraMenu.dll icine gomulmemis)";
					Hydra.Log?.LogError("[Music] NAudio could not be loaded: no embedded NAudio.Core/Wasapi/WinMM resource found. The DLL was built without the embedded assemblies.");
				}
				else if(LoadedCount < Names.Length)
				{
					Hydra.Log?.LogWarning($"[Music] only {LoadedCount}/{Names.Length} NAudio assemblies could be loaded");
				}
			}
			catch(Exception exception)
			{
				Problem = exception.GetType().Name;
				Hydra.Log?.LogError($"[Music] NAudio preload failed: {exception}");
			}
		}

		private static void LogResources()
		{
			try
			{
				string[] resources = typeof(Hydra).Assembly.GetManifestResourceNames();

				Hydra.Log?.LogInfo($"[Music] HydraMenu.dll embeds {resources.Length} resource(s)");

				foreach(string resource in resources)
				{
					if(resource.IndexOf("NAudio", StringComparison.OrdinalIgnoreCase) >= 0 || resource.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
					{
						Hydra.Log?.LogInfo($"[Music]   embedded: {resource}");
					}
				}
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Music] resource listing failed: {exception.Message}");
			}
		}

		public static Assembly Load(string simpleName)
		{
			if(string.IsNullOrEmpty(simpleName)) return null;

			Assembly cached;

			if(cache.TryGetValue(simpleName, out cached)) return cached;

			Assembly loaded = LoadEmbedded(simpleName) ?? LoadFromDisk(simpleName);

			if(loaded != null)
			{
				cache[simpleName] = loaded;
				LoadedCount++;

				string where = "embedded resource";

				try
				{
					if(!string.IsNullOrEmpty(loaded.Location)) where = loaded.Location;
				}
				catch { }

				Hydra.Log?.LogInfo($"[Music] loaded {simpleName} from {where}");
			}

			return loaded;
		}

		private static Assembly LoadEmbedded(string simpleName)
		{
			try
			{
				string resourceName = simpleName + ".dll";
				Stream resource = typeof(Hydra).Assembly.GetManifestResourceStream(resourceName);

				if(resource == null)
				{
					Hydra.Log?.LogWarning($"[Music] no embedded resource named {resourceName}");

					return null;
				}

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

					if(offset != data.Length) Array.Resize(ref data, offset);
				}

				if(data.Length == 0)
				{
					Hydra.Log?.LogWarning($"[Music] embedded resource {resourceName} is empty");

					return null;
				}

				return Assembly.Load(data);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Music] embedded {simpleName} failed ({exception.GetType().Name}: {exception.Message}), trying files");

				return null;
			}
		}

		private static Assembly LoadFromDisk(string simpleName)
		{
			string fileName = simpleName + ".dll";
			List<string> directories = new List<string>();

			void Add(string path)
			{
				try
				{
					if(!string.IsNullOrEmpty(path)) directories.Add(path);
				}
				catch { }
			}

			try
			{
				Add(Path.GetDirectoryName(typeof(Hydra).Assembly.Location));
			}
			catch { }

			try
			{
				Add(BepInEx.Paths.PluginPath);
			}
			catch { }

			try
			{
				Add(BepInEx.Paths.PluginPath == null ? null : Path.GetDirectoryName(BepInEx.Paths.PluginPath));
			}
			catch { }

			try
			{
				Add(MusicPlayer.Folder);
			}
			catch { }

			foreach(string directory in directories)
			{
				try
				{
					string candidate = Path.Combine(directory, fileName);

					if(File.Exists(candidate)) return Assembly.LoadFrom(candidate);
				}
				catch { }
			}

			// last resort: anywhere inside the BepInEx tree
			foreach(string directory in directories)
			{
				try
				{
					if(!Directory.Exists(directory)) continue;

					string[] matches = Directory.GetFiles(directory, fileName, SearchOption.AllDirectories);

					if(matches.Length > 0) return Assembly.LoadFrom(matches[0]);
				}
				catch { }
			}

			Hydra.Log?.LogWarning($"[Music] {fileName} not found next to the plugin or in BepInEx");

			return null;
		}
	}
}
