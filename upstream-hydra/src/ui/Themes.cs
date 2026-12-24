using UnityEngine;

namespace HydraMenu.ui
{
	// Menu accent themes.
	//
	// "Solid" is the classic behaviour: the active tab / row / button paint themselves with the
	// colour picked in the Menu tab. "Gradient" slowly blends that colour into a second palette
	// colour, and "Rgb" cycles the whole hue wheel. Everything is driven from one accent colour
	// that Styles rebuilds into a single 1x1 texture, so an animated theme costs one
	// SetPixel/Apply per changed frame instead of a new texture per frame.
	internal static class Themes
	{
		public enum Mode
		{
			Solid,
			Gradient,
			Rgb
		}

		public static Mode Current = Mode.Solid;
		public static Styles.UIColors Secondary = Styles.UIColors.Violet;

		// 0.05 = very slow, 1 = fast
		public static float Speed = 0.25f;

		public static readonly Mode[] Modes = { Mode.Solid, Mode.Gradient, Mode.Rgb };

		public static bool Animated
		{
			get { return Current != Mode.Solid; }
		}

		public static string ModeName(Mode mode)
		{
			switch(mode)
			{
				case Mode.Gradient: return "Gradient";
				case Mode.Rgb: return "RGB cycle";
				default: return "Solid";
			}
		}

		// The accent colour for this frame. Solid themes never touch the clock, so the menu looks
		// exactly like it always did when the theme is off.
		public static Color Accent
		{
			get
			{
				Color primary = Styles.ColorValues[Styles.primaryColor];

				if(Current == Mode.Solid) return primary;

				float speed = Mathf.Clamp(Speed, 0.05f, 1f);
				float time = Time.unscaledTime * speed;

				if(Current == Mode.Gradient)
				{
					Color secondary = Styles.ColorValues[Secondary];

					// PingPong keeps it seamless: it blends forward and then back, so there is no
					// hard jump when the cycle restarts
					return Color.Lerp(primary, secondary, Mathf.PingPong(time * 0.5f, 1f));
				}

				return Color.HSVToRGB(Mathf.Repeat(time * 0.15f, 1f), 0.8f, 1f);
			}
		}

		public static void Next()
		{
			int index = 0;

			for(int i = 0; i < Modes.Length; i++)
			{
				if(Modes[i] == Current) index = i;
			}

			Current = Modes[(index + 1) % Modes.Length];
		}
	}
}
