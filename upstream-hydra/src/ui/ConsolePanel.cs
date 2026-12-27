using HydraMenu.modules;
using HydraMenu.modules.troll;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui
{
	// In-game console.
	//
	// F8 (or the console keybind) opens a command line over the game. Commands are parsed here
	// without any reflection: every command is one case in Execute, so a typo prints the help text
	// instead of silently doing nothing.
	//
	// The panel is drawn from MainUI.OnGUI before the menu visibility check, which keeps it usable
	// while the menu is closed. Input goes through ui/TextInput (the only text field that works
	// under IL2CPP here) and is re-focused after every submitted line, so a whole session can be
	// typed without clicking the box again.
	internal static class ConsolePanel
	{
		private const string InputId = "hydraconsole";
		private const int MaxLines = 300;

		private static readonly List<string> lines = new List<string>();
		private static Vector2 scroll;
		private static string input = "";
		private static GUIStyle outputStyle;
		private static GUIStyle titleStyle;
		private static float styleScale = -1f;

		public static bool Visible { get; private set; }

		public static void Toggle()
		{
			Visible = !Visible;

			if(Visible)
			{
				// The menu is drawn in the same corner: hide it so the console is always on top
				if(Hydra.mainUI != null) Hydra.mainUI.visible = false;

				if(lines.Count == 0) Write("Type 'help' for the command list.");

				TextInput.Focus(InputId);
			}
			else
			{
				TextInput.ClearFocus();
			}
		}

		public static void Close()
		{
			Visible = false;
			TextInput.ClearFocus();
		}

		public static void Write(string line)
		{
			if(line == null) return;

			lines.Add($"{DateTime.Now:HH:mm:ss}  {line}");

			if(lines.Count > MaxLines) lines.RemoveRange(0, lines.Count - MaxLines);

			// Stick to the bottom so new output is always visible
			scroll.y = float.MaxValue;
		}

		public static void Render()
		{
			if(!Visible) return;

			float scale = Mathf.Max(0.5f, MainUI.scale);
			float width = Mathf.Min(Screen.width - 40f, 720f * scale);
			float height = Mathf.Min(Screen.height - 40f, 340f * scale);
			Rect area = new Rect(Screen.width * 0.5f - width * 0.5f, Screen.height - height - 18f * scale, width, height);

			if(outputStyle == null || !Mathf.Approximately(styleScale, scale))
			{
				styleScale = scale;

				outputStyle = new GUIStyle(GUI.skin.label)
				{
					alignment = TextAnchor.UpperLeft,
					fontSize = (int)(12 * scale),
					richText = false,
					wordWrap = true
				};
				outputStyle.normal.textColor = new Color(0.85f, 0.9f, 0.95f);

				titleStyle = new GUIStyle(GUI.skin.label)
				{
					alignment = TextAnchor.UpperLeft,
					fontSize = (int)(13 * scale),
					fontStyle = FontStyle.Bold,
					richText = false
				};
				titleStyle.normal.textColor = Themes.Accent;
			}

			GUI.Box(area, "", Styles.MainBox);

			GUILayout.BeginArea(new Rect(area.x + 8f * scale, area.y + 6f * scale, area.width - 16f * scale, area.height - 12f * scale));

			GUILayout.Label("Console", titleStyle);
			GUILayout.Label("F8 to close · help · clear · modules · on/off <module> · tp <player|x y|location> · vent <n> · repair · sabotage · players", outputStyle);

			float outputHeight = area.height - 78f * scale;

			scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(Mathf.Max(60f, outputHeight)));

			for(int i = 0; i < lines.Count; i++)
			{
				GUILayout.Label(lines[i], outputStyle);
			}

			GUILayout.EndScrollView();

			GUILayout.BeginHorizontal();
			GUILayout.Label(">", GUILayout.Width(14f * scale));

			bool submitted;
			input = TextInput.Draw(InputId, input, Mathf.Max(120f, area.width - 60f * scale), false, out submitted) ?? "";

			GUILayout.EndHorizontal();

			if(submitted)
			{
				string command = input.Trim();
				input = "";

				if(command.Length > 0)
				{
					Write("> " + command);
					Execute(command);
				}

				// Keep the caret in the box for the next command
				TextInput.Focus(InputId);
			}

			GUILayout.EndArea();
		}

		private static string[] Tokenize(string command)
		{
			return command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		}

		public static void Execute(string command)
		{
			string[] tokens = Tokenize(command);

			if(tokens.Length == 0) return;

			string verb = tokens[0].ToLowerInvariant();

			try
			{
				switch(verb)
				{
					case "help":
						Write("help - this list");
						Write("clear - empty the console");
						Write("version - mod version and module/bind counts");
						Write("modules [filter] - list modules and their state");
						Write("on/off/toggle <module> - switch a module by name");
						Write("players - list players with id, role and state");
						Write("tp <player|x y|location> - teleport");
						Write("vent <index> / vents - teleport to a vent, list the vents");
						Write("repair - repair every sabotage");
						Write("sabotage - fire every sabotage (host only)");
						Write("killhost - force the current host out (server-authoritative lobbies)");
						Write("o2 <0-99999> - custom O2 keypad code (only you see it)");
						Write("panic - turn every module off");
						Write("lang <index> - switch the menu language");
						Write("fps <30-999> - FPS unlocker target");
						Write("binds - list bound keys");
						Write("map - current map name");
						break;

					case "clear":
						lines.Clear();
						break;

					case "version":
						Write($"{MainUI.MenuTitle} · {Hydra.modules.moduleList.Length} modules · {Keybinds.BoundCount} keybinds bound");
						break;

					case "modules":
						ListModules(tokens.Length > 1 ? tokens[1] : null);
						break;

					case "on":
					case "off":
					case "toggle":
						SetModuleState(verb, tokens);
						break;

					case "players":
						ListPlayers();
						break;

					case "tp":
						Teleport(tokens);
						break;

					case "vent":
					case "vents":
						Vents(tokens, verb == "vents");
						break;

					case "repair":
						Sabotage.FixAllSabotages();
						Write("Repaired every sabotage.");
						break;

					case "sabotage":
						if(AmongUsClient.Instance != null && !AmongUsClient.Instance.AmHost)
						{
							Write("Not the host: sabotages sent from here will be rejected.");
						}

						Sabotage.SabotageAll();
						Write("Fired every sabotage.");
						break;

					case "killhost":
						HostKiller.KillHost();
						break;

					case "o2":
					{
						int code;

						if(tokens.Length < 2 || !int.TryParse(tokens[1], out code))
						{
							Write($"O2 code is {ModuleManager.customO2Code.Code:D5}. Usage: o2 <0-99999>");
							break;
						}

						ModuleManager.customO2Code.Code = Mathf.Clamp(code, 0, 99999);
						Write($"O2 code set to {ModuleManager.customO2Code.Code:D5}. Turn on Sabotage -> Custom O2 code to use it.");
						break;
					}

					case "panic":
						foreach(Module module in Hydra.modules.moduleList) module.Enabled = false;
						Write("Every module is off.");
						break;

					case "lang":
						LanguageCommand(tokens);
						break;

					case "fps":
						FpsCommand(tokens);
						break;

					case "binds":
						foreach(Keybinds.Binding binding in Keybinds.All)
						{
							if(binding.Key == KeyCode.None) continue;

							Write($"{binding.Label} = {binding.Key}");
						}
						break;

					case "map":
						Write($"Map: {Utilities.GetCurrentMap()}");
						break;

					default:
						Write($"Unknown command '{verb}'. Type 'help'.");
						break;
				}
			}
			catch(Exception exception)
			{
				Write($"Error: {exception.Message}");
			}
		}

		private static void ListModules(string filter)
		{
			int shown = 0;
			int enabled = 0;

			foreach(Module module in Hydra.modules.moduleList)
			{
				if(module.Enabled) enabled++;

				if(!string.IsNullOrEmpty(filter) && module.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;

				if(shown >= 40)
				{
					Write("... (filter to see more)");
					break;
				}

				Write($"{(module.Enabled ? "[on]" : "[off]")} {module.name}");
				shown++;
			}

			Write($"{enabled}/{Hydra.modules.moduleList.Length} modules enabled, {shown} listed.");
		}

		private static void SetModuleState(string verb, string[] tokens)
		{
			if(tokens.Length < 2)
			{
				Write($"Usage: {verb} <module name>");

				return;
			}

			Module found = FindModule(tokens[1]);

			if(found == null)
			{
				Write($"No module matches '{tokens[1]}'.");

				return;
			}

			switch(verb)
			{
				case "on":
					found.Enabled = true;
					break;
				case "off":
					found.Enabled = false;
					break;
				default:
					found.Enabled = !found.Enabled;
					break;
			}

			Write($"{found.name} is now {(found.Enabled ? "on" : "off")}.");
		}

		private static Module FindModule(string query)
		{
			foreach(Module module in Hydra.modules.moduleList)
			{
				if(string.Equals(module.name, query, StringComparison.OrdinalIgnoreCase)) return module;
			}

			foreach(Module module in Hydra.modules.moduleList)
			{
				if(module.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return module;
			}

			return null;
		}

		private static void ListPlayers()
		{
			if(PlayerControl.AllPlayerControls == null)
			{
				Write("No players.");

				return;
			}

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player.Data == null) continue;

				string role = player.Data.Role != null && player.Data.Role.IsImpostor ? "impostor" : "crew";
				Write($"#{player.PlayerId} {player.Data.PlayerName} · {role} · {(player.Data.IsDead ? "dead" : "alive")}");
			}
		}

		private static void Teleport(string[] tokens)
		{
			if(tokens.Length < 2)
			{
				Write("Usage: tp <player name> | tp <x> <y> | tp <location>");

				return;
			}

			if(tokens.Length >= 3 && float.TryParse(tokens[1], out float x) && float.TryParse(tokens[2], out float y))
			{
				Teleporter.TeleportTo(new Vector2(x, y));
				Write($"Teleported to {x:F1}, {y:F1}.");

				return;
			}

			PlayerControl player = FindPlayer(tokens[1]);

			if(player != null)
			{
				Teleporter.TeleportTo(player.transform.position);
				Write($"Teleported to {player.Data.PlayerName}.");

				return;
			}

			foreach(KeyValuePair<string, Vector2> location in Teleporter.GetTeleportLocations())
			{
				if(location.Key.IndexOf(tokens[1], StringComparison.OrdinalIgnoreCase) < 0) continue;

				Teleporter.TeleportTo(location.Value);
				Write($"Teleported to {location.Key}.");

				return;
			}

			Write($"Nothing matches '{tokens[1]}'.");
		}

		private static PlayerControl FindPlayer(string query)
		{
			if(PlayerControl.AllPlayerControls == null) return null;

			if(byte.TryParse(query, out byte id))
			{
				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player != null && player.Data != null && player.PlayerId == id) return player;
				}
			}

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player.Data == null) continue;
				if(player.Data.PlayerName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return player;
			}

			return null;
		}

		private static void Vents(string[] tokens, bool listOnly)
		{
			System.Collections.Generic.SortedList<int, string> vents = HydraMenu.assets.MapAssets.GetVents();

			if(vents == null || vents.Count == 0)
			{
				Write("No vent list for this map.");

				return;
			}

			if(listOnly || tokens.Length < 2)
			{
				foreach(KeyValuePair<int, string> vent in vents)
				{
					Write($"{vent.Key}: {vent.Value}");
				}

				return;
			}

			if(!int.TryParse(tokens[1], out int index))
			{
				Write("Usage: vent <index>");

				return;
			}

			string name = vents.ContainsKey(index) ? vents[index] : null;

			if(name == null)
			{
				Write($"No vent with index {index}.");

				return;
			}

			foreach(KeyValuePair<string, Vector2> location in Teleporter.GetTeleportLocations())
			{
				if(location.Key != name) continue;

				Teleporter.TeleportTo(location.Value);
				Write($"Teleported to vent {index} ({name}).");

				return;
			}

			Write($"Vent {index} ({name}) has no teleport position.");
		}

		private static void LanguageCommand(string[] tokens)
		{
			if(tokens.Length < 2 || !int.TryParse(tokens[1], out int index))
			{
				Write("Usage: lang <index> (see the Menu tab for the numbers)");

				return;
			}

			PlusSettings.Language[] languages = PlusSettings.Languages;

			if(index < 0 || index >= languages.Length)
			{
				Write($"Index must be 0-{languages.Length - 1}.");

				return;
			}

			PlusSettings.CurrentLanguage = languages[index];
			Write($"Language: {PlusSettings.LanguageName(languages[index])}");
		}

		private static void FpsCommand(string[] tokens)
		{
			if(tokens.Length < 2 || !int.TryParse(tokens[1], out int value))
			{
				Write("Usage: fps <30-999>");

				return;
			}

			ModuleManager.fpsUnlocker.TargetFps = value;
			ModuleManager.fpsUnlocker.Enabled = true;

			Write($"FPS target: {ModuleManager.fpsUnlocker.TargetFps}");
		}
	}
}
