namespace HydraMenu.modules.roles
{
	// Ported from Hydralum (MalumMenu RoleBehaviourPatches, gaIgnoreImpostors): the Guardian Angel
	// never picks an impostor as protect target. The target-selection patch itself lives in
	// InfiniteProtectRange, which honours this module's state as well.
	internal class IgnoreImpostorTargets : Module
	{
		public IgnoreImpostorTargets() : base("IgnoreImpostorTargets") { }
	}
}
