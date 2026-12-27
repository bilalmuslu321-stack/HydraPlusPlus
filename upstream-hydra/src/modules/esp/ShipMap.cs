using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// Runtime map geometry for the radar and the replay panel.
	//
	// The ship is not baked into a texture: the room rectangles are read from the live
	// ShipStatus, so the map always matches whatever is actually being played (Skeld, Mira,
	// Polus, Airship, Fungle or a modded map) and needs no assets at all.
	//
	// Every game member is read through reflection on purpose. `FastRooms`, `AllRooms` and
	// `roomArea` are Among Us internals that get renamed between versions, and a hard reference
	// to a member that no longer exists fails the build of the whole mod. With reflection the
	// worst case is simply "no map", and the radar falls back to its old range circle.
	internal static class ShipMap
	{
		private static readonly List<Rect> rooms = new List<Rect>();
		private static Rect bounds;
		private static int cachedInstance = int.MinValue;

		public static bool Available
		{
			get { return rooms.Count > 0 && bounds.width > 0.01f && bounds.height > 0.01f; }
		}

		public static List<Rect> Rooms
		{
			get { return rooms; }
		}

		public static Rect WorldBounds
		{
			get { return bounds; }
		}

		// Rebuilds the room list when the ship object changes (new round, new map)
		public static void Ensure(ShipStatus ship)
		{
			if(ship == null) return;

			int instance;

			try
			{
				instance = ship.GetInstanceID();
			}
			catch
			{
				return;
			}

			if(instance == cachedInstance) return;

			cachedInstance = instance;
			rooms.Clear();
			bounds = new Rect(0f, 0f, 0f, 0f);

			try
			{
				Collect(ship);
			}
			catch { }

			if(rooms.Count == 0) return;

			ComputeBounds();
		}

		private static void Collect(ShipStatus ship)
		{
			// FastRooms is a dictionary keyed by SystemTypes, AllRooms is the flat array
			foreach(object room in Items(Member(ship, "FastRooms"))) AddRoom(room);

			if(rooms.Count > 0) return;

			foreach(object room in Items(Member(ship, "AllRooms"))) AddRoom(room);
		}

		private static void AddRoom(object room)
		{
			try
			{
				Collider2D area = Member(room, "roomArea") as Collider2D;
				if(area == null) return;

				Bounds box = area.bounds;
				Vector3 center = box.center;
				Vector3 size = box.size;

				if(float.IsNaN(center.x) || float.IsNaN(center.y)) return;
				if(size.x < 0.5f || size.y < 0.5f) return;

				// A collider that spans the whole map would turn the panel into one grey block
				if(size.x > 120f || size.y > 120f) return;

				rooms.Add(new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y));
			}
			catch { }
		}

		private static void ComputeBounds()
		{
			float minX = float.MaxValue;
			float minY = float.MaxValue;
			float maxX = float.MinValue;
			float maxY = float.MinValue;

			foreach(Rect room in rooms)
			{
				minX = Mathf.Min(minX, room.xMin);
				minY = Mathf.Min(minY, room.yMin);
				maxX = Mathf.Max(maxX, room.xMax);
				maxY = Mathf.Max(maxY, room.yMax);
			}

			if(minX > maxX || minY > maxY) return;

			bounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
		}

		// Works for arrays and for the Il2Cpp dictionary wrappers (through their Values list)
		private static IEnumerable<object> Items(object source)
		{
			if(source == null) yield break;

			IEnumerable list = source as IEnumerable;

			if(list == null)
			{
				list = Member(source, "Values") as IEnumerable;
			}

			if(list != null)
			{
				IEnumerator enumerator = list.GetEnumerator();

				while(true)
				{
					try
					{
						if(!enumerator.MoveNext()) break;
					}
					catch
					{
						break;
					}

					object current = null;

					try
					{
						current = enumerator.Current;
					}
					catch { }

					if(current != null) yield return current;
				}

				yield break;
			}

			// Il2Cpp collections are not always System.Collections.IEnumerable, so the last
			// resort is Count + the int indexer
			foreach(object item in Indexed(source)) yield return item;
		}

		private static IEnumerable<object> Indexed(object source)
		{
			int count = 0;

			try
			{
				object raw = Member(source, "Count");
				if(raw is int) count = (int)raw;
			}
			catch { }

			if(count <= 0) yield break;

			PropertyInfo indexer = null;

			try
			{
				Type type = source.GetType();

				while(type != null && indexer == null)
				{
					foreach(PropertyInfo candidate in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
					{
						if(candidate.GetIndexParameters().Length != 1) continue;

						indexer = candidate;
						break;
					}

					type = type.BaseType;
				}
			}
			catch { }

			if(indexer == null) yield break;

			for(int i = 0; i < count; i++)
			{
				object item = null;

				try
				{
					item = indexer.GetValue(source, new object[] { i });
				}
				catch { }

				if(item != null) yield return item;
			}
		}

		private static object Member(object target, string name)
		{
			if(target == null) return null;

			Type type = target.GetType();

			while(type != null)
			{
				try
				{
					PropertyInfo property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

					if(property != null && property.GetIndexParameters().Length == 0) return property.GetValue(target, null);
				}
				catch { }

				try
				{
					FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

					if(field != null) return field.GetValue(target);
				}
				catch { }

				type = type.BaseType;
			}

			return null;
		}
	}
}
