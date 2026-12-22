using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui
{
	public static class PlusSettings
	{
		// Ten selectable UI languages. English is the source language: every key below is the
		// English string, and each table maps it to the target language.
		public enum Language
		{
			English, Turkish, German, Spanish, French, Italian, Portuguese, Russian, Polish, Japanese
		}

		public enum EspColor { Cyan, White, Yellow, Green, Magenta }

		public static readonly Language[] Languages =
		{
			Language.English, Language.Turkish, Language.German, Language.Spanish, Language.French,
			Language.Italian, Language.Portuguese, Language.Russian, Language.Polish, Language.Japanese
		};

		public static Language CurrentLanguage = Language.English;
		public static bool EspEnabled;
		public static bool ShowNames = true;
		public static bool ShowDistance = true;
		public static bool ShowDead;
		public static bool OnlyImpostors;
		public static EspColor MarkerColor = EspColor.Cyan;
		public static float FontSize = 14f;

		private static Dictionary<string, string> L(params string[] pairs)
		{
			Dictionary<string, string> table = new Dictionary<string, string>();
			for(int i = 0; i + 1 < pairs.Length; i += 2) table[pairs[i]] = pairs[i + 1];
			return table;
		}

		// key = English text (tab name or UI label)
		private static readonly Dictionary<Language, Dictionary<string, string>> Translations = new Dictionary<Language, Dictionary<string, string>>
		{
			{
				Language.Turkish, L(
					"General", "Genel", "Self", "Kendim", "Troll", "Troll", "Sabotage", "Sabotaj", "Host", "Kurucu",
					"Roles", "Roller", "Players", "Oyuncular", "Movement", "Hareket", "Visual", "Görsel",
					"Music", "Müzik", 
					"Cosmetics", "Kozmetik", 

					"Protections", "Koruma", "Anticheat", "Anticheat", "Spoofer", "Spoofer", "ESP", "ESP",
					"Chat", "Sohbet", "Logging", "Günlük", "Anti-Bot", "Anti-Bot", "Menu", "Menü", "Sussy", "Sussy",
					"Language", "Dil", "Disable Notifications", "Bildirimleri kapat",
					"Apply Changes", "Değişiklikleri uygula", "Eject", "Eklentiyi kaldır", "Save", "Kaydet",
					"Load", "Yükle", "New Config", "Yeni yapılandırma",
					"Open Config Folder", "Yapılandırma klasörünü aç", "Primary Color", "Ana renk",
					"Menu Opacity", "Menü saydamlığı", "UI Scale", "Arayüz ölçeği")
			},
			{
				Language.German, L(
					"General", "Allgemein", "Self", "Selbst", "Troll", "Troll", "Sabotage", "Sabotage", "Host", "Host",
					"Roles", "Rollen", "Players", "Spieler", "Movement", "Bewegung", "Visual", "Visuell",
					"Music", "Musik", 
					"Cosmetics", "Kosmetik", 

					"Protections", "Schutz", "Anticheat", "Anticheat", "Spoofer", "Spoofer", "ESP", "ESP",
					"Chat", "Chat", "Logging", "Logs", "Anti-Bot", "Anti-Bot", "Menu", "Menü", "Sussy", "Sussy",
					"Language", "Sprache", "Disable Notifications", "Benachrichtigungen deaktivieren",
					"Apply Changes", "Änderungen anwenden", "Eject", "Auswerfen", "Save", "Speichern",
					"Load", "Laden", "New Config", "Neue Konfiguration",
					"Open Config Folder", "Konfigurationsordner öffnen", "Primary Color", "Hauptfarbe",
					"Menu Opacity", "Menü-Deckkraft", "UI Scale", "UI-Skalierung")
			},
			{
				Language.Spanish, L(
					"General", "General", "Self", "Yo", "Troll", "Troll", "Sabotage", "Sabotaje", "Host", "Anfitrión",
					"Roles", "Roles", "Players", "Jugadores", "Movement", "Movimiento", "Visual", "Visual",
					"Music", "Música", 
					"Cosmetics", "Cosmética", 


					"Protections", "Protecciones", "Anticheat", "Anticheat", "Spoofer", "Spoofer", "ESP", "ESP",
					"Chat", "Chat", "Logging", "Registros", "Anti-Bot", "Anti-Bot", "Menu", "Menú", "Sussy", "Sussy",
					"Language", "Idioma", "Disable Notifications", "Desactivar notificaciones",
					"Apply Changes", "Aplicar cambios", "Eject", "Expulsar", "Save", "Guardar",
					"Load", "Cargar", "New Config", "Nueva configuración",
					"Open Config Folder", "Abrir carpeta de configuración", "Primary Color", "Color principal",
					"Menu Opacity", "Opacidad del menú", "UI Scale", "Escala de la interfaz")
			},
			{
				Language.French, L(
					"General", "Général", "Self", "Moi", "Troll", "Troll", "Sabotage", "Sabotage", "Host", "Hôte",
					"Roles", "Rôles", "Players", "Joueurs", "Movement", "Mouvement", "Visual", "Visuel",
					"Music", "Musique", 
					"Cosmetics", "Cosmétiques", 

					"Protections", "Protections", "Anticheat", "Anticheat", "Spoofer", "Spoofer", "ESP", "ESP",
					"Chat", "Chat", "Logging", "Journaux", "Anti-Bot", "Anti-Bot", "Menu", "Menu", "Sussy", "Sussy",
					"Language", "Langue", "Disable Notifications", "Désactiver les notifications",
					"Apply Changes", "Appliquer les modifications", "Eject", "Éjecter", "Save", "Enregistrer",
					"Load", "Charger", "New Config", "Nouvelle configuration",
					"Open Config Folder", "Ouvrir le dossier de configuration", "Primary Color", "Couleur principale",
					"Menu Opacity", "Opacité du menu", "UI Scale", "Échelle de l'interface")
			},
			{
				Language.Italian, L(
					"General", "Generale", "Self", "Io", "Troll", "Troll", "Sabotage", "Sabotaggio", "Host", "Host",
					"Roles", "Ruoli", "Players", "Giocatori", "Movement", "Movimento", "Visual", "Visuale",
					"Music", "Musica", 
					"Cosmetics", "Cosmetici", 

					"Protections", "Protezioni", "Anticheat", "Anticheat", "Spoofer", "Spoofer", "ESP", "ESP",
					"Chat", "Chat", "Logging", "Log", "Anti-Bot", "Anti-Bot", "Menu", "Menu", "Sussy", "Sussy",
					"Language", "Lingua", "Disable Notifications", "Disattiva notifiche",
					"Apply Changes", "Applica modifiche", "Eject", "Espelli", "Save", "Salva",
					"Load", "Carica", "New Config", "Nuova configurazione",
					"Open Config Folder", "Apri cartella configurazione", "Primary Color", "Colore principale",
					"Menu Opacity", "Opacità menu", "UI Scale", "Scala interfaccia")
			},
			{
				Language.Portuguese, L(
					"General", "Geral", "Self", "Eu", "Troll", "Troll", "Sabotage", "Sabotagem", "Host", "Anfitrião",
					"Roles", "Funções", "Players", "Jogadores", "Movement", "Movimento", "Visual", "Visual",
					"Music", "Música", 
					"Cosmetics", "Cosméticos", 
					"Protections", "Proteções", "Anticheat", "Anticheat", "Spoofer", "Spoofer", "ESP", "ESP",
					"Chat", "Chat", "Logging", "Registos", "Anti-Bot", "Anti-Bot", "Menu", "Menu", "Sussy", "Sussy",
					"Language", "Idioma", "Disable Notifications", "Desativar notificações",
					"Apply Changes", "Aplicar alterações", "Eject", "Ejetar", "Save", "Guardar",
					"Load", "Carregar", "New Config", "Nova configuração",
					"Open Config Folder", "Abrir pasta de configuração", "Primary Color", "Cor principal",
					"Menu Opacity", "Opacidade do menu", "UI Scale", "Escala da interface")
			},
			{
				Language.Russian, L(
					"General", "Общее", "Self", "Себя", "Troll", "Тролль", "Sabotage", "Саботаж", "Host", "Хост",
					"Roles", "Роли", "Players", "Игроки", "Movement", "Движение", "Visual", "Визуал",
					"Music", "Музыка", 
					"Cosmetics", "Косметика", 

					"Protections", "Защита", "Anticheat", "Античит", "Spoofer", "Спуфер", "ESP", "ESP",
					"Chat", "Чат", "Logging", "Логи", "Anti-Bot", "Анти-Бот", "Menu", "Меню", "Sussy", "Sussy",
					"Language", "Язык", "Disable Notifications", "Отключить уведомления",
					"Apply Changes", "Применить изменения", "Eject", "Извлечь", "Save", "Сохранить",
					"Load", "Загрузить", "New Config", "Новая конфигурация",
					"Open Config Folder", "Открыть папку конфигураций", "Primary Color", "Основной цвет",
					"Menu Opacity", "Прозрачность меню", "UI Scale", "Масштаб интерфейса")
			},
			{
				Language.Polish, L(
					"General", "Ogólne", "Self", "Sobie", "Troll", "Troll", "Sabotage", "Sabotaż", "Host", "Host",
					"Roles", "Role", "Players", "Gracze", "Movement", "Ruch", "Visual", "Wizualne",
					"Music", "Muzyka", 
					"Cosmetics", "Kosmetyki", 

					"Protections", "Ochrona", "Anticheat", "Anticheat", "Spoofer", "Spoofer", "ESP", "ESP",
					"Chat", "Czat", "Logging", "Logi", "Anti-Bot", "Anti-Bot", "Menu", "Menu", "Sussy", "Sussy",
					"Language", "Język", "Disable Notifications", "Wyłącz powiadomienia",
					"Apply Changes", "Zastosuj zmiany", "Eject", "Wysuń", "Save", "Zapisz",
					"Load", "Wczytaj", "New Config", "Nowa konfiguracja",
					"Open Config Folder", "Otwórz folder konfiguracji", "Primary Color", "Kolor główny",
					"Menu Opacity", "Przezroczystość menu", "UI Scale", "Skala interfejsu")
			},
			{
				Language.Japanese, L(
					"General", "一般", "Self", "自分", "Troll", "トロール", "Sabotage", "妨害", "Host", "ホスト",
					"Roles", "役職", "Players", "プレイヤー", "Movement", "移動", "Visual", "表示",
					"Music", "音楽", 
					"Cosmetics", "コスメ", 

					"Protections", "保護", "Anticheat", "アンチチート", "Spoofer", "なりすまし", "ESP", "ESP",
					"Chat", "チャット", "Logging", "ログ", "Anti-Bot", "アンチボット", "Menu", "メニュー", "Sussy", "Sussy",
					"Language", "言語", "Disable Notifications", "通知を無効化",
					"Apply Changes", "変更を適用", "Eject", "取り出し", "Save", "保存",
					"Load", "読み込み", "New Config", "新規設定",
					"Open Config Folder", "設定フォルダを開く", "Primary Color", "メインカラー",
					"Menu Opacity", "メニュー透明度", "UI Scale", "UIスケール")
			}
		};

		// Human readable name of the language as shown on its own selector button
		public static string LanguageName(Language language)
		{
			switch(language)
			{
				case Language.Turkish: return "Türkçe";
				case Language.German: return "Deutsch";
				case Language.Spanish: return "Español";
				case Language.French: return "Français";
				case Language.Italian: return "Italiano";
				case Language.Portuguese: return "Português";
				case Language.Russian: return "Русский";
				case Language.Polish: return "Polski";
				case Language.Japanese: return "日本語";
				default: return "English";
			}
		}

		// Translates an English key for the current language (falls back to English)
		public static string T(string english)
		{
			if(english == null) return "";

			Dictionary<string, string> table;
			if(Translations.TryGetValue(CurrentLanguage, out table) && table != null)
			{
				string translated;
				if(table.TryGetValue(english, out translated) && !string.IsNullOrEmpty(translated)) return translated;
			}

			return english;
		}

		// Backwards compatible helper: Turkish keeps the explicit fallback string
		public static string Text(string english, string turkish)
		{
			if(CurrentLanguage == Language.Turkish && !string.IsNullOrEmpty(turkish)) return turkish;
			return T(english);
		}

		public static string Tab(string name) => T(name);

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
			public bool OnlyImpostors { get; set; }
			public EspColor MarkerColor { get; set; } = EspColor.Cyan;
			public float FontSize { get; set; } = 14f;
		}

		public static Config Save() => new Config { Language = CurrentLanguage, EspEnabled = EspEnabled, ShowNames = ShowNames,
			ShowDistance = ShowDistance, ShowDead = ShowDead, OnlyImpostors = OnlyImpostors, MarkerColor = MarkerColor, FontSize = FontSize };

		public static void Load(Config config)
		{
			if(config == null) return;
			CurrentLanguage = Enum.IsDefined(typeof(Language), config.Language) ? config.Language : Language.English;
			MarkerColor = Enum.IsDefined(typeof(EspColor), config.MarkerColor) ? config.MarkerColor : EspColor.Cyan;
			EspEnabled = config.EspEnabled;
			ShowNames = config.ShowNames;
			ShowDistance = config.ShowDistance;
			ShowDead = config.ShowDead;
			OnlyImpostors = config.OnlyImpostors;
			FontSize = float.IsFinite(config.FontSize) ? Mathf.Clamp(config.FontSize, 10f, 28f) : 14f;
		}
	}
}
