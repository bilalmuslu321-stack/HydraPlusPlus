using HydraMenu.features;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Vent ESP, ported from Hydralum (MalumMenu MalumESP.VentESPCheat): tints occupied vents
	// red and floats a label over them listing the occupants (name, colour, role), while
	// hiding stray navigation arrow buttons on vents the local player isn't inside.
	internal class VentEsp : Module, IUpdatableFeature
	{
		public VentEsp() : base("VentEsp") { }

		// Plain English body-color names (index = ColorId); no locale/translation dependency
		private static readonly string[] ColorNameTable =
		{ "Red", "Blue", "Green", "Pink", "Orange", "Yellow", "Black", "White", "Purple", "Brown", "Cyan", "Lime", "Maroon", "Rose", "Banana", "Gray", "Tan", "Coral" };

		private static string ColorName(int id)
		{
			return (id >= 0 && id < ColorNameTable.Length) ? ColorNameTable[id] : "Unknown";
		}

		private static VentEsp Instance
		{
			get { return ModuleManager.ventEsp; }
		}

		private bool labelsDirty = true;

		public void OnUpdate()
		{
			try
			{
				if(ShipStatus.Instance == null || ShipStatus.Instance.AllVents == null || PlayerControl.AllPlayerControls == null) return;

				Vent[] allVents = ShipStatus.Instance.AllVents;
				// AllPlayerControls is an Il2Cpp list; var keeps us from copying it into a managed List
				var allPlayers = PlayerControl.AllPlayerControls;

				List<PlayerControl> ventingPlayers = new List<PlayerControl>();
				for(int i = 0; i < allPlayers.Count; i++)
				{
					PlayerControl p = allPlayers[i];
					if(p != null && p.Data != null && !p.Data.IsDead && !p.Data.Disconnected && p.inVent)
					{
						ventingPlayers.Add(p);
					}
				}

				bool localInVent = PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.inVent;
				Vent currentLocalVent = Vent.currentVent;

				bool espActive = Instance.Enabled && ventingPlayers.Count > 0;
				bool touchLabels = espActive || labelsDirty;
				labelsDirty = espActive;

				for(int vIdx = 0; vIdx < allVents.Length; vIdx++)
				{
					Vent vent = allVents[vIdx];
					if(vent == null || vent.gameObject == null || vent.transform == null) continue;

					// Hide stray navigation arrow buttons if local player is not inside this vent
					if((!localInVent || currentLocalVent != vent) && vent.Buttons != null)
					{
						for(int b = 0; b < vent.Buttons.Length; b++)
						{
							var btn = vent.Buttons[b];
							if(btn != null && btn.gameObject != null && btn.gameObject.activeSelf)
							{
								btn.gameObject.SetActive(false);
							}
						}
					}

					if(!touchLabels) continue;

					Transform textTransform = vent.transform.Find("VentEspText");
					GameObject textObj = textTransform != null ? textTransform.gameObject : null;
					TMPro.TextMeshPro tmp = textObj != null ? textObj.GetComponent<TMPro.TextMeshPro>() : null;

					if(!Instance.Enabled || ventingPlayers.Count == 0)
					{
						if(textObj != null && textObj.activeSelf) textObj.SetActive(false);
						if(vent.myRend != null && vent.myRend.color != Color.white) vent.myRend.color = Color.white;
						continue;
					}

					List<PlayerControl> occupants = new List<PlayerControl>();
					for(int pIdx = 0; pIdx < ventingPlayers.Count; pIdx++)
					{
						PlayerControl p = ventingPlayers[pIdx];
						if(p != null && Vector2.Distance(p.transform.position, vent.transform.position) < 1.5f)
						{
							occupants.Add(p);
						}
					}

					if(occupants.Count == 0)
					{
						if(textObj != null && textObj.activeSelf) textObj.SetActive(false);
						if(vent.myRend != null && vent.myRend.color != Color.white) vent.myRend.color = Color.white;
						continue;
					}

					if(textObj == null)
					{
						textObj = new GameObject("VentEspText");
						textObj.transform.SetParent(vent.transform, false);
						textObj.transform.localPosition = new Vector3(0f, 0.55f, -10f);
						textObj.transform.localScale = Vector3.one;

						tmp = textObj.AddComponent<TMPro.TextMeshPro>();
						tmp.fontSize = 2.2f;
						tmp.alignment = TMPro.TextAlignmentOptions.Center;
					}
					else if(tmp == null)
					{
						tmp = textObj.GetComponent<TMPro.TextMeshPro>();
						if(tmp == null) tmp = textObj.AddComponent<TMPro.TextMeshPro>();
						tmp.fontSize = 2.2f;
						tmp.alignment = TMPro.TextAlignmentOptions.Center;
					}

					// Render above walls and shadows, using the game's own nametag font
					if(PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.cosmetics != null && PlayerControl.LocalPlayer.cosmetics.nameText != null)
					{
						tmp.font = PlayerControl.LocalPlayer.cosmetics.nameText.font;
						tmp.fontSharedMaterial = PlayerControl.LocalPlayer.cosmetics.nameText.fontSharedMaterial;
						tmp.sortingLayerID = PlayerControl.LocalPlayer.cosmetics.nameText.sortingLayerID;
					}
					tmp.sortingOrder = 32767;
					textObj.transform.localPosition = new Vector3(0f, 0.55f, -10f);

					List<string> lines = new List<string>();
					foreach(PlayerControl occ in occupants)
					{
						if(occ == null || occ.Data == null) continue;

						int colorId = occ.Data.DefaultOutfit != null
							? occ.Data.DefaultOutfit.ColorId
							: (occ.CurrentOutfit != null ? occ.CurrentOutfit.ColorId : 0);

						string colorName = ColorName(colorId);

						string colorHex = Palette.PlayerColors != null && colorId >= 0 && colorId < Palette.PlayerColors.Length
							? ColorUtility.ToHtmlStringRGB(Palette.PlayerColors[colorId])
							: "FFFFFF";

						string playerName = occ.Data.PlayerName ?? (occ.Data.DefaultOutfit != null ? occ.Data.DefaultOutfit.PlayerName : "Player");
						string roleName = occ.Data.RoleType.ToString();
						string roleHex = occ.Data.Role != null ? ColorUtility.ToHtmlStringRGB(occ.Data.Role.TeamColor) : "00FFFF";

						lines.Add($"<color=#{colorHex}>{playerName}</color> <color=#FFAA00>[{colorName}]</color>\n<size=80%><color=#{roleHex}>{roleName}</color></size>");
					}

					tmp.text = string.Join("\n", lines);
					if(!textObj.activeSelf) textObj.SetActive(true);
					if(vent.myRend != null) vent.myRend.color = new Color(1f, 0.45f, 0.45f, 1f);
				}
			}
			catch { }
		}
	}
}
