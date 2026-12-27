using System;
using System.Collections.Generic;
using System.Linq;
using Mlie;
using RimWorld;
using UnityEngine;
using Verse;

namespace Ad2mod
{
    public class Ad2Mod : Mod
    {
        public static Ad2Settings Settings;
        private static string currentVersion;

        private const float GlobalPanelHeight = 144f;
        private Vector2 presetScroll;
        private Vector2 detailsScroll;
        private int selectedPresetIndex;
        private string multiplierBuffer = "2";
        private string maxTimeBuffer;
        private string recipePreviewKey;
        private string recipePreviewValue;
        private bool confirmDelete;
        private BulkRecipePreset pendingDeletePreset;

        public Ad2Mod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<Ad2Settings>();
            Settings.EnsureValid();
            currentVersion = VersionFromManifest.GetVersionFromModMetaData(content.ModMetaData);
            maxTimeBuffer = Settings.MaxTimeCutoff.ToString();
        }

        public override string SettingsCategory()
        {
            return "BRG.settingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            if (Settings == null)
                return;

            Settings.presets ??= new List<BulkRecipePreset>();
            if (Settings.presets.Count == 0)
                Settings.EnsureValid();

            selectedPresetIndex = Mathf.Clamp(
                selectedPresetIndex, 0, Settings.presets.Count - 1);

            DrawGlobalOptions(new Rect(
                inRect.x, inRect.y, inRect.width, GlobalPanelHeight));

            float contentY = inRect.y + GlobalPanelHeight + 8f;
            float contentHeight = Mathf.Max(180f, inRect.height - GlobalPanelHeight - 8f);
            float leftWidth = Mathf.Clamp(inRect.width * 0.30f, 220f, 290f);

            Rect leftRect = new Rect(inRect.x, contentY, leftWidth, contentHeight);
            Rect rightRect = new Rect(
                leftRect.xMax + 10f,
                contentY,
                inRect.width - leftWidth - 10f,
                contentHeight);

            DrawPresetList(leftRect);
            DrawPresetDetails(rightRect, Settings.presets[selectedPresetIndex]);
        }

