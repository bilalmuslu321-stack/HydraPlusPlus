namespace HydraMenu.modules.troll
{
	// Mushroom Mixup, ported from Hydralum (MalumMenu MalumSabotageCheats.HandleMushMix):
	// triggers the Fungle's MushroomMixup sabotage (everyone's colors/names get scrambled).
	// One-shot: fires when enabled; only works on The Fungle.
	internal class MushroomMixup : Module
	{
		public MushroomMixup() : base("MushroomMixup") { }

		private static MushroomMixup Instance
		{
			get { return ModuleManager.mushroomMixup; }
		}

		protected override void OnEnable()
		{
			base.OnEnable();

			try
			{
				if(ShipStatus.Instance == null || PlayerControl.LocalPlayer == null)
				{
					Hydra.notifications.Send("MushroomMixup", "Mushroom Mixup can only be used inside a game.", 10);
					return;
				}

				byte mapId = (byte)Utilities.GetCurrentMap();
				if(mapId == 5) // MushroomMixup only works on Fungle
				{
					ShipStatus.Instance.RpcUpdateSystem(SystemTypes.MushroomMixupSabotage, 1);
				}
				else
				{
					Hydra.notifications.Send("MushroomMixup", "Mushrooms are not present on this map.", 10);
				}
			}
			catch { }
		}
	}
}
