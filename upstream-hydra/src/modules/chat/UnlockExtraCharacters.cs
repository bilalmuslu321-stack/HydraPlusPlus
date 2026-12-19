using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace HydraMenu.modules.chat
{
	// Unlock Extra Characters, ported from Hydralum (MalumMenu TextBoxTMPPatches.
	// TextBoxTMP_IsCharAllowed): lets the chat box accept symbols the game normally blocks
	// (still rejecting a few that break text input or trip the anticheat).
	internal class UnlockExtraCharacters : Module
	{
		public UnlockExtraCharacters() : base("UnlockExtraCharacters") { }

		private static UnlockExtraCharacters Instance
		{
			get { return ModuleManager.unlockExtraCharacters; }
		}

		private static int currentCharPos;

		[HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.IsCharAllowed))]
		class IsCharAllowedPatch
		{
			static bool Prefix(TextBoxTMP __instance, ref bool __result)
			{
				// IME composition (CJK input) always allowed
				string compositionString = Input.compositionString;
				if(compositionString.Length > 0)
				{
					__result = true;
					return false;
				}

				// If the user pasted text, read from clipboard; otherwise use typed input
				string input = (UnlockClipboard.isPastingInput ? GUIUtility.systemCopyBuffer : Input.inputString) ?? string.Empty;

				// Allow everything when there is no input to validate
				if(input.Length == 0)
				{
					__result = true;
					return false;
				}

				// Reconstruct the full string being processed by TextBoxTMP.SetText
				string currentText = __instance.text ?? string.Empty;
				int caretPos = Mathf.Clamp(__instance.caretPos, 0, currentText.Length);
				string text = currentText.Insert(caretPos, input);
				if(string.IsNullOrEmpty(text))
				{
					__result = true;
					return false;
				}

				// Track which character of the SetText foreach loop is being checked
				currentCharPos = Mathf.Clamp(currentCharPos, 0, text.Length - 1);
				char currentChar = text[currentCharPos];

				if(currentCharPos >= text.Length - 1)
				{
					currentCharPos = 0; // reset when the loop finishes
				}
				else
				{
					currentCharPos++;
				}

				if(Instance.Enabled)
				{
					// Blocked characters to avoid breaking text input / getting kicked by anticheat
					HashSet<char> blockedSymbols = new() { '\b', '\r', '>', '<', '[' };
					__result = !blockedSymbols.Contains(currentChar);
				}
				else
				{
					// Normal IsCharAllowed logic
					if(__instance.IpMode)
					{
						__result = (currentChar >= '0' && currentChar <= '9') || currentChar == '.';
						return false;
					}

					__result = currentChar == ' ' ||
						(currentChar >= 'A' && currentChar <= 'Z') ||
						(currentChar >= 'a' && currentChar <= 'z') ||
						(currentChar >= '0' && currentChar <= '9') ||
						(currentChar >= 'À' && currentChar <= 'ÿ') ||
						(currentChar >= 'Ѐ' && currentChar <= 'џ') ||
						(currentChar >= '぀' && currentChar <= '㆟') ||
						(currentChar >= 'ⱡ' && currentChar <= '힣') ||
						(__instance.AllowSymbols && TextBoxTMP.SymbolChars.Contains(currentChar)) ||
						(__instance.AllowEmail && TextBoxTMP.EmailChars.Contains(currentChar));
				}

				return false;
			}
		}
	}
}
