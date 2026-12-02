using Verse;

namespace Ad2mod;

public class Ad2Settings : ModSettings
{
    public bool MakeBulkFor5x = true;
    public bool MakeBulkFor10x = true;
    public bool MakeBulkFor25x = true;
    public bool MakeBulkFor50x = true;
    public bool MakeBulkForQuality = true;
    public int MaxTimeCutoff = 120;
    public bool UseRightClickMenu = true;
    public bool UseSameQualityForAll;
    public bool VerboseLogging;

    public bool IsFactorEnabled(int factor) => factor switch
    {
        5 => MakeBulkFor5x,
        10 => MakeBulkFor10x,
        25 => MakeBulkFor25x,
        50 => MakeBulkFor50x,
        _ => false
    };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref MaxTimeCutoff, "maxtimecutoff", 120);
        Scribe_Values.Look(ref MakeBulkFor5x, "makeBulkFor5x", true);
        Scribe_Values.Look(ref MakeBulkFor10x, "makeBulkFor10x", true);
        Scribe_Values.Look(ref MakeBulkFor25x, "makeBulkFor25x", true);
        Scribe_Values.Look(ref MakeBulkFor50x, "makeBulkFor50x", true);
        Scribe_Values.Look(ref VerboseLogging, "verboseLogging");
        Scribe_Values.Look(ref UseRightClickMenu, "useRightClickMenu", true);
        Scribe_Values.Look(ref MakeBulkForQuality, "makeBulkForQuality", true);
        Scribe_Values.Look(ref UseSameQualityForAll, "useSameQualityForAll");
        base.ExposeData();
    }
}