using HydraMenu.features;
using HydraMenu.modules;
using UnityEngine;

namespace HydraMenu.ui
{
	// Dispatches overlay drawing to every enabled module that implements IEspFeature.
	// Kept separate from PlayerEsp so the original marker ESP keeps its PlusSettings gate.
	internal static class EspRenderer
	{
		public static void Render()
		{
			if(Event.current.type != EventType.Repaint) return;
			if(Hydra.modules == null || Hydra.modules.moduleList == null) return;

			foreach(Module module in Hydra.modules.moduleList)
			{
				if(!module.Enabled || module is not IEspFeature espFeature) continue;

				espFeature.RenderEsp();
			}

			NametagManager.Render();
		}
	}
}
