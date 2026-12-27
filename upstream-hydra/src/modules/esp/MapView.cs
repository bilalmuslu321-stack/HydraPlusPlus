using HydraMenu.ui;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Maps world coordinates onto a screen panel (and back) with a uniform scale and a flipped
	// Y axis, so the radar and the replay panel draw the real map instead of a blank circle.
	internal struct MapProjection
	{
		public bool Valid;
		public Rect Panel;
		public Rect World;

		public static MapProjection Create(Rect panel, Rect world)
		{
			MapProjection projection = new MapProjection();

			projection.Panel = panel;
			projection.World = world;
			projection.Valid = panel.width > 8f && panel.height > 8f && world.width > 0.01f && world.height > 0.01f;

			return projection;
		}

		private float Scale
		{
			get
			{
				float usableWidth = Mathf.Max(1f, Panel.width - 12f);
				float usableHeight = Mathf.Max(1f, Panel.height - 12f);

				float scaleX = usableWidth / Mathf.Max(0.01f, World.width);
				float scaleY = usableHeight / Mathf.Max(0.01f, World.height);

				return Mathf.Min(scaleX, scaleY);
			}
		}

		public Vector2 WorldToScreen(Vector2 world)
		{
			float scale = Scale;

			return new Vector2(
				Panel.x + Panel.width * 0.5f + (world.x - World.center.x) * scale,
				Panel.y + Panel.height * 0.5f - (world.y - World.center.y) * scale);
		}

		public Vector2 ScreenToWorld(Vector2 screen)
		{
			float scale = Mathf.Max(0.0001f, Scale);

			return new Vector2(
				World.center.x + (screen.x - (Panel.x + Panel.width * 0.5f)) / scale,
				World.center.y - (screen.y - (Panel.y + Panel.height * 0.5f)) / scale);
		}
	}

	// Draws the room rectangles from ShipMap inside a panel
	internal static class MapView
	{
		public static bool Available
		{
			get { return ShipMap.Available; }
		}

		public static Rect WorldBounds
		{
			get { return ShipMap.WorldBounds; }
		}

		public static MapProjection Projection(Rect panel)
		{
			return MapProjection.Create(panel, ShipMap.WorldBounds);
		}

		public static void Draw(Rect panel, Color fill, Color outline)
		{
			MapProjection projection = Projection(panel);
			if(!projection.Valid) return;

			foreach(Rect room in ShipMap.Rooms)
			{
				try
				{
					Vector2 cornerA = projection.WorldToScreen(new Vector2(room.xMin, room.yMax));
					Vector2 cornerB = projection.WorldToScreen(new Vector2(room.xMax, room.yMin));

					Rect screen = Rect.MinMaxRect(
						Mathf.Min(cornerA.x, cornerB.x),
						Mathf.Min(cornerA.y, cornerB.y),
						Mathf.Max(cornerA.x, cornerB.x),
						Mathf.Max(cornerA.y, cornerB.y));

					OverlayDraw.Fill(screen, fill);
					OverlayDraw.Outline(screen, outline, 1f);
				}
				catch { }
			}
		}
	}
}
