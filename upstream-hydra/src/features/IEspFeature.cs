namespace HydraMenu.features
{
	// Features that draw their own screen overlay from OnGUI. EspRenderer calls RenderEsp
	// for every enabled module implementing this during the repaint event only.
	internal interface IEspFeature
	{
		void RenderEsp();
	}
}
