using HydraMenu.scripting;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	// In-menu script console (V2). Hydralum ships its scripting as a separate build that compiles
	// real C# at runtime, which needs the Roslyn assemblies packed next to it; this is the same idea
	// with nothing extra to install - a small interpreted language that lives inside HydraPlusPlus.dll
	// and drives the same actions the menu buttons use.
	//
	// Language: one statement per line, { } blocks, # comments.
	//   print "hi"            note "toast"       say "chat message"
	//   wait 1.5              let n = 3          n = n + 1
	//   kill host             kill all           tp nearest             tpall     fix     sabo
	//   repeat 3 { ... }      for p in players { ... }        if p.dead { ... } else { ... }
	//   repeat 60 { if local.dead { fix } wait 2 }           <- repairs sabotages while you are a ghost
	// Values: local/me, host, players, players.count, p.name, p.id, p.level, p.dead, p.impostor,
	//         p.role, p.color, p.x, p.y, p.distance, find("name"), player(3), nearest, count(players)
	internal class ScriptSection : Section
	{
		public ScriptSection() : base("Script") { }

		private static readonly List<string> lines = new List<string>();
		private static string fileName = "myscript";
		private static GUIStyle codeStyle;
		private static int cachedFont = -1;

		// Ready-made scripts; the last ones are the "players do not know this is possible" ones
		private static readonly string[] SnippetTitles =
		{
			"Kill host", "Teleport to host", "Fix every sabotage", "Kill everyone (host)",
			"Chat loop", "List impostors", "Follow nearest", "Repair while dead", "Panic off (fix + stop)"
		};

		private static readonly string[] Snippets =
		{
			"kill host",
			"tp host",
			"fix",
			"kill all",
			"repeat 3 {\n  say \"gg\"\n  wait 1\n}",
			"for p in players {\n  if p.impostor {\n    print p.name, \"is an impostor\"\n  }\n}",
			"repeat 20 {\n  tp nearest\n  wait 1\n}",
			"repeat 300 {\n  if local.dead {\n    fix\n  }\n  wait 2\n}",
			"fix\nstop"
		};

		public override void Render()
		{
			GUILayout.Label("<b>─── Script console ───</b>");
			GUILayout.Label("<color=#9a9a9a>No extra DLL: the script runs inside the mod. One command per line, # for comments.</color>");

			ScriptRuntime runtime = ScriptRuntime.Current;

			// ---- Status ----
			string status = runtime.Running ? $"running · {runtime.Depth} block(s) open" : "stopped";

			if(runtime.Error.Length > 0) status += " · last error: " + runtime.Error;

			GUILayout.Label(status);

			GUILayout.BeginHorizontal();

			if(GUILayout.Button("Run", GUILayout.Width(70f))) runtime.Start(Join());

			if(GUILayout.Button("Stop", GUILayout.Width(70f))) runtime.Stop();

			if(GUILayout.Button("Clear output", GUILayout.Width(110f))) runtime.ClearOutput();

			if(GUILayout.Button("Clear script", GUILayout.Width(110f))) lines.Clear();

			GUILayout.EndHorizontal();

			// ---- Snippets ----
			GUILayout.Space(6);
			GUILayout.Label("<b>Snippets</b> (loads into the editor)");

			int perRow = 3;

			for(int row = 0; row < SnippetTitles.Length; row += perRow)
			{
				GUILayout.BeginHorizontal();

				for(int column = 0; column < perRow && row + column < SnippetTitles.Length; column++)
				{
					int index = row + column;

					if(GUILayout.Button(SnippetTitles[index], GUILayout.Width(150f)))
					{
						lines.Clear();
						lines.AddRange(Snippets[index].Split('\n'));
					}
				}

				GUILayout.EndHorizontal();
			}

			// ---- Editor ----
			GUILayout.Space(6);
			GUILayout.Label($"<b>Script</b> ({lines.Count} line(s))");

			if(lines.Count == 0)
			{
				GUILayout.Label("<color=#9a9a9a>Empty. Type a command below or load a snippet.</color>");
			}

			int shown = Mathf.Min(lines.Count, 40);
			int removeAt = -1;

			for(int i = 0; i < shown; i++)
			{
				GUILayout.BeginHorizontal();

				if(GUILayout.Button("x", GUILayout.Width(22f))) removeAt = i;

				GUILayout.Label($"{i + 1,2}: {lines[i]}", CodeStyle());

				GUILayout.EndHorizontal();
			}

			if(lines.Count > shown)
			{
				GUILayout.Label($"<color=#9a9a9a>… {lines.Count - shown} more line(s)</color>");
			}

			if(removeAt >= 0) lines.RemoveAt(removeAt);

			// Append a line: our own text field (the game's GUI.DoTextField is stripped)
			GUILayout.BeginHorizontal();

			string draft = TextInput.Draw("scriptdraft", draftLine, 260f, false) ?? "";

			draftLine = draft;

			if(GUILayout.Button("Add line", GUILayout.Width(80f)) && draftLine.Trim().Length > 0)
			{
				lines.Add(draftLine);
				draftLine = "";
			}

			GUILayout.EndHorizontal();

			// ---- Save / load ----
			GUILayout.Space(6);
			GUILayout.Label("<b>Save / load</b> (Hydra/Scripts)");

			GUILayout.BeginHorizontal();

			fileName = TextInput.Draw("scriptfile", fileName, 200f, false) ?? "myscript";

			if(GUILayout.Button("Save", GUILayout.Width(70f))) Save();
			if(GUILayout.Button("Refresh list", GUILayout.Width(110f))) savedFiles = null;

			GUILayout.EndHorizontal();

			DrawSavedScripts();

			// ---- Output ----
			GUILayout.Space(6);
			GUILayout.Label("<b>Output</b>");

			List<string> output = runtime.Lines;
			int first = Mathf.Max(0, output.Count - 14);

			for(int i = first; i < output.Count; i++)
			{
				GUILayout.Label(output[i], CodeStyle());
			}
		}

		private static string draftLine = "";
		private static string[] savedFiles;

		private static GUIStyle CodeStyle()
		{
			int font = Mathf.Clamp((int)(12 * MainUI.scale), 10, 20);

			if(codeStyle == null || cachedFont != font)
			{
				cachedFont = font;

				codeStyle = new GUIStyle(GUI.skin.label)
				{
					alignment = TextAnchor.MiddleLeft,
					fontSize = font,
					richText = false,
					clipping = TextClipping.Clip,
					wordWrap = false
				};
				codeStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f, 0.95f);
			}

			return codeStyle;
		}

		private static string Join()
		{
			if(lines.Count == 0) return "";

			string result = lines[0];

			for(int i = 1; i < lines.Count; i++)
			{
				result += "\n" + lines[i];
			}

			return result;
		}

		private static string ScriptDirectory()
		{
			try
			{
				return Path.Combine(Hydra.config.CONFIG_PATH, "Scripts");
			}
			catch
			{
				return null;
			}
		}

		private static void Save()
		{
			try
			{
				string directory = ScriptDirectory();
				if(directory == null) return;

				if(!Directory.Exists(directory)) Directory.CreateDirectory(directory);

				string safeName = Sanitize(fileName);
				string path = Path.Combine(directory, safeName + ".txt");

				File.WriteAllText(path, Join());

				savedFiles = null;

				Hydra.notifications.Send("Script", $"Saved to Hydra/Scripts/{safeName}.txt", 5);
			}
			catch(Exception exception)
			{
				Hydra.notifications.Send("Script", "Could not save: " + exception.Message, 6);
			}
		}

		private static string Sanitize(string name)
		{
			if(string.IsNullOrEmpty(name)) return "myscript";

			string result = "";

			foreach(char character in name)
			{
				if(char.IsLetterOrDigit(character) || character == '_' || character == '-' || character == ' ') result += character;
			}

			result = result.Trim();

			return result.Length == 0 ? "myscript" : result;
		}

		private static void DrawSavedScripts()
		{
			try
			{
				if(savedFiles == null)
				{
					string directory = ScriptDirectory();

					savedFiles = directory != null && Directory.Exists(directory) ? Directory.GetFiles(directory, "*.txt") : new string[0];
				}
			}
			catch
			{
				savedFiles = new string[0];
			}

			if(savedFiles.Length == 0)
			{
				GUILayout.Label("<color=#9a9a9a>No saved scripts yet.</color>");

				return;
			}

			int perRow = 3;

			for(int row = 0; row < savedFiles.Length; row += perRow)
			{
				GUILayout.BeginHorizontal();

				for(int column = 0; column < perRow && row + column < savedFiles.Length; column++)
				{
					string path = savedFiles[row + column];

					if(GUILayout.Button(Path.GetFileNameWithoutExtension(path), GUILayout.Width(150f))) Load(path);
				}

				GUILayout.EndHorizontal();
			}
		}

		private static void Load(string path)
		{
			try
			{
				string text = File.ReadAllText(path);

				lines.Clear();
				lines.AddRange(text.Replace("\r\n", "\n").Split('\n'));

				fileName = Path.GetFileNameWithoutExtension(path);

				Hydra.notifications.Send("Script", $"Loaded {Path.GetFileName(path)}", 4);
			}
			catch(Exception exception)
			{
				Hydra.notifications.Send("Script", "Could not load: " + exception.Message, 6);
			}
		}
	}
}
