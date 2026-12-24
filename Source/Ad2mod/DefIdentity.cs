using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Ad2mod
{
    internal static class DefIdentity
    {
        private const string Separator = "::";

        public static string GetKey(Def def)
        {
            if (def == null)
                return string.Empty;

            string packageId = def.modContentPack != null &&
                !string.IsNullOrWhiteSpace(def.modContentPack.PackageId)
                ? def.modContentPack.PackageId
                : "unknown";

            return packageId + Separator + def.defName;
        }

        public static bool Matches(List<string> savedKeys, Def def)
        {
            if (savedKeys == null || def == null)
                return false;

            // The defName-only check keeps older settings readable.
            return savedKeys.Contains(GetKey(def)) || savedKeys.Contains(def.defName);
        }

        public static void MigrateLegacyKeys(HashSet<string> selected, IEnumerable<Def> loadedDefs)
        {
            if (selected == null || loadedDefs == null)
                return;

            List<Def> defs = loadedDefs.Where(def => def != null).ToList();
            List<string> legacyKeys = selected
                .Where(key => !string.IsNullOrEmpty(key) && !key.Contains(Separator))
                .ToList();

            foreach (string legacyKey in legacyKeys)
            {
                List<Def> matches = defs
                    .Where(def => string.Equals(def.defName, legacyKey, StringComparison.Ordinal))
                    .ToList();

                if (matches.Count == 0)
                    continue;

                selected.Remove(legacyKey);
                foreach (Def def in matches)
                    selected.Add(GetKey(def));
            }
        }
    }
}
