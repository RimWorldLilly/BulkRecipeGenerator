using System.Collections.Generic;
using Verse;

namespace Ad2mod;

public class Ad2Settings : ModSettings
{
    public List<int> Multipliers = new() { 5, 10, 25, 50 };
    public List<int> EnabledMultipliers = new() { 5, 10, 25, 50 };
    public bool MakeBulkForQuality = true;
    public int MaxTimeCutoff = 120;
    public bool UseMaxTimeCutoff = true;
    public bool UseRightClickMenu = true;
    public bool UseSameQualityForAll;
    public bool VerboseLogging;

    public bool IsFactorEnabled(int factor) => EnabledMultipliers?.Contains(factor) == true;

    public bool AddMultiplier(int factor)
    {
        if (factor < 2 || factor > 1000000 || Multipliers.Contains(factor)) return false;
        Multipliers.Add(factor);
        Multipliers.Sort();
        EnabledMultipliers.Add(factor);
        EnabledMultipliers.Sort();
        return true;
    }

    public void RemoveMultiplier(int factor)
    {
        Multipliers.Remove(factor);
        EnabledMultipliers.Remove(factor);
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref MaxTimeCutoff, "maxtimecutoff", 120);
        Scribe_Values.Look(ref UseMaxTimeCutoff, "useMaxTimeCutoff", true);
        Scribe_Collections.Look(ref Multipliers, "multipliers", LookMode.Value);
        Scribe_Collections.Look(ref EnabledMultipliers, "enabledMultipliers", LookMode.Value);
        Scribe_Values.Look(ref VerboseLogging, "verboseLogging");
        Scribe_Values.Look(ref UseRightClickMenu, "useRightClickMenu", true);
        Scribe_Values.Look(ref MakeBulkForQuality, "makeBulkForQuality", true);
        Scribe_Values.Look(ref UseSameQualityForAll, "useSameQualityForAll");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            Multipliers ??= new List<int> { 5, 10, 25, 50 };
            EnabledMultipliers ??= new List<int>(Multipliers);
            Multipliers.RemoveAll(factor => factor < 2 || factor > 1000000);
            Multipliers = new List<int>(new SortedSet<int>(Multipliers));
            EnabledMultipliers.RemoveAll(factor => !Multipliers.Contains(factor));
        }
        base.ExposeData();
    }
}