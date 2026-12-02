using HarmonyLib;
using Verse;

namespace Ad2mod;

[HarmonyPatch(typeof(RecipeDef), nameof(RecipeDef.AvailableNow), MethodType.Getter)]
public static class RecipeDef_AvailableNow
{
    public static bool Postfix(bool __result, RecipeDef __instance)
    {
        if (__instance.IsSurgery || Ad2Mod.Settings.UseRightClickMenu)
        {
            return __result;
        }

        if (!__result)
        {
            return false;
        }

        // Bulk recipes are now generated only for enabled multipliers.
        // There is no longer a separate x5-only availability setting.
        return true;
    }
}
