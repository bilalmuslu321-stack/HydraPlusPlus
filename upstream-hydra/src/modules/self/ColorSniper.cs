using HarmonyLib;
using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Color Sniper, ported from Hydralum (MalumMenu MalumColorSniper): keeps trying to claim
	// TargetColor (0-17) - every 0.25s, and immediately whenever a color is freed by a color
	// change or a player leaving. LobbyOnly waits until the round ends before grabbing it, so
	// mid-game it never shows two of the same color.
	internal class ColorSniper : Module, IUpdatableFeature
	{
		public ColorSniper() : base("ColorSniper") { }

		private static ColorSniper Instance
		{
			get { return ModuleManager.colorSniper; }
		}

		public byte TargetColor { get; set; } = 0;
		public bool LobbyOnly { get; set; } = false;

		private float checkTimer;

		public void OnUpdate()
		{
			checkTimer += Time.deltaTime;
			if(checkTimer < 0.25f) return;
			checkTimer = 0f;
			TrySnipeColor();
		}

		public void TrySnipeColor()
		{
			try
			{
				if(!Instance.Enabled) return;

				// Lobby Only: don't grab the color mid-game; wait until we're back in the lobby
				if(Instance.LobbyOnly && ShipStatus.Instance != null) return;

				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.Data == null) return;
				if(AmongUsClient.Instance == null || !AmongUsClient.Instance.AmConnected) return;

				NetworkedPlayerInfo localData = local.Data;
				if(localData.DefaultOutfit == null) return;

				byte target = (byte)Mathf.Clamp(Instance.TargetColor, 0, 17);

				// Already have the target color
				if(localData.DefaultOutfit.ColorId == target) return;

				// Is the target color currently held by someone else?
				bool isTaken = false;
				foreach(PlayerControl p in PlayerControl.AllPlayerControls)
				{
					if(p != null && !p.AmOwner && p.Data != null && p.Data.DefaultOutfit != null
						&& p.Data.DefaultOutfit.ColorId == target)
					{
						isTaken = true;
						break;
					}
				}

				// Free color: claim it immediately
				if(!isTaken)
				{
					local.CmdCheckColor(target);
				}
			}
			catch { }
		}

		// Whenever any player's color changes, check if our target color was freed
		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetColor))]
		class RpcSetColorSniper
		{
			static void Postfix()
			{
				Instance?.TrySnipeColor();
			}
		}

		// Whenever a player leaves the lobby, check if our target color was freed
		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.OnDestroy))]
		class OnDestroySniper
		{
			static void Postfix()
			{
				Instance?.TrySnipeColor();
			}
		}
	}
}
