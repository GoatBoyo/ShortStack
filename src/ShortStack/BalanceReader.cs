using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using NativeItems = Il2CppSystem.Collections.Generic.IEnumerable<EFT.InventoryLogic.Item>;

namespace ShortStack
{
    internal static class BalanceReader
    {
        internal static CurrencyTotals ReadTotals(NativeItems inventoryItems)
        {
            var totals = new CurrencyTotals();
            var counted = new HashSet<string>();
            foreach (var root in inventoryItems)
            {
                if (root == null) continue;
                if (root.TryCast<ContainerCollection>() == null)
                {
                    Count(root, counted, ref totals);
                    continue;
                }
                foreach (var item in ItemExtensions.GetAllItems(root))
                    if (item != null) Count(item, counted, ref totals);
            }
            return totals;
        }

        private static void Count(Item item, HashSet<string> counted, ref CurrencyTotals totals)
        {
            if (item.Template == null) return;
            string id = item.StringTemplateId;
            if (!CurrencyTotals.IsBalanceItem(id) || !counted.Add(item.Id)) return;
            bool locked = item.PinLockState == EItemPinLockState.Locked;
            bool inStash = id == CurrencyTotals.BitcoinId && !locked && IsInStash(item);
            totals.Add(id, item.StackObjectsCount, locked, inStash);
        }

        private static bool IsInStash(Item item)
        {
            var address = item.CurrentAddress;
            if (address == null) return false;
            var context = ItemUiContext.Instance;
            var stash = context != null ? context._inventory?.Stash : null;
            if (stash != null)
                return ItemExtensions.IsChildOf(address, stash, false);

            foreach (var parent in ItemExtensions.GetAllParentItems(address, false))
            {
                if (parent == null) continue;
                if (parent.TryCast<SortingTable>() != null) return false;
                if (parent.TryCast<Stash>() != null) return true;
            }
            return false;
        }
    }
}
