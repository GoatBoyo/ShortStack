using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Attributes;
using System;
using System.Threading;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;

namespace ShortStack
{
    internal sealed class MoneyPanelRefresh : MonoBehaviour
    {
        public MoneyPanelRefresh(System.IntPtr pointer) : base(pointer) { }

        private static int _inventoryRevision;
        private int _displayedRevision;
        private Func<bool> _refresh;
        private const int RetryLimit = 2;
        private int _retriesLeft;
        private bool _refreshOnEnable;

        [HideFromIl2Cpp]
        internal static void InventoryChanged() => Interlocked.Increment(ref _inventoryRevision);

        [HideFromIl2Cpp]
        internal void Configure(Func<bool> refresh)
        {
            _refresh = refresh;
            Refresh(Volatile.Read(ref _inventoryRevision));
        }

        private void OnEnable() => _refreshOnEnable = true;

        private void LateUpdate()
        {
            if (_refresh == null) return;

            int revision = Volatile.Read(ref _inventoryRevision);
            if (_refreshOnEnable || _displayedRevision != revision)
            {
                Refresh(revision);
            }
            else if (_retriesLeft > 0)
            {
                _retriesLeft--;
                if (_refresh()) _retriesLeft = 0;
            }
        }

        [HideFromIl2Cpp]
        private void Refresh(int revision)
        {
            _refreshOnEnable = false;
            _displayedRevision = revision;
            _retriesLeft = _refresh() ? 0 : RetryLimit;
        }

        private void OnDestroy() => _refresh = null;
    }

    [HarmonyPatch(typeof(ItemController), nameof(ItemController.RaiseEvent), typeof(RefreshItemEventArgs))]
    internal static class ItemRefreshPatch
    {
        private static void Prefix(RefreshItemEventArgs __0) => BalanceEvents.Observe(__0);
    }

    [HarmonyPatch(typeof(ItemController), nameof(ItemController.RaiseAddEvent), typeof(AddItemEventArgs))]
    internal static class ItemAddedPatch
    {
        private static void Prefix(AddItemEventArgs __0) => BalanceEvents.Observe(__0);
    }

    [HarmonyPatch(typeof(ItemController), nameof(ItemController.RaiseRemoveEvent), typeof(RemoveItemEventArgs))]
    internal static class ItemRemovedPatch
    {
        private static void Prefix(RemoveItemEventArgs __0) => BalanceEvents.Observe(__0);
    }

    internal static class BalanceEvents
    {
        private static int _reportedFailure;

        internal static void Observe(Il2CppSystem.EventArgs args)
        {
            try
            {
                Item item = args is RefreshItemEventArgs refresh ? refresh.Item : (args as ItemEventArgs)?.Item;
                if (item != null && item.TryCast<ContainerCollection>() == null && item.Template != null &&
                    !CurrencyTotals.IsBalanceItem(item.StringTemplateId))
                    return;
            }
            catch (Exception exception)
            {
                if (Interlocked.Exchange(ref _reportedFailure, 1) == 0)
                    Plugin.Logger?.LogWarning("Could not filter an inventory event. Refreshing balances. " + exception.Message);
            }
            MoneyPanelRefresh.InventoryChanged();
        }
    }
}
