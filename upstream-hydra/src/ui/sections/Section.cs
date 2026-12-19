using UnityEngine;

namespace HydraMenu.ui.sections
{
	internal abstract class Section
	{
		public readonly string name;
		public Vector2 scrollVector;

		protected Section(string name)
		{
			this.name = name;
		}

		// Sections that must not show up in the tab list until they are unlocked
		public virtual bool Hidden { get { return false; } }

		public virtual void HandleSubsectionMove(int offset) { }

		public abstract void Render();
	}
}