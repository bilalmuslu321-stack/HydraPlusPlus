using AmongUs.InnerNet.GameDataMessages;
using HydraMenu.features;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Hand Animations, ported from Hydralum (MalumMenu MalumCheats.HandAnimationCheat): drives
	// the local petting hand through 13 movement patterns around the player and broadcasts the
	// hand position to other clients every 0.08s so peers see the animated hand path.
	internal class HandAnimations : Module, IUpdatableFeature
	{
		public HandAnimations() : base("HandAnimations") { }

		private static HandAnimations Instance
		{
			get { return ModuleManager.handAnimations; }
		}

		// 0 = Goon, 1 = Orbit, 2 = Figure 8, 3 = Halo, 4 = Wiper Wave, 5 = Head Pat,
		// 6 = Shield, 7 = Heart, 8 = Boomerang, 9 = Barrage, 10 = Spiral, 11 = Tornado,
		// 12 = Foot Tickle
		public int Pattern { get; set; } = 0;
		public float Speed { get; set; } = 1.0f;
		public float Radius { get; set; } = 1.0f;

		private float handAnimTimer;
		private bool wasHandAnimActive;

		public void OnUpdate()
		{
			PlayerControl local = PlayerControl.LocalPlayer;
			bool isDead = local != null && local.Data != null && local.Data.IsDead;

			if(Instance.Enabled && local != null && local.MyPhysics != null && !isDead)
			{
				Vector2 playerPos = local.GetTruePosition();
				bool isFlipped = local.MyPhysics.FlipX;
				float facing = isFlipped ? -1f : 1f;

				float speed = Mathf.Max(0.1f, Speed);
				float radius = Mathf.Max(0.1f, Radius);
				float t = Time.time * speed * 2.5f;

				Vector2 handPos = playerPos;
				int pattern = Mathf.Clamp(Pattern, 0, 12);

				switch(pattern)
				{
					case 0: // Goon (forward petting hand, stroke length scaled by radius)
						float strokeLength = 0.18f * radius;
						float gOsc = Mathf.Sin(t * 2.5f) * strokeLength;
						handPos.x = playerPos.x + (0.35f * facing) + (gOsc * facing);
						handPos.y = playerPos.y + 0.22f;
						break;

					case 1: // Orbit (circle around player)
						handPos.x = playerPos.x + Mathf.Cos(t) * radius;
						handPos.y = playerPos.y + 0.36f + Mathf.Sin(t) * radius;
						break;

					case 2: // Figure 8 (infinity loop)
						handPos.x = playerPos.x + Mathf.Sin(t) * radius;
						handPos.y = playerPos.y + 0.36f + Mathf.Sin(2f * t) * (radius * 0.5f);
						break;

					case 3: // Halo (floating ring above head)
						handPos.x = playerPos.x + Mathf.Cos(t) * (radius * 0.45f);
						handPos.y = playerPos.y + 0.85f + Mathf.Sin(t) * (radius * 0.18f);
						break;

					case 4: // Wiper Wave (arc swing in front)
						float arc = Mathf.Sin(t * 1.5f) * 0.8f;
						handPos.x = playerPos.x + (Mathf.Sin(arc) * radius * facing) + (0.35f * facing);
						handPos.y = playerPos.y + 0.36f + Mathf.Cos(arc) * (radius * 0.45f);
						break;

					case 5: // Head Pat (up and down bounce on head)
						float bounce = Mathf.Abs(Mathf.Sin(t * 2.5f)) * 0.35f;
						handPos.x = playerPos.x + (0.05f * facing);
						handPos.y = playerPos.y + 0.65f + bounce;
						break;

					case 6: // Shield (high-speed barrier spin)
						float fastT = Time.time * speed * 6.5f;
						handPos.x = playerPos.x + Mathf.Cos(fastT) * (radius * 0.85f);
						handPos.y = playerPos.y + 0.36f + Mathf.Sin(fastT) * (radius * 0.85f);
						break;

					case 7: // Heart (love pattern)
						float ht = t * 1.3f;
						float hx = Mathf.Pow(Mathf.Sin(ht), 3);
						float hy = (13f * Mathf.Cos(ht) - 5f * Mathf.Cos(2f * ht) - 2f * Mathf.Cos(3f * ht) - Mathf.Cos(4f * ht)) / 16f;
						handPos.x = playerPos.x + hx * (radius * 0.9f);
						handPos.y = playerPos.y + 0.45f + hy * (radius * 0.7f);
						break;

					case 8: // Boomerang (throws forward, arcs up, returns)
						float bT = t * 1.8f;
						float forwardReach = (1f - Mathf.Cos(bT)) * (radius * 1.25f);
						float arcHeight = Mathf.Sin(bT) * (radius * 0.65f);
						handPos.x = playerPos.x + (forwardReach * facing);
						handPos.y = playerPos.y + 0.40f + arcHeight;
						break;

					case 9: // Barrage (rapid punches in front)
						float pSpeed = t * 3.5f;
						float pDist = 0.35f + Mathf.PingPong(pSpeed, 0.45f * radius);
						float pY = Mathf.Sin(pSpeed * 2.2f) * 0.15f;
						handPos.x = playerPos.x + (pDist * facing);
						handPos.y = playerPos.y + 0.35f + pY;
						break;

					case 10: // Spiral (expanding and contracting vortex)
						float sRadius = radius * (0.3f + Mathf.PingPong(t * 0.4f, 1.1f));
						handPos.x = playerPos.x + Mathf.Cos(t * 1.6f) * sRadius;
						handPos.y = playerPos.y + 0.36f + Mathf.Sin(t * 1.6f) * sRadius;
						break;

					case 11: // Tornado (vertical corkscrew spiral)
						float vert = Mathf.Sin(t * 0.8f);
						float tRadius = radius * (0.35f + (vert + 1f) * 0.3f);
						handPos.x = playerPos.x + Mathf.Cos(t * 2.8f) * tRadius;
						handPos.y = playerPos.y + 0.35f + vert * 0.45f;
						break;

					case 12: // Foot Tickle (high-frequency flutter at the feet)
						float tickleVibeX = Mathf.Sin(t * 10f) * (0.15f * radius);
						float tickleVibeY = Mathf.Abs(Mathf.Sin(t * 16f)) * 0.06f;
						handPos.x = playerPos.x + tickleVibeX;
						handPos.y = playerPos.y + 0.08f + tickleVibeY;
						break;

					default:
						handPos.x = playerPos.x + Mathf.Cos(t) * radius;
						handPos.y = playerPos.y + 0.36f + Mathf.Sin(t) * radius;
						break;
				}

				try
				{
					if(local.cosmetics != null && local.cosmetics.PettingHand != null)
					{
						var hand = local.cosmetics.PettingHand;
						hand.gameObject.SetActive(true);
						hand.transform.position = new Vector3(handPos.x, handPos.y, -3.0f);

						if(hand.HandSprite != null)
						{
							hand.HandSprite.enabled = true;
							hand.HandSprite.gameObject.SetActive(true);
							hand.HandSprite.color = Color.white;
							if(pattern == 8)
							{
								hand.HandSprite.flipX = Mathf.Sin(t * 1.8f) < 0 ? (facing > 0) : (facing < 0);
							}
							else
							{
								hand.HandSprite.flipX = handPos.x < playerPos.x;
							}
							hand.HandSprite.maskInteraction = SpriteMaskInteraction.None;

							var bodyRenderer = local.cosmetics.currentBodySprite != null ? local.cosmetics.currentBodySprite.BodySprite : null;
							if(bodyRenderer != null)
							{
								hand.HandSprite.sortingLayerID = bodyRenderer.sortingLayerID;
								hand.HandSprite.sortingLayerName = bodyRenderer.sortingLayerName;
								hand.HandSprite.sortingOrder = bodyRenderer.sortingOrder + 1000;
							}
							else
							{
								hand.HandSprite.sortingOrder = 32767;
							}
						}

						if(hand.HandSpriteAnim != null && hand.PetClip != null)
						{
							if(!hand.HandSpriteAnim.Playing || !wasHandAnimActive)
							{
								hand.HandSpriteAnim.Play(hand.PetClip, 1f);
							}
						}
						else if(local.cosmetics.currentPet != null && !wasHandAnimActive)
						{
							hand.StartPet(local.cosmetics.currentPet);
						}
					}
				}
				catch { }

				// Broadcast so peers see the animated hand path smoothly
				handAnimTimer += Time.deltaTime;
				if(!wasHandAnimActive || handAnimTimer >= 0.08f)
				{
					handAnimTimer = 0f;
					try
					{
						if(AmongUsClient.Instance != null && local.MyPhysics != null)
						{
							Vector2 myPos = local.GetTruePosition();
							// Send-only pet message: peers see the hand, but the petting is not
							// executed on our own client, so movement never stutters
							RpcPetMessage petMsg = new RpcPetMessage(local.MyPhysics.NetId, myPos, handPos);
							AmongUsClient.Instance.LateBroadcastReliableMessage(Unsafe.As<IGameDataMessage>(petMsg));
						}
					}
					catch { }
				}
				wasHandAnimActive = true;
			}
			else if(wasHandAnimActive)
			{
				wasHandAnimActive = false;
				handAnimTimer = 0f;
				try
				{
					if(local != null && local.cosmetics != null && local.cosmetics.PettingHand != null)
					{
						var hand = local.cosmetics.PettingHand;
						hand.StopPetting();
						if(hand.HandSprite != null) hand.HandSprite.enabled = false;
						hand.gameObject.SetActive(false);
					}
					if(AmongUsClient.Instance != null && local != null && local.MyPhysics != null)
					{
						local.MyPhysics.RpcCancelPet();
					}
				}
				catch { }
			}
		}

		protected override void OnDisable()
		{
			wasHandAnimActive = false;
			handAnimTimer = 0f;
			try
			{
				PlayerControl local = PlayerControl.LocalPlayer;
				if(local != null && local.cosmetics != null && local.cosmetics.PettingHand != null)
				{
					var hand = local.cosmetics.PettingHand;
					hand.StopPetting();
					if(hand.HandSprite != null) hand.HandSprite.enabled = false;
					hand.gameObject.SetActive(false);
				}
				if(AmongUsClient.Instance != null && local != null && local.MyPhysics != null)
				{
					local.MyPhysics.RpcCancelPet();
				}
			}
			catch { }
		}
	}
}
