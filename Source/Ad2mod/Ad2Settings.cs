using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Ad2mod
{
    public class Ad2Settings : ModSettings
    {
        public List<BulkRecipePreset> presets = new();

        public bool MakeBulkForQuality = true;
        public int MaxTimeCutoff = 120;
        public int MaximumMultiplier = 1000000;
        public bool UseMaxTimeCutoff = true;
        public bool UseRightClickMenu = true;
        public bool UseSameQualityForAll;
        public bool VerboseLogging;
        public bool CopySourceBillSettings;

        // Read-only migration inputs for settings written before preset support.
        private List<int> legacyMultipliers = new() { 5, 10, 25, 50 };
        private List<int> legacyEnabledMultipliers = new() { 5, 10, 25, 50 };

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Scribe_Collections.Look(ref legacyMultipliers, "multipliers", LookMode.Value);
                Scribe_Collections.Look(ref legacyEnabledMultipliers, "enabledMultipliers", LookMode.Value);
            }

            Scribe_Collections.Look(ref presets, "presets", LookMode.Deep);
            Scribe_Values.Look(ref MakeBulkForQuality, "makeBulkForQuality", true);
            Scribe_Values.Look(ref MaxTimeCutoff, "maxtimecutoff", 120);
            Scribe_Values.Look(ref MaximumMultiplier, "maximumMultiplier", 1000000);
            Scribe_Values.Look(ref UseMaxTimeCutoff, "useMaxTimeCutoff", true);
            Scribe_Values.Look(ref VerboseLogging, "verboseLogging");
            Scribe_Values.Look(ref UseRightClickMenu, "useRightClickMenu", true);
            Scribe_Values.Look(ref UseSameQualityForAll, "useSameQualityForAll");
            Scribe_Values.Look(ref CopySourceBillSettings, "copySourceBillSettings", false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (presets == null || presets.Count == 0)
                {
                    List<int> factors = NormalizeFactors(legacyMultipliers ?? new List<int> { 5, 10, 25, 50 });
                    List<int> enabled = (legacyEnabledMultipliers ?? new List<int>(factors))
                        .Where(factors.Contains)
                        .Distinct()
                        .OrderBy(x => x)
                        .ToList();

                    presets = new List<BulkRecipePreset>
                    {
                        new BulkRecipePreset
                        {
                            name = "기본 프리셋",
                            active = true,
                            multipliers = factors,
                            enabledMultipliers = enabled,
                            allRecipes = true,
                            recipeScopeInitialized = true,
                            allWorkbenches = true
                        }
                    };
                }

                EnsureValid();
            }

            base.ExposeData();
        }

        public void EnsureValid()
        {
            MaximumMultiplier = Math.Clamp(MaximumMultiplier, 2, 1000000);
            presets ??= new List<BulkRecipePreset>();
            presets.RemoveAll(preset => preset == null);

            if (presets.Count == 0)
            {
                presets.Add(new BulkRecipePreset
                {
                    name = "기본 프리셋",
                    active = true,
                    multipliers = new List<int> { 5, 10, 25, 50 },
                    enabledMultipliers = new List<int> { 5, 10, 25, 50 },
                    allRecipes = true,
                    recipeScopeInitialized = true,
                    allWorkbenches = true
                });
            }

            foreach (BulkRecipePreset preset in presets)
            {
                if (string.IsNullOrWhiteSpace(preset.name))
                    preset.name = "새 프리셋";

                preset.multipliers = NormalizeFactors(preset.multipliers);
                preset.enabledMultipliers ??= new List<int>();
                preset.enabledMultipliers = preset.enabledMultipliers
                    .Where(preset.multipliers.Contains)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                preset.workbenchDefNames ??= new List<string>();
                preset.recipeDefNames ??= new List<string>();
                preset.workbenchDefNames = preset.workbenchDefNames
                    .Where(key => !string.IsNullOrWhiteSpace(key))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                preset.recipeDefNames = preset.recipeDefNames
                    .Where(key => !string.IsNullOrWhiteSpace(key))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            MaxTimeCutoff = Math.Max(0, MaxTimeCutoff);
        }

        private List<int> NormalizeFactors(List<int> values)
        {
            values ??= new List<int>();
            return values
                .Where(factor => factor >= 2 && factor <= MaximumMultiplier)
                .Distinct()
                .OrderBy(factor => factor)
                .ToList();
        }

        public bool AddMultiplier(BulkRecipePreset preset, int factor)
        {
            if (preset == null || factor < 2 || factor > MaximumMultiplier)
                return false;

            preset.multipliers ??= new List<int>();
            preset.enabledMultipliers ??= new List<int>();
            if (preset.multipliers.Contains(factor))
                return false;

            preset.multipliers.Add(factor);
            preset.multipliers.Sort();
            preset.enabledMultipliers.Add(factor);
            preset.enabledMultipliers.Sort();
            return true;
        }

        public void RemoveMultiplier(BulkRecipePreset preset, int factor)
        {
            if (preset == null)
                return;

            preset.multipliers?.Remove(factor);
            preset.enabledMultipliers?.Remove(factor);
        }

        public Dictionary<int, HashSet<ThingDef>> GetApplicableTargets(RecipeDef recipe)
        {
            Dictionary<int, HashSet<ThingDef>> result = new Dictionary<int, HashSet<ThingDef>>();
            if (recipe == null || presets == null || presets.Count == 0)
                return result;

            List<ThingDef> allUsers = recipe.AllRecipeUsers?
                .Where(user => user != null && user.IsWorkTable)
                .Distinct()
                .ToList() ?? new List<ThingDef>();

            if (allUsers.Count == 0)
                return result;

            foreach (BulkRecipePreset preset in presets)
            {
                if (preset == null || !preset.active)
                    continue;

                bool hasRecipeFilter = !preset.allRecipes;
                if (hasRecipeFilter &&
                    (preset.recipeDefNames == null ||
                     preset.recipeDefNames.Count == 0 ||
                     !DefIdentity.Matches(preset.recipeDefNames, recipe)))
                    continue;

                bool hasWorkbenchFilter = !preset.allWorkbenches &&
                    preset.workbenchDefNames != null &&
                    preset.workbenchDefNames.Count > 0;

                if (!preset.allWorkbenches && !hasWorkbenchFilter &&
                    preset.restrictToSelectedWorkbenches)
                    continue;

                if (!hasRecipeFilter && !preset.allWorkbenches && !hasWorkbenchFilter)
                    continue;

                IEnumerable<ThingDef> targetUsers = hasWorkbenchFilter
                    ? allUsers.Where(user => DefIdentity.Matches(preset.workbenchDefNames, user))
                    : allUsers;

                List<ThingDef> matchedUsers = targetUsers.Distinct().ToList();
                if (matchedUsers.Count == 0)
                    continue;

                foreach (int factor in preset.enabledMultipliers ?? new List<int>())
                {
                    if (factor < 2 || factor > MaximumMultiplier ||
                        preset.multipliers == null || !preset.multipliers.Contains(factor))
                        continue;

                    if (!result.TryGetValue(factor, out HashSet<ThingDef> users))
                    {
                        users = new HashSet<ThingDef>();
                        result.Add(factor, users);
                    }

                    foreach (ThingDef user in matchedUsers)
                        users.Add(user);
                }
            }

            return result;
        }
    }
}
