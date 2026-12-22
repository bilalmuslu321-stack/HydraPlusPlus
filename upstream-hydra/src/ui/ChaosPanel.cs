using HydraMenu.modules;
using HydraMenu.modules.host;
using HydraMenu.modules.troll;
using UnityEngine;

namespace HydraMenu.ui
{
	// The two chaos panels. The non-host one lives in the Troll tab, the host-only one in the
	// Host tab, so they can never be confused with each other.
	internal static class ChaosPanel
	{
		public static void RenderNonHost()
		{
			NonHostChaos chaos = ModuleManager.nonHostChaos;

			GUILayout.Space(8);
			GUILayout.Label("<b>Non-Host Chaos</b> (works without being host)");
			GUILayout.Label("Every burst boots every player into a random vent (a vent RPC is accepted from any client, unlike a raw position snap) and fires a random sabotage.");

			Controls.FeatureToggle(chaos, "Enable Non-Host Chaos");

			chaos.ScatterPlayers = GUILayout.Toggle(chaos.ScatterPlayers, "  Random vent teleports");
			chaos.RandomSabotages = GUILayout.Toggle(chaos.RandomSabotages, "  Random sabotages");

			GUILayout.Label($"Interval: {chaos.Interval:F1}s");
			chaos.Interval = GUILayout.HorizontalSlider(chaos.Interval, 2f, 30f);

			if(GUILayout.Button("Chaos now!")) chaos.Burst();
		}

		public static void RenderHost()
		{
			HostChaos chaos = ModuleManager.hostChaos;

			GUILayout.Space(8);
			GUILayout.Label("<b>Real Chaos</b> (host only)");
			GUILayout.Label("Everyone shapeshifts into a random player, gets a random color and cosmetics, and sabotages fire and repair instantly.");

			Controls.FeatureToggle(chaos, "Enable Real Chaos");

			chaos.ShapeshiftEveryone = GUILayout.Toggle(chaos.ShapeshiftEveryone, "  Everyone shapeshifts");
			chaos.ChaosCosmetics = GUILayout.Toggle(chaos.ChaosCosmetics, "  Random colors + cosmetics");
			chaos.InstantSabotages = GUILayout.Toggle(chaos.InstantSabotages, "  Sabotage flicker (fire + instant repair)");

			GUILayout.Label($"Interval: {chaos.Interval:F1}s");
			chaos.Interval = GUILayout.HorizontalSlider(chaos.Interval, 2f, 30f);

			if(GUILayout.Button("Chaos now!")) chaos.Burst();
		}
	}
}
