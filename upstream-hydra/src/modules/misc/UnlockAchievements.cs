using AmongUs.GameOptions;
using System;

namespace HydraMenu.modules.misc
{
	// Unlock All Achievements, ported from Hydralum (MalumMenu AchievementUnlocker): walks every
	// achievement key, makes sure it counts for both Normal and Hide-n-Seek (so mode-gated
	// achievements unlock), then writes the unlock to the EOS stats backend. Requires being
	// logged in. One-shot: fires when enabled.
	internal class UnlockAchievements : Module
	{
		public UnlockAchievements() : base("UnlockAchievements") { }

		private static UnlockAchievements Instance
		{
			get { return ModuleManager.unlockAchievements; }
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			try
			{
				AchievementManager manager = AchievementManager.Instance;
				if(manager == null)
				{
					Hydra.notifications.Send("UnlockAchievements", "Unavailable (you must be logged in).", 10);
					return;
				}

				var map = AchievementManager.AchievementGameModeKey;
				if(map == null)
				{
					Hydra.notifications.Send("UnlockAchievements", "Achievement list unavailable.", 10);
					return;
				}

				int count = 0;
				foreach(var key in map.Keys)
				{
					try
					{
						var modes = map[key];
						if(modes != null)
						{
							if(!modes.Contains(GameModes.Normal)) modes.Add(GameModes.Normal);
							if(!modes.Contains(GameModes.HideNSeek)) modes.Add(GameModes.HideNSeek);
						}
						manager.UnlockAchievement(key);
						count++;
					}
					catch { }
				}

				Hydra.notifications.Send("UnlockAchievements", $"Unlocked {count} achievements.", 10);
			}
			catch(Exception e)
			{
				Hydra.notifications.Send("UnlockAchievements", $"Failed: {e.Message}", 10);
			}
		}
	}
}
