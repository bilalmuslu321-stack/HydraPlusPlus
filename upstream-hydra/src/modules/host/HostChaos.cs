using BepInEx.Unity.IL2CPP.Utils.Collections;
using HydraMenu.features;
using HydraMenu.modules.self;
using HydraMenu.network;
using InnerNet;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.host
{
	// Real Chaos (host only).
	//
	// One burst does three things at once: everybody shapeshifts into a random other player,
	// everybody gets a random color and random cosmetics, and a sabotage is fired and instantly
	// repaired so the map flickers. Everything here sends host-authoritative RPCs, which is why
	// it only works as the host.
	internal class HostChaos : Module, IUpdatableFeature
	{
		public HostChaos() : base("HostChaos") { }

		public float Interval { get; set; } = 6f;
		public bool ShapeshiftEveryone { get; set; } = true;
		public bool ChaosCosmetics { get; set; } = true;
		public bool InstantSabotages { get; set; } = true;
		public bool ScatterPlayers { get; set; } = true;

		private readonly System.Random random = new System.Random();
		private float nextBurst;

		protected override void OnDisable()
		{
			nextBurst = 0f;
		}

		public void OnUpdate()
		{
			try
			{
				if(ShipStatus.Instance == null) return;
				if(AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;
				if(Time.unscaledTime < nextBurst) return;

				nextBurst = Time.unscaledTime + Mathf.Clamp(Interval, 2f, 60f);

				Burst(true);
			}
			catch { }
		}

		public void Burst(bool quiet = false)
		{
			if(AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost)
			{
				if(!quiet) Hydra.notifications.Send("Real Chaos", "You must be the host of the lobby for this.");

				return;
			}

			if(ShipStatus.Instance == null)
			{
				if(!quiet) Hydra.notifications.Send("Real Chaos", "The game must have started for this to work.");

				return;
			}

			int shifted = ShapeshiftEveryone ? DoShapeshifts() : 0;
			int scattered = ScatterPlayers ? ScatterIntoVents() : 0;
			int dressed = ChaosCosmetics ? DoCosmetics() : 0;
			bool sabotaged = InstantSabotages && DoSabotageFlicker();

			if(!quiet)
			{
				Hydra.notifications.Send("Real Chaos", $"{scattered} player(s) into vents, {shifted} shapeshift(s), {dressed} new look(s){(sabotaged ? ", sabotage flicker" : "")}.", 5);
			}
		}

		// Everyone turns into a random other player
		private int DoShapeshifts()
		{
			int count = 0;

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player.Data == null || player.Data.Disconnected) continue;

				PlayerControl target = RandomOther(player);

				if(target == null) continue;

				try
				{
					Utilities.ShapeshiftPlayer(player, target, true);
					count++;
				}
				catch(Exception exception)
				{
					Hydra.Log?.LogWarning($"[Chaos] shapeshift for {player.Data.PlayerName} failed: {exception.Message}");
				}
			}

			return count;
		}

		// Random color + random hat / visor / skin / pet / nameplate on every player
		private int DoCosmetics()
		{
			int count = 0;

			List<string> hats = CosmeticCatalog.Hats;
			List<string> visors = CosmeticCatalog.Visors;
			List<string> skins = CosmeticCatalog.Skins;
			List<string> pets = CosmeticCatalog.Pets;

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player.Data == null || player.Data.Disconnected) continue;

				try
				{
					// One batch per player keeps every batch well below the message packing limit
					BatchedMessage batch = new BatchedMessage();

					batch.QueueSetColor(player, (byte)random.Next(18));

					if(hats.Count > 0) batch.QueueSetHatStr(player, hats[random.Next(hats.Count)]);
					if(visors.Count > 0) batch.QueueSetVisorStr(player, visors[random.Next(visors.Count)]);
					if(skins.Count > 0) batch.QueueSetSkinStr(player, skins[random.Next(skins.Count)]);
					if(pets.Count > 0) batch.QueueSetPetStr(player, pets[random.Next(pets.Count)]);

					batch.FinishBatch();
					count++;
				}
				catch(Exception exception)
				{
					Hydra.Log?.LogWarning($"[Chaos] cosmetics for {player.Data.PlayerName} failed: {exception.Message}");
				}
			}

			return count;
		}

		// Fire every sabotage now and repair it half a second later, so the map actually shows
		// the emergency (lights dropping for a moment) instead of blinking in a single frame.
		private bool DoSabotageFlicker()
		{
			try
			{
				Sabotage.SabotageAll();

				if(AmongUsClient.Instance != null)
				{
					AmongUsClient.Instance.StartCoroutine(FixSabotagesLater().WrapToIl2Cpp());

					return true;
				}

				// No client to run the coroutine on: fall back to the instant flash
				Sabotage.FixAllSabotages();

				return true;
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Chaos] sabotage flicker failed: {exception.Message}");

				// Never leave a real sabotage running because the coroutine failed
				try { Sabotage.FixAllSabotages(); } catch { }

				return false;
			}
		}

		private IEnumerator FixSabotagesLater()
		{
			yield return Effects.Wait(0.5f);

			try
			{
				Sabotage.FixAllSabotages();
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Chaos] deferred sabotage fix failed: {exception.Message}");
			}
		}

		// As host this is legal for every player, so Real Chaos gets the "everybody into a
		// different vent" burst that a non-host cannot send without getting kicked.
		private int ScatterIntoVents()
		{
			int ventCount = 0;

			try
			{
				if(ShipStatus.Instance.AllVents != null) ventCount = ShipStatus.Instance.AllVents.Length;
			}
			catch { }

			if(ventCount <= 0) return 0;

			List<int> ventIds = new List<int>(ventCount);

			for(int i = 0; i < ventCount; i++) ventIds.Add(i);

			for(int i = ventIds.Count - 1; i > 0; i--)
			{
				int j = random.Next(i + 1);
				int swap = ventIds[i];
				ventIds[i] = ventIds[j];
				ventIds[j] = swap;
			}

			int moved = 0;
			int index = 0;

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player.Data == null || player.Data.Disconnected) continue;

				try
				{
					Teleporter.TeleportToVent(player, ventIds[index % ventIds.Count]);
					index++;
					moved++;
				}
				catch { }
			}

			return moved;
		}

		private PlayerControl RandomOther(PlayerControl self)
		{
			List<PlayerControl> players = new List<PlayerControl>();

			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				if(player == null || player == self || player.Data == null || player.Data.Disconnected) continue;

				players.Add(player);
			}

			if(players.Count == 0) return null;

			return players[random.Next(players.Count)];
		}
	}
}
