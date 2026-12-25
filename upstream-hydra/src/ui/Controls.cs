using AmongUs.GameOptions;
using HydraMenu.assets;
using HydraMenu.features;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HydraMenu.ui
{
	internal class Controls
	{
		public enum PlayerColors
		{
			Red,
			Blue,
			Green,
			Pink,
			Orange,
			Yellow,
			Black,
			White,
			Purple,
			Brown,
			Cyan,
			Lime,
			Maroon,
			Rose,
			Banana,
			Gray,
			Tan,
			Coral,
			Fortegreen
		}

		public static void FeatureToggle(IFeature feature, string label)
		{
			feature.Enabled = GUILayout.Toggle(feature.Enabled, label);
		}

		public static T HorizontalArraySlider<T>(T[] array, T currentValue)
		{
			int index = Array.IndexOf(array, currentValue);

			int newValue = (int)GUILayout.HorizontalSlider(index, 0, array.Length - 1);

			return array[newValue];
		}

		public static T HorizontalListSlider<T>(List<T> list, T currentValue)
		{
			int index = list.IndexOf(currentValue);

			int newValue = (int)GUILayout.HorizontalSlider(index, 0, list.Count - 1);

			return list[newValue];
		}

		public static TKey HorizontalListSlider<TKey, TValue>(SortedList<TKey, TValue> list, TKey currentValue)
		{
			int index = list.IndexOfKey(currentValue);

			int newIndex = (int)GUILayout.HorizontalSlider(index, 0, list.Count - 1);

			return list.Keys[newIndex];
		}

		public static RoleTypes HorizontalRoleSlider(RoleTypes currentRole)
		{
			return HorizontalListSlider(GameAssets.RolesList, currentRole);
		}

		public static PlayerColors HorizontalColorSlider(PlayerColors currentColor)
		{
			// Upper bound is the last valid index, not the entry count: Palette.ColorNames.Length
			// used to be the max, which let the slider select color id 18 ("Fortegreen") that
			// Palette.PlayerColors does not contain
			int count = Palette.ColorNames != null ? Palette.ColorNames.Length : 18;
			if(count <= 0) return PlayerColors.Red;

			int index = Mathf.Clamp((int)currentColor, 0, count - 1);
			int newIndex = Mathf.RoundToInt(GUILayout.HorizontalSlider(index, 0, count - 1));

			return (PlayerColors)Mathf.Clamp(newIndex, 0, count - 1);
		}

		public static int HorizontalVentSlider(SortedList<int, string> vents, int currentVent)
		{
			if(vents == null || vents.Count == 0) return currentVent;

			// Slider over the sorted key index instead of the raw vent id. The old version
			// compared the id against vents.Count and used vents.Count - 1 as the maximum, which
			// only works while the ids happen to be 0..N-1; on maps where they are not (or after
			// a vent was filtered out) the slider could select an id that does not exist.
			int index = vents.IndexOfKey(currentVent);
			if(index < 0) index = 0;

			int newIndex = Mathf.RoundToInt(GUILayout.HorizontalSlider(index, 0, vents.Count - 1));

			return vents.Keys[Mathf.Clamp(newIndex, 0, vents.Count - 1)];
		}

		public static void PlayerSpecificToggle(string label, IPlayerSpecificToggle feature, PlayerControl selectedPlayer)
		{
			GUIStyle toggle = new GUIStyle(GUI.skin.toggle);
			// We do not want the toggle to appear as enabled if selectedPlayer and currentPlayer are both null
			bool isCurrentSelection = selectedPlayer != null && selectedPlayer == feature.GetTarget();

			if(isCurrentSelection)
			{
				toggle.normal = toggle.onNormal;
				toggle.active = toggle.onActive;
				toggle.hover = toggle.onHover;
			}

			// The GUILayout::Toggle function always returns the current state of the toggle
			// It is possible to determine when the toggle is changed, however it requires messy hacks involving getters and setters
			// Using a GUILayout.Button disguised as a toggle that triggers only when the button is pressed is more practical here
			if(GUILayout.Button(label, toggle))
			{
				feature.SetTarget(isCurrentSelection ? null : selectedPlayer);
			}
		}

		public static void PlayerSpecificToggle(string label, IMultiPlayerSpecificToggle feature, PlayerControl selectedPlayer)
		{
			GUIStyle toggle = new GUIStyle(GUI.skin.toggle);
			bool isSelected = selectedPlayer != null && feature.IsTarget(selectedPlayer);

			if(isSelected)
			{
				toggle.normal = toggle.onNormal;
				toggle.active = toggle.onActive;
				toggle.hover = toggle.onHover;
			}

			// The GUILayout::Toggle function always returns the current state of the toggle
			// It is possible to determine when the toggle is changed, however it requires messy hacks involving getters and setters
			// Using a GUILayout.Button disguised as a toggle that triggers only when the button is pressed is more practical here
			if(GUILayout.Button(label, toggle) && selectedPlayer != null)
			{
				if(!isSelected)
				{
					feature.AddTarget(selectedPlayer);
				}
				else
				{
					feature.RemoveTarget(selectedPlayer);
				}
			}
		}

		public static void GlobalPlayerSpecificToggle(string label, IGlobalPlayerToggle feature)
		{
			GUIStyle toggle = new GUIStyle(GUI.skin.toggle);
			bool enabled = feature.IsGlobal();

			if(enabled)
			{
				toggle.normal = toggle.onNormal;
				toggle.active = toggle.onActive;
				toggle.hover = toggle.onHover;
			}

			if(GUILayout.Button(label, toggle))
			{
				feature.SetGlobal(!enabled);
			}
		}

		public static void DrawCrewmateColorBox(Rect rect, NetworkedPlayerInfo player)
		{
			string colorName = Utilities.GetPlayerColor(player);
			GUI.Box(rect, "", Styles.CreateCrewmateColorBox(colorName, colorName != "Fortegreen" ? player.Color : Color.black));
		}

		public static void DrawButtonCell<TKey, TValue>(Dictionary<TKey, TValue> buttons, Action<TValue> action, int columnsPerRow)
		{
			int currentColumn = 0;

			foreach((TKey key, TValue value) in buttons)
			{
				if(currentColumn == 0)
				{
					GUILayout.BeginHorizontal();
				}

				if(GUILayout.Button(key.ToString()))
				{
					action(value);
				}

				currentColumn++;
				if(currentColumn == columnsPerRow)
				{
					GUILayout.EndHorizontal();
					currentColumn = 0;
				}
			}

			// If the amount of buttons does not divide into the amount of columns per row then we won't be ending the horizontal layout
			// so we check if we need to end it here
			if(currentColumn != 0)
			{
				GUILayout.EndHorizontal();
			}
		}
	}
}