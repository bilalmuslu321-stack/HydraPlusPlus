using HydraMenu.music;
using HydraMenu.ui.sections;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui
{
	public class MainUI : MonoBehaviour
	{
		// Current window
		public KeyCode menuKey = KeyCode.Insert;
		public bool visible = false;
		public static float scale = 1.0f;

		// Shown in the window header instead of the assembly name/version
		public const string MenuTitle = "HydraPlusPlus 1.7 by bilo baba";

		// Joke tab state. Unlock it any of these ways:
		//   - Ctrl+Shift+S (works with the menu open or closed)
		//   - click the faint ? in the bottom-right corner of the window
		//   - click the window title 5 times
		//   - type "sussy" while the menu is open
		public static bool secretUnlocked = false;

		private static readonly KeyCode[] secretWord = { KeyCode.S, KeyCode.U, KeyCode.S, KeyCode.S, KeyCode.Y };
		private int secretWordIndex = 0;
		private int titleClicks = 0;
		private static GUIStyle secretHintStyle;
		private static GUIStyle secretButtonStyle;
		private static float secretHintScale = -1f;

		private bool isDragging = false;
		private Vector2 mouseDelta = new Vector2();

		public static Vector2 windowPosition = new Vector2(250, 100);
		public static Vector2 WindowSize
		{
			get { return new Vector2(500, 470) * scale; }
		}

		// UI Header
		public static Vector2 HeaderSize
		{
			get { return new Vector2(WindowSize.x, 20 * scale); }
		}

		public static Vector2 HeaderPosition
		{
			get { return new Vector2(windowPosition.x, windowPosition.y); }
		}

		// UI Section Pane
		private readonly Section[] sections = { new GeneralSection(), new MusicSection(), new SelfSection(), new TrollSection(), new SabotageSection(), new HostSection(), new RolesSection(), new PlayersSection(), new MovementSection(), new VisualSection(), new ProtectionsSection(), new AnticheatSection(), new SpooferSection(), new EspSection(), new ChatSection(), new LoggingSection(), new KeysSection(), new ScriptSection(), new MenuSection(), new SecretSection() };
		public byte activeTab = 0;

		// Running slot of the next visible tab, so hidden tabs never leave a gap and the list
		// always fits inside the window (19 tabs at 25px would overflow 450px)
		private int tabSlot;
		private float tabHeight = 25f;

		public static Vector2 SectionListSize
		{
			get { return new Vector2(100 * scale, WindowSize.y - HeaderSize.y); }
		}

		public static Vector2 SectionListPosition
		{
			get { return new Vector2(windowPosition.x, windowPosition.y + HeaderSize.y); }
		}

		public static Vector2 SectionButtonSize
		{
			get { return new Vector2(SectionListSize.x, 25 * scale); }
		}

		// Feature Pane
		public static Vector2 FeaturePaneSize
		{
			get { return new Vector2(WindowSize.x - SectionListSize.x, WindowSize.y - HeaderSize.y); }
		}

		public static Vector2 FeaturePanePosition
		{
			get { return new Vector2(SectionListPosition.x + SectionListSize.x, HeaderPosition.y + HeaderSize.y); }
		}

		public void Update()
		{
			// Bindings and the console run on their own key polling, so they keep working while
			// the menu is closed and while no GUI event is being pumped
			Keybinds.Update();

			// Script console: runs one step per frame, so `wait` never freezes the game
			HydraMenu.scripting.ScriptRuntime.Current.Tick();

			Event currentEvent = Event.current;
			if(currentEvent == null) return;

			// Input::GetKeyDown(KeyCodes.Insert) returns true if you press the dedicated Insert key, but not the numpad Insert key
			// so we have to rely on Event.current here
			if(currentEvent.type == EventType.KeyDown && currentEvent.keyCode == menuKey)
			{
				visible = !visible;

				// Closing the menu has to drop the text box focus. TextInput.IsTyping then stays
				// true forever and every keybind (panic included) silently stops firing until a
				// field is clicked again and left with Enter/Escape.
				if(!visible) TextInput.ClearFocus();
			}

			// Joke notifications keep running even while the menu is closed
			SecretSection.Tick();

			// Tool to test the notifications system
			if(Input.GetKeyDown(KeyCode.F6))
			{
				System.Random random = new System.Random();
				Hydra.notifications.Send("Test", $"The quick brown fox jumps over the lazy dog. {random.Next(0, 100)}");
			}

			// Secret tab shortcut (works whether the menu is open or not)
			if((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
				&& (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
				&& Input.GetKeyDown(KeyCode.S))
			{
				ToggleSecretTab();
			}

			if(!visible) return;

			// Typing "sussy" while the menu is open also unlocks the joke tab
			Event typingEvent = Event.current;
			if(typingEvent != null && typingEvent.type == EventType.KeyDown && typingEvent.keyCode != KeyCode.None)
			{
				if(typingEvent.keyCode == secretWord[secretWordIndex])
				{
					secretWordIndex++;

					if(secretWordIndex >= secretWord.Length)
					{
						secretWordIndex = 0;
						ToggleSecretTab();
					}
				}
				else
				{
					secretWordIndex = typingEvent.keyCode == secretWord[0] ? 1 : 0;
				}
			}

			// Handle changing the current section through arrow keys
			if(Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow))
			{
				int offset = Input.GetKeyDown(KeyCode.UpArrow) ? -1 : 1;

				MoveTab(offset);
			}

			if(Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.PageDown))
			{
				int offset = Input.GetKeyDown(KeyCode.PageUp) ? -1 : 1;

				sections[activeTab].HandleSubsectionMove(offset);
			}

			HandleBoxMovement();
		}

		public void OnGUI()
		{
			// https://docs.unity3d.com/6000.3/Documentation/Manual/GUIScriptingGuide.html
			EspRenderer.Render();
			PlayerEsp.Render();

			// Music is driven from OnGUI (Update has no Event.current) and is independent from
			// the menu being visible; Tick() is frame-guarded inside. The controls live in the
			// Music tab, only the now-playing line is drawn here.
			MusicPlayer.Tick();
			MusicPlayer.RenderHud();

			// Console sits on top of everything and works with the menu closed
			ConsolePanel.Render();

			if(!visible) return;

			// A UI scale change or a resolution change can push the window out of reach;
			// the title bar is kept on screen so it can always be dragged back
			ClampWindow();

			GUI.skin.label.fontSize = (int)(13 * scale);

			// Render UI box
			GUI.Box(new Rect(windowPosition.x, windowPosition.y, WindowSize.x, WindowSize.y), MenuTitle, Styles.MainBox);

			// Compact the tab list so every tab (including the unlocked joke tab) stays inside
			// the window, no matter how many sections there are
			int visibleTabs = 0;

			for(byte i = 0; i < sections.Length; i++)
			{
				if(!sections[i].Hidden) visibleTabs++;
			}

			float listHeight = WindowSize.y - HeaderSize.y;
			tabHeight = Mathf.Min(SectionButtonSize.y, listHeight / Mathf.Max(1, visibleTabs));
			tabSlot = 0;

			for(byte i = 0; i < sections.Length; i++)
			{
				Section section = sections[i];

				// Hidden sections (the joke tab) stay out of the tab list until unlocked
				if(section.Hidden) continue;

				// Add the tab to the left-pane
				RenderTab(i, section);

				if(i == activeTab)
				{
					GUILayout.BeginArea(new Rect(FeaturePanePosition.x, FeaturePanePosition.y, FeaturePaneSize.x, FeaturePaneSize.y));
					section.scrollVector = GUILayout.BeginScrollView(section.scrollVector);

					section.Render();

					GUILayout.EndScrollView();
					GUILayout.EndArea();
				}
			}

			// Faint "?" in the bottom-right corner: clicking it unlocks the secret tab
			Rect secretRect = new Rect(windowPosition.x + WindowSize.x - 22 * scale, windowPosition.y + WindowSize.y - 22 * scale, 20 * scale, 20 * scale);

			if(secretHintStyle == null || !Mathf.Approximately(secretHintScale, scale))
			{
				secretHintScale = scale;

				secretHintStyle = new GUIStyle(GUI.skin.label);
				secretHintStyle.alignment = TextAnchor.MiddleCenter;
				secretHintStyle.fontSize = (int)(11 * scale);
				secretHintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.20f);

				// Fully transparent button style: invisible, but still hit-tested
				secretButtonStyle = new GUIStyle(GUI.skin.button);
				secretButtonStyle.normal.background = null;
				secretButtonStyle.hover.background = null;
				secretButtonStyle.active.background = null;
				secretButtonStyle.focused.background = null;
				secretButtonStyle.normal.textColor = Color.clear;
				secretButtonStyle.hover.textColor = Color.clear;
				secretButtonStyle.active.textColor = Color.clear;
			}

			if(GUI.Button(secretRect, "", secretButtonStyle))
			{
				ToggleSecretTab();
			}

			GUI.Label(secretRect, "?", secretHintStyle);

			// Clicking the header title 5 times unlocks it too
			if(Event.current.type == EventType.MouseDown && Event.current.button == 0)
			{
				Rect headerRect = new Rect(HeaderPosition.x, HeaderPosition.y, HeaderSize.x, HeaderSize.y);

				if(headerRect.Contains(Event.current.mousePosition))
				{
					titleClicks++;

					if(titleClicks >= 5)
					{
						titleClicks = 0;
						ToggleSecretTab();
					}
				}
				else
				{
					titleClicks = 0;
				}
			}
		}

		private void MoveTab(int offset)
		{
			int next = activeTab;
			for(int i = 0; i < sections.Length; i++)
			{
				next += offset;

				if(next < 0) next = sections.Length - 1;
				else if(next >= sections.Length) next = 0;

				if(!sections[next].Hidden) break;
			}

			activeTab = (byte)next;
		}

		private void ToggleSecretTab()
		{
			secretUnlocked = !secretUnlocked;

			// Never leave the active tab pointing at a section that is hidden again
			if(activeTab < sections.Length && sections[activeTab].Hidden)
			{
				activeTab = 0;
			}

			Hydra.notifications.Send("???", secretUnlocked
				? "Secret tab unlocked. Have fun with cybrleek."
				: "Secret tab hidden again. Nobody saw anything.", 6);
		}

		private void HandleBoxMovement()
		{
			// https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Event.html
			Event currentEvent = Event.current;
			Vector2 mousePos = currentEvent.mousePosition;

			switch(currentEvent.type)
			{
				// I tried using currentEvent.delta to get the delta between the last mouse position and the current one,
				// however I noticed it would 'skip' quite frequently resulting in the window box not properly lining up where it should actually be dragged
				case EventType.MouseDown:
					if(!IsInBox(mousePos)) break;

					isDragging = true;
					mouseDelta = currentEvent.mousePosition - windowPosition;
					break;

				case EventType.MouseDrag:
					if(!isDragging) break;

					windowPosition.x = mousePos.x - mouseDelta.x;
					windowPosition.y = mousePos.y - mouseDelta.y;
					ClampWindow();
					break;

				case EventType.MouseUp:
					isDragging = false;
					break;
			}
		}

		// Keeps at least 100px of the window horizontally on screen and the whole title bar
		// vertically, so the menu can never be dragged to a place where it cannot be grabbed
		public static void ClampWindow()
		{
			if(Screen.width <= 0 || Screen.height <= 0) return;

			float margin = 100f;

			windowPosition.x = Mathf.Clamp(windowPosition.x, margin - WindowSize.x, Mathf.Max(margin - WindowSize.x, Screen.width - margin));
			windowPosition.y = Mathf.Clamp(windowPosition.y, 0f, Mathf.Max(0f, Screen.height - HeaderSize.y));
		}

		private bool IsInBox(Vector2 mousePos)
		{
			return
				mousePos.x >= windowPosition.x &&
				mousePos.x <= (windowPosition.x + WindowSize.x) &&
				mousePos.y >= windowPosition.y &&
				mousePos.y <= (windowPosition.y + WindowSize.y);
		}

		private void RenderTab(byte position, Section section)
		{
			Rect rect = new Rect(
				SectionListPosition.x,
				SectionListPosition.y + (tabSlot * tabHeight),
				SectionButtonSize.x,
				tabHeight
			);

			tabSlot++;

			GUIStyle style = activeTab == position ? Styles.SectionBoxActive : Styles.SectionBox;
			if(GUI.Button(rect, PlusSettings.Tab(section.name), style))
			{
				activeTab = position;
			}
		}

		public void OnDestroy()
		{
			Styles.ClearCache();
		}

		// Global search entry point: switch to the tab that owns a feature. Unknown or hidden
		// names are ignored, so a stale search index can never leave the user on a blank tab.
		public void GoToTab(string tabName)
		{
			if(string.IsNullOrEmpty(tabName)) return;

			for(int i = 0; i < sections.Length; i++)
			{
				if(sections[i] == null || sections[i].name != tabName) continue;
				if(sections[i].Hidden) return;

				// The search box lives inside the Menu tab, so it keeps the keyboard until it is
				// closed: leaving the tab with a focused field blocked every keybind
				TextInput.ClearFocus();

				activeTab = (byte)i;
				return;
			}
		}

		public class MainUIConfig
		{
			public PlusSettings.Config Plus { get; set; }
			public KeyCode MenuKey { get; set; }
			public Styles.UIColors PrimaryColor { get; set; }
			public float MenuOpacity { get; set; }
			public float UiScale { get; set; }
			public bool DisableNotifications { get; set; }
			public bool SecretUnlocked { get; set; }

			// 2.7.0 additions: keybinds, accent theme, toast layout
			public Dictionary<string, int> Bindings { get; set; }
			public int ThemeMode { get; set; }
			public int ThemeSecondary { get; set; }
			public float ThemeSpeed { get; set; }
			public int ToastAlignment { get; set; }
			public int MaxToasts { get; set; }
		}

		public MainUIConfig GetConfigData()
		{
			return new MainUIConfig
			{
				Plus = PlusSettings.Save(),
				MenuKey = menuKey,
				PrimaryColor = Styles.primaryColor,
				MenuOpacity = Styles.menuOpacity,
				UiScale = scale,
				DisableNotifications = Hydra.notifications.DisableNotifications,
				SecretUnlocked = secretUnlocked,
				Bindings = Keybinds.Save(),
				ThemeMode = (int)Themes.Current,
				ThemeSecondary = (int)Themes.Secondary,
				ThemeSpeed = Themes.Speed,
				ToastAlignment = (int)NotificationManager.Alignment,
				MaxToasts = NotificationManager.MaxOnScreen
			};
		}

		public void LoadConfigData(MainUIConfig configData)
		{
			if(configData == null) return;

			PlusSettings.Load(configData.Plus);
			if(configData.MenuKey != KeyCode.None)
			{
				Hydra.mainUI.menuKey = configData.MenuKey;
			}

			Styles.primaryColor = (Styles.UIColors)Math.Clamp((int)configData.PrimaryColor, 0, Styles.ColorValues.Count - 1);
			Styles.menuOpacity = Mathf.Clamp(configData.MenuOpacity, 0.0f, 1.0f);
			scale = Mathf.Clamp(configData.UiScale, 0.5f, 2.0f);
			Hydra.notifications.DisableNotifications = configData.DisableNotifications;
			secretUnlocked = configData.SecretUnlocked;

			Themes.Current = (Themes.Mode)Math.Clamp(configData.ThemeMode, 0, 2);
			Themes.Secondary = (Styles.UIColors)Math.Clamp(configData.ThemeSecondary, 0, Styles.ColorValues.Count - 1);
			Themes.Speed = Mathf.Clamp(configData.ThemeSpeed > 0f ? configData.ThemeSpeed : 0.25f, 0.05f, 1f);
			NotificationManager.Alignment = (ToastAlignment)Math.Clamp(configData.ToastAlignment, 0, 3);
			NotificationManager.MaxOnScreen = Mathf.Clamp(configData.MaxToasts, 0, 12);
			Keybinds.Load(configData.Bindings);
		}
	}
}