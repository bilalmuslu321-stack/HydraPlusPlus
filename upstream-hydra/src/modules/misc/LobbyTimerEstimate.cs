using HarmonyLib;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HydraMenu.modules.misc
{
	// Lobby Timer Estimate, ported from Hydralum (MalumMenu LobbyTimerEstimate): shows a
	// "Closes in ~m:ss" estimate to NON-hosts beside the "ROOM CODE" header in the lobby panel.
	// The server only sends the real time remaining to the host, but a lobby joined through
	// Find Game has a listing with its age, so: closes at ~ (listing seen - age) + standard
	// 600s lobby length. Limits: no estimate when joining by code (no listing), and a lobby
	// older than the standard length has been extended, so it gets no estimate.
	internal class LobbyTimerEstimate : Module
	{
		public LobbyTimerEstimate() : base("LobbyTimerEstimate") { }

		private static LobbyTimerEstimate Instance
		{
			get { return ModuleManager.lobbyTimerEstimate; }
		}

		public const float LobbyLengthSeconds = 600f;

		// Lobby ages from the Find Game list: game id -> (age in seconds, realtime when seen)
		private static readonly Dictionary<int, (float age, float seenAt)> ListingAges = new Dictionary<int, (float, float)>();

		private static float closesAt = -1f; // realtime the joined lobby should close, or -1 if unknown
		private static TextMeshPro label;    // our text beside the ROOM CODE header
		private static string labelText;

		[HarmonyPatch(typeof(GameContainer), nameof(GameContainer.SetupGameInfo))]
		class RecordListingAge
		{
			static void Postfix(GameContainer __instance)
			{
				try
				{
					if(!Instance.Enabled) return;

					var listing = __instance != null ? __instance.gameListing : null;
					if(listing == null) return;
					if(ListingAges.Count > 500) ListingAges.Clear();
					ListingAges[listing.GameId] = (listing.Age, Time.realtimeSinceStartup);
				}
				catch { }
			}
		}

		[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
		class EstimateOnJoin
		{
			static void Postfix()
			{
				closesAt = -1f;
				try
				{
					if(!Instance.Enabled) return;

					AmongUsClient client = AmongUsClient.Instance;
					if(client == null || client.AmHost) return;
					if(!ListingAges.TryGetValue(client.GameId, out var seen)) return; // joined by code: no age known
					if(seen.age >= LobbyLengthSeconds) return; // already extended: can't be estimated
					closesAt = seen.seenAt - seen.age + LobbyLengthSeconds;
				}
				catch { }
			}
		}

		[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.ExitGame))]
		class ClearOnExit
		{
			static void Postfix() => closesAt = -1f;
		}

		[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
		class UpdateWhileInLobby
		{
			static void Postfix()
			{
				try
				{
					if(!Instance.Enabled) { HideLabel(); return; }
					UpdateLabel();
				}
				catch { try { HideLabel(); } catch { } }
			}
		}

		private static void HideLabel()
		{
			if(label != null && label.gameObject.activeSelf) label.gameObject.SetActive(false);
		}

		private static void UpdateLabel()
		{
			// GameStartManager.Instance must not be read outside the lobby: the game's singleton
			// getter CREATES a blank GameStartManager when none exists, which then throws every
			// frame for the rest of the match. InstanceExists only checks.
			AmongUsClient client = AmongUsClient.Instance;
			bool want = closesAt > 0f && LobbyBehaviour.Instance != null
				&& client != null && !client.AmHost && GameStartManager.InstanceExists;
			GameStartManager gsm = want ? GameStartManager.Instance : null;
			want = want && gsm != null && gsm.GameRoomNameCode != null;
			if(!want)
			{
				HideLabel();
				return;
			}

			// Child of the "ROOM CODE" header text with the same rect, shifted right past the
			// header's words, so it shares the header's line exactly
			TMP_Text header = HeaderText(gsm);
			if(header == null)
			{
				HideLabel();
				return;
			}
			if(label == null || label.transform.parent != header.transform) CreateLabel(header);
			if(!label.gameObject.activeSelf) label.gameObject.SetActive(true);

			int remaining = Mathf.FloorToInt(closesAt - Time.realtimeSinceStartup);
			string text;
			if(remaining > 0)
			{
				string color = remaining <= 60 ? "#FF5050" : remaining <= 120 ? "#FFD030" : "#FFFFFF";
				text = $"<color={color}>Closes in ~{remaining / 60}:{remaining % 60:00}</color>";
			}
			else text = "<color=#AAAAAA>Extended by host</color>";
			if(text != labelText) { labelText = text; label.text = text; }

			// Where the header's own words end, in its rect's units
			float w = header.rectTransform.rect.width;
			float pw = header.GetPreferredValues(header.text).x;
			float start = header.horizontalAlignment switch
			{
				HorizontalAlignmentOptions.Center => (w - pw) * 0.5f,
				HorizontalAlignmentOptions.Right => w - pw - header.margin.z,
				_ => header.margin.x,
			};
			float x = start + pw + pw * 0.1f;
			RectTransform rt = label.rectTransform;
			if(Mathf.Abs(rt.anchoredPosition.x - x) > 0.0001f) rt.anchoredPosition = new Vector2(x, 0f);
		}

		private static TMP_Text HeaderText(GameStartManager gsm) =>
			gsm.RoomCodeHeader != null ? gsm.RoomCodeHeader.GetComponentInChildren<TMP_Text>() : null;

		private static void CreateLabel(TMP_Text header)
		{
			if(label != null) Object.Destroy(label.gameObject);
			GameObject go = new GameObject("HydraLobbyCloseEstimate");
			go.layer = header.gameObject.layer;
			go.transform.SetParent(header.transform, false);

			TextMeshPro t = go.AddComponent<TextMeshPro>();
			RectTransform rt = t.rectTransform;
			rt.anchorMin = Vector2.zero; // same rect as the header...
			rt.anchorMax = Vector2.one;
			rt.sizeDelta = Vector2.zero;
			rt.pivot = header.rectTransform.pivot;
			rt.anchoredPosition = Vector2.zero; // ...moved right in UpdateLabel
			rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
			rt.localRotation = Quaternion.identity;
			rt.localScale = Vector3.one;

			t.font = header.font;
			t.fontSharedMaterial = header.fontSharedMaterial;
			t.enableAutoSizing = false;
			t.fontStyle = FontStyles.Normal;
			t.fontSize = header.fontSize * 0.7f;
			t.enableWordWrapping = false;
			t.overflowMode = TextOverflowModes.Overflow;
			t.horizontalAlignment = HorizontalAlignmentOptions.Left;
			t.verticalAlignment = header.verticalAlignment;
			t.margin = Vector4.zero;
			t.richText = true;

			MeshRenderer mine = go.GetComponent<MeshRenderer>();
			MeshRenderer theirs = header.GetComponent<MeshRenderer>();
			if(mine != null && theirs != null)
			{
				mine.sortingLayerID = theirs.sortingLayerID;
				mine.sortingOrder = theirs.sortingOrder + 1;
			}
			label = t;
			labelText = null;
		}
	}
}
