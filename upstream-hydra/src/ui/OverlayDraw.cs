using UnityEngine;

namespace HydraMenu.ui
{
	// Small drawing helpers for the ESP overlays that need real shapes (boxes, borders, trail
	// lines). Unity's GUI.Box only gives a skin frame, so the shapes are drawn from one cached
	// 1x1 white texture with GUI.color as the tint - no per-call allocations and no Texture2D
	// churn. Everything here is a no-op outside the Repaint pass.
	internal static class OverlayDraw
	{
		private static Texture2D white;

		private static Texture2D White()
		{
			if(white != null) return white;

			white = new Texture2D(1, 1);
			white.SetPixel(0, 0, Color.white);
			white.Apply();

			return white;
		}

		public static void Fill(Rect rect, Color color)
		{
			if(Event.current == null || Event.current.type != EventType.Repaint) return;
			if(rect.width <= 0f || rect.height <= 0f) return;

			Color previous = GUI.color;
			GUI.color = color;
			GUI.DrawTexture(rect, White());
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

		// Rotated bar between two points (IMGUI has no line primitive)
		public static void Line(Vector2 from, Vector2 to, Color color, float thickness)
		{
			if(Event.current == null || Event.current.type != EventType.Repaint) return;

			Vector2 delta = to - from;
			float length = delta.magnitude;
			if(length <= 0.01f) return;

			Matrix4x4 previous = GUI.matrix;
			GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
			Fill(new Rect(from.x, from.y - Mathf.Max(1f, thickness) * 0.5f, length, Mathf.Max(1f, thickness)), color);
			GUI.matrix = previous;
		}
	}
}