        private void DrawGlobalOptions(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f),
                "BRG.global".Translate());

            float y = inner.y + 24f;
            float lineHeight = Text.LineHeight;
            float gap = 8f;
            float columnWidth = (inner.width - gap * 2f) / 3f;

            Widgets.CheckboxLabeled(
                new Rect(inner.x, y, columnWidth, lineHeight),
                "BRG.logging".Translate(),
                ref Settings.VerboseLogging);
            TooltipHandler.TipRegion(
                new Rect(inner.x, y, columnWidth, lineHeight),
                "BRG.logginginfo".Translate());

            Widgets.CheckboxLabeled(
                new Rect(inner.x + columnWidth + gap, y, columnWidth, lineHeight),
                "BRG.contextmenu".Translate(),
                ref Settings.UseRightClickMenu);
            TooltipHandler.TipRegion(
                new Rect(inner.x + columnWidth + gap, y, columnWidth, lineHeight),
                "BRG.contextmenuinfo".Translate());

            Widgets.CheckboxLabeled(
                new Rect(inner.x + (columnWidth + gap) * 2f, y, columnWidth, lineHeight),
                "BRG.qualityitems".Translate(),
                ref Settings.MakeBulkForQuality);
            TooltipHandler.TipRegion(
                new Rect(inner.x + (columnWidth + gap) * 2f, y, columnWidth, lineHeight),
                "BRG.qualityitemsinfo".Translate());

            y += lineHeight + 2f;
            float cutoffWidth = Mathf.Min(210f, inner.width * 0.28f);
            Widgets.CheckboxLabeled(
                new Rect(inner.x, y, cutoffWidth, lineHeight),
                "BRG.useMaxTimeCutoff".Translate(),
                ref Settings.UseMaxTimeCutoff);
            TooltipHandler.TipRegion(
                new Rect(inner.x, y, cutoffWidth, lineHeight),
                "BRG.useMaxTimeCutoffInfo".Translate());

            float fieldX = inner.x + cutoffWidth + 4f;
            Widgets.Label(
                new Rect(fieldX, y, 132f, lineHeight),
                "BRG.maxtimecutoff".Translate());
            fieldX += 134f;

            maxTimeBuffer ??= Settings.MaxTimeCutoff.ToString();
            maxTimeBuffer = Widgets.TextField(
                new Rect(fieldX, y, 68f, lineHeight),
                maxTimeBuffer);
            fieldX += 72f;

            if (Widgets.ButtonText(
                new Rect(fieldX, y, 76f, lineHeight),
                "BRG.apply".Translate()))
            {
                if (int.TryParse(maxTimeBuffer, out int parsed))
                {
                    Settings.MaxTimeCutoff = Mathf.Max(0, parsed);
                    maxTimeBuffer = Settings.MaxTimeCutoff.ToString();
                    Messages.Message(
                        "BRG.maxtimecutoffchange".Translate(Settings.MaxTimeCutoff),
                        MessageTypeDefOf.NeutralEvent);
                }
                else
                {
                    maxTimeBuffer = Settings.MaxTimeCutoff.ToString();
                    Messages.Message(
                        "BRG.invalidTime".Translate(),
                        MessageTypeDefOf.RejectInput,
                        false);
                }
            }

            if (Settings.MakeBulkForQuality)
            {
                Widgets.CheckboxLabeled(
                    new Rect(inner.xMax - 220f, y, 220f, lineHeight),
                    "BRG.sameforall".Translate(),
                    ref Settings.UseSameQualityForAll);
                TooltipHandler.TipRegion(
                    new Rect(inner.xMax - 220f, y, 220f, lineHeight),
                    "BRG.sameforallinfo".Translate());
            }

            y += lineHeight + 2f;
            Rect refreshRecipesRect = new Rect(
                inner.x, y, 190f, lineHeight + 2f);
            if (Widgets.ButtonText(
                refreshRecipesRect,
                "BRG.refreshRecipes".Translate()))
            {
                RefreshGeneratedRecipes();
            }

            TooltipHandler.TipRegion(
                refreshRecipesRect,
                "BRG.refreshRecipesInfo".Translate());

            y += lineHeight + 2f;
            Rect copySourceBillsRect = new Rect(
                inner.x, y, inner.width, lineHeight);
            Widgets.CheckboxLabeled(
                copySourceBillsRect,
                "BRG.copySourceBillSettings".Translate(),
                ref Settings.CopySourceBillSettings);
            TooltipHandler.TipRegion(
                copySourceBillsRect,
                "BRG.copySourceBillSettingsInfo".Translate());

            if (Current.Game != null)
            {
                Rect removeBillsRect = new Rect(
                    inner.x + 198f, y, 190f, lineHeight + 2f);
                if (Widgets.ButtonText(
                    removeBillsRect,
                    "BRG.removerecipes".Translate()))
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        "BRG.confirmRemoveBills".Translate(),
                        RemoveGeneratedBills,
                        destructive: true,
                        title: "BRG.removeBillsTitle".Translate()));
                }

                TooltipHandler.TipRegion(
                    removeBillsRect,
                    "BRG.removerecipesInfo".Translate());
            }

            if (currentVersion != null)
            {
                GUI.contentColor = Color.gray;
                Widgets.Label(
                    new Rect(inner.xMax - 220f, y, 220f, lineHeight),
                    "BRG.modversion".Translate(currentVersion));
                GUI.contentColor = Color.white;
            }
        }

        private void RefreshGeneratedRecipes()
        {
            try
            {
                int refreshedCount = Ad2.RefreshGeneratedRecipes();
                Messages.Message(
                    "BRG.recipesRefreshed".Translate(refreshedCount),
                    MessageTypeDefOf.NeutralEvent);
                if (Settings.CopySourceBillSettings)
                {
                    int copiedBillCount = Ad2.CopySourceBillSettingsToGeneratedRecipes();
                    Messages.Message(
                        "BRG.sourceBillsCopied".Translate(copiedBillCount),
                        MessageTypeDefOf.NeutralEvent);
                }
            }
            catch (Exception exception)
            {
                Log.Error("[BulkRecipeGenerator]: Failed to refresh generated recipes: " + exception);
                Messages.Message(
                    "BRG.recipesRefreshFailed".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
            }
        }

        private void RemoveGeneratedBills()
        {
            try
            {
                // Re-scan only after explicit confirmation so the latest bill state is used.
                List<Bill> bills = Ad2.FindRecipesUses();
                foreach (Bill bill in bills)
                    bill.billStack.Delete(bill);

                Messages.Message(
                    "BRG.billsremoved".Translate(bills.Count),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception exception)
            {
                Log.Warning("[BulkRecipeGenerator]: Could not scan current maps for generated bills: " + exception);
                Messages.Message(
                    "BRG.removeBillsUnavailable".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
            }
        }

        private void DrawPresetList(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 26f), "BRG.presets".Translate());

            Rect listRect = new Rect(inner.x, inner.y + 28f, inner.width,
                Mathf.Max(30f, inner.height - 116f));
            const float rowHeight = 48f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f,
                Mathf.Max(listRect.height, Settings.presets.Count * rowHeight));

            Widgets.BeginScrollView(listRect, ref presetScroll, viewRect);
            for (int index = 0; index < Settings.presets.Count; index++)
            {
                BulkRecipePreset preset = Settings.presets[index];
                Rect row = new Rect(0f, index * rowHeight, viewRect.width, 44f);
                if (index == selectedPresetIndex)
                    Widgets.DrawHighlightSelected(row);
                if (Widgets.ButtonInvisible(row))
                {
                    selectedPresetIndex = index;
                    multiplierBuffer = "2";
                    confirmDelete = false;
                    pendingDeletePreset = null;
                }

                Widgets.Label(new Rect(row.x + 6f, row.y + 2f, row.width - 12f, 20f),
                    preset.name ?? string.Empty);
                string status = (preset.active ? "BRG.enabled" : "BRG.disabled").Translate().ToString();
                string recipeSummary = (preset.allRecipes ? "BRG.presetRecipeAll" : "BRG.presetRecipeSelected")
                    .Translate(preset.recipeDefNames?.Count ?? 0).ToString();

                Color oldColor = GUI.color;
                GUI.color = Color.gray;
                Widgets.Label(new Rect(row.x + 6f, row.y + 22f, row.width - 12f, 18f),
                    status + "  |  " + recipeSummary);
                GUI.color = oldColor;
            }
            Widgets.EndScrollView();

            float rowY = inner.yMax - 76f;
            float firstWidth = (inner.width - 4f) / 2f;
            if (Widgets.ButtonText(new Rect(inner.x, rowY, firstWidth, 32f), "BRG.addPreset".Translate()))
                AddPreset();
            if (Widgets.ButtonText(new Rect(inner.x + firstWidth + 4f, rowY, firstWidth, 32f), "BRG.duplicatePreset".Translate()))
                DuplicatePreset();

            rowY += 36f;
            float buttonGap = 4f;
            float buttonWidth = (inner.width - buttonGap * 2f) / 3f;
            if (Widgets.ButtonText(new Rect(inner.x, rowY, buttonWidth, 32f), "↑"))
                MovePreset(-1);
            if (Widgets.ButtonText(new Rect(inner.x + buttonWidth + buttonGap, rowY, buttonWidth, 32f), "↓"))
                MovePreset(1);
            if (Widgets.ButtonText(new Rect(inner.x + (buttonWidth + buttonGap) * 2f, rowY, buttonWidth, 32f), "−"))
                RequestRemovePreset();
        }

        private void DrawPresetDetails(Rect rect, BulkRecipePreset preset)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            preset.recipeDefNames ??= new List<string>();
            preset.workbenchDefNames ??= new List<string>();
            preset.multipliers ??= new List<int>();
            preset.enabledMultipliers ??= new List<int>();

            Rect footerRect = new Rect(inner.x, inner.yMax - 38f, inner.width, 34f);
            Rect scrollRect = new Rect(inner.x, inner.y, inner.width, Mathf.Max(40f, inner.height - 44f));
            float contentHeight = 560f + preset.multipliers.Count * 28f;
            Rect viewRect = new Rect(0f, 0f, scrollRect.width - 16f, Mathf.Max(scrollRect.height, contentHeight));

            Widgets.BeginScrollView(scrollRect, ref detailsScroll, viewRect);
            float y = 0f;
            Widgets.Label(new Rect(0f, y, viewRect.width, 26f), "BRG.selectedPreset".Translate());
            y += 30f;

            Widgets.Label(new Rect(0f, y, 88f, 28f), "BRG.presetName".Translate());
            preset.name = Widgets.TextField(new Rect(92f, y, viewRect.width - 92f, 28f), preset.name ?? string.Empty);
            y += 34f;

            Widgets.CheckboxLabeled(new Rect(0f, y, viewRect.width, 28f), "BRG.enabled".Translate(), ref preset.active);
            y += 34f;

            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "BRG.recipeTargets".Translate());
            y += 26f;
            Widgets.CheckboxLabeled(new Rect(0f, y, viewRect.width, 28f), "BRG.allRecipes".Translate(), ref preset.allRecipes);
            TooltipHandler.TipRegion(new Rect(0f, y, viewRect.width, 28f), "BRG.allRecipesInfo".Translate());
            y += 32f;

            if (preset.allRecipes)
            {
                Widgets.Label(new Rect(0f, y, viewRect.width, 28f), "BRG.allRecipesSummary".Translate());
                y += 32f;
            }
            else
            {
                Widgets.Label(new Rect(0f, y, viewRect.width, 24f),
                    "BRG.selectedRecipesSummary".Translate(preset.recipeDefNames.Count));
                y += 26f;
                Rect previewRect = new Rect(0f, y, viewRect.width, 64f);
                string preview = GetRecipePreview(preset);
                Widgets.Label(previewRect, preview);
                TooltipHandler.TipRegion(previewRect, preview);
                y += 68f;
                if (Widgets.ButtonText(new Rect(0f, y, viewRect.width, 34f),
                    "BRG.selectRecipes".Translate(preset.recipeDefNames.Count)))
                    Find.WindowStack.Add(new DefSelectionWindow(preset, true, this));
                y += 40f;
            }

            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "BRG.workbenchTargets".Translate());
            y += 26f;
            bool previousAllWorkbenches = preset.allWorkbenches;
            Widgets.CheckboxLabeled(new Rect(0f, y, viewRect.width, 28f),
                "BRG.allWorkbenches".Translate(), ref preset.allWorkbenches);
            if (previousAllWorkbenches != preset.allWorkbenches)
                preset.restrictToSelectedWorkbenches = !preset.allWorkbenches;
            TooltipHandler.TipRegion(new Rect(0f, y, viewRect.width, 28f), "BRG.allWorkbenchesInfo".Translate());
            y += 32f;

            if (preset.allWorkbenches)
            {
                Widgets.Label(new Rect(0f, y, viewRect.width, 26f), "BRG.allWorkbenchesSummary".Translate());
                y += 30f;
            }
            else
            {
                string summary = preset.workbenchDefNames.Count > 0
                    ? "BRG.selectedWorkbenchesSummary".Translate(preset.workbenchDefNames.Count).ToString()
                    : "BRG.noWorkbenchesSelected".Translate().ToString();
                Widgets.Label(new Rect(0f, y, viewRect.width, 28f), summary);
                y += 32f;
                if (Widgets.ButtonText(new Rect(0f, y, viewRect.width, 34f),
                    "BRG.selectWorkbenches".Translate(preset.workbenchDefNames.Count)))
                    Find.WindowStack.Add(new DefSelectionWindow(preset, false, this));
                y += 40f;
            }

            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "BRG.presetMultipliers".Translate());
            y += 26f;
            foreach (int factor in new List<int>(preset.multipliers))
            {
                bool enabled = preset.enabledMultipliers.Contains(factor);
                Widgets.CheckboxLabeled(new Rect(0f, y, viewRect.width - 82f, 24f), factor + "x", ref enabled);
                if (enabled)
                {
                    if (!preset.enabledMultipliers.Contains(factor))
                        preset.enabledMultipliers.Add(factor);
                }
                else
                    preset.enabledMultipliers.Remove(factor);

                if (Widgets.ButtonText(new Rect(viewRect.width - 76f, y, 72f, 24f), "BRG.removeMultiplier".Translate()))
                    Settings.RemoveMultiplier(preset, factor);
                y += 28f;
            }

            Widgets.Label(new Rect(0f, y, 110f, 26f), "BRG.addMultiplier".Translate());
            multiplierBuffer = Widgets.TextField(new Rect(114f, y, 78f, 26f), multiplierBuffer ?? "2");
            if (Widgets.ButtonText(new Rect(198f, y, 86f, 26f), "BRG.add".Translate()))
            {
                if (int.TryParse(multiplierBuffer, out int factor) && Settings.AddMultiplier(preset, factor))
                    multiplierBuffer = "2";
                else
                    Messages.Message("BRG.invalidMultiplier".Translate(), MessageTypeDefOf.RejectInput, false);
            }

            y += 34f;
            Widgets.Label(new Rect(0f, y, viewRect.width, 48f), "BRG.targetRule".Translate());
            Widgets.EndScrollView();

            if (confirmDelete && pendingDeletePreset != null)
            {
                Widgets.Label(new Rect(footerRect.x, footerRect.y, footerRect.width, 18f),
                    "BRG.confirmRemove".Translate(pendingDeletePreset.name));
                float half = (footerRect.width - 8f) / 2f;
                if (Widgets.ButtonText(new Rect(footerRect.x, footerRect.y + 18f, half, 30f), "BRG.delete".Translate()))
                    RemovePreset();
                if (Widgets.ButtonText(new Rect(footerRect.x + half + 8f, footerRect.y + 18f, half, 30f), "BRG.cancel".Translate()))
                {
                    confirmDelete = false;
                    pendingDeletePreset = null;
                }
            }
            else if (Widgets.ButtonText(new Rect(footerRect.xMax - 150f, footerRect.y, 150f, 32f), "BRG.save".Translate()))
                SaveSettings();
        }

        private string GetRecipePreview(BulkRecipePreset preset)
        {
            string cacheKey = string.Join("\u001f",
                (preset.recipeDefNames ?? new List<string>()).OrderBy(key => key, StringComparer.OrdinalIgnoreCase));
            if (cacheKey == recipePreviewKey && recipePreviewValue != null)
                return recipePreviewValue;

            recipePreviewKey = cacheKey;
            if (preset.recipeDefNames == null || preset.recipeDefNames.Count == 0)
            {
                recipePreviewValue = "BRG.noRecipesSelected".Translate().ToString();
                return recipePreviewValue;
            }

            List<RecipeDef> selected = DefDatabase<RecipeDef>.AllDefsListForReading
                .Where(recipe => !Ad2.IsNewRecipe(recipe) && DefIdentity.Matches(preset.recipeDefNames, recipe))
                .OrderBy(recipe => recipe.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (selected.Count == 0)
            {
                recipePreviewValue = "BRG.noLoadedRecipes".Translate(preset.recipeDefNames.Count).ToString();
                return recipePreviewValue;
            }

            List<string> lines = selected.Take(3).Select(recipe => recipe.LabelCap.ToString()).ToList();
            if (selected.Count > lines.Count)
                lines.Add("BRG.previewMoreRecipes".Translate(selected.Count - lines.Count).ToString());
            recipePreviewValue = string.Join("\n", lines);
            return recipePreviewValue;
        }

        private void AddPreset()
        {
            List<int> defaultFactors = new() { 5, 10, 25, 50 };
            BulkRecipePreset preset = new BulkRecipePreset
            {
                name = "BRG.newPreset".Translate().ToString() + " " + (Settings.presets.Count + 1),
                active = true,
                multipliers = new List<int>(defaultFactors),
                enabledMultipliers = new List<int>(defaultFactors),
                allRecipes = false,
                recipeScopeInitialized = true,
                allWorkbenches = true,
                restrictToSelectedWorkbenches = false
            };

            Settings.presets.Insert(0, preset);
            selectedPresetIndex = 0;
            multiplierBuffer = "2";
            confirmDelete = false;
            pendingDeletePreset = null;
            detailsScroll = Vector2.zero;
        }

        private void DuplicatePreset()
        {
            BulkRecipePreset copy = Settings.presets[selectedPresetIndex].Copy();
            Settings.presets.Insert(0, copy);
            selectedPresetIndex = 0;
            multiplierBuffer = "2";
            confirmDelete = false;
            pendingDeletePreset = null;
            detailsScroll = Vector2.zero;
        }

        private void RequestRemovePreset()
        {
            if (Settings.presets.Count <= 1)
                return;

            pendingDeletePreset = Settings.presets[selectedPresetIndex];
            confirmDelete = true;
        }

        private void RemovePreset()
        {
            if (Settings.presets.Count <= 1)
            {
                confirmDelete = false;
                pendingDeletePreset = null;
                return;
            }

            int deleteIndex = Settings.presets.IndexOf(pendingDeletePreset);
            if (deleteIndex < 0)
            {
                confirmDelete = false;
                pendingDeletePreset = null;
                return;
            }

            Settings.presets.RemoveAt(deleteIndex);
            selectedPresetIndex = Mathf.Clamp(
                selectedPresetIndex > deleteIndex
                    ? selectedPresetIndex - 1
                    : selectedPresetIndex,
                0,
                Settings.presets.Count - 1);

            multiplierBuffer = "2";
            confirmDelete = false;
            pendingDeletePreset = null;
            detailsScroll = Vector2.zero;
        }

        private void MovePreset(int direction)
        {
            int targetIndex = selectedPresetIndex + direction;
            if (targetIndex < 0 || targetIndex >= Settings.presets.Count)
                return;

            BulkRecipePreset preset = Settings.presets[selectedPresetIndex];
            Settings.presets.RemoveAt(selectedPresetIndex);
            Settings.presets.Insert(targetIndex, preset);
            selectedPresetIndex = targetIndex;
        }

        public void SaveSettings()
        {
            Settings.EnsureValid();
            WriteSettings();
            Messages.Message(
                "BRG.restartRequired".Translate(),
                MessageTypeDefOf.NeutralEvent);
        }
    }
}
