using HydraMenu.features;
using HydraMenu.ui;
using UnityEngine;

namespace HydraMenu.modules.self
{
	// Teleport To Cursor, ported from Hydralum (MalumMenu MalumCheats.TeleportCursorCheat):
	// right-click teleports the local player to the cursor's world position, rate limited to
	// one teleport per 0.15s to avoid RPC spam kicks. Clicks over the menu window are ignored.
	internal class TeleportToCursor : Module, IUpdatableFeature
	{
		public TeleportToCursor() : base("TeleportToCursor") { }

		private static TeleportToCursor Instance
		{
			get { return ModuleManager.teleportToCursor; }
		}

		private float lastTeleportTime;

		public void OnUpdate()
		{
			if(PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.NetTransform == null || Camera.main == null) return;

			if(!Input.GetMouseButtonDown(1)) return;
			if(Time.time - lastTeleportTime < 0.15f) return;
			if(IsMouseOverMenu()) return;

			lastTeleportTime = Time.time;

			Vector3 mousePos = Input.mousePosition;
			Vector2 worldPos = Camera.main.ScreenToWorldPoint(mousePos);

			Teleporter.TeleportTo(worldPos);
		}

		// IMGUI coordinates are top-left; Input.mousePosition is bottom-left
		private static bool IsMouseOverMenu()
		{
			if(Hydra.mainUI == null || !Hydra.mainUI.visible) return false;

			Vector3 mousePos = Input.mousePosition;
			Vector2 guiPos = new Vector2(mousePos.x, Screen.height - mousePos.y);

			return guiPos.x >= MainUI.windowPosition.x && guiPos.x <= MainUI.windowPosition.x + MainUI.WindowSize.x
				&& guiPos.y >= MainUI.windowPosition.y && guiPos.y <= MainUI.windowPosition.y + MainUI.WindowSize.y;
		}
	}
}
