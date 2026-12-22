using AmongUs.Data;
using HydraMenu.modules;
using HydraMenu.modules.self;
using HydraMenu.ui;
using InnerNet;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	// Cosmetics tab: everything about how you (and, as host, everyone else) look.
	//
	// The avatar buttons moved here from the Self tab, the wardrobe sliders are built from the
	// game's own item list (no hardcoded product ids), and the presets are plain files in
	// BepInEx/config/HydraPlusPlus/Outfits.
	internal class CosmeticsSection : Section
	{
		public CosmeticsSection() : base("Cosmetics") { }

		private static string presetName = "my outfit";
		private static string search = "";
		private static readonly List<string> framePresets = new List<string>();
		private static bool loadedOnce;

		private static int hatIndex;
		private static int visorIndex;
		private static int skinIndex;
		private static int petIndex;
		private static int nameplateIndex;

		private static Vector2 presetScroll;

		// The Cosmetics tab is gone: this body is drawn from the Menu tab now.
		public override void Render()
		{
			RenderBody();
		}

		internal static void RenderBody()
		{
			GUILayout.Label("<b>Cosmetics</b> <color=#8afcfc>· hydraplus+ signature</color>");
			GUILayout.Label("Only changes how players look - no gameplay effect.");
			GUILayout.Label("Presets are plain text files, so you can edit them by hand or share them.");
			GUILayout.Label("Free Cosmetics (own every item) is in the General tab.");

			GUILayout.Space(6);
			GUILayout.Label("Search cosmetics (hat / visor / skin / pet / nameplate):");
			search = TextInput.Draw("cosmetics_search", search, 240f);

			if(!string.IsNullOrEmpty(search))
			{
				GUILayout.Label($"Filter: \"{search}\" - {CosmeticCatalog.Filter(CosmeticCatalog.Hats, search).Count} hat(s), {CosmeticCatalog.Filter(CosmeticCatalog.Nameplates, search).Count} nameplate(s)");
			}

			GUILayout.Space(6);
			RenderAvatar();

			GUILayout.Space(6);
			RenderWardrobe();

			GUILayout.Space(6);
			RenderPresets();

			GUILayout.Space(6);
			GUILayout.Label("Automatic:");
			Controls.FeatureToggle(ModuleManager.randomizeCosmeticsOnStart, "Randomize my outfit at every round start");
			ModuleManager.randomizeCosmeticsOnStart.RandomizeColor = GUILayout.Toggle(ModuleManager.randomizeCosmeticsOnStart.RandomizeColor, "  ... and randomize my color too");

		}

		// ---- avatar ---------------------------------------------------------------------------------

		private static void RenderAvatar()
		{
			GUILayout.Label("Avatar:");

			if(GUILayout.Button("Randomize Avatar"))
			{
				if(AmongUsClient.Instance != null && AmongUsClient.Instance.AmConnected)
				{
					Utilities.RandomizePlayer(true);
					Hydra.notifications.Send("Player Randomizer", "Your avatar has been randomized for this game.", 5);
				}
				else
				{
					Utilities.RandomizePlayer();
					Hydra.notifications.Send("Player Randomizer", "Your name and avatar have been randomized.", 5);
				}
			}

			if(GUILayout.Button("Randomize Color"))
			{
				PlayerControl.LocalPlayer.CmdCheckColor((byte)Utilities.GetRandomUnusedColor());
			}

			if(GUILayout.Button("Restore Avatar"))
			{
				PlayerControl.LocalPlayer.CmdCheckColor(DataManager.Player.Customization.Color);
				PlayerControl.LocalPlayer.RpcSetHat(DataManager.Player.Customization.Hat);
				PlayerControl.LocalPlayer.RpcSetVisor(DataManager.Player.Customization.Visor);
				PlayerControl.LocalPlayer.RpcSetSkin(DataManager.Player.Customization.Skin);
				PlayerControl.LocalPlayer.RpcSetPet(DataManager.Player.Customization.Pet);

				Hydra.notifications.Send("Cosmetics", "Your saved outfit is back.", 5);
			}
		}

		// ---- wardrobe -------------------------------------------------------------------------------

		private static void RenderWardrobe()
		{
			GUILayout.Label("Wardrobe (applies to you):");

			// The search box at the top filters every list
			List<string> hats = CosmeticCatalog.Filter(CosmeticCatalog.Hats, search);
			List<string> visors = CosmeticCatalog.Filter(CosmeticCatalog.Visors, search);
			List<string> skins = CosmeticCatalog.Filter(CosmeticCatalog.Skins, search);
			List<string> pets = CosmeticCatalog.Filter(CosmeticCatalog.Pets, search);
			List<string> nameplates = CosmeticCatalog.Filter(CosmeticCatalog.Nameplates, search);

			if(hats.Count == 0 && visors.Count == 0 && skins.Count == 0 && pets.Count == 0)
			{
				GUILayout.Label(string.IsNullOrEmpty(search)
					? "Item list is not loaded yet - join a lobby once, or press Refresh."
					: "Nothing matches that search.");

				if(GUILayout.Button("Refresh item list")) CosmeticCatalog.Invalidate();

				return;
			}

			hatIndex = Slider("Hat", hats, hatIndex);
			visorIndex = Slider("Visor", visors, visorIndex);
			skinIndex = Slider("Skin", skins, skinIndex);
			petIndex = Slider("Pet", pets, petIndex);
			nameplateIndex = Slider("Nameplate", nameplates, nameplateIndex);

			GUILayout.BeginHorizontal();

			if(GUILayout.Button("Apply wardrobe"))
			{
				OutfitPreset outfit = new OutfitPreset
				{
					Name = "wardrobe",
					ColorId = CurrentColor(),
					HatId = CosmeticCatalog.HatAt(hatIndex),
					VisorId = CosmeticCatalog.VisorAt(visorIndex),
					SkinId = CosmeticCatalog.SkinAt(skinIndex),
					PetId = CosmeticCatalog.PetAt(petIndex),
					NamePlateId = CosmeticCatalog.NameplateAt(nameplateIndex)
				};

				if(OutfitPresets.Apply(outfit, PlayerControl.LocalPlayer))
				{
					Hydra.notifications.Send("Cosmetics", "Wardrobe applied.", 5);
				}
			}

			if(GUILayout.Button("Nothing equipped"))
			{
				OutfitPreset outfit = new OutfitPreset
				{
					Name = "empty",
					ColorId = CurrentColor(),
					HatId = CosmeticCatalog.NoHat,
					VisorId = CosmeticCatalog.NoVisor,
					SkinId = CosmeticCatalog.NoSkin,
					PetId = CosmeticCatalog.NoPet,
					NamePlateId = CosmeticCatalog.NoNameplate
				};

				OutfitPresets.Apply(outfit, PlayerControl.LocalPlayer);
			}

			GUILayout.EndHorizontal();

			if(GUILayout.Button("Refresh item list")) CosmeticCatalog.Invalidate();
		}

		// Controls.HorizontalListSlider works on the value itself (it looks the current value up
		// in the list), so the id is fed in and the resulting index is looked up again.
		private static int Slider(string label, List<string> items, int index)
		{
			if(items == null || items.Count == 0) return index;

			if(index < 0 || index >= items.Count) index = 0;

			GUILayout.Label($"{label}: {items[index]}");

			string selected = Controls.HorizontalListSlider<string>(items, items[index]);
			int newIndex = items.IndexOf(selected);

			return newIndex >= 0 ? newIndex : index;
		}

		private static int CurrentColor()
		{
			try
			{
				if(PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.Data != null) return PlayerControl.LocalPlayer.Data.DefaultOutfit.ColorId;
			}
			catch { }

			return 0;
		}

		// ---- presets --------------------------------------------------------------------------------

		private static void RenderPresets()
		{
			GUILayout.Label("Outfit presets:");

			if(!loadedOnce)
			{
				loadedOnce = true;
				OutfitPresets.Refresh();
			}

			// IMGUI re-uses the control structure of the Layout pass for the rest of the frame, so
			// the list used for drawing may only change between frames - otherwise adding or
			// deleting a preset throws "Getting control N's position in a group with only M controls".
			if(Event.current != null && Event.current.type == EventType.Layout)
			{
				framePresets.Clear();

				foreach(OutfitPreset preset in OutfitPresets.All) framePresets.Add(preset.Name);
			}

			GUILayout.Label("Preset name:");
			presetName = TextInput.Draw("cosmetic_preset_name", presetName, 240f);

			GUILayout.BeginHorizontal();

			if(GUILayout.Button("Save current outfit"))
			{
				if(OutfitPresets.Save(OutfitPresets.Capture(presetName)))
				{
					Hydra.notifications.Send("Cosmetics", $"Preset saved: {presetName}", 5);
				}
			}

			if(GUILayout.Button("Open folder", GUILayout.Width(100f * MainUI.scale))) OutfitPresets.OpenFolder();

			GUILayout.EndHorizontal();

			if(framePresets.Count == 0)
			{
				GUILayout.Label("No presets yet - save your current look above.");

				return;
			}

			GUILayout.Label($"{framePresets.Count} preset(s) - Load puts it on you, Give all puts it on everyone (host):");

			presetScroll = GUILayout.BeginScrollView(presetScroll, GUILayout.Height(96f * MainUI.scale));

			foreach(string name in framePresets)
			{
				GUILayout.BeginHorizontal();

				GUILayout.Label(name, GUILayout.Width(110f * MainUI.scale));

				if(GUILayout.Button("Load", GUILayout.Width(48f * MainUI.scale)))
				{
					OutfitPreset preset = OutfitPresets.Get(name);

					if(preset != null && OutfitPresets.Apply(preset, PlayerControl.LocalPlayer))
					{
						Hydra.notifications.Send("Cosmetics", $"{name} applied.", 5);
					}
				}

				if(GUILayout.Button("Give all", GUILayout.Width(68f * MainUI.scale)))
				{
					OutfitPreset preset = OutfitPresets.Get(name);

					if(preset != null)
					{
						int count = OutfitPresets.ApplyToEveryone(preset);
						Hydra.notifications.Send("Cosmetics", $"{name} applied to {count} player(s).", 5);
					}
				}

				if(GUILayout.Button("X", GUILayout.Width(24f * MainUI.scale)))
				{
					OutfitPresets.Delete(name);
				}

				GUILayout.EndHorizontal();
			}

			GUILayout.EndScrollView();
		}
	}
}
