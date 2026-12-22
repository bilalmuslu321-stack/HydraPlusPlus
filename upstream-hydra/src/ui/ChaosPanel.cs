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
			GUILayout.Label("<b>Non-Host Chaos</b> (safe without host rights)");
			GUILayout.Label("Only your own player is moved: vent hops + a new random look. Moving other players or firing sabotages without host rights is what gets the sender kicked, so that part lives in Real Chaos.");

			Controls.FeatureToggle(chaos, "Enable Non-Host Chaos");

			chaos.TeleportSelf = GUILayout.Toggle(chaos.TeleportSelf, "  Random vent hop (me)");
			chaos.RandomizeSelf = GUILayout.Toggle(chaos.RandomizeSelf, "  Randomize my cosmetics");
			chaos.RandomSabotages = GUILayout.Toggle(chaos.RandomSabotages, "  Random sabotages (risky - can kick you)");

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

			chaos.ScatterPlayers = GUILayout.Toggle(chaos.ScatterPlayers, "  Everyone into a different vent");
			chaos.ShapeshiftEveryone = GUILayout.Toggle(chaos.ShapeshiftEveryone, "  Everyone shapeshifts");
			chaos.ChaosCosmetics = GUILayout.Toggle(chaos.ChaosCosmetics, "  Random colors + cosmetics");
			chaos.InstantSabotages = GUILayout.Toggle(chaos.InstantSabotages, "  Sabotage flicker (fire + instant repair)");

			GUILayout.Label($"Interval: {chaos.Interval:F1}s");
			chaos.Interval = GUILayout.HorizontalSlider(chaos.Interval, 2f, 30f);

			if(GUILayout.Button("Chaos now!")) chaos.Burst();
		}
	}
}
