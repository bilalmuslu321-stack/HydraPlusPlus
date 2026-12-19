using HarmonyLib;
using HydraMenu.features;
using AmongUs.GameOptions;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Guardian Angel Protect Cooldown ESP, ported from Hydralum (MalumMenu GuardianAngelEsp):
	// shows each Guardian Angel's remaining protect cooldown above their head, estimated from
	// the lobby's GuardianAngelCooldown setting and restarted whenever a protect happens.
	internal class GaProtectCooldownEsp : Module, INametagContributor, IUpdatableFeature
	{
		public GaProtectCooldownEsp() : base("GaProtectCooldownEsp") { }

		private static GaProtectCooldownEsp Instance
		{
			get { return ModuleManager.gaProtectCooldownEsp; }
		}

		private readonly Dictionary<byte, float> readyAt = new Dictionary<byte, float>();

		public string GetNametagLine(PlayerControl player)
		{
			try
			{
				if(!Instance.Enabled || !IsGuardianAngel(player)) return "";

				float remaining = readyAt.TryGetValue(player.PlayerId, out float t) ? t - Time.time : 0f;

				if(remaining > 0.05f)
					return $"<color=#00CCFF><size=70%>{Mathf.CeilToInt(remaining)}s</size></color>";

				return "<color=#55ff55><size=70%>Ready</size></color>";
			}
			catch { return ""; }
		}

		private static bool IsGuardianAngel(PlayerControl player)
		{
			return player != null && player.Data != null && player.Data.Role != null
				&& player.Data.Role.Role == RoleTypes.GuardianAngel;
		}

		private static float GetProtectCooldown()
		{
			try
			{
				IGameOptions opts = GameManager.Instance != null && GameManager.Instance.LogicOptions != null
					? GameManager.Instance.LogicOptions.currentGameOptions
					: null;
				if(opts != null) return opts.GetFloat(FloatOptionNames.GuardianAngelCooldown);
			}
			catch { }
			return 60f;
		}

		private void OnProtect(byte guardianId)
		{
			readyAt[guardianId] = Time.time + GetProtectCooldown();
		}

		private void Reset()
		{
			readyAt.Clear();
		}

		public void OnUpdate()
		{
			try
			{
				if(PlayerControl.AllPlayerControls == null) return;

				bool globalBusy = MeetingHud.Instance != null || ExileController.Instance != null;
				float dt = Time.deltaTime;

				foreach(PlayerControl pc in PlayerControl.AllPlayerControls)
				{
					if(pc == null) continue;
					if(!readyAt.TryGetValue(pc.PlayerId, out float t) || t <= Time.time) continue;
					if(globalBusy || !pc.CanMove) readyAt[pc.PlayerId] = t + dt;
				}
			}
			catch { }
		}

		// ProtectPlayer runs on every client when a Guardian Angel protects someone,
		// so __instance is the guardian
		[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.ProtectPlayer))]
		class OnProtectPatch
		{
			static void Postfix(PlayerControl __instance)
			{
				try
				{
					if(__instance == null) return;
					Instance.OnProtect(__instance.PlayerId);
				}
				catch { }
			}
		}

		[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
		class RoundStart
		{
			static void Postfix()
			{
				try { Instance.Reset(); } catch { }
			}
		}
	}
}
