using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Ad2mod
{
    internal class DefSelectionWindow : Window
    {
        private sealed class ModGroup
        {
            public string key;
            public string label;
            public readonly List<Def> defs = new();
        }

        private sealed class CategoryEntry
        {
            public string key;
            public string label;
            public int depth;
            public ThingCategoryDef category;
            public readonly List<CategoryEntry> children = new();
            public readonly HashSet<RecipeDef> recipes = new();
        }

        private const string NoCategoryKey = "__brg_no_category__";

        private readonly BulkRecipePreset preset;
        private readonly bool recipes;
        private readonly Ad2Mod mod;
        private readonly List<ModGroup> groups;
        private readonly List<CategoryEntry> categories;
        private readonly HashSet<string> selected;
        private readonly HashSet<string> collapsed = new();
        private readonly HashSet<string> collapsedCategories = new();

        private Vector2 modScrollPosition;
        private Vector2 categoryScrollPosition;
        private Vector2 listScrollPosition;
        private string selectedModKey;
        private string selectedCategoryKey;
        private string search = string.Empty;

        // 0 = all, 1 = selected, 2 = unselected
        private int selectionFilter;

        public override Vector2 InitialSize => recipes
            ? new Vector2(1220f, 700f)
            : new Vector2(850f, 700f);

        public DefSelectionWindow(BulkRecipePreset preset, bool recipes, Ad2Mod mod)
        {
            this.preset = preset;
            this.recipes = recipes;
            this.mod = mod;
            selected = new HashSet<string>(recipes
                ? preset.recipeDefNames
                : preset.workbenchDefNames);

            groups = BuildGroups();
            categories = recipes ? BuildCategories() : new List<CategoryEntry>();

            // Expand old defName-only entries without collapsing same-named Defs from different mods.
            IEnumerable<Def> availableDefs = groups.SelectMany(group => group.defs);
            DefIdentity.MigrateLegacyKeys(selected, availableDefs);

            // Remove saved keys that no longer belong to the supported selector candidates.
            // This covers legacy non-workbench entries and recipes that cannot produce bulk variants.
            HashSet<string> validDefKeys = new HashSet<string>(
                availableDefs.Select(def => DefIdentity.GetKey(def)),
                StringComparer.Ordinal);
            selected.IntersectWith(validDefKeys);

            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            draggable = true;
        }

        private List<ModGroup> BuildGroups()
        {
            IEnumerable<Def> defs = recipes
                ? DefDatabase<RecipeDef>.AllDefsListForReading
                    .Where(Ad2.IsEligibleSourceRecipe)
                    .Cast<Def>()
                : DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(def => def.IsWorkTable &&
                        def.AllRecipes != null &&
                        def.AllRecipes.Count > 0)
                    .Cast<Def>();

            return defs
                .GroupBy(def => def.modContentPack != null
                    ? def.modContentPack.PackageId
                    : "unknown")
                .Select(group =>
                {
                    ModGroup result = new ModGroup
                    {
                        key = group.Key,
                        label = group.First().modContentPack != null
                            ? group.First().modContentPack.Name
                            : "Unknown"
                    };
                    result.defs.AddRange(group
                        .OrderBy(def => def.LabelCap.ToString())
                        .ThenBy(def => def.defName));
                    return result;
                })
                .OrderBy(group => group.label, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private List<CategoryEntry> BuildCategories()
        {
            Dictionary<string, CategoryEntry> byCategory = new();
            HashSet<RecipeDef> uncategorizedRecipes = new();

            foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
            {
                if (!Ad2.IsEligibleSourceRecipe(recipe))
                    continue;

                HashSet<string> recipeCategoryKeys = new();

                if (recipe.products != null)
                {
                    foreach (ThingDefCountClass product in recipe.products)
                    {
                        if (product?.thingDef?.thingCategories == null)
                            continue;

                        foreach (ThingCategoryDef directCategory in product.thingDef.thingCategories)
                        {
                            // Include category ancestors so selecting a parent includes child categories.
                            for (ThingCategoryDef category = directCategory;
                                category != null && category != ThingCategoryDefOf.Root;
                                category = category.parent)
                            {
                                string key = DefIdentity.GetKey(category);
                                if (!byCategory.TryGetValue(key, out CategoryEntry entry))
                                {
                                    entry = new CategoryEntry
                                    {
                                        key = key,
                                        label = category.LabelCap.ToString(),
                                        category = category
                                    };
                                    byCategory.Add(key, entry);
                                }

                                entry.recipes.Add(recipe);
                                recipeCategoryKeys.Add(key);
                            }
                        }
                    }
                }

                if (recipeCategoryKeys.Count == 0)
                    uncategorizedRecipes.Add(recipe);
            }

            List<CategoryEntry> result = new();
            HashSet<string> added = new();

            void AddCategory(CategoryEntry entry, int depth)
            {
                if (entry == null || !added.Add(entry.key))
                    return;

                entry.depth = depth;
                result.Add(entry);

                List<CategoryEntry> children = byCategory.Values
                    .Where(candidate => candidate.category.parent == entry.category)
                    .OrderBy(candidate => candidate.label, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                entry.children.AddRange(children);
                foreach (CategoryEntry child in children)
                    AddCategory(child, depth + 1);
            }

            foreach (CategoryEntry rootChild in byCategory.Values
                .Where(entry => entry.category.parent == ThingCategoryDefOf.Root ||
                    entry.category.parent == null)
                .OrderBy(entry => entry.label, StringComparer.OrdinalIgnoreCase))
            {
                AddCategory(rootChild, 0);
            }

            // Keep modded category chains visible even if their parent chain is not rooted in vanilla categories.
            foreach (CategoryEntry remaining in byCategory.Values
                .Where(entry => !added.Contains(entry.key))
                .OrderBy(entry => entry.label, StringComparer.OrdinalIgnoreCase))
            {
                AddCategory(remaining, 0);
            }

            if (uncategorizedRecipes.Count > 0)
            {
                CategoryEntry uncategorized = new CategoryEntry
                {
                    key = NoCategoryKey,
                    label = "BRG.noCategory".Translate().ToString()
                };
                foreach (RecipeDef recipe in uncategorizedRecipes)
                    uncategorized.recipes.Add(recipe);
                result.Add(uncategorized);
            }

            return result;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 32f),
                recipes
                    ? "BRG.recipeSelector".Translate()
                    : "BRG.workbenchSelector".Translate());
            Text.Font = GameFont.Small;

            float contentX;
            if (recipes)
            {
                const float modColumnWidth = 220f;
                const float categoryColumnWidth = 250f;
                const float columnGap = 12f;
                float columnHeight = inRect.height - 82f;

                DrawModColumn(new Rect(0f, 38f, modColumnWidth, columnHeight));
                DrawCategoryColumn(new Rect(modColumnWidth + columnGap, 38f,
                    categoryColumnWidth, columnHeight));

                contentX = modColumnWidth + columnGap + categoryColumnWidth + columnGap;
            }
            else
            {
                float modColumnWidth = Mathf.Clamp(inRect.width * 0.27f, 190f, 235f);
                DrawModColumn(new Rect(0f, 38f, modColumnWidth, inRect.height - 82f));
                contentX = modColumnWidth + 12f;
            }

            float contentWidth = inRect.width - contentX;
            Widgets.Label(new Rect(contentX, 38f, 58f, 28f), "BRG.search".Translate());
            string updatedSearch = Widgets.TextField(
                new Rect(contentX + 62f, 38f, contentWidth - 70f, 28f),
                search ?? string.Empty);
            if (!string.Equals(updatedSearch, search, StringComparison.Ordinal))
                listScrollPosition = Vector2.zero;
            search = updatedSearch;

            string[] filterLabels =
            {
                "BRG.filterAll".Translate(),
                "BRG.filterSelected".Translate(),
                "BRG.filterUnselected".Translate()
            };

            const float filterGap = 6f;
            float filterWidth = (contentWidth - filterGap * 2f) / 3f;
            for (int index = 0; index < filterLabels.Length; index++)
            {
                Rect filterRect = new Rect(
                    contentX + index * (filterWidth + filterGap),
                    70f,
                    filterWidth,
                    28f);

                if (selectionFilter == index)
                    Widgets.DrawHighlightSelected(filterRect);

                if (Widgets.ButtonText(filterRect, filterLabels[index]) &&
                    selectionFilter != index)
                {
                    selectionFilter = index;
                    listScrollPosition = Vector2.zero;
                }
            }

            List<(ModGroup group, List<Def> defs)> visible = BuildVisibleGroups();
            int visibleDefCount = visible.Sum(item => item.defs.Count);
            const float visibleActionGap = 6f;
            float visibleActionWidth = (contentWidth - visibleActionGap) / 2f;

            if (Widgets.ButtonText(
                new Rect(contentX, 102f, visibleActionWidth, 28f),
                "BRG.selectVisible".Translate(visibleDefCount)))
            {
                foreach (var item in visible)
                {
                    foreach (Def def in item.defs)
                        selected.Add(DefIdentity.GetKey(def));
                }
                listScrollPosition = Vector2.zero;
            }

            if (Widgets.ButtonText(
                new Rect(contentX + visibleActionWidth + visibleActionGap, 102f,
                    visibleActionWidth, 28f),
                "BRG.clearVisible".Translate(visibleDefCount)))
            {
                foreach (var item in visible)
                {
                    foreach (Def def in item.defs)
                        selected.Remove(DefIdentity.GetKey(def));
                }
                listScrollPosition = Vector2.zero;
            }

            float contentHeight = 0f;
            foreach (var item in visible)
                contentHeight += 30f + (collapsed.Contains(item.group.key)
                    ? 0f
                    : item.defs.Count * 28f);
            if (visible.Count == 0)
                contentHeight = 34f;

            Rect outRect = new Rect(contentX, 136f, contentWidth, inRect.height - 180f);
            Rect viewRect = new Rect(
                0f,
                0f,
                outRect.width - 16f,
                Math.Max(outRect.height, contentHeight));

            Widgets.BeginScrollView(outRect, ref listScrollPosition, viewRect);
            float y = 0f;

            foreach (var item in visible)
            {
                ModGroup group = item.group;
                List<Def> defs = item.defs;
                Rect header = new Rect(0f, y, viewRect.width, 28f);
                Widgets.DrawMenuSection(header);

                const float actionWidth = 72f;
                Rect groupButton = new Rect(
                    header.x + 4f,
                    header.y + 1f,
                    header.width - actionWidth * 2f - 16f,
                    26f);

                string arrow = collapsed.Contains(group.key) ? "▶ " : "▼ ";
                int selectedInGroup = defs.Count(def =>
                    selected.Contains(DefIdentity.GetKey(def)));
                string groupSummary = group.label + " (" +
                    selectedInGroup + "/" + defs.Count + ")";

                if (Widgets.ButtonText(groupButton, arrow + groupSummary))
                {
                    if (!collapsed.Add(group.key))
                        collapsed.Remove(group.key);
                }

                if (Widgets.ButtonText(
                    new Rect(header.xMax - actionWidth * 2f - 4f,
                        header.y + 1f, actionWidth, 26f),
                    "BRG.selectAll".Translate()))
                {
                    foreach (Def def in defs)
                        selected.Add(DefIdentity.GetKey(def));
                }

                if (Widgets.ButtonText(
                    new Rect(header.xMax - actionWidth - 2f,
                        header.y + 1f, actionWidth, 26f),
                    "BRG.clear".Translate()))
                {
                    foreach (Def def in defs)
                        selected.Remove(DefIdentity.GetKey(def));
                }

                y += 30f;
                if (collapsed.Contains(group.key))
                    continue;

                foreach (Def def in defs)
                {
                    Rect row = new Rect(8f, y, viewRect.width - 12f, 26f);
                    bool isSelected = selected.Contains(DefIdentity.GetKey(def));
                    Widgets.CheckboxLabeled(
                        row,
                        def.LabelCap + "  [" + def.defName + "]",
                        ref isSelected);

                    if (isSelected)
                        selected.Add(DefIdentity.GetKey(def));
                    else
                        selected.Remove(DefIdentity.GetKey(def));

                    y += 28f;
                }
            }

            if (visible.Count == 0)
            {
                Widgets.Label(new Rect(8f, 4f, viewRect.width - 16f, 28f),
                    "BRG.noMatchingDefs".Translate());
            }

            Widgets.EndScrollView();

            int visibleSelectedCount = visible.Sum(item =>
                item.defs.Count(def => selected.Contains(DefIdentity.GetKey(def))));

            Widgets.Label(new Rect(0f, inRect.height - 38f, 220f, 28f),
                "BRG.selectedCount".Translate(selected.Count));
            Widgets.Label(new Rect(225f, inRect.height - 38f, 250f, 28f),
                "BRG.visibleSelectedCount".Translate(visibleSelectedCount));

            if (Widgets.ButtonText(
                new Rect(inRect.width - 220f, inRect.height - 38f, 100f, 32f),
                "BRG.apply".Translate()))
            {
                List<string> target = recipes
                    ? preset.recipeDefNames
                    : preset.workbenchDefNames;
                target.Clear();
                target.AddRange(selected.OrderBy(
                    key => key, StringComparer.OrdinalIgnoreCase));
                if (!recipes && !preset.allWorkbenches)
                    preset.restrictToSelectedWorkbenches = true;
                mod.SaveSettings();
                Close();
            }

            if (Widgets.ButtonText(
                new Rect(inRect.width - 110f, inRect.height - 38f, 100f, 32f),
                "BRG.cancel".Translate()))
            {
                Close();
            }
        }

        private void DrawModColumn(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            float innerX = rect.x + 5f;
            float innerWidth = rect.width - 10f;
            Widgets.Label(new Rect(innerX, rect.y + 2f, innerWidth, 22f),
                "BRG.mods".Translate());

            Rect outRect = new Rect(
                innerX,
                rect.y + 24f,
                innerWidth,
                Math.Max(24f, rect.height - 29f));

            int totalDefs = groups.Sum(group => group.defs.Count);
            int totalSelected = groups.Sum(group =>
                group.defs.Count(def => selected.Contains(DefIdentity.GetKey(def))));
            float contentHeight = 26f * (groups.Count + 1);
            Rect viewRect = new Rect(
                0f,
                0f,
                outRect.width - 16f,
                Math.Max(outRect.height, contentHeight));

            Widgets.BeginScrollView(outRect, ref modScrollPosition, viewRect);
            float y = 0f;

            DrawModButton(
                new Rect(0f, y, viewRect.width, 25f),
                null,
                "BRG.allMods".Translate(),
                totalSelected,
                totalDefs);
            y += 26f;

            foreach (ModGroup group in groups)
            {
                int selectedCount = group.defs.Count(def =>
                    selected.Contains(DefIdentity.GetKey(def)));
                DrawModButton(
                    new Rect(0f, y, viewRect.width, 25f),
                    group.key,
                    group.label,
                    selectedCount,
                    group.defs.Count);
                y += 26f;
            }

            Widgets.EndScrollView();
        }

        private void DrawCategoryColumn(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            float innerX = rect.x + 5f;
            float innerWidth = rect.width - 10f;
            Widgets.Label(new Rect(innerX, rect.y + 2f, innerWidth, 22f),
                "BRG.categories".Translate());

            Rect outRect = new Rect(
                innerX,
                rect.y + 24f,
                innerWidth,
                Math.Max(24f, rect.height - 29f));

            // Keep the hierarchy in the same order as BuildCategories, but hide descendants
            // of collapsed nodes just like the in-game Thing Category tree.
            List<CategoryEntry> visibleCategories = categories
                .Where(entry => !IsHiddenByCollapsedCategory(entry))
                .ToList();

            float contentHeight = 26f * (visibleCategories.Count + 1);
            Rect viewRect = new Rect(
                0f,
                0f,
                outRect.width - 16f,
                Math.Max(outRect.height, contentHeight));

            Widgets.BeginScrollView(outRect, ref categoryScrollPosition, viewRect);
            int totalRecipes = groups.Sum(group => group.defs.Count);
            float y = 0f;

            DrawCategoryButton(
                new Rect(0f, y, viewRect.width, 25f),
                null,
                "BRG.allCategories".Translate(),
                selected.Count,
                totalRecipes);
            y += 26f;

            foreach (CategoryEntry entry in visibleCategories)
            {
                int selectedCount = entry.recipes.Count(recipe =>
                    selected.Contains(DefIdentity.GetKey(recipe)));

                // Reserve an arrow column at every level so sibling labels line up.
                float indent = Math.Min(entry.depth, 8) * 14f;
                Rect expandRect = new Rect(indent, y, 18f, 25f);
                if (entry.children.Count > 0)
                {
                    bool isCollapsed = collapsedCategories.Contains(entry.key);
                    if (Widgets.ButtonText(expandRect, isCollapsed ? "+" : "-"))
                    {
                        if (!collapsedCategories.Add(entry.key))
                            collapsedCategories.Remove(entry.key);
                    }
                }

                Rect categoryRect = new Rect(
                    indent + 18f,
                    y,
                    Math.Max(1f, viewRect.width - indent - 18f),
                    25f);

                DrawCategoryButton(
                    categoryRect,
                    entry.key,
                    entry.label,
                    selectedCount,
                    entry.recipes.Count);
                y += 26f;
            }

            Widgets.EndScrollView();
        }

        private bool IsHiddenByCollapsedCategory(CategoryEntry entry)
        {
            if (entry.category == null)
                return false;

            for (ThingCategoryDef ancestor = entry.category.parent;
                ancestor != null && ancestor != ThingCategoryDefOf.Root;
                ancestor = ancestor.parent)
            {
                if (collapsedCategories.Contains(DefIdentity.GetKey(ancestor)))
                    return true;
            }

            return false;
        }

        private void DrawModButton(Rect rect, string key, string label,
            int selectedCount, int totalCount)
        {
            bool isActive = selectedModKey == key;
            string marker = isActive ? "▶ " : "   ";
            string text = marker + label + " (" + selectedCount + "/" + totalCount + ")";

            // Draw the selected highlight after ButtonText so the button background
            // cannot cover the active-filter state. The marker remains visible too.
            bool clicked = Widgets.ButtonText(rect, text);
            if (isActive)
                Widgets.DrawHighlightSelected(rect);

            if (clicked && !isActive)
            {
                selectedModKey = key;
                listScrollPosition = Vector2.zero;
            }
        }

        private void DrawCategoryButton(Rect rect, string key, string label,
            int selectedCount, int totalCount)
        {
            bool isActive = selectedCategoryKey == key;
            string marker = isActive ? "▶ " : "   ";
            string text = marker + label + " (" + selectedCount + "/" + totalCount + ")";

            // Match the mod filter: show the active category after the button is drawn.
            bool clicked = Widgets.ButtonText(rect, text);
            if (isActive)
                Widgets.DrawHighlightSelected(rect);

            if (clicked && !isActive)
            {
                selectedCategoryKey = key;
                listScrollPosition = Vector2.zero;
            }
        }

        private List<(ModGroup group, List<Def> defs)> BuildVisibleGroups()
        {
            List<(ModGroup group, List<Def> defs)> visible = new();
            string query = (search ?? string.Empty).Trim();

            foreach (ModGroup group in groups)
            {
                if (selectedModKey != null &&
                    !string.Equals(group.key, selectedModKey, StringComparison.Ordinal))
                    continue;

                List<Def> filtered = group.defs
                    .Where(def =>
                        query.Length == 0 ||
                        def.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        def.LabelCap.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        group.label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .Where(MatchesSelectedCategory)
                    .Where(def => selectionFilter == 0 ||
                        (selectionFilter == 1 && selected.Contains(DefIdentity.GetKey(def))) ||
                        (selectionFilter == 2 && !selected.Contains(DefIdentity.GetKey(def))))
                    .ToList();

                if (filtered.Count > 0)
                    visible.Add((group, filtered));
            }

            return visible;
        }

        private bool MatchesSelectedCategory(Def def)
        {
            if (!recipes || selectedCategoryKey == null)
                return true;

            CategoryEntry category = categories.FirstOrDefault(
                entry => entry.key == selectedCategoryKey);
            if (category == null)
                return true;

            return category.recipes.Contains(def as RecipeDef);
        }
    }
}
