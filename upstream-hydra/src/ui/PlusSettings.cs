using System;
using UnityEngine;

namespace HydraMenu.ui
{
	public static class PlusSettings
	{
		public enum Language { English, Turkish }
		public enum EspColor { Cyan, White, Yellow, Green, Magenta }
		public static Language CurrentLanguage = Language.English;
		public static bool EspEnabled;
		public static bool ShowNames = true;
		public static bool ShowDistance = true;
		public static bool ShowDead;
		public static EspColor MarkerColor = EspColor.Cyan;
		public static float FontSize = 14f;

		public static string Text(string english, string turkish) => CurrentLanguage == Language.Turkish ? turkish : english;

		public static string Tab(string name)
		{
			if(CurrentLanguage != Language.Turkish) return name;
			return name switch {
				"General" => "Genel", "Self" => "Kendim", "Troll" => "Troll", "Sabotage" => "Sabotaj",
				"Host" => "Kurucu", "Roles" => "Roller", "Players" => "Oyuncular", "Movement" => "Hareket",
				"Visual" => "Görsel", "Protections" => "Koruma", "Anticheat" => "Anticheat", "Spoofer" => "Spoofer", "Menu" => "Menü", _ => name
			};
		}

		public static Color ColorValue => MarkerColor switch {
			EspColor.White => Color.white, EspColor.Yellow => Color.yellow, EspColor.Green => Color.green,
			EspColor.Magenta => Color.magenta, _ => Color.cyan
		};

		public class Config
		{
			public Language Language { get; set; } = Language.English;
			public bool EspEnabled { get; set; }
			public bool ShowNames { get; set; } = true;
			public bool ShowDistance { get; set; } = true;
			public bool ShowDead { get; set; }
			public EspColor MarkerColor { get; set; } = EspColor.Cyan;
			public float FontSize { get; set; } = 14f;
		}

		public static Config Save() => new Config { Language = CurrentLanguage, EspEnabled = EspEnabled, ShowNames = ShowNames,
			ShowDistance = ShowDistance, ShowDead = ShowDead, MarkerColor = MarkerColor, FontSize = FontSize };

		public static void Load(Config config)
		{
			if(config == null) return;
			CurrentLanguage = Enum.IsDefined(typeof(Language), config.Language) ? config.Language : Language.English;
			MarkerColor = Enum.IsDefined(typeof(EspColor), config.MarkerColor) ? config.MarkerColor : EspColor.Cyan;
			EspEnabled = config.EspEnabled;
			ShowNames = config.ShowNames;
			ShowDistance = config.ShowDistance;
			ShowDead = config.ShowDead;
			FontSize = float.IsFinite(config.FontSize) ? Mathf.Clamp(config.FontSize, 10f, 28f) : 14f;
		}
	}
}
