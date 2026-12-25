using HydraMenu.features;
using HydraMenu.ui;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Vision Range ESP, ported from Hydralum (MalumMenu VisionRangeEsp): an outlined circle
	// around every other living player showing how far they can see - blue for crewmates, red
	// for impostors. The radius is the game's own ShipStatus.CalculateLightRadius for that
	// player, so it follows the lobby's vision settings and shrinks while Lights are sabotaged.
	// Drawn in the world as a thin line, so it zooms with the camera. Opacity 5-100%.
	internal class VisionRangeEsp : Module, IUpdatableFeature
	{
		public VisionRangeEsp() : base("VisionRangeEsp") { }

		private static VisionRangeEsp Instance
		{
			get { return ModuleManager.visionRangeEsp; }
		}

		public int Opacity { get; set; } = 50;

		private const int Segments = 72;
		private const float LineWidth = 0.04f;

		private static readonly Color CrewColor = new Color(0.15f, 0.45f, 1f);
		private static readonly Color ImpostorColor = new Color(1f, 0.15f, 0.15f);

		private readonly Dictionary<byte, LineRenderer> circles = new Dictionary<byte, LineRenderer>();

		public void OnUpdate()
		{
			bool on = Instance.Enabled;
			ShipStatus ship = ShipStatus.Instance;
			if(!on || ship == null || PlayerControl.AllPlayerControls == null || PlayerControl.LocalPlayer == null
				|| MeetingHud.Instance != null || ExileController.Instance != null)
			{
				HideAll();
				return;
			}

			float alpha = Mathf.Clamp(Opacity, 5, 100) / 100f;

			// The real body for each player id (hosts' dummies share a real player's id)
			Dictionary<byte, PlayerControl> real = new Dictionary<byte, PlayerControl>();
			foreach(PlayerControl p in PlayerControl.AllPlayerControls)
			{
				if(p == null) continue;
				if(!real.TryGetValue(p.PlayerId, out PlayerControl have) || have == null || p.NetId < have.NetId) real[p.PlayerId] = p;
			}

			HashSet<byte> seen = new HashSet<byte>();
			foreach(PlayerControl player in PlayerControl.AllPlayerControls)
			{
				// EspColors.IsDead does not throw for a player with a null DefaultOutfit; reading
				// player.Data.IsDead directly aborted this loop and hid every other circle
				if(player == null || player.Data == null || EspColors.IsDead(player) || player.Data.Disconnected) continue;
				if(player == PlayerControl.LocalPlayer || player.PlayerId == PlayerControl.LocalPlayer.PlayerId) continue;
				if(!real.TryGetValue(player.PlayerId, out PlayerControl realBody) || realBody != player) continue;

				float radius;
				try { radius = ship.CalculateLightRadius(player.Data); }
				catch { continue; }
				if(radius <= 0.01f) continue;

				LineRenderer line = CircleFor(player.PlayerId);
				if(line == null) continue;
				seen.Add(player.PlayerId);

				bool impostor = EspColors.IsImpostor(player);
				Color c = impostor ? ImpostorColor : CrewColor;
				Color color = new Color(c.r, c.g, c.b, alpha);
				line.startColor = color;
				line.endColor = color;

				Vector3 center = player.transform.position;
				for(int i = 0; i < Segments; i++)
				{
					float angle = i * Mathf.PI * 2f / Segments;
					line.SetPosition(i, new Vector3(center.x + Mathf.Cos(angle) * radius, center.y + Mathf.Sin(angle) * radius, -1f));
				}
				line.gameObject.layer = player.gameObject.layer;
				if(!line.gameObject.activeSelf) line.gameObject.SetActive(true);
			}

			foreach(var kv in circles)
			{
				if(!seen.Contains(kv.Key) && kv.Value != null && kv.Value.gameObject.activeSelf)
				{
					kv.Value.gameObject.SetActive(false);
				}
			}
		}

		protected override void OnDisable()
		{
			HideAll();
		}

		private void HideAll()
		{
			if(circles.Count == 0) return;
			foreach(var kv in circles)
			{
				if(kv.Value != null && kv.Value.gameObject.activeSelf) kv.Value.gameObject.SetActive(false);
			}
		}

		private LineRenderer CircleFor(byte playerId)
		{
			// Scene changes destroy the objects: make a new one then
			if(circles.TryGetValue(playerId, out LineRenderer existing) && existing != null) return existing;

			try
			{
				GameObject go = new GameObject($"HydraVisionRange{playerId}");
				LineRenderer line = go.AddComponent<LineRenderer>();
				line.useWorldSpace = true;
				line.loop = true;
				line.positionCount = Segments;
				line.startWidth = LineWidth;
				line.endWidth = LineWidth;
				// The same game material the tracers use
				line.material = DestroyableSingleton<HatManager>.Instance.PlayerMaterial;
				circles[playerId] = line;
				return line;
			}
			catch(System.Exception ex)
			{
				Hydra.Log.LogWarning($"VisionRangeEsp couldn't make its circle: {ex.Message}");
				return null;
			}
		}
	}
}
