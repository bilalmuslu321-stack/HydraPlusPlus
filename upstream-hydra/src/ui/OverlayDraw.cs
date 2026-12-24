using UnityEngine;

namespace HydraMenu.ui
{
	// Shape helpers for the ESP overlays (boxes, borders, trail lines).
	//
	// Drawing goes through GUI.Box with the engine built-in Texture2D.whiteTexture as the style
	// background, exactly like MalumMenu/Hydralum do (GUIStylePreset + GuiDraw). GUI.DrawTexture
	// is deliberately NOT used here: the runtime texture-drawing path is the same family of
	// interop calls that this game strips (GUI.DoTextField is gone for the same reason), and a
	// throw inside a feature's RenderEsp silently killed the whole overlay. GUI.color tints the
	// white texture, so one cached style covers every colour.
	internal static class OverlayDraw
	{
		private static GUIStyle fillStyle;

		private static GUIStyle FillStyle()
		{
			if(fillStyle == null)
			{
				fillStyle = new GUIStyle(GUI.skin.box)
				{
					normal = { background = Texture2D.whiteTexture },
					border = new RectOffset(),
					padding = new RectOffset(),
					margin = new RectOffset()
				};
			}

			return fillStyle;
		}

		private static bool CanDraw()
		{
			return Event.current != null && Event.current.type == EventType.Repaint;
		}

		public static void Fill(Rect rect, Color color)
		{
			if(!CanDraw()) return;
			if(rect.width <= 0f || rect.height <= 0f) return;

			Color previous = GUI.color;
			GUI.color = new Color(color.r, color.g, color.b, color.a * previous.a);
			GUI.Box(rect, GUIContent.none, FillStyle());
			GUI.color = previous;
		}

		// Four thin bars, so the inside of the box stays see-through
		public static void Outline(Rect rect, Color color, float thickness)
		{
			float t = Mathf.Max(1f, thickness);

			Fill(new Rect(rect.x, rect.y, rect.width, t), color);
			Fill(new Rect(rect.x, rect.yMax - t, rect.width, t), color);
			Fill(new Rect(rect.x, rect.y, t, rect.height), color);
			Fill(new Rect(rect.xMax - t, rect.y, t, rect.height), color);
		}

		// Rotated bar between two points (IMGUI has no line primitive); the matrix is restored
		// even if the fill bails out, so a bad rect can never skew the rest of the overlay.
		public static void Line(Vector2 from, Vector2 to, Color color, float thickness)
		{
			if(!CanDraw()) return;

			Vector2 delta = to - from;
			float length = delta.magnitude;
			if(length <= 0.01f) return;

			Matrix4x4 previous = GUI.matrix;

			try
			{
				GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
				Fill(new Rect(from.x, from.y - Mathf.Max(1f, thickness) * 0.5f, length, Mathf.Max(1f, thickness)), color);
			}
			finally
			{
				GUI.matrix = previous;
			}
		}
	}
}
