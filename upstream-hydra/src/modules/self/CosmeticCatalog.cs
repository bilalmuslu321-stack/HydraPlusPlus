using System;
using System.Collections.Generic;

namespace HydraMenu.modules.self
{
	// Every cosmetic product id the game knows about, sorted, so the Cosmetics tab can offer a
	// slider instead of a free-text box.
	//
	// The lists are built lazily: HatManager is not ready when the static ModuleManager fields
	// are created, and the item data changes when a new cosmetic pack is released, so nothing is
	// cached across rounds.
	internal static class CosmeticCatalog
	{
		private static List<string> hats;
		private static List<string> visors;
		private static List<string> skins;
		private static List<string> pets;
		private static List<string> nameplates;

		public static List<string> Hats { get { if(hats == null) hats = BuildHats(); return hats; } }
		public static List<string> Visors { get { if(visors == null) visors = BuildVisors(); return visors; } }
		public static List<string> Skins { get { if(skins == null) skins = BuildSkins(); return skins; } }
		public static List<string> Pets { get { if(pets == null) pets = BuildPets(); return pets; } }
		public static List<string> Nameplates { get { if(nameplates == null) nameplates = BuildNameplates(); return nameplates; } }

		// Clear the cache (used by the "Refresh item list" button)
		public static void Invalidate()
		{
			hats = null;
			visors = null;
			skins = null;
			pets = null;
			nameplates = null;
		}

		// The "nothing equipped" item of a list. The vanilla ids are hat_NoHat, visor_EmptyVisor,
		// skin_None, pet_EmptyPet and nameplate_NoPlate, but they are looked up by marker instead
		// of being hardcoded, so an update that renames them does not break the buttons.
		public static string NoHat { get { return FindLike(Hats, "NoHat"); } }
		public static string NoVisor { get { return FindLike(Visors, "EmptyVisor"); } }
		public static string NoSkin { get { return FindLike(Skins, "None"); } }
		public static string NoPet { get { return FindLike(Pets, "EmptyPet"); } }
		public static string NoNameplate { get { return FindLike(Nameplates, "NoPlate"); } }

		// Search: product ids contain the cosmetic name (hat_partyHat, pet_Bedcrab, ...), so a
		// plain case-insensitive substring match is enough.
		public static List<string> Filter(List<string> ids, string query)
		{
			if(ids == null || ids.Count == 0) return ids;
			if(string.IsNullOrEmpty(query) || query.Trim().Length == 0) return ids;

			string needle = query.Trim();
			List<string> matches = new List<string>();

			foreach(string id in ids)
			{
				if(string.IsNullOrEmpty(id)) continue;

				// "party hat", "partyHat" and "party_hat" all find hat_partyHat
				string readable = id.Replace('_', ' ');

				if(id.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0
					|| readable.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0) matches.Add(id);
			}

			return matches;
		}

		public static string FindLike(List<string> ids, string marker)
		{
			if(ids == null) return "";

			foreach(string id in ids)
			{
				if(!string.IsNullOrEmpty(id) && id.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0) return id;
			}

			return "";
		}

		private static string At(List<string> ids, int index)
		{
			if(ids == null || ids.Count == 0) return "";
			if(index < 0 || index >= ids.Count) index = 0;

			return ids[index];
		}

		public static string HatAt(int index) { return At(Hats, index); }
		public static string VisorAt(int index) { return At(Visors, index); }
		public static string SkinAt(int index) { return At(Skins, index); }
		public static string PetAt(int index) { return At(Pets, index); }
		public static string NameplateAt(int index) { return At(Nameplates, index); }

		private static void Add(List<string> ids, string id)
		{
			if(string.IsNullOrEmpty(id)) return;
			if(ids.Contains(id)) return;

			ids.Add(id);
		}

		private static List<string> BuildHats()
		{
			List<string> ids = new List<string>();

			try
			{
				Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<HatData> all = HatManager.Instance.allHats;

				if(all != null) foreach(HatData hat in all) if(hat != null) Add(ids, hat.ProductId);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] hat list failed: {exception.Message}");
			}

			ids.Sort(StringComparer.OrdinalIgnoreCase);

			return ids;
		}

		private static List<string> BuildVisors()
		{
			List<string> ids = new List<string>();

			try
			{
				Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<VisorData> all = HatManager.Instance.allVisors;

				if(all != null) foreach(VisorData visor in all) if(visor != null) Add(ids, visor.ProductId);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] visor list failed: {exception.Message}");
			}

			ids.Sort(StringComparer.OrdinalIgnoreCase);

			return ids;
		}

		private static List<string> BuildSkins()
		{
			List<string> ids = new List<string>();

			try
			{
				Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<SkinData> all = HatManager.Instance.allSkins;

				if(all != null) foreach(SkinData skin in all) if(skin != null) Add(ids, skin.ProductId);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] skin list failed: {exception.Message}");
			}

			ids.Sort(StringComparer.OrdinalIgnoreCase);

			return ids;
		}

		private static List<string> BuildPets()
		{
			List<string> ids = new List<string>();

			try
			{
				Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<PetData> all = HatManager.Instance.allPets;

				if(all != null) foreach(PetData pet in all) if(pet != null) Add(ids, pet.ProductId);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] pet list failed: {exception.Message}");
			}

			ids.Sort(StringComparer.OrdinalIgnoreCase);

			return ids;
		}

		private static List<string> BuildNameplates()
		{
			List<string> ids = new List<string>();

			try
			{
				Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NamePlateData> all = HatManager.Instance.allNamePlates;

				if(all != null) foreach(NamePlateData plate in all) if(plate != null) Add(ids, plate.ProductId);
			}
			catch(Exception exception)
			{
				Hydra.Log?.LogWarning($"[Cosmetics] nameplate list failed: {exception.Message}");
			}

			ids.Sort(StringComparer.OrdinalIgnoreCase);

			return ids;
		}
	}
}
