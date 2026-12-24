using UnityEngine;

namespace HydraMenu.ui
{
	// Hand-written IMGUI text input.
	//
	// Every Unity text field overload (GUILayout.TextField, GUI.TextField, GUI.DoTextField) ends
	// up in GUI.DoTextField, which cannot be called from IL2CPP in this game ("Method
	// unstripping failed"). The exception it throws unbalances the GUIClip stack, and that makes
	// the rest of the window - the tab list below the field - disappear. So the field is drawn
	// and handled here: box + label + caret, click to focus, printable keys append, Backspace
	// removes the last character, Enter/Escape leaves the field.
	internal static class TextInput
	{
		private static string focusedId;
		private static GUIStyle style;
		private static System.IntPtr styleSkin;

		public static bool HasFocus(string id)
		{
			return focusedId == id;
		}

		public static void ClearFocus()
		{
			focusedId = null;
		}

		// True while any input box owns the keyboard, so keybinds do not fire on the letters the
		// user types into a field
		public static bool IsTyping
		{
			get { return focusedId != null; }
		}

		public static void Focus(string id)
		{
			focusedId = id;
		}

		public static string Draw(string id, string value, float width, bool drawHint = true)
		{
			bool submitted;

			return Draw(id, value, width, drawHint, out submitted);
		}

		// Console variant: reports whether Enter was pressed, so a command line can submit and
		// keep the caret in the box instead of losing focus on every command
		public static string Draw(string id, string value, float width, bool drawHint, out bool submitted)
		{
			submitted = false;

			if(value == null) value = "";

			float scale = Mathf.Max(0.5f, MainUI.scale);

			Rect rect = GUILayoutUtility.GetRect(width * scale, 22f * scale);

			GUI.Box(rect, GUIContent.none);

			GUIStyle label = Style();
			GUI.Label(new Rect(rect.x + 6f * scale, rect.y, rect.width - 12f * scale, rect.height), value, label);

			if(focusedId == id)
			{
				float caretX = rect.x + 6f * scale + label.CalcSize(new GUIContent(value)).x;

				GUI.Label(new Rect(caretX, rect.y, 2f * scale, rect.height), "|", label);
			}

			Event currentEvent = Event.current;

			if(currentEvent != null)
			{
				if(currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition))
				{
					focusedId = focusedId == id ? null : id;
					currentEvent.Use();
				}
				else if(focusedId == id && currentEvent.type == EventType.KeyDown)
				{
					if(currentEvent.keyCode == KeyCode.Backspace)
					{
						if(value.Length > 0) value = value.Substring(0, value.Length - 1);

						currentEvent.Use();
					}
					else if(currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.KeypadEnter || currentEvent.keyCode == KeyCode.Escape)
					{
						if(currentEvent.keyCode != KeyCode.Escape) submitted = true;

						focusedId = null;
						currentEvent.Use();
					}
					else if(currentEvent.character >= ' ' && !char.IsControl(currentEvent.character))
					{
						value += currentEvent.character;
						currentEvent.Use();
					}
				}
			}

			if(drawHint) GUILayout.Label(focusedId == id ? "  typing... (Enter/Esc to stop)" : "  click the box to type");

			return value;
		}

		private static GUIStyle Style()
		{
			// Rebuild when the skin changes (menu scale / theme change) so the caret stays in sync
			if(style == null || styleSkin != GUI.skin.label.Pointer)
			{
				styleSkin = GUI.skin.label.Pointer;
				style = new GUIStyle(GUI.skin.label)
				{
					alignment = TextAnchor.MiddleLeft,
					richText = false,
					clipping = TextClipping.Clip
				};
			}

			return style;
		}
	}
}
