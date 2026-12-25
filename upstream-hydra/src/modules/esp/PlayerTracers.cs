using HydraMenu.features;
using HydraMenu.ui;
using InnerNet;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Player Tracers, ported from Hydralum (MalumMenu TracersHandler): draws a line from the
	// local player to every other player (and optionally to unreported dead bodies). Colour
	// modes: team (default), per-player body colour, or distance-based (red close, green far).
	//
	// Every player and every body is handled inside its own try/catch: one player without an
	// outfit (null DefaultOutfit, disconnected mid-load) used to throw inside the colour lookup
	// and kill the whole loop, so only the first tracer was ever drawn.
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

		// Turning the module off used to leave the last LineRenderer state on screen, because
		// OnUpdate stops running the moment Enabled goes false. The lines stayed frozen in world
		// space until the round ended.
		protected override void OnDisable()
		{
			ClearTracers();
		}

		public void OnUpdate()
		{
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local == null || local.gameObject == null || PlayerControl.AllPlayerControls == null) return;

				bool anyPlayerOption = Crew || Impostors || Ghosts;
				if(anyPlayerOption) playerTracersOffSince = -1f;
				else if(playerTracersOffSince < 0f) playerTracersOffSince = Time.unscaledTime;

				// One grace second after the last player option is turned off the loop still runs
				// so every line gets a "clear" colour pass. It must not skip the dead body block
				// below: with "Bodies" as the only enabled option the old early return made body
				// tracers disappear after one second.
				bool drawPlayers = anyPlayerOption || Time.unscaledTime - playerTracersOffSince <= 1f;
				bool inLobby = IsInLobby();

				if(drawPlayers)
				{
					foreach(PlayerControl player in PlayerControl.AllPlayerControls)
					{
						try
						{
							if(player == null || player == local || player.Data == null) continue;
							if(player.gameObject == null) continue;

							Color color = Color.clear; // invisible by default; keeps existing lines cleared

							if(!(HideInLobby && inLobby))
							{
								if(!EspColors.IsDead(player))
								{
									bool impostor = EspColors.IsImpostor(player);

									if((Crew && !impostor) || (Impostors && impostor))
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
						catch { }
					}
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
							try
							{
								if(bodyObject == null) continue;

								DeadBody deadBody = bodyObject.GetComponent<DeadBody>();
								if(deadBody == null) continue;

								Color color = Color.clear;
								if(Bodies && !(HideInLobby && inLobby))
								{
									color = ResolveColor(deadBody.transform.position, null, false, deadBody.ParentId);
								}

								DrawTracer(bodyObject, local.gameObject, color);
							}
							catch { }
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
				// EspColors.Body never throws (a player without DefaultOutfit falls back to white)
				if(player != null) return EspColors.Body(player);
				if(bodyParentId != 255 && GameData.Instance != null)
				{
					NetworkedPlayerInfo info = GameData.Instance.GetPlayerById(bodyParentId);
					if(info != null) return EspColors.Body(info);
				}
				return Color.yellow;
			}

			if(player == null) return Color.yellow; // dead body tracer (yellow)
			if(ghost) return Palette.White; // ghost tracer (white)
			return EspColors.TeamColor(player);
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
			if(sourceObject == null || targetObject == null) return;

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

		// Removes every tracer this module added (players and dead bodies)
		private static void ClearTracers()
		{
			try
			{
				if(PlayerControl.AllPlayerControls != null)
				{
					foreach(PlayerControl player in PlayerControl.AllPlayerControls)
					{
						if(player == null || player.gameObject == null) continue;

						RemoveTracer(player.gameObject);
					}
				}
			}
			catch { }

			try
			{
				foreach(GameObject bodyObject in GameObject.FindGameObjectsWithTag("DeadBody"))
				{
					if(bodyObject == null) continue;

					RemoveTracer(bodyObject);
				}
			}
			catch { }
		}

		private static void RemoveTracer(GameObject target)
		{
			try
			{
				LineRenderer lineRenderer = target.GetComponent<LineRenderer>();
				if(lineRenderer == null) return;

				lineRenderer.positionCount = 0;
				lineRenderer.enabled = false;

				UnityEngine.Object.Destroy(lineRenderer);
			}
			catch { }
		}
	}
}
