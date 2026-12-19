using HarmonyLib;
using HydraMenu.features;
using AmongUs.GameOptions;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Kill Cooldown ESP, ported from Hydralum (MalumMenu KillCooldownEsp): shows each
	// impostor's remaining kill cooldown above their head. The game doesn't network other
	// players' kill timers, so it is estimated: the lobby's Kill Cooldown setting, restarted
	// whenever an impostor kills, at round start and after meetings, and frozen while the
	// player can't act (meeting, ejection, vent, minigame, map open).
	internal class KillCooldownEsp : Module, INametagContributor, IUpdatableFeature
	{
		public KillCooldownEsp() : base("KillCooldownEsp") { }

		private static KillCooldownEsp Instance
		{
			get { return ModuleManager.killCooldownEsp; }
		}

		private const float RoundStartKillTimer = 10f;

		private readonly Dictionary<byte, float> readyAt = new Dictionary<byte, float>();
		private bool wasBusy;

		public string GetNametagLine(PlayerControl player)
		{
			try
			{
				if(!Instance.Enabled || player == null || player.Data == null || player.Data.Role == null) return "";
				// While Advanced Role Cooldown ESP is on, it draws the kill line itself (with the
				// Viper colour) so the two labels never double up
				AdvancedRoleCooldownEsp advanced = ModuleManager.advancedRoleCooldownEsp;
				if(advanced != null && advanced.Enabled) return "";
				if(!player.Data.Role.IsImpostor || player.Data.IsDead) return "";

				float remaining = GetRemaining(player.PlayerId);

				if(remaining > 0.05f)
					return $"<color=#ff5555><size=70%>{Mathf.CeilToInt(remaining)}s</size></color>";

				return "<color=#55ff55><size=70%>Ready</size></color>";
			}
			catch { return ""; }
		}

		private static float GetKillCooldown()
		{
			try
			{
				IGameOptions opts = GameManager.Instance != null && GameManager.Instance.LogicOptions != null
					? GameManager.Instance.LogicOptions.currentGameOptions
					: null;
				if(opts != null) return opts.GetFloat(FloatOptionNames.KillCooldown);
			}
			catch { }
			return 30f;
		}

		private void OnKill(byte killerId)
		{
			readyAt[killerId] = Time.time + GetKillCooldown();
		}

		private void ResetAllImpostors(bool roundStart = false)
		{
			if(PlayerControl.AllPlayerControls == null) return;
			float cd = GetKillCooldown();
			if(roundStart) cd = Mathf.Min(RoundStartKillTimer, cd);
			foreach(PlayerControl p in PlayerControl.AllPlayerControls)
			{
				if(p == null || p.Data == null || p.Data.Role == null) continue;
				if(p.Data.Role.IsImpostor) readyAt[p.PlayerId] = Time.time + cd;
			}
		}

		public float GetRemaining(byte playerId)
		{
			PlayerControl local = PlayerControl.LocalPlayer;
			if(local != null && local.PlayerId == playerId)
			{
				try { return local.killTimer; } catch { }
			}
			return readyAt.TryGetValue(playerId, out float t) ? t - Time.time : 0f;
		}

		public void OnUpdate()
		{
			try
			{
				bool busy = MeetingHud.Instance != null || ExileController.Instance != null;
				if(wasBusy && !busy) ResetAllImpostors();
				wasBusy = busy;
				if(busy) return;

				if(PlayerControl.AllPlayerControls == null) return;
				float dt = Time.deltaTime;
				foreach(PlayerControl pc in PlayerControl.AllPlayerControls)
				{
					if(pc == null) continue;
					if(!readyAt.TryGetValue(pc.PlayerId, out float t) || t <= Time.time) continue;
					if(pc.CanMove) continue;
					readyAt[pc.PlayerId] = t + dt;
				}
			}
			catch { }
		}

		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
		class OnMurder
		{
			static void Postfix(PlayerControl __instance, MurderResultFlags resultFlags)
			{
				try
				{
					if(__instance == null || __instance.Data == null) return;
					if(!resultFlags.HasFlag(MurderResultFlags.Succeeded)) return;
					Instance.OnKill(__instance.PlayerId);
				}
				catch { }
			}
		}

		// The intro is destroyed once roles are assigned and the round actually begins
		[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
		class RoundStart
		{
			static void Postfix()
			{
				try { Instance.ResetAllImpostors(true); } catch { }
			}
		}
	}
}
