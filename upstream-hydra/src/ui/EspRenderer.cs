using HydraMenu.features;
using HydraMenu.modules;
using System;
using UnityEngine;

namespace HydraMenu.ui
{
	// Dispatches overlay drawing to every enabled module that implements IEspFeature.
	//
	// Every feature is called inside its own try/catch. Before this, one module throwing (a null
	// Target, a missing component, a stripped interop call) took the whole OnGUI pass down with
	// it, and every overlay after it - radar, boxes, replay - silently stopped drawing for the
	// rest of the session. The first error is kept in LastError and shown on the ESP tab.
	internal static class EspRenderer
	{
		// Repaint passes that reached the dispatcher (proof that the overlay path is alive)
		public static int Frames { get; private set; }

		// Name + message of the last failing feature, empty when everything drew fine
		public static string LastError { get; private set; } = "";

		// Diagnostic: draws a red rectangle in the top-left corner every frame
		public static bool OverlayTest { get; set; }

		public static void Render()
		{
			if(Event.current == null || Event.current.type != EventType.Repaint) return;
			if(Hydra.modules == null || Hydra.modules.moduleList == null) return;

			Frames++;

			foreach(Module module in Hydra.modules.moduleList)
			{
				if(!module.Enabled || module is not IEspFeature espFeature) continue;

				try
				{
					espFeature.RenderEsp();
				}
				catch(Exception exception)
				{
					LastError = $"{module.name}: {exception.GetType().Name}: {exception.Message}";
				}
			}

			try
			{
				NametagManager.Render();
			}
			catch(Exception exception)
			{
				LastError = $"Nametags: {exception.GetType().Name}: {exception.Message}";
			}

			if(OverlayTest) DrawTest();
		}

		private static GUIStyle testStyle;

		// If this rectangle does not show up while the toggle is on, the overlay never runs:
		// either the DLL is not the one that was just built, or OnGUI is throwing before us.
		private static void DrawTest()
		{
			Rect rect = new Rect(20f, 20f, 280f, 44f);

			OverlayDraw.Fill(rect, new Color(0.85f, 0.1f, 0.1f, 0.85f));
			OverlayDraw.Outline(rect, Color.white, 2f);

			if(testStyle == null)
			{
				testStyle = new GUIStyle(GUI.skin.label)
				{
					alignment = TextAnchor.MiddleLeft,
					fontSize = 13,
					fontStyle = FontStyle.Bold,
					richText = false
				};
				testStyle.normal.textColor = Color.white;
			}

			GUI.Label(new Rect(rect.x + 10f, rect.y + 4f, rect.width - 20f, 20f), "OVERLAY OK", testStyle);
			GUI.Label(new Rect(rect.x + 10f, rect.y + 22f, rect.width - 20f, 18f), $"{Frames} frames drawn", testStyle);
		}
	}
}
