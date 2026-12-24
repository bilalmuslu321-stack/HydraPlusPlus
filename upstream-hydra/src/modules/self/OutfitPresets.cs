using BepInEx;
using HydraMenu.network;
using InnerNet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace HydraMenu.modules.self
{
	internal class OutfitPreset
	{
		public string Name = "outfit";
		public int ColorId;
		public string HatId = "";
		public string VisorId = "";
		public string SkinId = "";
		public string PetId = "";
		public string NamePlateId = "";
	}

	// Outfit presets: a saved look (color + hat + visor + skin + pet + nameplate) that can be
	// applied to yourself or handed to every player in the lobby.
	//
	// Files live in BepInEx/config/HydraPlusPlus/Outfits/<name>.txt as plain "key=value" lines:
	// no JSON dependency at runtime (IL2CPP strips System.Text.Json helpers now and then) and
	// the files stay readable and hand-editable.
	internal static class OutfitPresets
	{
		private const string Header = "hydraplus-outfit-v1";

		private static readonly List<OutfitPreset> presets = new List<OutfitPreset>();
		private static string folder;
		private static bool loaded;

		public static string Folder
		{
			get
			{
				if(folder != null) return folder;

				try
				{
					folder = Path.Combine(Paths.ConfigPath, "HydraPlusPlus", "Outfits");
				}
				catch
				{
					folder = "HydraPlusPlus" + Path.DirectorySeparatorChar + "Outfits";
				}

				return folder;
			}
		}

		public static List<OutfitPreset> All
		{
			get
			{
				if(!loaded) Refresh();

				return presets;
			}
		}

		public static void EnsureFolder()
		{
			try
			{
				if(!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] cannot create {Folder}: {exception.Message}");
			}
		}

		public static void OpenFolder()
		{
			try
			{
				EnsureFolder();
				Application.OpenURL("file:///" + Folder.Replace("\\", "/").Replace(" ", "%20"));
			}
			catch { }
		}

		public static void Refresh()
		{
			loaded = true;
			presets.Clear();

			try
			{
				EnsureFolder();

				string[] files = Directory.GetFiles(Folder, "*.txt", SearchOption.TopDirectoryOnly);

				foreach(string file in files)
				{
					OutfitPreset preset = Read(file);

					if(preset != null)
					{
						preset.Name = Path.GetFileNameWithoutExtension(file);
						presets.Add(preset);
					}
				}

				presets.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] cannot list presets: {exception.Message}");
			}
		}

		public static OutfitPreset Get(string name)
		{
			if(string.IsNullOrEmpty(name)) return null;

			foreach(OutfitPreset preset in All)
			{
				if(string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase)) return preset;
			}

			return null;
		}

		// Snapshot of what the local player is wearing right now
		public static OutfitPreset Capture(string name)
		{
			OutfitPreset preset = new OutfitPreset { Name = string.IsNullOrEmpty(name) ? "outfit" : name.Trim() };

			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;

				if(local == null || local.Data == null) return preset;

				NetworkedPlayerInfo.PlayerOutfit outfit = local.CurrentOutfit;

				preset.ColorId = outfit.ColorId;
				preset.HatId = outfit.HatId ?? "";
				preset.VisorId = outfit.VisorId ?? "";
				preset.SkinId = outfit.SkinId ?? "";
				preset.PetId = outfit.PetId ?? "";
				preset.NamePlateId = outfit.NamePlateId ?? "";
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] cannot read current outfit: {exception.Message}");
			}

			return preset;
		}

		// Snapshot of what another player is wearing (used by "Copy cosmetics" on the Players tab)
		public static OutfitPreset CaptureFrom(PlayerControl source, string name)
		{
			OutfitPreset preset = new OutfitPreset { Name = string.IsNullOrEmpty(name) ? "copy" : name.Trim() };

			try
			{
				if(source == null || source.Data == null) return preset;

				NetworkedPlayerInfo.PlayerOutfit outfit = source.CurrentOutfit;

				if(outfit == null) return preset;

				preset.ColorId = outfit.ColorId;
				preset.HatId = outfit.HatId ?? "";
				preset.VisorId = outfit.VisorId ?? "";
				preset.SkinId = outfit.SkinId ?? "";
				preset.PetId = outfit.PetId ?? "";
				preset.NamePlateId = outfit.NamePlateId ?? "";
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] cannot read the outfit of that player: {exception.Message}");
			}

			return preset;
		}

		// Copies a player's current look onto yourself. Only sends RPCs for the local player, so
		// it stays legal without host rights (the same path the Menu tab presets use).
		public static bool CopyFrom(PlayerControl source)
		{
			if(source == null || source.Data == null) return false;

			return Apply(CaptureFrom(source, "copy"), PlayerControl.LocalPlayer);
		}

		public static bool SaveFrom(PlayerControl source)
		{
			if(source == null || source.Data == null) return false;

			return Save(CaptureFrom(source, "copy-" + (source.PlayerId + 1)));
		}

		public static bool Save(OutfitPreset preset)
		{
			if(preset == null) return false;

			try
			{
				EnsureFolder();

				string name = Sanitize(preset.Name);
				preset.Name = name;

				StringBuilder text = new StringBuilder();
				text.AppendLine(Header);
				text.AppendLine($"color={preset.ColorId}");
				text.AppendLine($"hat={preset.HatId}");
				text.AppendLine($"visor={preset.VisorId}");
				text.AppendLine($"skin={preset.SkinId}");
				text.AppendLine($"pet={preset.PetId}");
				text.AppendLine($"nameplate={preset.NamePlateId}");

				File.WriteAllText(Path.Combine(Folder, name + ".txt"), text.ToString());

				Refresh();
				Hydra.Log?.LogInfo($"[Cosmetics] preset saved: {name}");

				return true;
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogError($"[Cosmetics] cannot save preset: {exception}");
				Hydra.notifications.Send("Cosmetics", $"Could not save the preset: {exception.Message}", 5);

				return false;
			}
		}

		public static bool Delete(string name)
		{
			try
			{
				string path = Path.Combine(Folder, Sanitize(name) + ".txt");

				if(!File.Exists(path)) return false;

				File.Delete(path);
				Refresh();

				return true;
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] cannot delete preset: {exception.Message}");

				return false;
			}
		}

		// Puts a preset on one player (yourself, or someone else when you are host)
		public static bool Apply(OutfitPreset preset, PlayerControl target)
		{
			if(preset == null || target == null || target.Data == null) return false;

			try
			{
				bool hasAnticheat = Utilities.IsAnticheatPresent();
				BatchedMessage batch = new BatchedMessage();

				// Color and name are server-authoritative in anticheat lobbies
				if(!hasAnticheat || AmongUsClient.Instance.AmHost)
				{
					batch.QueueSetColor(target, (byte)Mathf.Clamp(preset.ColorId, 0, 17));
				}

				if(!string.IsNullOrEmpty(preset.NamePlateId)) batch.QueueSetNameplateStr(target, preset.NamePlateId);
				if(!string.IsNullOrEmpty(preset.HatId)) batch.QueueSetHatStr(target, preset.HatId);
				if(!string.IsNullOrEmpty(preset.VisorId)) batch.QueueSetVisorStr(target, preset.VisorId);
				if(!string.IsNullOrEmpty(preset.SkinId)) batch.QueueSetSkinStr(target, preset.SkinId);
				if(!string.IsNullOrEmpty(preset.PetId)) batch.QueueSetPetStr(target, preset.PetId);

				batch.FinishBatch();

				return true;
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogError($"[Cosmetics] cannot apply preset: {exception}");

				return false;
			}
		}

		public static int ApplyToEveryone(OutfitPreset preset)
		{
			int count = 0;

			try
			{
				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null || player.Data == null) continue;
					if(Apply(preset, player)) count++;
				}
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] cannot apply to everyone: {exception.Message}");
			}

			return count;
		}

		private static OutfitPreset Read(string path)
		{
			try
			{
				string[] lines = File.ReadAllLines(path);

				if(lines.Length == 0 || !lines[0].StartsWith(Header, StringComparison.OrdinalIgnoreCase)) return null;

				OutfitPreset preset = new OutfitPreset();

				foreach(string line in lines)
				{
					int separator = line.IndexOf('=');

					if(separator <= 0) continue;

					string key = line.Substring(0, separator).Trim();
					string value = line.Substring(separator + 1).Trim();

					switch(key.ToLowerInvariant())
					{
						case "color": int.TryParse(value, out preset.ColorId); break;
						case "hat": preset.HatId = value; break;
						case "visor": preset.VisorId = value; break;
						case "skin": preset.SkinId = value; break;
						case "pet": preset.PetId = value; break;
						case "nameplate": preset.NamePlateId = value; break;
					}
				}

				return preset;
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] cannot read {Path.GetFileName(path)}: {exception.Message}");

				return null;
			}
		}

		private static string Sanitize(string name)
		{
			if(string.IsNullOrWhiteSpace(name)) name = "outfit";

			StringBuilder safe = new StringBuilder();

			foreach(char character in name.Trim())
			{
				if(char.IsLetterOrDigit(character) || character == ' ' || character == '-' || character == '_') safe.Append(character);
			}

			string result = safe.ToString().Trim();

			if(result.Length == 0) result = "outfit";
			if(result.Length > 40) result = result.Substring(0, 40);

			return result;
		}
	}
}
