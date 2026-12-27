using AmongUs.GameOptions;
using HydraMenu.modules.esp;
using HydraMenu.network;
using HydraMenu.ui;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.scripting
{
	internal class ScriptFrame
	{
		public List<ScriptStatement> Body;
		public int Index;

		// 0 = plain block, 1 = repeat, 2 = for-each
		public int LoopKind;
		public int RepeatLeft;
		public string LoopVariable;
		public List<PlayerControl> Items;
		public int ItemIndex;
	}

	// Executes the parsed script one statement at a time, so `wait` never freezes the game and a
	// runaway loop can only burn its per-tick statement budget instead of locking the round up.
	internal class ScriptRuntime
	{
		private const int MaxOutputLines = 200;
		private const int StepBudget = 4000;
		private const float MaxWait = 3600f;

		private static ScriptRuntime current;

		public static ScriptRuntime Current
		{
			get
			{
				if(current == null) current = new ScriptRuntime();

				return current;
			}
		}

		private readonly List<ScriptFrame> frames = new List<ScriptFrame>();
		private readonly Dictionary<string, ScriptValue> variables = new Dictionary<string, ScriptValue>();
		private readonly List<string> lines = new List<string>();

		private float waitUntil;

		public bool Running { get; private set; }
		public string Error { get; private set; } = "";
		public List<string> Lines { get { return lines; } }
		public int Depth { get { return frames.Count; } }

		public void Start(string source)
		{
			Stop();
			ClearOutput();

			List<ScriptStatement> program;

			try
			{
				program = ScriptParser.Parse(source ?? "");
			}
			catch(Exception exception)
			{
				Error = "syntax: " + exception.Message;
				Write("error: " + exception.Message);

				return;
			}

			if(program == null || program.Count == 0)
			{
				Write("script is empty");
				return;
			}

			Error = "";
			waitUntil = 0f;

			Push(program, 0);

			Running = true;
			Write($"started ({program.Count} statement(s))");
		}

		public void Stop()
		{
			Running = false;
			frames.Clear();
			waitUntil = 0f;
		}

		public void ClearOutput()
		{
			lines.Clear();
		}

		public void Tick()
		{
			if(!Running) return;

			if(Time.unscaledTime < waitUntil) return;

			int budget = StepBudget;

			try
			{
				while(Running && budget-- > 0)
				{
					if(frames.Count == 0)
					{
						Running = false;
						Write("finished");

						return;
					}

					ScriptFrame frame = frames[frames.Count - 1];

					if(frame.Index >= frame.Body.Count)
					{
						if(frame.LoopKind == 1 && frame.RepeatLeft > 0)
						{
							frame.RepeatLeft--;
							frame.Index = 0;

							continue;
						}

						if(frame.LoopKind == 2 && frame.Items != null && frame.ItemIndex + 1 < frame.Items.Count)
						{
							frame.ItemIndex++;
							frame.Index = 0;
							SetValue(frame.LoopVariable, ScriptValue.FromPlayer(frame.Items[frame.ItemIndex]));

							continue;
						}

						frames.RemoveAt(frames.Count - 1);

						continue;
					}

					ScriptStatement statement = frame.Body[frame.Index];
					frame.Index++;

					statement.Run(this);

					if(Time.unscaledTime < waitUntil) return;
				}
			}
			catch(Exception exception)
			{
				Running = false;
				frames.Clear();
				Error = exception.Message;
				Write("error: " + exception.Message);
			}
		}

		// ---- Frames ----

		public void ExecuteBlock(List<ScriptStatement> body)
		{
			if(body == null || body.Count == 0) return;

			Push(body, 0);
		}

		public void ExecuteRepeat(int count, List<ScriptStatement> body)
		{
			if(count <= 0 || body == null || body.Count == 0) return;

			ScriptFrame frame = Push(body, 1);
			frame.RepeatLeft = count - 1;
		}

		public void ExecuteEach(string name, List<PlayerControl> items, List<ScriptStatement> body)
		{
			if(items == null || items.Count == 0 || body == null || body.Count == 0) return;

			ScriptFrame frame = Push(body, 2);
			frame.LoopVariable = name;
			frame.Items = items;
			frame.ItemIndex = 0;

			SetValue(name, ScriptValue.FromPlayer(items[0]));
		}

		private ScriptFrame Push(List<ScriptStatement> body, int loopKind)
		{
			ScriptFrame frame = new ScriptFrame();

			frame.Body = body;
			frame.Index = 0;
			frame.LoopKind = loopKind;

			frames.Add(frame);

			return frame;
		}

		// ---- Variables ----

		public void SetValue(string name, ScriptValue value)
		{
			if(string.IsNullOrEmpty(name)) return;

			variables[name] = value;
		}

		public ScriptValue GetValue(string name)
		{
			if(string.IsNullOrEmpty(name)) return ScriptValue.Empty();

			switch(name)
			{
				case "local":
				case "me": return ScriptValue.FromPlayer(PlayerControl.LocalPlayer);
				case "host": return ScriptValue.FromPlayer(HostPlayer());
				case "players": return ScriptValue.FromPlayers(AllPlayers());
				case "all":
				case "everyone":
				case "herkes": return ScriptValue.FromPlayers(AllPlayers());
				case "nearest": return ScriptValue.FromPlayer(NearestPlayer());
				case "true": return ScriptValue.FromFlag(true);
				case "false": return ScriptValue.FromFlag(false);
				case "null": return ScriptValue.Empty();
			}

			ScriptValue stored;

			if(variables.TryGetValue(name, out stored)) return stored;

			return ScriptValue.Empty();
		}

		public ScriptValue Member(ScriptValue target, string member)
		{
			if(string.IsNullOrEmpty(member)) return ScriptValue.Empty();

			if(target.Kind == ScriptKind.Player) return PlayerMember(target.Player, member);

			if(target.Kind == ScriptKind.Players)
			{
				if(member == "count") return ScriptValue.FromNumber(target.Players == null ? 0 : target.Players.Count);

				return ScriptValue.Empty();
			}

			if(target.Kind == ScriptKind.Text && member == "length") return ScriptValue.FromNumber((target.Text ?? "").Length);

			return ScriptValue.Empty();
		}

		private ScriptValue PlayerMember(PlayerControl player, string member)
		{
			if(player == null) return ScriptValue.Empty();

			try
			{
				switch(member)
				{
					case "name": return ScriptValue.FromText(StreamerMode.Name(player));
					case "id": return ScriptValue.FromNumber(player.PlayerId);
					case "level": return ScriptValue.FromNumber(player.Data == null ? 0 : player.Data.PlayerLevel + 1);
					case "dead": return ScriptValue.FromFlag(EspColors.IsDead(player));
					case "impostor": return ScriptValue.FromFlag(EspColors.IsImpostor(player));
					case "role": return ScriptValue.FromText(RoleName(player));
					case "color": return ScriptValue.FromNumber(ColorId(player));
					case "x": return ScriptValue.FromNumber(player.transform.position.x);
					case "y": return ScriptValue.FromNumber(player.transform.position.y);
					case "distance": return ScriptValue.FromNumber(DistanceToMe(player));
					case "host": return ScriptValue.FromFlag(AmongUsClient.Instance != null && player.OwnerId == AmongUsClient.Instance.HostId);
					case "local": return ScriptValue.FromFlag(player == PlayerControl.LocalPlayer);
				}
			}
			catch { }

			return ScriptValue.Empty();
		}

		// ---- Function calls (values) ----

		public ScriptValue Call(string name, List<ScriptExpr> arguments)
		{
			ScriptValue[] values = Evaluate(arguments);

			switch(name)
			{
				case "find": return ScriptValue.FromPlayer(PlayerByName(FirstText(values)));
				case "player": return ScriptValue.FromPlayer(PlayerByIdOrName(values));
				case "nearest": return ScriptValue.FromPlayer(NearestPlayer());
				case "count": return ScriptValue.FromNumber(values.Length > 0 ? CountOf(values[0]) : 0);
				case "random": return ScriptValue.FromNumber(values.Length > 0 ? UnityEngine.Random.Range(0, Mathf.Max(1, (int)values[0].AsNumber())) : 0);
				case "min": return ScriptValue.FromNumber(values.Length > 1 ? Math.Min(values[0].AsNumber(), values[1].AsNumber()) : 0);
				case "max": return ScriptValue.FromNumber(values.Length > 1 ? Math.Max(values[0].AsNumber(), values[1].AsNumber()) : 0);
				case "floor": return ScriptValue.FromNumber(values.Length > 0 ? Math.Floor(values[0].AsNumber()) : 0);
				case "round": return ScriptValue.FromNumber(values.Length > 0 ? Math.Round(values[0].AsNumber()) : 0);
				case "abs": return ScriptValue.FromNumber(values.Length > 0 ? Math.Abs(values[0].AsNumber()) : 0);
				case "time": return ScriptValue.FromNumber(Time.unscaledTime);
			}

			Write($"unknown function: {name}()");

			return ScriptValue.Empty();
		}

		// ---- Commands ----

		public void Invoke(string verb, List<ScriptExpr> arguments)
		{
			if(string.IsNullOrEmpty(verb)) return;

			ScriptValue[] values = Evaluate(arguments);

			switch(verb)
			{
				case "print":
				case "log":
					Write(Join(values));
					return;

				case "note":
				case "notify":
					Notify(Join(values));
					return;

				case "say":
				case "chat":
					Say(Join(values));
					return;

				case "wait":
					Wait(values.Length > 0 ? values[0].AsNumber() : 0);
					return;

				case "kill":
					Kill(values);
					return;

				case "tp":
				case "teleport":
					Teleport(values);
					return;

				case "tpall":
					TeleportAll();
					return;

				case "fix":
					Sabotage.FixAllSabotages();
					Write("fix: repaired every sabotage");
					return;

				case "sabo":
				case "sabotage":
					Sabotage.SabotageAll();
					Write("sabo: fired every sabotage");
					return;

				case "revive":
					Revive(values);
					return;

				case "stop":
					Stop();
					return;
			}

			Write($"unknown command: {verb}");
		}

		// ---- Actions ----

		private void Kill(ScriptValue[] values)
		{
			PlayerControl local = PlayerControl.LocalPlayer;

			if(local == null)
			{
				Write("kill: not in a game");
				return;
			}

			List<PlayerControl> targets = Targets(values);

			if(targets.Count == 0)
			{
				Write("kill: no target");
				return;
			}

			int killed = 0;

			foreach(PlayerControl target in targets)
			{
				try
				{
					if(target == null || target == local) continue;

					BatchedMessage batch = new BatchedMessage();
					batch.QueueMurderPlayer(local, target, MurderResultFlags.Succeeded);
					batch.FinishBatch();

					killed++;
				}
				catch { }
			}

			Write($"kill: sent {killed} murder RPC(s)");
		}

		private void Teleport(ScriptValue[] values)
		{
			PlayerControl local = PlayerControl.LocalPlayer;

			if(local == null)
			{
				Write("tp: not in a game");
				return;
			}

			List<PlayerControl> targets = Targets(values);

			if(targets.Count == 0)
			{
				Write("tp: no target");
				return;
			}

			PlayerControl target = targets[0];

			if(target == null || target.transform == null) return;

			Teleporter.TeleportTo(target.transform.position);
			Write($"tp: moved to {StreamerMode.Name(target)}");
		}

		private void TeleportAll()
		{
			PlayerControl local = PlayerControl.LocalPlayer;

			if(local == null)
			{
				Write("tpall: not in a game");
				return;
			}

			Teleporter.TeleportAllTo(local.transform.position);
			Write("tpall: everyone was moved to you");
		}

		private void Revive(ScriptValue[] values)
		{
			List<PlayerControl> targets = Targets(values);

			if(targets.Count == 0)
			{
				Write("revive: no target");
				return;
			}

			foreach(PlayerControl target in targets)
			{
				try
				{
					if(target == null) continue;

					Utilities.RevivePlayer(target);
				}
				catch { }
			}

			Write($"revive: asked to revive {targets.Count} player(s)");
		}

		private void Say(string text)
		{
			PlayerControl local = PlayerControl.LocalPlayer;

			if(local == null)
			{
				Write("say: not in a game");
				return;
			}

			if(string.IsNullOrEmpty(text)) return;

			try
			{
				local.RpcSendChat(text);
			}
			catch { }
		}

		private void Notify(string text)
		{
			if(string.IsNullOrEmpty(text)) return;

			try
			{
				Hydra.notifications.Send("Script", text, 5);
			}
			catch { }
		}

		public void Wait(double seconds)
		{
			if(double.IsNaN(seconds) || seconds <= 0) return;

			waitUntil = Time.unscaledTime + (float)Math.Min(seconds, MaxWait);
		}

		// ---- Helpers ----

		private ScriptValue[] Evaluate(List<ScriptExpr> expressions)
		{
			if(expressions == null || expressions.Count == 0) return new ScriptValue[0];

			ScriptValue[] values = new ScriptValue[expressions.Count];

			for(int i = 0; i < expressions.Count; i++)
			{
				ScriptExpr expression = expressions[i];

				values[i] = expression == null ? ScriptValue.Empty() : expression.Eval(this);
			}

			return values;
		}

		private List<PlayerControl> Targets(ScriptValue[] values)
		{
			List<PlayerControl> targets = new List<PlayerControl>();

			if(values == null) return targets;

			foreach(ScriptValue value in values)
			{
				if(value.Kind == ScriptKind.Players)
				{
					if(value.Players == null) continue;

					targets.AddRange(value.Players);
					continue;
				}

				if(value.Kind == ScriptKind.Player)
				{
					if(value.Player != null) targets.Add(value.Player);
					continue;
				}

				if(value.Kind != ScriptKind.Text) continue;

				string text = (value.Text ?? "").Trim();

				if(text == "all" || text == "everyone" || text == "herkes")
				{
					targets.AddRange(AllPlayers());
					continue;
				}

				PlayerControl found = PlayerByName(text);

				if(found != null) targets.Add(found);
			}

			return targets;
		}

		private static string Join(ScriptValue[] values)
		{
			if(values == null || values.Length == 0) return "";

			string result = values[0].AsText();

			for(int i = 1; i < values.Length; i++)
			{
				result += " " + values[i].AsText();
			}

			return result;
		}

		private static string FirstText(ScriptValue[] values)
		{
			if(values == null || values.Length == 0) return "";

			return values[0].AsText();
		}

		private static int CountOf(ScriptValue value)
		{
			if(value.Kind == ScriptKind.Players) return value.Players == null ? 0 : value.Players.Count;

			return (int)Math.Round(value.AsNumber());
		}

		private static List<PlayerControl> AllPlayers()
		{
			List<PlayerControl> players = new List<PlayerControl>();

			try
			{
				if(PlayerControl.AllPlayerControls == null) return players;

				int count = Mathf.Min(PlayerControl.AllPlayerControls.Count, 64);

				for(int i = 0; i < count; i++)
				{
					PlayerControl player = PlayerControl.AllPlayerControls[i];

					if(player != null) players.Add(player);
				}
			}
			catch { }

			return players;
		}

		private static PlayerControl HostPlayer()
		{
			try
			{
				if(AmongUsClient.Instance == null) return null;

				foreach(PlayerControl player in AllPlayers())
				{
					if(player.OwnerId == AmongUsClient.Instance.HostId) return player;
				}
			}
			catch { }

			return null;
		}

		private static PlayerControl PlayerByName(string name)
		{
			if(string.IsNullOrEmpty(name)) return null;

			PlayerControl partial = null;

			foreach(PlayerControl player in AllPlayers())
			{
				try
				{
					if(player.Data == null) continue;

					string playerName = player.Data.PlayerName;

					if(string.IsNullOrEmpty(playerName)) continue;

					if(string.Equals(playerName, name, StringComparison.OrdinalIgnoreCase)) return player;

					if(partial == null && playerName.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) partial = player;
				}
				catch { }
			}

			return partial;
		}

		private static PlayerControl PlayerByIdOrName(ScriptValue[] values)
		{
			if(values == null || values.Length == 0) return null;

			ScriptValue value = values[0];

			if(value.Kind == ScriptKind.Player) return value.Player;

			if(value.Kind == ScriptKind.Number)
			{
				int id = (int)Math.Round(value.Number);

				foreach(PlayerControl player in AllPlayers())
				{
					if(player.PlayerId == id) return player;
				}

				return null;
			}

			return PlayerByName(value.AsText());
		}

		private static PlayerControl NearestPlayer()
		{
			PlayerControl local = PlayerControl.LocalPlayer;

			if(local == null) return null;

			PlayerControl nearest = null;
			float best = float.MaxValue;
			Vector2 origin = local.transform.position;

			foreach(PlayerControl player in AllPlayers())
			{
				try
				{
					if(player == local || player.transform == null) continue;

					float distance = Vector2.Distance(origin, player.transform.position);

					if(distance >= best) continue;

					best = distance;
					nearest = player;
				}
				catch { }
			}

			return nearest;
		}

		private static float DistanceToMe(PlayerControl player)
		{
			PlayerControl local = PlayerControl.LocalPlayer;

			if(local == null || player == null) return 0f;

			return Vector2.Distance(local.transform.position, player.transform.position);
		}

		private static string RoleName(PlayerControl player)
		{
			try
			{
				if(player == null || player.Data == null || player.Data.Role == null) return "";

				return EspNametagHelper.GetRoleDisplayName(player.Data.RoleType);
			}
			catch
			{
				return "";
			}
		}

		private static double ColorId(PlayerControl player)
		{
			try
			{
				if(player == null || player.Data == null) return 0;

				var outfit = player.Data.DefaultOutfit;

				return outfit == null ? 0 : outfit.ColorId;
			}
			catch
			{
				return 0;
			}
		}

		public void Write(string line)
		{
			if(line == null) return;

			lines.Add(line);

			while(lines.Count > MaxOutputLines) lines.RemoveAt(0);

			try
			{
				Hydra.Log?.LogMessage("[Script] " + line);
			}
			catch { }
		}
	}
}
