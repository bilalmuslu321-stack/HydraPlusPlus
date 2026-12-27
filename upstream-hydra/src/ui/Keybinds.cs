using HydraMenu.modules;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui
{
	// Keybind system.
	//
	// Every entry either toggles one module or runs a small action (panic, console, menu). The
	// table below is the single source of truth: the Keys tab renders it, the config saves it and
	// MainUI.Update fires it, so a new binding only has to be added in one place.
	//
	// Keys are matched with Input.GetKeyDown instead of IMGUI events because the bindings have to
	// work while the menu is closed and while nobody is sending GUI events (the game only pumps
	// them for the mod's own windows).
	internal static class Keybinds
	{
		internal class Binding
		{
			public string Id;
			public string Label;
			public string Category;
			public KeyCode Default = KeyCode.None;
			public KeyCode Key = KeyCode.None;
			public Module Module;
			public Action Action;
		}

		private static readonly List<Binding> bindings = new List<Binding>();
		private static bool initialized;
		private static KeyCode[] allKeys;

		// Binding currently waiting for the user to press a key (Keys tab)
		public static Binding Capturing { get; private set; }
		public static Binding WaitingToClear { get; private set; }

		public static List<Binding> All
		{
			get
			{
				Initialize();

				return bindings;
			}
		}

		public static string[] Categories
		{
			get
			{
				Initialize();

				List<string> categories = new List<string>();

				foreach(Binding binding in bindings)
				{
					if(!categories.Contains(binding.Category)) categories.Add(binding.Category);
				}

				return categories.ToArray();
			}
		}

		public static List<Binding> InCategory(string category)
		{
			Initialize();

			List<Binding> result = new List<Binding>();

			foreach(Binding binding in bindings)
			{
				if(binding.Category == category) result.Add(binding);
			}

			return result;
		}

		public static int BoundCount
		{
			get
			{
				Initialize();

				int count = 0;

				foreach(Binding binding in bindings)
				{
					if(binding.Key != KeyCode.None) count++;
				}

				return count;
			}
		}

		public static void BeginCapture(Binding binding)
		{
			Capturing = binding;
			WaitingToClear = null;
		}

		public static void CancelCapture()
		{
			Capturing = null;
		}

		public static void Clear(Binding binding)
		{
			if(binding == null) return;

			binding.Key = KeyCode.None;
		}

		public static void ClearAll()
		{
			Initialize();

			foreach(Binding binding in bindings) binding.Key = KeyCode.None;
		}

		public static void ResetDefaults()
		{
			Initialize();

			foreach(Binding binding in bindings) binding.Key = binding.Default;
		}

		// First binding on the same key, so the Keys tab can warn about conflicts
		public static Binding Conflict(Binding binding)
		{
			if(binding == null || binding.Key == KeyCode.None) return null;

			Initialize();

			foreach(Binding other in bindings)
			{
				if(other == binding || other.Key != binding.Key) continue;

				return other;
			}

			return null;
		}

		private static void Add(string id, string label, string category, KeyCode key, Module module = null, Action action = null)
		{
			bindings.Add(new Binding
			{
				Id = id,
				Label = label,
				Category = category,
				Default = key,
				Key = key,
				Module = module,
				Action = action
			});
		}

		private static void Initialize()
		{
			if(initialized) return;

			initialized = true;

			// Global
			Add("menu", "Show / hide menu", "Global", KeyCode.Insert, null, () =>
			{
				if(Hydra.mainUI == null) return;

				Hydra.mainUI.visible = !Hydra.mainUI.visible;

				// Hiding the menu must release the keyboard, otherwise TextInput.IsTyping stays
				// true and every other binding is skipped for the rest of the session
				if(!Hydra.mainUI.visible) TextInput.ClearFocus();
			});
			Add("console", "Console", "Global", KeyCode.F8, null, () => ConsolePanel.Toggle());
			Add("panic", "Panic mode (everything off)", "Global", KeyCode.End, null, Panic);

			// ESP / visuals
			Add("boxesp", "Box ESP", "ESP", KeyCode.None, ModuleManager.boxEsp);
			Add("radar", "Player radar", "ESP", KeyCode.None, ModuleManager.playerRadar);
			Add("replay", "Replay panel", "ESP", KeyCode.None, ModuleManager.replayRecorder);
			Add("tracers", "Player tracers", "ESP", KeyCode.None, ModuleManager.playerTracers);
			Add("bodyesp", "Dead body ESP", "ESP", KeyCode.None, ModuleManager.bodyEsp);
			Add("ventesp", "Vent ESP", "ESP", KeyCode.None, ModuleManager.ventEsp);
			Add("fullbright", "Fullbright", "ESP", KeyCode.F3, ModuleManager.fullbright);
			Add("seeghosts", "See ghosts", "ESP", KeyCode.None, ModuleManager.showGhosts);
			Add("seeroles", "See roles", "ESP", KeyCode.None, ModuleManager.seeRoles);
			Add("fps", "FPS counter", "ESP", KeyCode.None, ModuleManager.showFps);
			Add("extrahud", "Extra HUD", "ESP", KeyCode.None, ModuleManager.extraHud);
			Add("targethud", "Target HUD", "ESP", KeyCode.None, ModuleManager.targetHud);

			// Self / movement
			Add("noclip", "No clip", "Self", KeyCode.None, ModuleManager.noClip);
			Add("speed", "Speed modifier", "Self", KeyCode.None, ModuleManager.speedModifier);
			Add("freecam", "Free camera", "Self", KeyCode.F4, ModuleManager.freeCam);
			Add("zoom", "Zoom out camera", "Self", KeyCode.None, ModuleManager.cameraZoomOut);
			Add("invisible", "Invisibility", "Self", KeyCode.None, ModuleManager.invisibility);
			Add("moonwalk", "Moonwalk", "Self", KeyCode.None, ModuleManager.moonWalk);
			Add("invert", "Invert controls", "Self", KeyCode.None, ModuleManager.invertControls);
			Add("handanims", "Hand animations", "Self", KeyCode.None, ModuleManager.handAnimations);
			Add("evade", "Auto evade teleport", "Self", KeyCode.None, ModuleManager.autoEvadeTeleport);
			Add("kinetic", "Kinetic motion", "Self", KeyCode.None, ModuleManager.kineticMotion);
			Add("mimic", "Mimic player", "Self", KeyCode.None, ModuleManager.mimicPlayer);

			// Troll
			Add("nonhostchaos", "Non-host chaos", "Troll", KeyCode.None, ModuleManager.nonHostChaos);
			Add("hostchaos", "Real chaos (host)", "Troll", KeyCode.None, ModuleManager.hostChaos);
			Add("doorspam", "Door spam", "Troll", KeyCode.None, ModuleManager.doorSpam);
			Add("jail", "Jail vent", "Troll", KeyCode.None, ModuleManager.jailVent);
			Add("disco", "Self disco", "Troll", KeyCode.None, ModuleManager.selfDisco);
			Add("shiftspam", "Shapeshift spam", "Troll", KeyCode.None, ModuleManager.shapeshiftSpam);

			// Host / sabotage
			Add("sabotageall", "Sabotage everything", "Host", KeyCode.None, null, () =>
			{
				Sabotage.SabotageAll();
				Hydra.notifications.Send("Keybind", "All sabotages fired.", 4);
			});
			Add("fixall", "Repair everything", "Host", KeyCode.None, null, () =>
			{
				Sabotage.FixAllSabotages();
				Hydra.notifications.Send("Keybind", "All sabotages repaired.", 4);
			});
			Add("autofix", "Auto fix sabotages", "Host", KeyCode.None, ModuleManager.autoFixSabotages);
			Add("ghostrepair", "Fix sabotages while dead", "Host", KeyCode.None, ModuleManager.ghostRepair);
			Add("skipmeeting", "Skip meeting", "Host", KeyCode.None, ModuleManager.skipMeeting);
			Add("blocklow", "Block low levels", "Host", KeyCode.None, ModuleManager.blockLowLevels);

			// Chat / protections / tasks
			Add("chatspam", "Chat spam", "Chat", KeyCode.None, ModuleManager.chatSpam);
			Add("chatvisible", "Always visible chat", "Chat", KeyCode.None, ModuleManager.alwaysVisibleChat);
			Add("antikick", "Anti kick", "Protections", KeyCode.None, ModuleManager.antiKick);
			Add("godmode", "Immortality", "Protections", KeyCode.None, ModuleManager.immortality);
			Add("tasks", "Complete my tasks", "Tasks", KeyCode.None, ModuleManager.autoCompleteTasks);
			Add("medscan", "Free medbay scan", "Tasks", KeyCode.None, ModuleManager.freeMedbayScan);
			Add("strongerchat", "Chat extras", "Chat", KeyCode.None, ModuleManager.chatExtras);

			// Snapshot the key list once for the capture loop
			KeyCode[] values = (KeyCode[])Enum.GetValues(typeof(KeyCode));
			allKeys = values;
		}

		// Turns every module off and hides the menu: the "get out of trouble" key
		private static void Panic()
		{
			int disabled = 0;

			try
			{
				foreach(Module module in Hydra.modules.moduleList)
				{
					if(!module.Enabled) continue;

					try
					{
						module.Enabled = false;
						disabled++;
					}
					catch { }
				}

				if(Hydra.mainUI != null) Hydra.mainUI.visible = false;

				Hydra.notifications.Send("Panic", $"{disabled} module(s) turned off, the menu is hidden.", 5);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Keybinds] panic failed: {exception.Message}");
			}
		}

		private static void Fire(Binding binding)
		{
			try
			{
				if(binding.Action != null)
				{
					binding.Action();

					return;
				}

				if(binding.Module != null) binding.Module.Enabled = !binding.Module.Enabled;
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Keybinds] '{binding.Id}' failed: {exception.Message}");
			}
		}

		public static void Update()
		{
			Initialize();

			// A key is being rebound: the next key that goes down becomes the new bind
			if(Capturing != null)
			{
				if(WaitingToClear == null && Input.GetKeyDown(KeyCode.Escape))
				{
					CancelCapture();

					return;
				}

				for(int i = 0; i < allKeys.Length; i++)
				{
					KeyCode key = allKeys[i];

					if(key == KeyCode.None) continue;
					if(!Input.GetKeyDown(key)) continue;

					if(Capturing != null)
					{
						Capturing.Key = key;

						// The menu key is still owned by MainUI (it also catches the numpad
						// Insert key through IMGUI), so the binding has to write it through
						if(Capturing.Id == "menu" && Hydra.mainUI != null) Hydra.mainUI.menuKey = key;
					}

					Capturing = null;

					return;
				}

				return;
			}

			// Never steal keys from a text box or from the console
			if(TextInput.IsTyping || ConsolePanel.Visible) return;

			foreach(Binding binding in bindings)
			{
				if(binding.Key == KeyCode.None) continue;
				if(!Input.GetKeyDown(binding.Key)) continue;

				// The menu key is handled by MainUI (it also has to catch the numpad Insert key)
				if(binding.Id == "menu") continue;

				Fire(binding);
			}
		}

		public static Dictionary<string, int> Save()
		{
			Initialize();

			Dictionary<string, int> data = new Dictionary<string, int>();

			foreach(Binding binding in bindings)
			{
				data[binding.Id] = (int)binding.Key;
			}

			return data;
		}

		public static void Load(Dictionary<string, int> data)
		{
			Initialize();

			if(data == null) return;

			foreach(Binding binding in bindings)
			{
				if(!data.TryGetValue(binding.Id, out int value)) continue;

				binding.Key = Enum.IsDefined(typeof(KeyCode), value) ? (KeyCode)value : KeyCode.None;
			}

			foreach(Binding binding in bindings)
			{
				if(binding.Id != "menu" || binding.Key == KeyCode.None) continue;
				if(Hydra.mainUI != null) Hydra.mainUI.menuKey = binding.Key;
			}
		}
	}
}
