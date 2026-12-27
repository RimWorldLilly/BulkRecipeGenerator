using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Ad2mod
{
    public class BulkRecipeBillTracker : GameComponent
    {
        private Dictionary<string, string> sourceBillIdsByGeneratedBillId =
            new Dictionary<string, string>();

        public BulkRecipeBillTracker(Game game)
        {
        }

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Collections.Look(
                ref sourceBillIdsByGeneratedBillId,
                "sourceBillIdsByGeneratedBillId",
                LookMode.Value,
                LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                sourceBillIdsByGeneratedBillId ??= new Dictionary<string, string>();
        }

        public bool HasSource(Bill generatedBill)
        {
            if (generatedBill == null || generatedBill.recipe == null)
                return false;

            sourceBillIdsByGeneratedBillId ??= new Dictionary<string, string>();
            return sourceBillIdsByGeneratedBillId.ContainsKey(generatedBill.GetUniqueLoadID());
        }

        public bool IsCopyOf(Bill generatedBill, Bill sourceBill)
        {
            if (generatedBill == null || generatedBill.recipe == null ||
                sourceBill == null || sourceBill.recipe == null)
                return false;

            sourceBillIdsByGeneratedBillId ??= new Dictionary<string, string>();
            return sourceBillIdsByGeneratedBillId.TryGetValue(
                       generatedBill.GetUniqueLoadID(),
                       out string sourceBillId) &&
                   string.Equals(
                       sourceBillId,
                       sourceBill.GetUniqueLoadID(),
                       StringComparison.Ordinal);
        }

        public void RegisterCopy(Bill generatedBill, Bill sourceBill)
        {
            if (generatedBill == null || generatedBill.recipe == null ||
                sourceBill == null || sourceBill.recipe == null)
                return;

            sourceBillIdsByGeneratedBillId ??= new Dictionary<string, string>();
            sourceBillIdsByGeneratedBillId[generatedBill.GetUniqueLoadID()] =
                sourceBill.GetUniqueLoadID();
        }
    }
}
