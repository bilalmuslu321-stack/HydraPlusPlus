using HydraMenu.features;
using InnerNet;

namespace HydraMenu.modules.self
{
	// Randomizes the local player's cosmetics the first time a round starts, so every match has a
	// different look. Runs from ModuleManager's per-frame update (IUpdatableFeature): no Harmony
	// patch on the spawn/round-start code, so it cannot break other mods that touch it.
	internal class RandomizeOnStart : Module, IUpdatableFeature
	{
		public RandomizeOnStart() : base("RandomizeOnStart") { }

		// Randomizing the color too changes who you look like, so it is a separate switch
		public bool RandomizeColor = true;

		private bool waitingForRound = true;
		private int lastRoundFrame = -1;

		public void OnUpdate()
		{
			try
			{
				bool inRound = AmongUsClient.Instance != null
					&& AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started
					&& PlayerControl.LocalPlayer != null
					&& PlayerControl.LocalPlayer.Data != null;

				if(!inRound)
				{
					// Back in the lobby (or the game ended): the next round may randomize again
					waitingForRound = true;

					return;
				}

				if(!waitingForRound) return;

				// The player object exists for a few frames before the role is assigned; waiting a
				// beat also keeps the RPC burst small while the intro is starting
				if(lastRoundFrame < 0)
				{
					lastRoundFrame = UnityEngine.Time.frameCount;

					return;
				}

				if(UnityEngine.Time.frameCount - lastRoundFrame < 60) return;

				waitingForRound = false;
				lastRoundFrame = -1;

				Utilities.RandomizeCosmeticsOnly(RandomizeColor);

				Hydra.notifications.Send("Cosmetics", "Stock outfit randomized for this round.", 5);
			}
			catch { }
		}
	}
}
