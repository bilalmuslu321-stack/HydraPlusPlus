using HydraMenu.features;
using InnerNet;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Player Tracers, ported from Hydralum (MalumMenu TracersHandler): draws a line from the
	// local player to every other player (and optionally to unreported dead bodies). Colour
	// modes: team (default), per-player body colour, or distance-based (red close, green far).
	internal class PlayerTracers : Module, IUpdatableFeature
	{
		public PlayerTracers() : base("PlayerTracers") { }

		private static PlayerTracers Instance
		{
			get { return ModuleManager.playerTracers; }
		}

		public bool Crew { get; set; } = true;
		public bool Impostors { get; set; } = true;
		public bool Ghosts { get; set; } = true;
		public bool Bodies { get; set; } = false;
		public bool ColorBased { get; set; } = false;
		public bool DistanceBased { get; set; } = false;
		public bool HideInLobby { get; set; } = false;
		public float LineWidth { get; set; } = 0.02f;

		private float playerTracersOffSince = -1f;
		private float bodiesOffSince = -1f;

		public void OnUpdate()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.gameObject == null || PlayerControl.AllPlayerControls == null) return;

				bool anyPlayerOption = Crew || Impostors || Ghosts;
				if(anyPlayerOption) playerTracersOffSince = -1f;
				else if(playerTracersOffSince < 0f) playerTracersOffSince = Time.unscaledTime;
				else if(Time.unscaledTime - playerTracersOffSince > 1f) return;

				bool inLobby = IsInLobby();

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null || player == local || player.Data == null || player.Data.Role == null) continue;

					Color color = Color.clear; // invisible by default; keeps existing lines cleared

					if(!(HideInLobby && inLobby))
					{
						if(!player.Data.IsDead)
						{
							if((Crew && !player.Data.Role.IsImpostor) || (Impostors && player.Data.Role.IsImpostor))
							{
								color = ResolveColor(player.transform.position, player, false);
							}
						}
						else if(Ghosts)
						{
							color = ResolveColor(player.transform.position, player, true);
						}
					}

					DrawTracer(player.gameObject, local.gameObject, color);
				}

				// Dead body tracers
				if(Bodies || bodiesOffSince >= 0f)
				{
					if(Bodies) bodiesOffSince = -1f;
					else if(bodiesOffSince < 0f) bodiesOffSince = Time.unscaledTime;

					bool scan = Bodies || Time.unscaledTime - bodiesOffSince < 1f;
					if(scan)
					{
						GameObject[] bodyObjects = GameObject.FindGameObjectsWithTag("DeadBody");
						foreach(GameObject bodyObject in bodyObjects)
						{
							DeadBody deadBody = bodyObject.GetComponent<DeadBody>();
							if(deadBody == null) continue;

							Color color = Color.clear;
							if(Bodies && !(HideInLobby && inLobby))
							{
								color = ResolveColor(deadBody.transform.position, null, false, deadBody.ParentId);
							}

							DrawTracer(deadBody.gameObject, local.gameObject, color);
						}
					}
				}
			}
			catch { }
		}

		private Color ResolveColor(Vector3 targetPosition, PlayerControl player, bool ghost, byte bodyParentId = 255)
		{
			if(DistanceBased) return GetDistanceBasedColor(targetPosition);
			if(ColorBased)
			{
				if(player != null && player.Data != null) return player.Data.Color;
				if(bodyParentId != 255 && GameData.Instance != null)
				{
					NetworkedPlayerInfo info = GameData.Instance.GetPlayerById(bodyParentId);
					if(info != null) return info.Color;
				}
				return Color.yellow;
			}

			if(player == null) return Color.yellow; // dead body tracer (yellow)
			if(ghost) return Palette.White; // ghost tracer (white)
			return player.Data.Role.TeamColor;
		}

		// Closer distances are red, medium yellow, farther green (2..20 world units)
		private static Color GetDistanceBasedColor(Vector3 targetPosition)
		{
			if(PlayerControl.LocalPlayer == null) return Color.white;

			const float maxDistance = 20f;
			const float minDistance = 2f;

			float distance = Vector3.Distance(targetPosition, PlayerControl.LocalPlayer.transform.position);
			float normalized = Mathf.InverseLerp(minDistance, maxDistance, distance);

			return normalized < 0.5f
				? Color.Lerp(Color.red, Color.yellow, normalized * 2f)
				: Color.Lerp(Color.yellow, Color.green, (normalized - 0.5f) * 2f);
		}

		private static bool IsInLobby()
		{
			if(AmongUsClient.Instance == null) return false;
			return AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined
				&& AmongUsClient.Instance.NetworkMode != NetworkModes.FreePlay;
		}

		// LineRenderer between two game objects, ported from Hydralum Utils.DrawTracer.
		// Colour Color.clear makes the line invisible while keeping the component around so a
		// re-enable just recolours it.
		private static void DrawTracer(GameObject sourceObject, GameObject targetObject, Color color)
		{
			LineRenderer lineRenderer = sourceObject.GetComponent<LineRenderer>();

			if(lineRenderer == null)
			{
				lineRenderer = sourceObject.AddComponent<LineRenderer>();
			}

			float width = Mathf.Clamp(Instance.LineWidth, 0.01f, 0.3f);

			lineRenderer.positionCount = 2;
			lineRenderer.startWidth = width;
			lineRenderer.endWidth = width;

			lineRenderer.material = DestroyableSingleton<HatManager>.Instance.PlayerMaterial;
			lineRenderer.startColor = color;
			lineRenderer.endColor = color;

			lineRenderer.SetPosition(0, sourceObject.transform.position);
			lineRenderer.SetPosition(1, targetObject.transform.position);
		}
	}
}
