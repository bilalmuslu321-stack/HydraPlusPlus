using HarmonyLib;
using Hazel;
using HydraMenu.features;
using InnerNet;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Serverside/networked invisibility, ported from Hydralum (MalumMenu MalumInvisibility).
	// NOT a client-side effect: while enabled we suppress the local player's own position
	// broadcast (CustomNetworkTransform.FixedUpdate) and instead repeatedly send a real SnapTo RPC
	// to every other client (targetClientId -1), pinning our avatar to an off-map "void" position.
	// Remote players see us far outside any camera while our own client keeps our true position.
	// Events (kills, vents, meetings, received SnapTo, ladders, exile, death) can yank the
	// networked position back on-map, so the void position is re-sent right after each of them.
	internal class Invisibility : Module, IUpdatableFeature
	{
		public Invisibility() : base("Invisibility") { }

		private static Invisibility Instance
		{
			get { return ModuleManager.invisibility; }
		}

		private const float VoidCenter = 3000f;
		private const float VoidSpread = 100f;
		private const float ReinforceInterval = 1.2f;
		private const float GhostAlpha = 0.5f;

		private static float lastReinforceTime;
		private static bool wasEnabled;
		private static bool ghostApplied;

		private static bool InLobbyOrGame()
		{
			if(PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.NetTransform == null || AmongUsClient.Instance == null) return false;
			InnerNetClient.GameStates state = AmongUsClient.Instance.GameState;
			return state == InnerNetClient.GameStates.Joined || state == InnerNetClient.GameStates.Started;
		}

		private static bool ShouldRun()
		{
			return Instance.Enabled && InLobbyOrGame();
		}

		public void OnUpdate()
		{
			if(wasEnabled && !Instance.Enabled) Reappear();
			wasEnabled = Instance.Enabled;
			UpdateGhostLook();
		}

		protected override void OnDisable()
		{
			if(wasEnabled) Reappear();
			wasEnabled = false;
			ghostApplied = false;
		}

		// Ghost-like see-through look on our own screen while hidden
		private static void UpdateGhostLook()
		{
			PlayerControl lp = PlayerControl.LocalPlayer;
			if(lp == null || lp.cosmetics == null || lp.Data == null)
			{
				ghostApplied = false;
				return;
			}

			try
			{
				if(ShouldRun() && !lp.Data.IsDead && !lp.shouldAppearInvisible)
				{
					lp.cosmetics.SetPhantomRoleAlpha(GhostAlpha);
					ghostApplied = true;
				}
				else if(ghostApplied)
				{
					if(!lp.Data.IsDead && !lp.shouldAppearInvisible) lp.cosmetics.SetPhantomRoleAlpha(1f);
					ghostApplied = false;
				}
			}
			catch { }
		}

		private static void Reappear()
		{
			PlayerControl lp = PlayerControl.LocalPlayer;
			if(lp == null || lp.NetTransform == null || AmongUsClient.Instance == null) return;
			if(!InLobbyOrGame()) return;
			try { BroadcastSnapTo(lp.NetTransform, lp.GetTruePosition()); } catch { }
		}

		private static void Reinforce()
		{
			if(!ShouldRun() || PlayerControl.LocalPlayer == null) return;
			CustomNetworkTransform netTransform = PlayerControl.LocalPlayer.NetTransform;
			if(netTransform != null) BroadcastSnapTo(netTransform, NextVoidPosition());
		}

		// Send a SnapTo to every other client (-1) WITHOUT moving ourselves locally. This avoids
		// CustomNetworkTransform.RpcSnapTo, which would also snap our own view.
		private static void BroadcastSnapTo(CustomNetworkTransform netTransform, Vector2 position)
		{
			if(AmongUsClient.Instance == null) return;
			try
			{
				ushort seq = (ushort)(netTransform.lastSequenceId + 1);
				netTransform.lastSequenceId = seq;
				MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(
					netTransform.NetId, (byte)RpcCalls.SnapTo, SendOption.Reliable, -1);
				NetHelpers.WriteVector2(position, writer);
				writer.Write(seq);
				AmongUsClient.Instance.FinishRpcImmediately(writer);
			}
			catch { }
		}

		private static Vector2 NextVoidPosition()
		{
			return new Vector2(VoidCenter + Random.Range(-VoidSpread, VoidSpread),
				VoidCenter + Random.Range(-VoidSpread, VoidSpread));
		}

		// Core: suppress the vanilla position broadcast for ourselves and, outside meetings,
		// keep re-pinning our avatar to the void on the reinforce cadence.
		[HarmonyPatch(typeof(CustomNetworkTransform), nameof(CustomNetworkTransform.FixedUpdate))]
		class TransformFixedUpdate
		{
			static bool Prefix(CustomNetworkTransform __instance)
			{
				if(!ShouldRun()) return true;
				if(__instance == null || __instance.myPlayer == null || __instance.myPlayer != PlayerControl.LocalPlayer)
					return true;

				if(MeetingHud.Instance == null && Time.time - lastReinforceTime >= ReinforceInterval)
				{
					lastReinforceTime = Time.time;
					BroadcastSnapTo(__instance, NextVoidPosition());
				}
				return false;
			}
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
		class OnKill
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.RpcEnterVent))]
		class OnVentEnterRpc
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.RpcExitVent))]
		class OnVentExitRpc
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(Vent), nameof(Vent.EnterVent))]
		class OnVentEnter
		{
			static void Postfix(PlayerControl __0)
			{
				if(__0 == PlayerControl.LocalPlayer) Reinforce();
			}
		}

		[HarmonyPatch(typeof(Vent), nameof(Vent.ExitVent))]
		class OnVentExit
		{
			static void Postfix(PlayerControl __0)
			{
				if(__0 == PlayerControl.LocalPlayer) Reinforce();
			}
		}

		[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.RpcBootFromVent))]
		class OnBootFromVent
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.RpcClimbLadder))]
		class OnClimbLadder
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcUsePlatform))]
		class OnUsePlatform
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
		class OnMeetingStart
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Close))]
		class OnMeetingEnd
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Exiled))]
		class OnExiled
		{
			static void Postfix() => Reinforce();
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Die))]
		class OnDie
		{
			static void Postfix(PlayerControl __instance)
			{
				if(__instance == PlayerControl.LocalPlayer) Reinforce();
			}
		}

		// A transform/control RPC received for our own player is the host trying to pull us back
		// on-map, so immediately re-pin to the void right after we process it.
		[HarmonyPatch(typeof(CustomNetworkTransform), nameof(CustomNetworkTransform.HandleRpc))]
		class OnTransformRpc
		{
			static void Postfix(CustomNetworkTransform __instance)
			{
				if(__instance != null && __instance.myPlayer == PlayerControl.LocalPlayer) Reinforce();
			}
		}

		[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.HandleRpc))]
		class OnPhysicsRpc
		{
			static void Postfix(PlayerPhysics __instance)
			{
				if(__instance != null && __instance.myPlayer == PlayerControl.LocalPlayer) Reinforce();
			}
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
		class OnControlRpc
		{
			static void Postfix(PlayerControl __instance)
			{
				if(__instance == PlayerControl.LocalPlayer) Reinforce();
			}
		}
	}
}
