using System;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	// Hidden joke tab. It is not listed until it is unlocked, and everything inside is a
	// deliberate no-op: it only fires notifications, it never touches the game.
	//
	// Unlock: click the 14x14 invisible spot in the bottom-right corner of the menu window,
	// or press Ctrl+Shift+S while the menu is open.
	internal class SecretSection : Section
	{
		public SecretSection() : base("Sussy") { }

		public override bool Hidden { get { return !MainUI.secretUnlocked; } }

		// Random "sussy" notifications every few seconds while enabled
		public static bool SussyMode;
		private static float lastSussy = 0f;
		private const float SussyInterval = 3f;

		private static readonly string[] SussyLines =
		{
			"sussy baka :3",
			"have fun with cybrleek",
			"GTA 7 leaked — 100% real, no fake (source: trust me bro)",
			"hydra menu plus cool",
			"sus? sus. sus!",
			"i am the impostor (source: my heart)",
			"venting is the new cardio",
			"among us but every kill makes the menu bigger",
			"this tab does literally nothing and that is the point",
			"say gex 🗿",
			"born goy oy po-------"
		};

		private static readonly string[] SusVerdicts =
		{
			"is sus (100% accurate, definitely not random)",
			"was in electrical. alone. for 0.2s. sus.",
			"faked a task. the task was in their head.",
			"is definitely the impostor. or crewmate. hard to say.",
			"is asking too many questions. sus.",
			"is not sus. wait. sus."
		};

		private static string Pick(string[] list)
		{
			if(list == null || list.Length == 0) return "";
			return list[UnityEngine.Random.Range(0, list.Length)];
		}

		private static void Say(string text)
		{
			Hydra.notifications.Send("???", text, 6);
		}

		// Called every frame from MainUI.Update so the joke tick keeps running while the menu is closed
		public static void Tick()
		{
			if(!SussyMode) return;
			if(Time.unscaledTime - lastSussy < SussyInterval) return;

			lastSussy = Time.unscaledTime;
			Say(Pick(SussyLines));
		}

		public override void Render()
		{
			GUILayout.Label("<b>???</b>");
			GUILayout.Label("Nothing in this tab does anything. It is purely for laughs.");
			GUILayout.Space(5);

			if(GUILayout.Button("sussy baka text"))
			{
				Say("sussy baka :3 " + Pick(SussyLines));
			}

			if(GUILayout.Button("have fun with cybrleek"))
			{
				Say("have fun with cybrleek :3");
			}

			if(GUILayout.Button("leak GTA 7"))
			{
				Say("GTA 7 leaked! Download link: not here. Release date: yes. 100% real, no fake.");
			}

			if(GUILayout.Button("hydra menu plus cool"))
			{
				Say("hydra menu plus cool 😎");
			}

			if(GUILayout.Button("say gex"))
			{
				Say("say gex 🗿 (this button is scientifically proven to do nothing)");
			}

			if(GUILayout.Button("born goy oy po-------"))
			{
				Say("born goy oy po------- ??? do not search this. it is not a thing. it never was.");
			}

			if(GUILayout.Button("sus detector"))
			{
				// AllPlayerControls is an Il2Cpp list, so index it directly (no LINQ)
				var players = PlayerControl.AllPlayerControls;
				if(players == null || players.Count == 0)
				{
					Say("nobody to scan. the void is not sus.");
				}
				else
				{
					PlayerControl target = players[UnityEngine.Random.Range(0, players.Count)];
					string name = target != null && target.Data != null ? target.Data.PlayerName : "";
					Say($"{(string.IsNullOrEmpty(name) ? "someone" : name)} {Pick(SusVerdicts)}");
				}
			}

			if(GUILayout.Button("random compliment"))
			{
				Say("you are doing great today. sus, but great.");
			}

			GUILayout.Space(5);
			SussyMode = GUILayout.Toggle(SussyMode, "sussy mode (random sussy notification every 3s)");

			GUILayout.Space(5);
			GUILayout.Label("How to get here: Ctrl+Shift+S (any time), click the faint ? in the bottom-right corner of the window, click the title 5 times, or type sussy while the menu is open.");
			GUILayout.Label("Doing any of those again hides this tab.");
		}
	}
}
