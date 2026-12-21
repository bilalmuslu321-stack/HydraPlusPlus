using HydraMenu.modules;
using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal class VisualSection : Section
	{
		public VisualSection() : base("Visual") { }

		public override void Render()
		{
			GUILayout.Label(PlusSettings.Text("Player ESP", "Oyuncu ESP"));
			PlusSettings.EspEnabled = GUILayout.Toggle(PlusSettings.EspEnabled, PlusSettings.Text("Enable player ESP", "Oyuncu ESP aç"));
			PlusSettings.ShowNames = GUILayout.Toggle(PlusSettings.ShowNames, PlusSettings.Text("Show names", "İsimleri göster"));
			PlusSettings.ShowDistance = GUILayout.Toggle(PlusSettings.ShowDistance, PlusSettings.Text("Show distance (world units)", "Mesafeyi göster (dünya birimi)"));
			PlusSettings.ShowDead = GUILayout.Toggle(PlusSettings.ShowDead, PlusSettings.Text("Include dead players", "Ölü oyuncuları dahil et"));
			PlusSettings.OnlyImpostors = GUILayout.Toggle(PlusSettings.OnlyImpostors, PlusSettings.Text("Only show impostors", "Sadece impostorları göster"));
			GUILayout.Label(PlusSettings.Text("Marker color: ", "İşaret rengi: ") + PlusSettings.MarkerColor);
			PlusSettings.MarkerColor = (PlusSettings.EspColor)(int)GUILayout.HorizontalSlider((float)PlusSettings.MarkerColor, 0, 4);
			GUILayout.Label(PlusSettings.Text("Marker size: ", "İşaret boyutu: ") + (int)PlusSettings.FontSize);
			PlusSettings.FontSize = GUILayout.HorizontalSlider(PlusSettings.FontSize, 10, 28);
			GUILayout.Space(8);
			Controls.FeatureToggle(ModuleManager.skipShhhAnimation, "Skip Shhh Animation");
			Controls.FeatureToggle(ModuleManager.noSeekerAnimation, "Skip Seeker Animation");
			Controls.FeatureToggle(ModuleManager.accurateDisconnectReason, "Use more accurate disconnection reasons");

			Controls.FeatureToggle(ModuleManager.fullbright, "Fullbright");
			Controls.FeatureToggle(ModuleManager.showProtections, "Show Guardian Angel Protections");

			Controls.FeatureToggle(ModuleManager.alwaysVisibleChat, "Always Visible Chat");

			Controls.FeatureToggle(ModuleManager.showGhosts, "Show Ghosts");
			Controls.FeatureToggle(ModuleManager.showGhostMessages, "Show messages by ghosts");

			Controls.FeatureToggle(ModuleManager.showAnonymousVotes, "Show Anonymous Votes");
			Controls.FeatureToggle(ModuleManager.realtimeVotes, "Show Realtime Votes");
		}
	}
}