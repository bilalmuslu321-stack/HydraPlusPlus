using HydraMenu.features;
using UnityEngine;

namespace HydraMenu.modules.troll
{
	// Jail Vent, ported from Hydralum (Hydra JailVentRoutine, as a toggle module with "everyone
	// except yourself" targeting): every Delay seconds, each jailed player is sent to the jail
	// room's vent, wherever they are. Short delays keep them stuck in the vent's jump-out
	// animation. The jail room is rolled once per game (RandomRoom) or fixed to Room.
	internal class JailVent : Module, IUpdatableFeature
	{
		public JailVent() : base("JailVent") { }

		private static JailVent Instance
		{
			get { return ModuleManager.jailVent; }
		}

		// Saved settings (public properties are written to the config)
		public float Delay { get; set; } = 0.5f;
		public bool RandomRoom { get; set; } = true;
		public bool ExcludeSelf { get; set; } = true;

		public const float MinDelay = 0.1f;
		public const float MaxDelay = 5f;

		// Not saved: every map has different rooms
		public SystemTypes room = SystemTypes.Admin;

		// The random room, rolled once per game
		private SystemTypes rolledRoom;
		private ShipStatus rolledShip;
		private readonly System.Random rnd = new System.Random();

		private float timeElapsed;

		public void OnUpdate()
		{
			if(ShipStatus.Instance == null || PlayerControl.AllPlayerControls == null) return;
			// Everyone gets moved for meetings and ejections anyway
			if(MeetingHud.Instance != null || ExileController.Instance != null) return;

			// Fires once per Delay and starts counting again from zero, so a lag spike never
			// fires a backlog
			timeElapsed += Time.deltaTime;
			if(timeElapsed < Mathf.Clamp(Delay, MinDelay, MaxDelay)) return;
			timeElapsed = 0f;

			try
			{
				RoomLock lockModule = ModuleManager.roomLock;
				if(lockModule == null) return;

				int ventId = FirstVentIn(CurrentRoom(lockModule));
				if(ventId < 0) return;

				foreach(PlayerControl player in PlayerControl.AllPlayerControls)
				{
					if(player == null || player.Data == null || player.Data.Disconnected) continue;
					if(ExcludeSelf && player.AmOwner) continue;
					// Moving them mid-ladder or mid-platform on the Airship can leave them stuck
					if(player.onLadder || player.inMovingPlat) continue;

					Teleporter.TeleportToVent(player, ventId);
				}
			}
			catch { }
		}

		// Rooms with a vent, from the RoomLock module's map data
		private System.Collections.Generic.List<SystemTypes> GetVentRooms(RoomLock lockModule)
		{
			System.Collections.Generic.List<SystemTypes> result = new System.Collections.Generic.List<SystemTypes>();
			foreach(SystemTypes id in lockModule.GetRooms())
			{
				if(lockModule.RoomHasVent(id)) result.Add(id);
			}
			return result;
		}

		private int FirstVentIn(SystemTypes id)
		{
			return ModuleManager.roomLock != null ? ModuleManager.roomLock.FirstVentIn(id) : -1;
		}

		// The room players are jailed in right now (the rolled one in Random mode)
		private SystemTypes CurrentRoom(RoomLock lockModule)
		{
			if(!RandomRoom)
			{
				// A room picked on another map (or never picked) falls back to the first room with a vent
				if(!lockModule.RoomHasVent(room))
				{
					var rooms = GetVentRooms(lockModule);
					if(rooms.Count > 0) room = rooms[0];
				}
				return room;
			}

			if(rolledShip == null || rolledShip != ShipStatus.Instance)
			{
				var rooms = GetVentRooms(lockModule);
				if(rooms.Count == 0) return room;
				rolledRoom = rooms[rnd.Next(rooms.Count)];
				rolledShip = ShipStatus.Instance;
			}
			return rolledRoom;
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			if(PlayerControl.LocalPlayer == null || ShipStatus.Instance == null)
			{
				Hydra.notifications.Send("JailVent", "Jail Vent can only be used once the game has started.", 10);
				Enabled = false;
				return;
			}

			// Fires right away instead of waiting out the first delay
			timeElapsed = float.MaxValue;
		}
	}
}
