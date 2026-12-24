using HydraMenu.ui;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	// "Keys" tab: every bindable action grouped by area, one row per binding.
	//
	// Clicking a key button arms Keybinds.Capturing for that row; Keybinds.Update then takes the
	// next key that goes down and drops it into the binding (Esc cancels). Conflicts with another
	// binding are printed under the row, and bindings that drive a module show its on/off state.
	internal class KeysSection : Section
	{
		public KeysSection() : base("Keys") { }

		public override void Render()
		{
			GUILayout.Label($"<b>Keybinds</b> — {Keybinds.BoundCount} of {Keybinds.All.Count} bound");
			GUILayout.Label("Click a key button and press the new key. Esc cancels. Bindings work with the menu closed.");
			GUILayout.Label("<color=#9a9a9a>Bindings marked [on]/[off] toggle a module; the rest run an action.</color>");

			GUILayout.BeginHorizontal();

			if(GUILayout.Button("Reset to defaults"))
			{
				Keybinds.ResetDefaults();
				Hydra.notifications.Send("Keybinds", "Default keys restored.");
			}

			if(GUILayout.Button("Clear all"))
			{
				Keybinds.ClearAll();
				Hydra.notifications.Send("Keybinds", "All keys cleared.");
			}

			GUILayout.EndHorizontal();

			Keybinds.Binding capturing = Keybinds.Capturing;

			if(capturing != null)
			{
				GUILayout.Label($"<color=#ffd479>Waiting for a key: {capturing.Label} (Esc to cancel)</color>");
			}

			GUILayout.Space(6);

			string[] categories = Keybinds.Categories;

			foreach(string category in categories)
			{
				GUILayout.Space(4);
				GUILayout.Label($"<b>─── {category} ───</b>");

				foreach(Keybinds.Binding binding in Keybinds.InCategory(category))
				{
					RenderRow(binding);
				}
			}
		}

		private void RenderRow(Keybinds.Binding binding)
		{
			GUILayout.BeginHorizontal();

			string state = binding.Module == null ? "    " : (binding.Module.Enabled ? "[on]" : "[off]");
			GUILayout.Label(state, GUILayout.Width(40f));
			GUILayout.Label(binding.Label);

			string caption;

			if(Keybinds.Capturing == binding)
			{
				caption = "press a key...";
			}
			else if(binding.Key == KeyCode.None)
			{
				caption = "unbound";
			}
			else
			{
				caption = binding.Key.ToString();
			}

			if(GUILayout.Button(caption, GUILayout.Width(140f)))
			{
				Keybinds.BeginCapture(binding);
			}

			if(GUILayout.Button("x", GUILayout.Width(24f)))
			{
				Keybinds.Clear(binding);
			}

			GUILayout.EndHorizontal();

			Keybinds.Binding conflict = Keybinds.Conflict(binding);

			if(conflict != null)
			{
				GUILayout.Label($"<color=#ff8f8f>    also bound to: {conflict.Label}</color>");
			}
		}
	}
}
