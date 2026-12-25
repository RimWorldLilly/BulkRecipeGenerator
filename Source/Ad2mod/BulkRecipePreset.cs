using System.Collections.Generic;
using Verse;

namespace Ad2mod
{
    public class BulkRecipePreset : IExposable
    {
        public string name = "새 프리셋";
        public bool active = true;
        public List<int> multipliers = new() { 5, 10, 25, 50 };
        public List<int> enabledMultipliers = new() { 5, 10, 25, 50 };
        public bool allRecipes;
        public bool recipeScopeInitialized;
        public bool allWorkbenches;
        public bool restrictToSelectedWorkbenches;
        public List<string> workbenchDefNames = new();
        public List<string> recipeDefNames = new();

        public void ExposeData()
        {
            Scribe_Values.Look(ref name, "name", "새 프리셋");
            Scribe_Values.Look(ref active, "active", true);
            Scribe_Collections.Look(ref multipliers, "multipliers", LookMode.Value);
            Scribe_Collections.Look(ref enabledMultipliers, "enabledMultipliers", LookMode.Value);
            Scribe_Values.Look(ref allRecipes, "allRecipes");
            Scribe_Values.Look(ref recipeScopeInitialized, "recipeScopeInitialized");
            Scribe_Values.Look(ref allWorkbenches, "allWorkbenches", false);
            Scribe_Values.Look(ref restrictToSelectedWorkbenches, "restrictToSelectedWorkbenches");
            Scribe_Collections.Look(ref workbenchDefNames, "workbenchDefNames", LookMode.Value);
            Scribe_Collections.Look(ref recipeDefNames, "recipeDefNames", LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (string.IsNullOrWhiteSpace(name))
                    name = "새 프리셋";
                multipliers ??= new List<int> { 5, 10, 25, 50 };
                enabledMultipliers ??= new List<int>();
                workbenchDefNames ??= new List<string>();
                recipeDefNames ??= new List<string>();

                if (!recipeScopeInitialized)
                {
                    // Older presets used an empty recipe list to mean all recipes.
                    allRecipes = recipeDefNames.Count == 0;
                    recipeScopeInitialized = true;

                    // Preserve the old effective behavior when no workbench was saved.
                    if (!allWorkbenches && workbenchDefNames.Count == 0)
                    {
                        if (recipeDefNames.Count > 0)
                            allWorkbenches = true;
                        else
                            restrictToSelectedWorkbenches = true;
                    }
                }
            }
        }

        public BulkRecipePreset Copy()
        {
            return new BulkRecipePreset
            {
                name = name + " " + "BRG.copySuffix".Translate().ToString(),
                active = active,
                multipliers = new List<int>(multipliers ?? new List<int>()),
                enabledMultipliers = new List<int>(enabledMultipliers ?? new List<int>()),
                allRecipes = allRecipes,
                recipeScopeInitialized = true,
                allWorkbenches = allWorkbenches,
                restrictToSelectedWorkbenches = restrictToSelectedWorkbenches,
                workbenchDefNames = new List<string>(workbenchDefNames ?? new List<string>()),
                recipeDefNames = new List<string>(recipeDefNames ?? new List<string>())
            };
        }
    }
}
