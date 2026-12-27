# Bulk Recipe Generator (Lilly Edition)

A RimWorld 1.7 mod that generates bulk variants of eligible recipes at game startup and can be regenerated during a session with the **Refresh recipes now** button in Mod Options. Ingredient counts, product counts, and work amounts are scaled by the selected multiplier. Settings are organized into **presets**, each with its own multipliers and target workbenches and recipes.

## Features

- Create multiple presets, rename them, toggle them, reorder, duplicate, and delete them.
- Define multiplier lists per preset and enable only the multipliers to generate. Multipliers are integers from 2 to 1,000,000.
- Select workbenches and recipes independently for each preset, or enable all workbenches.
- Browse workbenches and recipes by source mod.
- The recipe selector displays product Thing Categories as a collapsible tree, similar to the in-game category filter. Expand or collapse child categories; selecting a parent still includes recipes from all descendants. Recipes without a product category remain available under a separate uncategorized entry.
- Search, filter by all/selected/unselected, select or clear visible mod groups, and inspect selection counts.
- Merge targets when multiple presets request the same source recipe and multiplier, avoiding duplicate generated recipe Defs.

## Preset target rules

A preset must be active and have at least one enabled multiplier.

Each preset has an explicit recipe scope. A new preset starts in **selected recipes only** mode and generates nothing until at least one recipe is selected. Enable **Use all eligible recipes** to include every eligible recipe regardless of the selection list. Existing presets infer their previous recipe scope from whether their saved recipe selection list was empty.

| Recipe scope | Workbench scope | Generated targets |
|---|---|---|
| All eligible recipes | All compatible workbenches | Every eligible recipe on every workbench that can use it |
| Selected recipes only | All compatible workbenches | Selected recipes on every compatible workbench |
| All eligible recipes | Selected workbenches only | Every eligible recipe available on selected workbenches |
| Selected recipes only | Selected workbenches only | Intersection of selected recipes and selected workbenches |
| Selected recipes only, none selected | Any workbench scope | No generated variants |
| Selected workbenches only, none selected | Any recipe scope | No generated variants |

When both target types are specified, they are combined with AND semantics. Selecting a recipe and a workbench creates a variant only when that recipe is usable at that workbench. Enabling **All workbenches** ignores the individual workbench selection.

When several presets request the same multiplier for the same source recipe, the mod creates one generated Def and merges the applicable workbench set. It does not create duplicate recipe definitions for overlapping targets.

## Setup

1. Enable Harmony and Bulk Recipe Generator.
2. Open the mod options and create a preset or edit the default preset.
3. Check the multipliers that should be generated. Add a new integer multiplier from 2 to 1,000,000 when needed.
4. Use **Select workbenches** and **Select recipes** to choose targets. Search, mod filters, the collapsible category tree, and selection-state filters can be combined. Use the +/- control beside a category to expand or collapse its children.
5. After changing the settings, click **Refresh recipes now** in the global options. Restarting the game also applies the settings.
6. Use the generated bulk variants in the workbench bill list. When the context-menu option is enabled, right-click an original recipe to choose one of its bulk variants.

Recipe Defs are generated at game startup. When multipliers, targets, or the maximum work amount limit change during a session, click **Refresh recipes now** in Mod Options to rebuild the generated Defs and invalidate every workbench recipe cache. Existing bills are not deleted or edited. Remove bills using variants that are being disabled before refreshing.

## Global options

- **Refresh recipes now**: rebuilds generated recipe Defs from the current preset settings and refreshes workbench recipe caches without restarting.
- **Copy settings from existing source bills**: when enabled, each source production bill on a colonist-owned workbench on a currently loaded map is cloned for every bulk variant available on that workbench. Repeat mode and counts, ingredient filters, worker restrictions, quality and hit-point ranges, and storage settings are preserved. Existing or user-edited bulk bills are not overwritten. Off by default.
- **Verbose logging**: emits additional diagnostic messages.
- **Put recipes in context menu**: shows generated variants in the original recipe's right-click menu. When disabled, generated entries appear directly in the workbench recipe list.
- **Generate bulk recipes for quality items**: allows recipes whose products have a quality component.
- **Same quality for all items**: applies the same quality to all output items of a quality-product bulk recipe.
- **Maximum work amount limit**: skips a variant when the source recipe or its scaled work amount exceeds the configured limit.
- **Remove bills using generated bulk recipes**: finds and removes bills using generated recipes from colonist-owned worktables on currently loaded maps. Review the target count before using it.

## Existing settings and save data

On the first load after upgrading, the previous global multiplier list and enabled multiplier list are migrated into a default preset. That preset targets all workbenches to preserve the previous behavior. You do not need to recreate the old multiplier configuration.

Bills that use generated recipe Defs can remain in save data. Remove those bills before uninstalling the mod. The removal option targets bills on colonist-owned worktables on currently loaded maps.

## Compatibility

- Supported game version: RimWorld 1.7
- Required dependency: Harmony
- Package ID: **lilly.bulkrecipegenerator**
- Recipes are discovered from loaded Defs. Compatibility with every mod combination or custom crafting system is not guaranteed.

## Credits and license

This Lilly Edition is a separately packaged version based on Lowlofir's original Bulk Recipe Generator and Mlie's continuation. It is not the original Workshop distribution and does not imply endorsement by the original or continuation authors.

- Original project: https://ludeon.com/forums/index.php?topic=48838.0
- Original source: https://github.com/Lowlofir/BulkRecipeGenerator
- Continued work by Mlie: https://github.com/emipa606/BulkRecipeGenerator
- Continued Workshop page: https://steamcommunity.com/sharedfiles/filedetails/?id=2377889028
- Lilly Edition source: https://github.com/RimWorldLilly/BulkRecipeGenerator

The retained license is MIT. Preserve the applicable copyright and license notices in [LICENSE.md](LICENSE.md) when redistributing this mod or substantial portions of its source.
