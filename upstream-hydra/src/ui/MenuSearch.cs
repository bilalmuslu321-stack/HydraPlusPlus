using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui
{
	// Global feature search, drawn at the top of the Menu tab.
	//
	// The index is a plain keyword table instead of reflection over the sections: reflection would
	// pick up every internal helper as a "feature", and a hand written table lets a feature be
	// found by words that never appear in its label ("lag" -> FPS, "nickname" -> Streamer Mode).
	// Picking a result only switches the active tab; the user still presses the toggle, which
	// keeps search from flipping settings by accident.
	internal static class MenuSearch
	{
		private struct Entry
		{
			public string Tab;
			public string Feature;
			public string Keywords;
		}

		private static readonly Entry[] entries =
		{
			new Entry { Tab = "General", Feature = "Notifications", Keywords = "notification toast popup disable" },
			new Entry { Tab = "General", Feature = "Menu key / hotkeys", Keywords = "keybind key hotkey insert open close" },

			new Entry { Tab = "Music", Feature = "Music player", Keywords = "music song audio track mp3 play" },

			new Entry { Tab = "Self", Feature = "FPS Unlocker", Keywords = "fps frame rate cap limit infinite stutter lag smooth" },
			new Entry { Tab = "Self", Feature = "Speed / no clip", Keywords = "speed boost noclip walls walk fly" },
			new Entry { Tab = "Self", Feature = "Kill cooldown", Keywords = "cooldown kill timer no cooldown" },
			new Entry { Tab = "Self", Feature = "Complete tasks", Keywords = "task tasks complete finish objective" },
			new Entry { Tab = "Self", Feature = "Level / name spoofer", Keywords = "level name nickname spoof fake mimic title" },

			new Entry { Tab = "Troll", Feature = "Non-Host Chaos", Keywords = "chaos troll vent cosmetic random kick safe" },
			new Entry { Tab = "Troll", Feature = "Real Chaos (host)", Keywords = "chaos troll sabotage flicker shapeshift scatter vents host" },
			new Entry { Tab = "Troll", Feature = "Shapeshift anyone", Keywords = "shapeshift morph disguise look like" },
			new Entry { Tab = "Troll", Feature = "Spam / freeze players", Keywords = "spam freeze lock stop movement troll" },

			new Entry { Tab = "Sabotage", Feature = "Sabotage all / fix all", Keywords = "sabotage reactor oxygen lights fix repair emergency" },
			new Entry { Tab = "Sabotage", Feature = "Trigger spores", Keywords = "spores mushrooms trigger fungus" },

			new Entry { Tab = "Host", Feature = "Kick low level players", Keywords = "kick level filter minimum low level host" },
			new Entry { Tab = "Host", Feature = "Game settings / options", Keywords = "settings options rules impostors tasks speed host" },
			new Entry { Tab = "Host", Feature = "Force start / end game", Keywords = "force start end game lobby timer extend" },
			new Entry { Tab = "Host", Feature = "Kick / ban players", Keywords = "kick ban player remove host" },
			new Entry { Tab = "Host", Feature = "Map / flipped Skeld", Keywords = "map skeld mira polus airship fungle flip" },

			new Entry { Tab = "Roles", Feature = "Role changer", Keywords = "role impostor crewmate engineer scientist shapeshifter guardian angel" },
			new Entry { Tab = "Roles", Feature = "No phantom animation", Keywords = "phantom vanish animation invisible" },

			new Entry { Tab = "Players", Feature = "Teleport to player", Keywords = "teleport player jump" },
			new Entry { Tab = "Players", Feature = "Mimic player", Keywords = "mimic copy follow clone delay player" },
			new Entry { Tab = "Players", Feature = "Spectate / follow / pet", Keywords = "spectate follow pet camera watch jail" },
			new Entry { Tab = "Players", Feature = "Player info / level", Keywords = "info level friend code puid platform device" },

			new Entry { Tab = "Movement", Feature = "Teleport / waypoints", Keywords = "movement teleport waypoint save position" },

			new Entry { Tab = "Visual", Feature = "Zoom / freecam", Keywords = "zoom freecam camera far see" },
			new Entry { Tab = "Visual", Feature = "Full bright / no shadows", Keywords = "bright light darkness shadow vision" },
			new Entry { Tab = "Visual", Feature = "Cosmetic changer", Keywords = "cosmetic hat skin visor outfit dress" },

			new Entry { Tab = "Protections", Feature = "Anti-kick / anti-ban", Keywords = "protect protection kick ban immunity safe" },

			new Entry { Tab = "Anticheat", Feature = "Anticheat detector", Keywords = "anticheat detection detect mod check" },

			new Entry { Tab = "Spoofer", Feature = "Account / platform spoofer", Keywords = "spoof platform device account steam epic" },

			new Entry { Tab = "ESP", Feature = "Player ESP / radar", Keywords = "esp box radar tracer outline see players wallhack" },
			new Entry { Tab = "ESP", Feature = "Show FPS", Keywords = "fps counter overlay performance" },
			new Entry { Tab = "ESP", Feature = "Vents / tasks ESP", Keywords = "vent task console esp marker" },
			new Entry { Tab = "ESP", Feature = "Radar map (real ship)", Keywords = "radar map ship rooms whole map follow teleport waypoint" },
			new Entry { Tab = "ESP", Feature = "Target HUD (nearby players)", Keywords = "target hud nearby closest proximity level platform friend code distance" },

			new Entry { Tab = "Chat", Feature = "Chat tools / record chat", Keywords = "chat message whisper record log color" },

			new Entry { Tab = "Logging", Feature = "Log players / lobby", Keywords = "log logging record lobby id players history" },

			new Entry { Tab = "Keys", Feature = "Keybinds", Keywords = "keybind hotkey key bind shortcut panic console" },
			new Entry { Tab = "Menu", Feature = "Theme (gradient / RGB)", Keywords = "theme gradient rgb colour accent rainbow animation" },
			new Entry { Tab = "Menu", Feature = "Notification layout", Keywords = "toast notification position max stack corner" },
			new Entry { Tab = "Menu", Feature = "Console", Keywords = "console command line terminal fps vent tp" },
			new Entry { Tab = "Script", Feature = "Script console", Keywords = "script scripting macro code automate loop run" },
			new Entry { Tab = "ESP", Feature = "Replay panel", Keywords = "replay trail history movement" },
			new Entry { Tab = "Menu", Feature = "Language", Keywords = "language translation turkish english locale" },
			new Entry { Tab = "Menu", Feature = "Streamer Mode", Keywords = "streamer stream twitch youtube nickname hide privacy" },
			new Entry { Tab = "Menu", Feature = "Configs / save system", Keywords = "config save load backup restore session reset default" },
			new Entry { Tab = "Menu", Feature = "Cosmetics", Keywords = "cosmetics hats skins colors outfits" },
			new Entry { Tab = "Menu", Feature = "UI scale / color / opacity", Keywords = "theme accent color scale opacity ui" },
		};

		private static readonly List<Entry> matches = new List<Entry>();
		private const int MaxResults = 6;
		private const string InputId = "menusearch";

		public static string Query = "";

		public static void Render()
		{
			GUILayout.Label("<b>─── Search ───</b>");

			GUILayout.BeginHorizontal();
			Query = TextInput.Draw(InputId, Query, 180f) ?? "";

			if(GUILayout.Button("Clear", GUILayout.Width(50f)))
			{
				Query = "";
				TextInput.ClearFocus();
			}
			GUILayout.EndHorizontal();

			if(Query.Length == 0)
			{
				GUILayout.Label("<color=#9a9a9a>Type a feature name, e.g. \"fps\" or \"chaos\".</color>");
				return;
			}

			string needle = Query.Trim().ToLowerInvariant();
			if(needle.Length == 0) return;

			matches.Clear();
			foreach(Entry entry in entries)
			{
				if(matches.Count >= MaxResults) break;

				if(entry.Feature.ToLowerInvariant().Contains(needle) ||
					entry.Tab.ToLowerInvariant().Contains(needle) ||
					entry.Keywords.Contains(needle))
				{
					matches.Add(entry);
				}
			}

			if(matches.Count == 0)
			{
				GUILayout.Label($"No feature matches \"{Query}\".");
				return;
			}

			for(int i = 0; i < matches.Count; i++)
			{
				Entry match = matches[i];

				if(GUILayout.Button($"{match.Feature}  →  {match.Tab}"))
				{
					Hydra.mainUI.GoToTab(match.Tab);
				}
			}
		}
	}
}
