namespace HydraMenu.features
{
	// Modules that contribute a rich-text line to a player's nametag (role, level, cooldowns...)
	// while enabled. NametagManager composes and applies the result.
	internal interface INametagContributor
	{
		string GetNametagLine(PlayerControl player);
	}
}
