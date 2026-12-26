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
            public int selectedCount;
            public readonly List<Def> defs = new();
        }

        private sealed class VisibleModGroup
        {
            public ModGroup group;
            public int selectedCount;
            public readonly List<Def> defs = new();
        }

        private sealed class CategoryEntry
        {
            public string key;
            public string label;
            public int depth;
            public ThingCategoryDef category;
            public TreeNode_ThingCategory node;
            public int selectedCount;
            public readonly List<CategoryEntry> children = new();
            public readonly HashSet<RecipeDef> recipes = new();
        }

        private const string NoCategoryKey = "__brg_no_category__";
        private const int CategoryOpenMask = 1 << 29;

        private readonly BulkRecipePreset preset;
        private readonly bool recipes;
        private readonly Ad2Mod mod;
        private readonly List<ModGroup> groups;
        private readonly List<CategoryEntry> categories;
        private readonly HashSet<string> selected;
        private readonly HashSet<string> collapsed = new();
        private readonly Dictionary<string, List<CategoryEntry>> categoryEntriesByRecipeKey = new(StringComparer.Ordinal);
        private readonly Dictionary<string, CategoryEntry> categoryByKey = new(StringComparer.Ordinal);
        private readonly Dictionary<Def, string> defKeys = new();
        private readonly Dictionary<Def, string> defSearchTerms = new();
        private readonly Dictionary<Def, string> defRowLabels = new();
        private readonly Dictionary<Def, ModGroup> groupByDef = new();
        private readonly List<VisibleModGroup> visibleGroups = new();
        private readonly RecipeCategoryTreeListing categoryListing;

        private HashSet<RecipeDef> selectedCategoryRecipes;
        private bool visibleGroupsDirty = true;
        private bool categoryContentHeightDirty = true;
        private float categoryContentHeight;
        private int totalDefCount;
        private int totalSelectedCount;
        private int visibleDefCount;
        private int visibleSelectedCount;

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

            // Expand legacy defName-only entries without merging same-named Defs from different mods.
            IEnumerable<Def> availableDefs = groups.SelectMany(group => group.defs);
            DefIdentity.MigrateLegacyKeys(selected, availableDefs);

            // Remove saved keys that no longer belong to the supported selector candidates.
            HashSet<string> validDefKeys = new HashSet<string>(
                availableDefs.Select(def => DefIdentity.GetKey(def)),
                StringComparer.Ordinal);
            selected.IntersectWith(validDefKeys);

            BuildDefIndexes();
            if (recipes)
            {
                BuildCategorySelectionIndex();
                categoryListing = new RecipeCategoryTreeListing(this);
            }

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
            // Build a one-time product -> eligible recipe lookup. The category hierarchy
            // and direct ThingDef membership come from RimWorld's initialized database.
            Dictionary<ThingDef, HashSet<RecipeDef>> recipesByProduct = new();
            HashSet<RecipeDef> uncategorizedRecipes = new();

            foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
            {
                if (!Ad2.IsEligibleSourceRecipe(recipe))
                    continue;

                bool hasCategory = false;
                if (recipe.products != null)
                {
                    foreach (ThingDefCountClass product in recipe.products)
                    {
                        ThingDef productDef = product?.thingDef;
                        if (productDef?.thingCategories == null ||
                            productDef.thingCategories.Count == 0)
                            continue;

                        hasCategory = true;
                        if (!recipesByProduct.TryGetValue(
                            productDef, out HashSet<RecipeDef> productRecipes))
                        {
                            productRecipes = new HashSet<RecipeDef>();
                            recipesByProduct.Add(productDef, productRecipes);
                        }

                        productRecipes.Add(recipe);
                    }
                }

                if (!hasCategory)
                    uncategorizedRecipes.Add(recipe);
            }

            TreeNode_ThingCategory rootNode = ThingCategoryNodeDatabase.RootNode;
            if (!ThingCategoryNodeDatabase.initialized || rootNode == null)
            {
                Log.Warning("[Bulk Recipe Generator] The vanilla Thing Category tree is not initialized. The recipe category filter will be unavailable.");
                return new List<CategoryEntry>();
            }

            List<CategoryEntry> result = new();
            HashSet<ThingCategoryDef> visited = new();

            foreach (TreeNode_ThingCategory childNode in rootNode.ChildCategoryNodes)
            {
                CategoryEntry entry = BuildCategoryEntry(
                    childNode, 0, recipesByProduct, visited);
                if (entry != null)
                    result.Add(entry);
            }

            // Preserve valid modded categories that are not attached to the vanilla Root node.
            HashSet<ThingCategoryDef> allCategoryDefs = new(
                DefDatabase<ThingCategoryDef>.AllDefsListForReading);

            foreach (ThingCategoryDef category in allCategoryDefs)
            {
                if (category == ThingCategoryDefOf.Root ||
                    visited.Contains(category) ||
                    (category.parent != null &&
                     category.parent != ThingCategoryDefOf.Root &&
                     allCategoryDefs.Contains(category.parent)))
                    continue;

                CategoryEntry entry = BuildCategoryEntry(
                    category.treeNode, 0, recipesByProduct, visited);
                if (entry != null)
                    result.Add(entry);
            }

            // Last-resort handling for unusual orphaned mod category chains.
            foreach (ThingCategoryDef category in allCategoryDefs)
            {
                if (category == ThingCategoryDefOf.Root || visited.Contains(category))
                    continue;

                CategoryEntry entry = BuildCategoryEntry(
                    category.treeNode, 0, recipesByProduct, visited);
                if (entry != null)
                    result.Add(entry);
            }

            if (uncategorizedRecipes.Count > 0)
            {
                CategoryEntry uncategorized = new CategoryEntry
                {
                    key = NoCategoryKey,
                    label = "BRG.noCategory".Translate().ToString()
                };
                uncategorized.recipes.UnionWith(uncategorizedRecipes);
                result.Add(uncategorized);
            }

            return result;
        }

        private CategoryEntry BuildCategoryEntry(
            TreeNode_ThingCategory node,
            int depth,
            Dictionary<ThingDef, HashSet<RecipeDef>> recipesByProduct,
            HashSet<ThingCategoryDef> visited)
        {
            ThingCategoryDef category = node?.catDef;
            if (category == null || !visited.Add(category))
                return null;

            CategoryEntry entry = new CategoryEntry
            {
                key = DefIdentity.GetKey(category),
                label = category.LabelCap.ToString(),
                depth = depth,
                category = category,
                node = node
            };

            // childThingDefs contains only products directly assigned to this category.
            if (category.childThingDefs != null)
            {
                foreach (ThingDef productDef in category.childThingDefs)
                {
                    if (recipesByProduct.TryGetValue(
                        productDef, out HashSet<RecipeDef> productRecipes))
                        entry.recipes.UnionWith(productRecipes);
                }
            }

            // Child categories are already linked by RimWorld during initialization.
            foreach (TreeNode_ThingCategory childNode in node.ChildCategoryNodes)
            {
                CategoryEntry child = BuildCategoryEntry(
                    childNode, depth + 1, recipesByProduct, visited);
                if (child == null)
                    continue;

                entry.children.Add(child);
                entry.recipes.UnionWith(child.recipes);
            }

            return entry.recipes.Count > 0 ? entry : null;
        }

        private void BuildDefIndexes()
        {
            defKeys.Clear();
            defSearchTerms.Clear();
            defRowLabels.Clear();
            groupByDef.Clear();
            totalDefCount = 0;
            totalSelectedCount = selected.Count;

            foreach (ModGroup group in groups)
            {
                group.selectedCount = 0;
                foreach (Def def in group.defs)
                {
                    string key = DefIdentity.GetKey(def);
                    string label = def.LabelCap.ToString();
                    defKeys[def] = key;
                    defSearchTerms[def] = label + "\n" + def.defName;
                    defRowLabels[def] = label + "  [" + def.defName + "]";
                    groupByDef[def] = group;
                    totalDefCount++;

                    if (selected.Contains(key))
                        group.selectedCount++;
                }
            }
        }

        private void BuildCategorySelectionIndex()
        {
            categoryEntriesByRecipeKey.Clear();
            categoryByKey.Clear();
            foreach (CategoryEntry entry in categories)
                RegisterCategorySelectionEntry(entry);

            // Initialize counts once. Later selections update only affected categories.
            foreach (string selectedKey in selected)
            {
                if (!categoryEntriesByRecipeKey.TryGetValue(
                    selectedKey, out List<CategoryEntry> entries))
                    continue;

                foreach (CategoryEntry entry in entries)
                    entry.selectedCount++;
            }
        }

        private void RegisterCategorySelectionEntry(CategoryEntry entry)
        {
            if (entry.key != null)
                categoryByKey[entry.key] = entry;

            foreach (RecipeDef recipe in entry.recipes)
            {
                string recipeKey = DefIdentity.GetKey(recipe);
                if (!categoryEntriesByRecipeKey.TryGetValue(
                    recipeKey, out List<CategoryEntry> entries))
                {
                    entries = new List<CategoryEntry>();
                    categoryEntriesByRecipeKey.Add(recipeKey, entries);
                }

                entries.Add(entry);
            }

            foreach (CategoryEntry child in entry.children)
                RegisterCategorySelectionEntry(child);
        }

        private void SetSelected(Def def, bool isSelected)
        {
            if (!defKeys.TryGetValue(def, out string key))
                key = DefIdentity.GetKey(def);

            bool changed = isSelected ? selected.Add(key) : selected.Remove(key);
            if (!changed)
                return;

            totalSelectedCount += isSelected ? 1 : -1;
            if (groupByDef.TryGetValue(def, out ModGroup group))
                group.selectedCount += isSelected ? 1 : -1;

            visibleGroupsDirty = true;

            if (!recipes || !categoryEntriesByRecipeKey.TryGetValue(
                key, out List<CategoryEntry> entries))
                return;

            int delta = isSelected ? 1 : -1;
            foreach (CategoryEntry entry in entries)
                entry.selectedCount += delta;
        }

        private void SetSelectedCategory(string key)
        {
            if (string.Equals(selectedCategoryKey, key, StringComparison.Ordinal))
                return;

            selectedCategoryKey = key;
            selectedCategoryRecipes = key != null &&
                categoryByKey.TryGetValue(key, out CategoryEntry entry)
                    ? entry.recipes
                    : null;

            visibleGroupsDirty = true;
            listScrollPosition = Vector2.zero;
        }

        private void MarkCategoryContentHeightDirty()
        {
            categoryContentHeightDirty = true;
        }

        private float GetCategoryContentHeight()
        {
            if (!categoryContentHeightDirty)
                return categoryContentHeight;

            int rowCount = 1; // The all-categories row.
            foreach (CategoryEntry entry in categories)
                rowCount += CountVisibleCategoryRows(entry);

            categoryContentHeight = rowCount * 26f + 4f;
            categoryContentHeightDirty = false;
            return categoryContentHeight;
        }

        private int CountVisibleCategoryRows(CategoryEntry entry)
        {
            int count = 1;
            if (entry.node != null && entry.node.IsOpen(CategoryOpenMask))
            {
                foreach (CategoryEntry child in entry.children)
                    count += CountVisibleCategoryRows(child);
            }

            return count;
        }

        private void RebuildVisibleGroups()
        {
            visibleGroups.Clear();
            visibleDefCount = 0;
            visibleSelectedCount = 0;

            string query = (search ?? string.Empty).Trim();
            foreach (ModGroup group in groups)
            {
                if (selectedModKey != null &&
                    !string.Equals(group.key, selectedModKey, StringComparison.Ordinal))
                    continue;

                bool groupMatchesSearch = query.Length > 0 &&
                    group.label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                VisibleModGroup visible = new VisibleModGroup
                {
                    group = group
                };

                foreach (Def def in group.defs)
                {
                    if (query.Length > 0 && !groupMatchesSearch &&
                        (!defSearchTerms.TryGetValue(def, out string searchTerms) ||
                         searchTerms.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0))
                        continue;

                    if (selectedCategoryRecipes != null &&
                        !selectedCategoryRecipes.Contains(def as RecipeDef))
                        continue;

                    string key = defKeys[def];
                    bool isSelected = selected.Contains(key);
                    if (selectionFilter == 1 && !isSelected)
                        continue;
                    if (selectionFilter == 2 && isSelected)
                        continue;

                    visible.defs.Add(def);
                    if (isSelected)
                        visible.selectedCount++;
                }

                if (visible.defs.Count == 0)
                    continue;

                visibleGroups.Add(visible);
                visibleDefCount += visible.defs.Count;
                visibleSelectedCount += visible.selectedCount;
            }

            visibleGroupsDirty = false;
        }

        private sealed class RecipeCategoryTreeListing : Listing_Tree
        {
            private readonly DefSelectionWindow owner;
            private Rect visibleRect;

            public RecipeCategoryTreeListing(DefSelectionWindow owner)
            {
                this.owner = owner;
                lineHeight = 24f;
                verticalSpacing = 2f;
                nestIndentWidth = 14f;
                maxOneColumn = true;
            }

            public void Draw(List<CategoryEntry> entries, Rect viewRect, Rect visibleRect)
            {
                this.visibleRect = visibleRect;
                Begin(new Rect(0f, 0f, viewRect.width, viewRect.height));
                Text.Font = GameFont.Small;

                DrawAllCategoriesRow();
                foreach (CategoryEntry entry in entries)
                    DrawCategoryEntry(entry);

                End();
            }

            private void DrawAllCategoriesRow()
            {
                float y = CurHeight;
                Rect rowRect = new Rect(0f, y, ColumnWidth, lineHeight);
                if (visibleRect.Overlaps(rowRect))
                {
                    Rect labelRect = new Rect(18f, y, ColumnWidth - 18f, lineHeight);
                    if (owner.selectedCategoryKey == null)
                        Widgets.DrawHighlightSelected(labelRect);
                    if (Widgets.ButtonInvisible(labelRect, false))
                        owner.SetSelectedCategory(null);

                    LabelLeft(
                        "BRG.allCategories".Translate() + " (" +
                        owner.totalSelectedCount + "/" + owner.totalDefCount + ")",
                        null,
                        0,
                        0f,
                        null,
                        0f);
                }

                EndLine();
            }

            private void DrawCategoryEntry(CategoryEntry entry)
            {
                int depth = entry.depth;
                float y = CurHeight;
                Rect rowRect = new Rect(0f, y, ColumnWidth, lineHeight);
                bool rowVisible = visibleRect.Overlaps(rowRect);

                if (rowVisible && entry.node != null && entry.children.Count > 0 &&
                    OpenCloseWidget(entry.node, depth, CategoryOpenMask))
                {
                    owner.MarkCategoryContentHeightDirty();
                }

                if (rowVisible)
                {
                    float labelX = XAtIndentLevel(depth) + 18f;
                    Rect labelRect = new Rect(
                        labelX,
                        y,
                        Math.Max(1f, ColumnWidth - labelX),
                        lineHeight);

                    if (owner.selectedCategoryKey == entry.key)
                        Widgets.DrawHighlightSelected(labelRect);
                    if (Widgets.ButtonInvisible(labelRect, false))
                        owner.SetSelectedCategory(entry.key);

                    string label = entry.label + " (" +
                        entry.selectedCount + "/" + entry.recipes.Count + ")";
                    LabelLeft(
                        label,
                        entry.category?.description,
                        depth,
                        0f,
                        null,
                        0f);
                }

                EndLine();

                if (entry.node != null && entry.node.IsOpen(CategoryOpenMask))
                {
                    foreach (CategoryEntry child in entry.children)
                        DrawCategoryEntry(child);
                }
            }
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
            {
                search = updatedSearch;
                visibleGroupsDirty = true;
                listScrollPosition = Vector2.zero;
            }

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
                    visibleGroupsDirty = true;
                    listScrollPosition = Vector2.zero;
                }
            }

            if (visibleGroupsDirty)
                RebuildVisibleGroups();

            const float visibleActionGap = 6f;
            float visibleActionWidth = (contentWidth - visibleActionGap) / 2f;

            if (Widgets.ButtonText(
                new Rect(contentX, 102f, visibleActionWidth, 28f),
                "BRG.selectVisible".Translate(visibleDefCount)))
            {
                foreach (VisibleModGroup item in visibleGroups)
                {
                    foreach (Def def in item.defs)
                        SetSelected(def, true);
                }
                listScrollPosition = Vector2.zero;
            }

            if (Widgets.ButtonText(
                new Rect(contentX + visibleActionWidth + visibleActionGap, 102f,
                    visibleActionWidth, 28f),
                "BRG.clearVisible".Translate(visibleDefCount)))
            {
                foreach (VisibleModGroup item in visibleGroups)
                {
                    foreach (Def def in item.defs)
                        SetSelected(def, false);
                }
                listScrollPosition = Vector2.zero;
            }

            float contentHeight = 0f;
            foreach (VisibleModGroup item in visibleGroups)
            {
                contentHeight += 30f;
                if (!collapsed.Contains(item.group.key))
                    contentHeight += item.defs.Count * 28f;
            }
            if (visibleGroups.Count == 0)
                contentHeight = 34f;

            Rect outRect = new Rect(contentX, 136f, contentWidth, inRect.height - 180f);
            Rect viewRect = new Rect(
                0f,
                0f,
                outRect.width - 16f,
                Math.Max(outRect.height, contentHeight));

            Widgets.BeginScrollView(outRect, ref listScrollPosition, viewRect);
            Rect visibleListRect = new Rect(
                0f,
                listScrollPosition.y,
                outRect.width,
                outRect.height);
            float y = 0f;

            foreach (VisibleModGroup item in visibleGroups)
            {
                ModGroup group = item.group;
                Rect header = new Rect(0f, y, viewRect.width, 28f);
                if (visibleListRect.Overlaps(header))
                {
                    Widgets.DrawMenuSection(header);

                    const float actionWidth = 72f;
                    Rect groupButton = new Rect(
                        header.x + 4f,
                        header.y + 1f,
                        header.width - actionWidth * 2f - 16f,
                        26f);

                    string arrow = collapsed.Contains(group.key) ? "▶ " : "▼ ";
                    string groupSummary = group.label + " (" +
                        item.selectedCount + "/" + item.defs.Count + ")";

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
                        foreach (Def def in item.defs)
                            SetSelected(def, true);
                    }

                    if (Widgets.ButtonText(
                        new Rect(header.xMax - actionWidth - 2f,
                            header.y + 1f, actionWidth, 26f),
                        "BRG.clear".Translate()))
                    {
                        foreach (Def def in item.defs)
                            SetSelected(def, false);
                    }
                }

                y += 30f;
                if (collapsed.Contains(group.key))
                    continue;

                float defsStartY = y;
                int firstIndex = Math.Max(
                    0,
                    (int)Math.Floor((visibleListRect.yMin - defsStartY) / 28f) - 1);
                int lastIndex = Math.Min(
                    item.defs.Count,
                    (int)Math.Ceiling((visibleListRect.yMax - defsStartY) / 28f) + 1);

                for (int index = firstIndex; index < lastIndex; index++)
                {
                    Def def = item.defs[index];
                    Rect row = new Rect(
                        8f,
                        defsStartY + index * 28f,
                        viewRect.width - 12f,
                        26f);
                    if (!visibleListRect.Overlaps(row))
                        continue;

                    bool isSelected = selected.Contains(defKeys[def]);
                    Widgets.CheckboxLabeled(
                        row,
                        defRowLabels[def],
                        ref isSelected);
                    SetSelected(def, isSelected);
                }

                y += item.defs.Count * 28f;
                if (y > visibleListRect.yMax)
                    break;
            }

            if (visibleGroups.Count == 0)
            {
                Widgets.Label(new Rect(8f, 4f, viewRect.width - 16f, 28f),
                    "BRG.noMatchingDefs".Translate());
            }

            Widgets.EndScrollView();

            Widgets.Label(new Rect(0f, inRect.height - 38f, 220f, 28f),
                "BRG.selectedCount".Translate(totalSelectedCount));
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
            float contentHeight = 26f * (groups.Count + 1);
            Rect viewRect = new Rect(
                0f,
                0f,
                outRect.width - 16f,
                Math.Max(outRect.height, contentHeight));

            Widgets.BeginScrollView(outRect, ref modScrollPosition, viewRect);
            Rect visibleRect = new Rect(
                0f,
                modScrollPosition.y,
                outRect.width,
                outRect.height);

            DrawModRow(
                new Rect(0f, 0f, viewRect.width, 25f),
                visibleRect,
                null,
                "BRG.allMods".Translate(),
                totalSelectedCount,
                totalDefCount);

            float y = 26f;
            foreach (ModGroup group in groups)
            {
                DrawModRow(
                    new Rect(0f, y, viewRect.width, 25f),
                    visibleRect,
                    group.key,
                    group.label,
                    group.selectedCount,
                    group.defs.Count);
                y += 26f;
            }

            Widgets.EndScrollView();
        }

        private void DrawModRow(
            Rect rowRect,
            Rect visibleRect,
            string key,
            string label,
            int selectedCount,
            int totalCount)
        {
            if (!visibleRect.Overlaps(rowRect))
                return;

            bool isActive = selectedModKey == key;
            if (isActive)
                Widgets.DrawHighlightSelected(rowRect);

            string marker = isActive ? "▶ " : "   ";
            Widgets.Label(
                rowRect,
                marker + label + " (" + selectedCount + "/" + totalCount + ")");

            // A normal list row with an invisible click region, not a button-styled row.
            if (Widgets.ButtonInvisible(rowRect, false) && !isActive)
            {
                selectedModKey = key;
                visibleGroupsDirty = true;
                listScrollPosition = Vector2.zero;
            }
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
            float contentHeight = GetCategoryContentHeight();
            Rect viewRect = new Rect(
                0f,
                0f,
                outRect.width - 16f,
                Math.Max(outRect.height, contentHeight));

            Widgets.BeginScrollView(outRect, ref categoryScrollPosition, viewRect);
            Rect visibleRect = new Rect(
                0f,
                categoryScrollPosition.y,
                outRect.width,
                outRect.height);
            categoryListing.Draw(categories, viewRect, visibleRect);
            Widgets.EndScrollView();
        }

    }
}
