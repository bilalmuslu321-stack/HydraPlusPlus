using HarmonyLib;
using UnityEngine;

namespace HydraMenu.modules.sabotage
{
	// Vent Interaction Range, ported from Hydralum (MalumMenu VentPatches): lets a role that
	// can already vent reach a vent from farther away, scaled by Multiplier, and retargets the
	// exit vent to the nearest one inside the extended range. Multiplier is clamped to >= 1.
	internal class VentRange : Module
	{
		public VentRange() : base("VentRange") { }

		private static VentRange Instance
		{
			get { return ModuleManager.ventRange; }
		}

		public float Multiplier { get; set; } = 2.5f;

		private static float ScaledDistance(float baseDistance)
		{
			return baseDistance * Mathf.Max(1f, Instance.Multiplier);
		}

		[HarmonyPatch(typeof(Vent), nameof(Vent.CanUse))]
		class VentCanUse
		{
			static void Postfix(Vent __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
			{
				try
				{
					PlayerControl local = PlayerControl.LocalPlayer;
					if(local == null || local.Data == null || pc == null || pc.Object != local || local.Collider == null) return;

					bool alive = !local.Data.IsDead;
					bool roleCanVent = alive && local.Data.Role != null && local.Data.Role.CanVent;
					if(!Instance.Enabled || !roleCanVent) return;

					Vector2 center = local.Collider.bounds.center;
					Vector3 position = __instance.transform.position;
					float num = Vector2.Distance(center, position);

					float maxDist = ScaledDistance(__instance.UsableDistance);

					canUse = num <= maxDist && !PhysicsHelpers.AnythingBetween(local.Collider, center, position, Constants.ShipOnlyMask, false);
					couldUse = true;
					__result = num;
				}
				catch { }
			}
		}

		// Retarget the exit to the nearest vent inside the extended range
		[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.RpcExitVent))]
		class RpcExitVentRange
		{
			static void Prefix(PlayerPhysics __instance, ref int ventId)
			{
				try
				{
					if(!Instance.Enabled) return;

					PlayerControl local = PlayerControl.LocalPlayer;
					if(local == null || __instance == null || __instance.myPlayer != local) return;
					if(local.Data == null || local.Data.IsDead) return;
					if(ShipStatus.Instance == null || ShipStatus.Instance.AllVents == null) return;

					Vector2 pos = local.GetTruePosition();
					Vent nearest = null;
					float best = float.MaxValue;

					foreach(Vent v in ShipStatus.Instance.AllVents)
					{
						if(v == null) continue;
						float d = Vector2.Distance(pos, (Vector2)v.transform.position);
						float maxDist = ScaledDistance(v.UsableDistance);
						if(d <= maxDist && d < best) { best = d; nearest = v; }
					}

					if(nearest != null) ventId = nearest.Id;
				}
				catch { }
			}
		}
	}
}
