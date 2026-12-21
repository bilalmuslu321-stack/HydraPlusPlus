using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Body ESP: marks every unreported dead body on screen with the victim's name and the
	// distance to the local player. This is the "only show dead bodies" ESP - it never draws
	// living players. Bodies are found through the vanilla "DeadBody" tag, so reported bodies
	// disappear on their own.
	internal class BodyEsp : Module, IEspFeature
	{
		public BodyEsp() : base("BodyEsp") { }

		private static BodyEsp Instance
		{
			get { return ModuleManager.bodyEsp; }
		}

		public bool ShowName { get; set; } = true;
		public bool ShowDistance { get; set; } = true;

		private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

		public void RenderEsp()
		{
			if(!Instance.Enabled) return;

			try
			{
				Event currentEvent = Event.current;
				if(currentEvent == null || currentEvent.type != EventType.Repaint) return;
				if(ShipStatus.Instance == null || MeetingHud.Instance != null) return;

				PlayerControl local = PlayerControl.LocalPlayer;
				Camera camera = Camera.main;
				if(local == null || local.Data == null || camera == null) return;
				if(Screen.width <= 0 || Screen.height <= 0) return;

				Vector3 localPosition = local.transform.position;
				if(!Finite(localPosition.x) || !Finite(localPosition.y) || !Finite(localPosition.z)) return;

				GUIStyle style = new GUIStyle(GUI.skin.label);
				style.fontSize = 13;
				style.alignment = TextAnchor.MiddleCenter;
				style.normal.textColor = new Color(1f, 0.35f, 0.35f);
				style.richText = false;

				GameObject[] bodyObjects = GameObject.FindGameObjectsWithTag("DeadBody");

				foreach(GameObject bodyObject in bodyObjects)
				{
					if(bodyObject == null) continue;

					DeadBody deadBody = bodyObject.GetComponent<DeadBody>();
					if(deadBody == null) continue;

					Vector3 position = deadBody.transform.position;
					if(!Finite(position.x) || !Finite(position.y) || !Finite(position.z)) continue;

					Vector3 screen = camera.WorldToScreenPoint(position);
					if(!Finite(screen.x) || !Finite(screen.y) || !Finite(screen.z)) continue;
					if(screen.z <= 0 || screen.x < 0 || screen.x > Screen.width || screen.y < 0 || screen.y > Screen.height) continue;

					string name = "";
					if(Instance.ShowName && GameData.Instance != null)
					{
						NetworkedPlayerInfo info = GameData.Instance.GetPlayerById(deadBody.ParentId);
						if(info != null && !string.IsNullOrEmpty(info.PlayerName))
						{
							name = info.PlayerName.Length > 64 ? info.PlayerName.Substring(0, 64) : info.PlayerName;
						}
					}

					float distance = Vector2.Distance(
						new Vector2(localPosition.x, localPosition.y),
						new Vector2(position.x, position.y));

					if(!Finite(distance) || distance > 10000f) continue;

					string label = "◉" + (name.Length > 0 ? " " + name : "")
						+ (Instance.ShowDistance ? $" [{distance:F1}u]" : "");

					GUI.Label(new Rect(screen.x - 100, Screen.height - screen.y - 35, 200, 25), label, style);
				}
			}
			catch { }
		}
	}
}
