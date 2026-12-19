using HarmonyLib;
using UnityEngine;

namespace HydraMenu.modules.chat
{
	// Unlock Clipboard, ported from Hydralum (MalumMenu TextBoxTMPPatches.TextBoxTMP_Update):
	// Ctrl+C / Ctrl+V / Ctrl+X copy, paste and cut between the chat box and the system clipboard.
	internal class UnlockClipboard : Module
	{
		public UnlockClipboard() : base("UnlockClipboard") { }

		private static UnlockClipboard Instance
		{
			get { return ModuleManager.unlockClipboard; }
		}

		// Read by UnlockExtraCharacters so pasted text is validated against the clipboard
		internal static bool isPastingInput;

		[HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.Update))]
		class TextBoxUpdatePatch
		{
			static void Postfix(TextBoxTMP __instance)
			{
				if(!Instance.Enabled || !__instance.hasFocus) return;

				if(!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)) return;

				if(Input.GetKeyDown(KeyCode.C))
				{
					GUIUtility.systemCopyBuffer = __instance.text;
				}

				if(Input.GetKeyDown(KeyCode.V))
				{
					isPastingInput = true;
					__instance.SetText(__instance.text + GUIUtility.systemCopyBuffer);
					isPastingInput = false;
				}

				if(Input.GetKeyDown(KeyCode.X))
				{
					GUIUtility.systemCopyBuffer = __instance.text;
					__instance.SetText("");
				}
			}
		}
	}
}
