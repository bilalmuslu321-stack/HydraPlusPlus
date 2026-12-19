using HydraMenu.features;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Room Lock/Block, ported from Hydralum (Hydra RoomLockRoutine, as a toggle module with the
	// "everyone" targeting): rooms are the same areas the game uses for the room name pop-up.
	// Lock (BlockMode = false): players must stay in the room - anyone who walks out is sent back
	// to the room's nearest vent (only rooms with a vent can be locked).
	// Block (BlockMode = true): players can't be in the room - anyone who walks in is sent to the
	// nearest vent outside it. Applies to everyone except yourself (ExcludeSelf).
	internal class RoomLock : Module, IUpdatableFeature
	{
		public RoomLock() : base("RoomLock") { }

		private static RoomLock Instance
		{
			get { return ModuleManager.roomLock; }
		}

		// Saved settings (public properties are written to the config)
		public bool BlockMode { get; set; } = false;
		public bool ExcludeSelf { get; set; } = true;

		// Not saved: every map has different rooms
		public SystemTypes room = SystemTypes.Admin;

		// Checked twice a second
		private const float DELAY = 0.5f;
		private float timeElapsed;

		// Room areas and vents for the current map, rebuilt when the map changes
		private ShipStatus cachedShip;
		private readonly List<SystemTypes> rooms = new List<SystemTypes>();
		private readonly Dictionary<SystemTypes, List<Collider2D>> areas = new Dictionary<SystemTypes, List<Collider2D>>();
		private readonly Dictionary<SystemTypes, HashSet<int>> ventsInside = new Dictionary<SystemTypes, HashSet<int>>();

		public void OnUpdate()
		{
			if(ShipStatus.Instance == null || PlayerControl.AllPlayerControls == null) return;
			// Everyone gets moved for meetings and ejections anyway
			if(MeetingHud.Instance != null || ExileController.Instance != null) return;

			timeElapsed += Time.deltaTime;
			if(timeElapsed < DELAY) return;
			timeElapsed = 0f;

			try
			{
				EnsureMap();
				if(!areas.ContainsKey(room)) return;
				if(!BlockMode && ventsInside[room].Count == 0) return; // nowhere inside to send them back to

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					// Ghosts count too: they can be vented like anyone else
					if(player == null || player.Data == null || player.Data.Disconnected) continue;
					if(ExcludeSelf && player.AmOwner) continue;
					// Moving them mid-ladder or mid-platform on the Airship can leave them stuck
					if(player.onLadder || player.inMovingPlat) continue;

					Vector2 position = player.GetTruePosition();
					bool inside = IsInRoom(room, position);

					if(!BlockMode && !inside)
					{
						int ventId = NearestVent(position, ventsInside[room], true);
						if(ventId >= 0) Teleporter.TeleportToVent(player, ventId);
					}
					else if(BlockMode && inside)
					{
						int ventId = NearestVent(position, ventsInside[room], false);
						if(ventId >= 0) Teleporter.TeleportToVent(player, ventId);
					}
				}
			}
			catch { }
		}

		/// <summary>The rooms on the current map, sorted by name. Empty outside a game.</summary>
		public List<SystemTypes> GetRooms()
		{
			EnsureMap();
			return rooms;
		}

		public bool RoomHasVent(SystemTypes id)
		{
			EnsureMap();
			return ventsInside.TryGetValue(id, out var vents) && vents.Count > 0;
		}

		/// <summary>The lowest-numbered vent inside the room, or -1 if it has none.</summary>
		public int FirstVentIn(SystemTypes id)
		{
			EnsureMap();
			if(!ventsInside.TryGetValue(id, out var vents) || vents.Count == 0) return -1;
			int first = int.MaxValue;
			foreach(int ventId in vents) if(ventId < first) first = ventId;
			return first;
		}

		public static string RoomName(SystemTypes id)
		{
			try
			{
				if(TranslationController.InstanceExists) return TranslationController.Instance.GetString(id);
			}
			catch { }
			return id.ToString();
		}

		private void EnsureMap()
		{
			ShipStatus ship = ShipStatus.Instance;
			if(ship == null)
			{
				cachedShip = null;
				rooms.Clear();
				areas.Clear();
				ventsInside.Clear();
				return;
			}
			if(cachedShip != null && cachedShip == ship && rooms.Count > 0) return;

			cachedShip = ship;
			rooms.Clear();
			areas.Clear();
			ventsInside.Clear();
			if(ship.AllRooms == null) return;

			// A room can be made of several areas that share one id
			foreach(PlainShipRoom shipRoom in ship.AllRooms)
			{
				if(shipRoom == null || shipRoom.roomArea == null || shipRoom.RoomId == SystemTypes.Hallway) continue;
				if(!areas.TryGetValue(shipRoom.RoomId, out List<Collider2D> list))
				{
					list = new List<Collider2D>();
					areas[shipRoom.RoomId] = list;
					rooms.Add(shipRoom.RoomId);
				}
				list.Add(shipRoom.roomArea);
			}

			foreach(SystemTypes id in rooms)
			{
				HashSet<int> inside = new HashSet<int>();
				if(ship.AllVents != null)
				{
					foreach(Vent vent in ship.AllVents)
					{
						if(vent != null && IsInRoom(id, vent.transform.position)) inside.Add(vent.Id);
					}
				}
				ventsInside[id] = inside;
			}

			rooms.Sort((a, b) => string.Compare(RoomName(a), RoomName(b), System.StringComparison.OrdinalIgnoreCase));
		}

		private bool IsInRoom(SystemTypes id, Vector2 position)
		{
			if(!areas.TryGetValue(id, out List<Collider2D> list)) return false;
			foreach(Collider2D area in list)
			{
				if(area != null && area.OverlapPoint(position)) return true;
			}
			return false;
		}

		// Nearest vent that is inside the room (wantInside) or outside it. -1 if there is none.
		private int NearestVent(Vector2 from, HashSet<int> roomVents, bool wantInside)
		{
			if(ShipStatus.Instance == null || ShipStatus.Instance.AllVents == null) return -1;
			int best = -1;
			float bestDistance = float.MaxValue;
			foreach(Vent vent in ShipStatus.Instance.AllVents)
			{
				if(vent == null || roomVents.Contains(vent.Id) != wantInside) continue;
				float distance = ((Vector2)vent.transform.position - from).sqrMagnitude;
				if(distance < bestDistance)
				{
					bestDistance = distance;
					best = vent.Id;
				}
			}
			return best;
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			if(PlayerControl.LocalPlayer == null)
			{
				Hydra.notifications.Send("RoomLock", "Room Lock/Block can only be used in a lobby or game.", 10);
				Enabled = false;
				return;
			}

			timeElapsed = 0f;
		}
	}
}
