namespace HydraMenu.features
{
	// Features that need per-frame logic while enabled. ModuleManager::Update calls OnUpdate
	// for every enabled module implementing this, mirroring Malum's per-frame cheat ticks.
	internal interface IUpdatableFeature
	{
		void OnUpdate();
	}
}
