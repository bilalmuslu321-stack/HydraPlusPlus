using HydraMenu.features;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.esp
{
	// See Vanished Phantoms, ported from Hydralum (MalumMenu MalumESP.SeeVanishedPhantomsCheat):
	// a vanished Phantom is shown to us half see-through with a VANISHED tag over their name.
	// Purely local - nothing is sent. Detection uses shouldAppearInvisible (the game's own flag);
	// revealing shows the cosmetics layer directly, turning it off hands the player back to the
	// game's own invisibility.
	internal class SeeVanishedPhantom : Module, INametagContributor, IUpdatableFeature
	{
		public SeeVanishedPhantom() : base("SeeVanishedPhantom") { }

		private static SeeVanishedPhantom Instance
		{
			get { return ModuleManager.seeVanishedPhantom; }
		}

		private readonly HashSet<byte> revealedPhantoms = new HashSet<byte>();

		public string GetNametagLine(PlayerControl player)
		{
			try
			{
				if(!Instance.Enabled || player == null || player.AmOwner) return "";
				if(!IsVanishedPhantom(player)) return "";

				return "<color=#B58CFF><size=70%>VANISHED</size></color>";
			}
			catch { return ""; }
		}

		private static bool IsVanishedPhantom(PlayerControl p)
		{
			if(p == null || p.Data == null || p.Data.IsDead) return false;
			if(p.shouldAppearInvisible) return true;
			PhantomRole phantom = p.Data.Role != null ? p.Data.Role.TryCast<PhantomRole>() : null;
			return phantom != null && phantom.isInvisible;
		}

		public void OnUpdate()
		{
			if(!Instance.Enabled && revealedPhantoms.Count == 0) return;

			try
			{
				if(PlayerControl.AllPlayerControls == null) return;
				foreach(PlayerControl p in PlayerControl.AllPlayerControls)
				{
					if(p == null || p.AmOwner) continue;

					bool vanished = IsVanishedPhantom(p);
					if(vanished && Instance.Enabled && !p.inVent)
					{
						if(p.cosmetics != null)
						{
							if(!p.cosmetics.Visible) p.cosmetics.Visible = true;
							p.invisibilityAlpha = 0.5f;
							p.cosmetics.SetPhantomRoleAlpha(0.5f);
						}
						revealedPhantoms.Add(p.PlayerId);
					}
					else if(revealedPhantoms.Remove(p.PlayerId) && vanished)
					{
						p.SetInvisibility(true); // hand them back to the game's own invisibility
					}
				}
			}
			catch { }
		}

		protected override void OnDisable()
		{
			try
			{
				foreach(byte playerId in revealedPhantoms)
				{
					PlayerControl p = null;
					foreach(PlayerControl candidate in PlayerControl.AllPlayerControls)
					{
						if(candidate != null && candidate.PlayerId == playerId) { p = candidate; break; }
					}
					if(p != null && IsVanishedPhantom(p)) p.SetInvisibility(true);
				}
			}
			catch { }
			revealedPhantoms.Clear();
		}
	}
}
