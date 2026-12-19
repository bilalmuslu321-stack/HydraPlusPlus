using HarmonyLib;
using HydraMenu.features;
using AmongUs.GameOptions;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Advanced Role Cooldown ESP, ported from Hydralum (MalumMenu AdvancedRoleCooldownEsp):
	// shows each player's role-ability cooldown(s) above their head, colour-coded per ability,
	// counting down to "Ready". The kill line is read from the Kill Cooldown ESP estimator so
	// the two features never double-count; while this toggle is on, the standalone kill label
	// from KillCooldownEsp is suppressed (see KillCooldownEsp.GetNametagLine).
	// Covered: impostor kill (red, Viper dark green), Shapeshifter (darker red), Phantom
	// disappear (dark purple), Engineer vent (grey). Estimates are frozen while the player
	// can't act (meeting, ejection, vent, minigame, map open).
	internal class AdvancedRoleCooldownEsp : Module, INametagContributor, IUpdatableFeature
	{
		public AdvancedRoleCooldownEsp() : base("AdvancedRoleCooldownEsp") { }

		private static AdvancedRoleCooldownEsp Instance
		{
			get { return ModuleManager.advancedRoleCooldownEsp; }
		}

		// Per-ability "ready at" timestamps (Time.time) keyed by player id
		private readonly Dictionary<byte, float> shapeshiftReady = new Dictionary<byte, float>();
		private readonly Dictionary<byte, float> vanishReady = new Dictionary<byte, float>();
		private readonly Dictionary<byte, float> ventReady = new Dictionary<byte, float>();

		private const string KillColor = "#ff3b3b";       // red
		private const string ViperKillColor = "#1f8a3b";  // dark green (replaces red for Viper)
		private const string ShapeshiftColor = "#8a1a1a"; // darker red
		private const string VanishColor = "#7a3bd0";     // dark purple
		private const string VentColor = "#9a9a9a";       // grey
		private const string ReadyColor = "#55ff55";

		private static float Opt(FloatOptionNames name, float fallback)
		{
			try
			{
				var opts = GameManager.Instance != null && GameManager.Instance.LogicOptions != null
					? GameManager.Instance.LogicOptions.currentGameOptions
					: null;
				if(opts != null) return opts.GetFloat(name);
			}
			catch { }
			return fallback;
		}

		private void OnShapeshift(byte id) => shapeshiftReady[id] = Time.time + Opt(FloatOptionNames.ShapeshifterCooldown, 10f);
		private void OnVanish(byte id) => vanishReady[id] = Time.time + Opt(FloatOptionNames.PhantomCooldown, 30f);
		private void OnVent(byte id) => ventReady[id] = Time.time + Opt(FloatOptionNames.EngineerCooldown, 30f);

		// Cleared at round start
		private void ResetAll()
		{
			shapeshiftReady.Clear();
			vanishReady.Clear();
			ventReady.Clear();
		}

		// Freeze estimates while the player can't act (meeting / ejection globally, and per-player
		// while venting, in a minigame or with the map open - CanMove is false then)
		public void OnUpdate()
		{
			try
			{
				if(!Instance.Enabled || PlayerControl.AllPlayerControls == null) return;

				bool globalBusy = MeetingHud.Instance != null || ExileController.Instance != null;
				float dt = Time.deltaTime;

				foreach(PlayerControl pc in PlayerControl.AllPlayerControls)
				{
					if(pc == null) continue;
					if(!globalBusy && pc.CanMove) continue;

					byte id = pc.PlayerId;
					FreezeOne(shapeshiftReady, id, dt);
					FreezeOne(vanishReady, id, dt);
					FreezeOne(ventReady, id, dt);
				}
			}
			catch { }
		}

		private static void FreezeOne(Dictionary<byte, float> d, byte id, float dt)
		{
			if(d.TryGetValue(id, out float t) && t > Time.time) d[id] = t + dt;
		}

		private static float Rem(Dictionary<byte, float> d, byte id) => d.TryGetValue(id, out float t) ? t - Time.time : 0f;

		private static string Line(string color, float remaining)
			=> remaining > 0.05f
				? $"<color={color}><size=70%>{Mathf.CeilToInt(remaining)}s</size></color>"
				: $"<color={ReadyColor}><size=70%>Ready</size></color>";

		public string GetNametagLine(PlayerControl player)
		{
			try
			{
				if(!Instance.Enabled || player == null || player.Data == null || player.Data.Role == null || player.Data.IsDead) return "";

				RoleTypes role = player.Data.Role.Role;
				byte id = player.PlayerId;
				List<string> lines = new List<string>();

				// Impostor ability cooldowns stack above the kill line
				if(role == RoleTypes.Shapeshifter) lines.Add(Line(ShapeshiftColor, Rem(shapeshiftReady, id)));
				if(role == RoleTypes.Phantom) lines.Add(Line(VanishColor, Rem(vanishReady, id)));

				// Kill line (base) for every impostor; Viper shows it in dark green. Read from the
				// shared Kill Cooldown ESP estimator so we never double-count.
				if(player.Data.Role.IsImpostor)
				{
					KillCooldownEsp killEsp = ModuleManager.killCooldownEsp;
					string killColor = role == RoleTypes.Viper ? ViperKillColor : KillColor;
					lines.Add(Line(killColor, killEsp != null ? killEsp.GetRemaining(id) : 0f));
				}

				// Crewmate: Engineer vent
				if(role == RoleTypes.Engineer) lines.Add(Line(VentColor, Rem(ventReady, id)));

				return lines.Count == 0 ? "" : string.Join("\r\n", lines);
			}
			catch { return ""; }
		}

		// --- Ability-use hooks (each runs on every client, so __instance is the acting player) ---

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Shapeshift))]
		class ShapeshiftPatch
		{
			static void Postfix(PlayerControl __instance, PlayerControl targetPlayer)
			{
				try
				{
					if(__instance == null || !Instance.Enabled) return;
					// Reverting (shifting back into yourself) reuses Shapeshift but doesn't start
					// a new cooldown - only an actual shift into another player does
					if(targetPlayer == __instance) return;
					Instance.OnShapeshift(__instance.PlayerId);
				}
				catch { }
			}
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleServerVanish))]
		class VanishPatch
		{
			static void Postfix(PlayerControl __instance)
			{
				try { if(__instance != null && Instance.Enabled) Instance.OnVanish(__instance.PlayerId); } catch { }
			}
		}

		[HarmonyPatch(typeof(Vent), nameof(Vent.ExitVent))]
		class VentExitPatch
		{
			// Engineer vent cooldown starts when they leave the vent. Impostor vents are free.
			static void Postfix(PlayerControl pc)
			{
				try
				{
					if(pc == null || pc.Data == null || pc.Data.Role == null || !Instance.Enabled) return;
					if(pc.Data.Role.Role == RoleTypes.Engineer) Instance.OnVent(pc.PlayerId);
				}
				catch { }
			}
		}

		[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
		class RoundStartPatch
		{
			static void Postfix() { try { Instance.ResetAll(); } catch { } }
		}
	}
}
