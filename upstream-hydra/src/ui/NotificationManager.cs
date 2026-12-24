using System;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.ui
{
	// Where the toasts stack from. The game's own notifications are fixed, so this only moves
	// the mod's boxes out of the way of whatever HUD the user has on that side.
	internal enum ToastAlignment
	{
		BottomRight,
		BottomLeft,
		TopRight,
		TopLeft
	}

	internal class NotificationManager : MonoBehaviour
	{
		private readonly List<Notification> notifications = new List<Notification>();
		public bool DisableNotifications { get; set; } = false;

		public static ToastAlignment Alignment { get; set; } = ToastAlignment.BottomRight;

		// 0 = as many as fit on the screen height
		public static int MaxOnScreen { get; set; } = 0;

		public static Vector2 BoxSize
		{
			get { return new Vector2(325, 90) * MainUI.scale; }
		}

		public static Vector2 BoxHeaderSize
		{
			get { return new Vector2(BoxSize.x, 17 * MainUI.scale); }
		}

		public static Vector2 BoxContentPadding
		{
			get { return new Vector2(10, 0) * MainUI.scale; }
		}

		public static Vector2 BoxContentSize
		{
			get { return new Vector2(BoxSize.x - BoxContentPadding.x, BoxSize.y - BoxHeaderSize.y - BoxSliderSize.y); }
		}

		public static Vector2 BoxSliderSize
		{
			get { return new Vector2(BoxSize.x, 20 * MainUI.scale); }
		}

		public void Update()
		{
			int notificationCount = Math.Min(GetMaxNotifications(), notifications.Count);

			for(int i = 0; i < notificationCount; i++)
			{
				Notification notification = notifications[i];
				notification.lifetime += Time.deltaTime;

				if(notification.HasExpired)
				{
					notifications.RemoveAt(i);

					// Since we removed an element from the notifications list, we have to decrement both the current notification index
					// and the max notifications to avoid errors from accessing outside the list length
					i--;
					notificationCount--;
					continue;
				}
			}
		}

		public void OnGUI()
		{
			if(DisableNotifications) return;

			int notificationCount = Math.Min(GetMaxNotifications(), notifications.Count);

			for(byte i = 0; i < notificationCount; i++)
			{
				RenderNotification(i, notifications[i]);
			}
		}

		private void RenderNotification(byte position, Notification notification)
		{
			bool left = Alignment == ToastAlignment.BottomLeft || Alignment == ToastAlignment.TopLeft;

			float boxX = left ? 0f : Screen.width - BoxSize.x;
			float boxY = Alignment == ToastAlignment.BottomRight || Alignment == ToastAlignment.BottomLeft
				? Screen.height - (int)(BoxSize.y * (position + 1))
				: (int)(BoxSize.y * position);

			GUI.Box(new Rect(boxX, boxY, BoxSize.x, BoxSize.y), notification.title);

			GUI.Label(new Rect(boxX + BoxContentPadding.x, boxY + BoxHeaderSize.y, BoxContentSize.x, BoxContentSize.y), notification.message);

			GUI.HorizontalSlider(new Rect(boxX, boxY + BoxHeaderSize.y + BoxContentSize.y, BoxSize.x, BoxSize.y), notification.ttl - notification.lifetime, 0, notification.ttl);
		}

		public int GetMaxNotifications()
		{
			if(MaxOnScreen > 0) return Mathf.Clamp(MaxOnScreen, 1, 12);

			return Screen.height / 2 / (int)BoxSize.y;
		}

		// The time to live value for a notification should be five seconds if it is a success message, and ten seconds if it is a failure message
		public void Send(string title, string message, float ttl = 10)
		{
			Hydra.Log.LogMessage($"[Notification] [{title}] {message}");

			if(DisableNotifications) return;

			Notification notification = new Notification(title, message, ttl);
			notifications.Add(notification);
		}

		public void ClearNotifications()
		{
			notifications.Clear();
		}
	}
}