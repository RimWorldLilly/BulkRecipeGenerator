using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Ad2mod
{
    [StaticConstructorOnStartup]
    public static class Ad2
    {
        private static readonly Dictionary<RecipeDef, List<RecipeDef>> dictOn = new();
        private static readonly Dictionary<RecipeDef, RecipeDef> dictNo = new();
        private static readonly Dictionary<string, RecipeDef> dictLr = new();
        private static readonly Dictionary<RecipeDef, HashSet<ThingDef>> dictUsers = new();
        private static readonly ThingDef GeneratedUnfinishedBulkItems;

        static Ad2()
        {
            GeneratedUnfinishedBulkItems = ThingDef.Named("GeneratedUnfinishedBulkItems");
            new Harmony("com.local.anon.ad2").PatchAll(Assembly.GetExecutingAssembly());
            genRecipes();
        }

        private static string transformRecipeLabel(string value)
        {
            if (value.NullOrEmpty())
                value = "(missing label)";
            return value.TrimEnd();
        }

        private static void logMessage(string message, bool forced = false, bool warning = false)
        {
            if (!forced && (Ad2Mod.Settings == null || !Ad2Mod.Settings.VerboseLogging))
                return;

            if (warning)
            {
                Log.Warning("[BulkRecipeGenerator]: " + message);
                return;
            }

            Log.Message("[BulkRecipeGenerator]: " + message);
        }

        private static void rememberRecipeLabel(RecipeDef recipe)
        {
            string label = transformRecipeLabel(recipe.LabelCap);
            if (dictLr.TryAdd(label, recipe))
                return;
            if (dictLr[label] == recipe)
                return;

            logMessage("Ambiguous recipe label: " + label + ". Right-click menu lookup is disabled for this label.", false, true);
            dictLr[label] = null;
        }

        private static void rememberNewRecipe(RecipeDef source, RecipeDef generated)
        {
            if (!dictOn.ContainsKey(source))
                dictOn.Add(source, new List<RecipeDef>());

            dictOn[source].Add(generated);
            if (!dictNo.TryAdd(generated, source))
            {
                Log.Error("[BulkRecipeGenerator]: dictNo already contains " + generated.defName);
                return;
            }

            rememberRecipeLabel(source);
            rememberRecipeLabel(generated);
        }

        public static bool IsSrcRecipe(RecipeDef recipe) => dictOn.ContainsKey(recipe);
        public static bool IsNewRecipe(RecipeDef recipe) => dictNo.ContainsKey(recipe);

        // Keep the selector and generation pipeline on the same eligibility rules.
        public static bool IsEligibleSourceRecipe(RecipeDef recipe)
        {
            // Surgery/treatment recipes also use RecipeDef, but do not manufacture a product.
            if (recipe == null || IsNewRecipe(recipe) || recipe.IsSurgery ||
                recipe.ingredients == null || recipe.ingredients.Count == 0 ||
                recipe.products == null || recipe.products.Count != 1 ||
                recipe.ProducedThingDef == null)
                return false;

            if (!Ad2Mod.Settings.MakeBulkForQuality &&
                recipe.products[0].thingDef.HasComp(typeof(CompQuality)))
                return false;

            if (Ad2Mod.Settings.UseMaxTimeCutoff &&
                recipe.WorkAmountTotal(null) > Ad2Mod.Settings.MaxTimeCutoff * 60)
                return false;

            return recipe.AllRecipeUsers?.Any(user => user != null && user.IsWorkTable) == true;
        }
        public static RecipeDef GetSrcRecipe(RecipeDef recipe) => dictNo.TryGetValue(recipe, out RecipeDef source) ? source : null;
        public static List<RecipeDef> GetNewRecipesList(RecipeDef recipe) => dictOn.TryGetValue(recipe, out List<RecipeDef> generated) ? generated : null;
        public static RecipeDef GetRecipeByLabel(string label) => dictLr.TryGetValue(label, out RecipeDef recipe) ? recipe : null;

        public static bool IsAvailableOn(RecipeDef generated, ThingDef workbench)
        {
            return generated != null && workbench != null &&
                dictUsers.TryGetValue(generated, out HashSet<ThingDef> users) &&
                users.Contains(workbench);
        }

        public static List<Bill> FindRecipesUses()
        {
            if (Find.Maps == null)
                throw new Exception("Find.Maps == null");

            List<Bill> result = new List<Bill>();
            foreach (Map map in Find.Maps)
            {
                foreach (Building_WorkTable worktable in map.listerBuildings.AllBuildingsColonistOfClass<Building_WorkTable>())
                {
                    foreach (Bill bill in worktable.BillStack)
                    {
                        if (IsNewRecipe(bill.recipe))
                            result.Add(bill);
                    }
                }
            }

            return result;
        }

        public static int RefreshGeneratedRecipes()
        {
            // Capture old generated recipes still referenced by live bills before replacing the Defs.
            HashSet<RecipeDef> recipesUsedByBills = Find.Maps == null
                ? new HashSet<RecipeDef>()
                : new HashSet<RecipeDef>(FindRecipesUses().Select(bill => bill.recipe));

            List<RecipeDef> previousGenerated = dictUsers.Keys.ToList();
            if (previousGenerated.Count > 0)
            {
                MethodInfo removeMethod = typeof(DefDatabase<RecipeDef>)
                    .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(method =>
                    {
                        if (method.Name != "Remove")
                            return false;

                        ParameterInfo[] parameters = method.GetParameters();
                        return parameters.Length == 1 &&
                            parameters[0].ParameterType.IsAssignableFrom(typeof(RecipeDef));
                    });

                if (removeMethod == null)
                    throw new MissingMethodException(
                        "Could not find DefDatabase<RecipeDef>.Remove(RecipeDef).");

                foreach (RecipeDef recipe in previousGenerated)
                {
                    if (DefDatabase<RecipeDef>.GetNamedSilentFail(recipe.defName) != recipe)
                        continue;

                    removeMethod.Invoke(null, new object[] { recipe });
                }
            }

            // Keep only old generated Def references that are still used by bills.
            foreach (RecipeDef trackedRecipe in dictNo.Keys.ToList())
            {
                if (!recipesUsedByBills.Contains(trackedRecipe))
                    dictNo.Remove(trackedRecipe);
            }

            dictOn.Clear();
            dictLr.Clear();
            dictUsers.Clear();

            // Rebuild from the current in-memory preset settings.
            genRecipes();

            // Every workbench may have cached an old generated recipe target.
            foreach (ThingDef thingDef in DefDatabase<ThingDef>.AllDefsListForReading)
                Traverse.Create(thingDef).Field("allRecipesCached").SetValue(null);

            return dictUsers.Count;
        }

        public static int CopySourceBillSettingsToGeneratedRecipes()
        {
            if (Find.Maps == null || Current.Game == null)
                return 0;

            BulkRecipeBillTracker tracker = Current.Game.GetComponent<BulkRecipeBillTracker>();
            if (tracker == null)
            {
                logMessage("Could not find the bulk recipe Bill tracker; source Bill settings were not copied.", true, true);
                return 0;
            }

            int copiedCount = 0;

            foreach (Map map in Find.Maps)
            {
                if (map == null)
                    continue;

                foreach (Building_WorkTable worktable in map.listerBuildings.AllBuildingsColonistOfClass<Building_WorkTable>())
                {
                    BillStack billStack = worktable?.BillStack;
                    if (billStack == null)
                        continue;

                    // Snapshot source bills so newly added variants are never processed as sources.
                    List<Bill> sourceBills = billStack.Bills
                        .Where(bill => bill is Bill_Production &&
                                       bill.recipe != null &&
                                       !IsNewRecipe(bill.recipe))
                        .ToList();

                    foreach (Bill sourceBill in sourceBills)
                    {
                        List<RecipeDef> generatedRecipes = GetNewRecipesList(sourceBill.recipe);
                        if (generatedRecipes == null || generatedRecipes.Count == 0)
                            continue;

                        foreach (RecipeDef generatedRecipe in generatedRecipes)
                        {
                            if (!IsAvailableOn(generatedRecipe, worktable.def))
                                continue;

                            bool alreadyCopied = billStack.Bills.Any(existingBill =>
                                existingBill != null &&
                                existingBill.recipe != null &&
                                existingBill.recipe.defName == generatedRecipe.defName &&
                                tracker.IsCopyOf(existingBill, sourceBill));

                            if (alreadyCopied)
                                continue;

                            // Adopt an existing untracked variant plan without changing any user settings.
                            Bill existingUntracked = billStack.Bills.FirstOrDefault(existingBill =>
                                existingBill != null &&
                                existingBill.recipe != null &&
                                existingBill.recipe.defName == generatedRecipe.defName &&
                                !tracker.HasSource(existingBill));

                            if (existingUntracked != null)
                            {
                                tracker.RegisterCopy(existingUntracked, sourceBill);
                                continue;
                            }

                            try
                            {
                                Bill copiedBill = sourceBill.Clone();
                                if (copiedBill is not Bill_Production)
                                    continue;

                                copiedBill.recipe = generatedRecipe;
                                copiedBill.InitializeAfterClone();
                                billStack.AddBill(copiedBill);
                                tracker.RegisterCopy(copiedBill, sourceBill);

                                // Keep generated plans directly below their source in multiplier order.
                                int insertIndex = billStack.IndexOf(sourceBill) + 1;
                                while (insertIndex < billStack.Count &&
                                       tracker.IsCopyOf(billStack[insertIndex], sourceBill))
                                {
                                    insertIndex++;
                                }

                                int copiedIndex = billStack.IndexOf(copiedBill);
                                if (insertIndex < copiedIndex)
                                    billStack.Reorder(copiedBill, insertIndex - copiedIndex);

                                copiedCount++;
                            }
                            catch (Exception exception)
                            {
                                logMessage(
                                    "Could not copy Bill settings for " + sourceBill.recipe.defName +
                                    " to " + generatedRecipe.defName + ": " + exception,
                                    true,
                                    true);
                            }
                        }
                    }
                }
            }

            return copiedCount;
        }

        private static RecipeDef mkNewRecipe(RecipeDef source, int factor, List<ThingDef> targetUsers)
        {
            if (source.ingredients.Count == 0 || source.products.Count != 1)
                return null;

            RecipeDef generated = new RecipeDef
            {
                defName = source.defName + "_" + factor + "x",
                label = source.label + " x" + factor,
                description = source.description + " (x" + factor + ")",
                jobString = source.jobString,
                modContentPack = source.modContentPack,
                workSpeedStat = source.workSpeedStat,
                efficiencyStat = source.efficiencyStat,
                fixedIngredientFilter = source.fixedIngredientFilter,
                productHasIngredientStuff = source.productHasIngredientStuff,
                workSkill = source.workSkill,
                workSkillLearnFactor = source.workSkillLearnFactor,
                skillRequirements = source.skillRequirements.ListFullCopyOrNull(),
                recipeUsers = targetUsers,
                unfinishedThingDef = GeneratedUnfinishedBulkItems,
                effectWorking = source.effectWorking,
                soundWorking = source.soundWorking,
                allowMixingIngredients = source.allowMixingIngredients,
                defaultIngredientFilter = source.defaultIngredientFilter,
                researchPrerequisite = source.researchPrerequisite,
                factionPrerequisiteTags = source.factionPrerequisiteTags
            };

            if (!Ad2Mod.Settings.UseSameQualityForAll && source.products[0].thingDef.HasComp(typeof(CompQuality)))
            {
                for (int index = 0; index < factor; index++)
                    generated.products.Add(new ThingDefCountClass(source.products[0].thingDef, source.products[0].count));
            }
            else
            {
                generated.products.Add(new ThingDefCountClass(
                    source.products[0].thingDef, source.products[0].count * factor));
            }

            List<IngredientCount> newIngredients = new List<IngredientCount>();
            foreach (IngredientCount ingredient in source.ingredients)
            {
                IngredientCount newIngredient = new IngredientCount();
                newIngredient.SetBaseCount(ingredient.GetBaseCount() * factor);
                newIngredient.filter = ingredient.filter;
                newIngredients.Add(newIngredient);
            }

            generated.ingredients = newIngredients;
            generated.workAmount = source.WorkAmountTotal(null) * factor;

            Type ingredientValueGetterClass = (Type)Traverse.Create(source)
                .Field("ingredientValueGetterClass").GetValue();
            Traverse.Create(generated).Field("ingredientValueGetterClass")
                .SetValue(ingredientValueGetterClass);

            return generated;
        }

        private static void genRecipes()
        {
            List<ThingDef> recipesUsers = new List<ThingDef>();

            // DefDatabase.Add below mutates AllDefsListForReading. Iterate a snapshot
            // so the enumerator stays valid and generated recipes are not reprocessed
            // as source recipes during this initialization pass.
            List<RecipeDef> sourceRecipes =
                DefDatabase<RecipeDef>.AllDefsListForReading.ToList();

            foreach (RecipeDef recipe in sourceRecipes)
            {
                if (!IsEligibleSourceRecipe(recipe))
                    continue;

                Dictionary<int, HashSet<ThingDef>> factorTargets =
                    Ad2Mod.Settings.GetApplicableTargets(recipe);

                foreach (KeyValuePair<int, HashSet<ThingDef>> entry in factorTargets.OrderBy(entry => entry.Key))
                {
                    int factor = entry.Key;
                    if (Ad2Mod.Settings.UseMaxTimeCutoff &&
                        (double)factor * recipe.WorkAmountTotal(null) > Ad2Mod.Settings.MaxTimeCutoff * 60d)
                        continue;

                    List<ThingDef> targetUsers = entry.Value
                        .Where(user => user != null)
                        .ToList();
                    if (targetUsers.Count == 0)
                        continue;

                    RecipeDef generated = mkNewRecipe(recipe, factor, targetUsers);
                    if (generated == null)
                    {
                        logMessage("Could not generate a bulk recipe for " + recipe.defName, false, true);
                        continue;
                    }

                    generated.ResolveReferences();
                    DefDatabase<RecipeDef>.Add(generated);
                    rememberNewRecipe(recipe, generated);
                    dictUsers[generated] = new HashSet<ThingDef>(targetUsers);

                    foreach (ThingDef user in targetUsers)
                    {
                        if (!recipesUsers.Contains(user))
                            recipesUsers.Add(user);
                    }
                }
            }

            // Invalidate cached recipe lists after all generated Defs have been registered.
            foreach (ThingDef user in recipesUsers)
                Traverse.Create(user).Field("allRecipesCached").SetValue(null);
        }
    }
}
