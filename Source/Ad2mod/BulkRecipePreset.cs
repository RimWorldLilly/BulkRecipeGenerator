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
        public bool allWorkbenches;
        public List<string> workbenchDefNames = new();
        public List<string> recipeDefNames = new();

        public void ExposeData()
        {
            Scribe_Values.Look(ref name, "name", "새 프리셋");
            Scribe_Values.Look(ref active, "active", true);
            Scribe_Collections.Look(ref multipliers, "multipliers", LookMode.Value);
            Scribe_Collections.Look(ref enabledMultipliers, "enabledMultipliers", LookMode.Value);
            Scribe_Values.Look(ref allWorkbenches, "allWorkbenches", false);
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
                allWorkbenches = allWorkbenches,
                workbenchDefNames = new List<string>(workbenchDefNames ?? new List<string>()),
                recipeDefNames = new List<string>(recipeDefNames ?? new List<string>())
            };
        }
    }
}
