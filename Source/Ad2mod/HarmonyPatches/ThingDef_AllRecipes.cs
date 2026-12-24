using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace Ad2mod
{
    [HarmonyPatch(typeof(ThingDef), nameof(ThingDef.AllRecipes), MethodType.Getter)]
    public static class ThingDef_AllRecipes
    {
        public static void Prefix(ref bool __state, List<RecipeDef> ___allRecipesCached)
        {
            __state = ___allRecipesCached == null;
        }

        public static List<RecipeDef> Postfix(
            List<RecipeDef> __result,
            ref List<RecipeDef> ___allRecipesCached,
            bool __state,
            ThingDef __instance)
        {
            if (!__state)
                return __result;

            List<RecipeDef> result = new List<RecipeDef>();
            foreach (RecipeDef recipe in __result)
            {
                if (Ad2.IsNewRecipe(recipe))
                    continue;

                result.Add(recipe);
                List<RecipeDef> generatedRecipes = Ad2.GetNewRecipesList(recipe);
                if (generatedRecipes == null)
                    continue;

                foreach (RecipeDef generated in generatedRecipes)
                {
                    if (Ad2.IsAvailableOn(generated, __instance))
                        result.Add(generated);
                }
            }

            ___allRecipesCached = result;
            return result;
        }
    }
}
