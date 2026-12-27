using HydraMenu.ui;
using System;
using System.Collections.Generic;

namespace HydraMenu.scripting
{
	// Value kinds the in-menu script language can hold. Everything is a struct to keep the
	// interpreter allocation free on the hot path (a loop over 15 players runs thousands of
	// statements per second).
	internal enum ScriptKind
	{
		None,
		Number,
		Text,
		Flag,
		Player,
		Players
	}

	internal struct ScriptValue
	{
		public ScriptKind Kind;
		public double Number;
		public string Text;
		public bool Flag;
		public PlayerControl Player;
		public List<PlayerControl> Players;

		public static ScriptValue Empty()
		{
			ScriptValue value = new ScriptValue();
			value.Kind = ScriptKind.None;

			return value;
		}

		public static ScriptValue FromNumber(double number)
		{
			ScriptValue value = new ScriptValue();
			value.Kind = ScriptKind.Number;
			value.Number = number;

			return value;
		}

		public static ScriptValue FromText(string text)
		{
			ScriptValue value = new ScriptValue();
			value.Kind = ScriptKind.Text;
			value.Text = text ?? "";

			return value;
		}

		public static ScriptValue FromFlag(bool flag)
		{
			ScriptValue value = new ScriptValue();
			value.Kind = ScriptKind.Flag;
			value.Flag = flag;

			return value;
		}

		public static ScriptValue FromPlayer(PlayerControl player)
		{
			ScriptValue value = new ScriptValue();
			value.Kind = ScriptKind.Player;
			value.Player = player;

			return value;
		}

		public static ScriptValue FromPlayers(List<PlayerControl> players)
		{
			ScriptValue value = new ScriptValue();
			value.Kind = ScriptKind.Players;
			value.Players = players;

			return value;
		}

		public bool Truthy
		{
			get
			{
				switch(Kind)
				{
					case ScriptKind.Number: return Math.Abs(Number) > 0.0001;
					case ScriptKind.Text: return !string.IsNullOrEmpty(Text);
					case ScriptKind.Flag: return Flag;
					case ScriptKind.Player: return Player != null;
					case ScriptKind.Players: return Players != null && Players.Count > 0;
					default: return false;
				}
			}
		}

		public double AsNumber()
		{
			switch(Kind)
			{
				case ScriptKind.Number: return Number;
				case ScriptKind.Flag: return Flag ? 1 : 0;
				case ScriptKind.Player: return Player != null ? Player.PlayerId : -1;
				case ScriptKind.Players: return Players != null ? Players.Count : 0;
				case ScriptKind.Text:
				{
					double parsed;

					return double.TryParse(Text, out parsed) ? parsed : 0;
				}
				default: return 0;
			}
		}

		public string AsText()
		{
			switch(Kind)
			{
				case ScriptKind.Number: return Number.ToString("0.###");
				case ScriptKind.Text: return Text ?? "";
				case ScriptKind.Flag: return Flag ? "true" : "false";
				case ScriptKind.Player: return Player == null ? "null" : StreamerMode.Name(Player);
				case ScriptKind.Players: return (Players == null ? 0 : Players.Count) + " player(s)";
				default: return "null";
			}
		}

		public PlayerControl AsPlayer()
		{
			return Kind == ScriptKind.Player ? Player : null;
		}

		public static bool Equal(ScriptValue a, ScriptValue b)
		{
			if(a.Kind == ScriptKind.Player || b.Kind == ScriptKind.Player) return a.AsPlayer() == b.AsPlayer();
			if(a.Kind == ScriptKind.Text || b.Kind == ScriptKind.Text) return string.Equals(a.AsText(), b.AsText(), StringComparison.Ordinal);

			return Math.Abs(a.AsNumber() - b.AsNumber()) < 0.0001;
		}
	}
}
