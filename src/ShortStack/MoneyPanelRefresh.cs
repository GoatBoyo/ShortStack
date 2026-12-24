using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;

namespace ShortStack
{
    internal sealed class MoneyPanelRefresh : MonoBehaviour
    {
        private static int _inventoryRevision;
        private int _displayedRevision;
        private Func<bool> _refresh;
        private const int RetryLimit = 2;
        private int _retriesLeft;
        private bool _refreshOnEnable;

        internal static void InventoryChanged() => Interlocked.Increment(ref _inventoryRevision);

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

        private void Refresh(int revision)
        {
            _refreshOnEnable = false;
            _displayedRevision = revision;
            _retriesLeft = _refresh() ? 0 : RetryLimit;
        }

        private void OnDestroy() => _refresh = null;
    }

    [HarmonyPatch]
    internal static class MoneyInventoryChangedPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return typeof(ItemController).GetMethod(nameof(ItemController.RaiseEvent),
                new[] { typeof(RefreshItemEventArgs) });
            yield return typeof(ItemController).GetMethod(nameof(ItemController.RaiseAddEvent), new[] { typeof(AddItemEventArgs) });
            yield return typeof(ItemController).GetMethod(nameof(ItemController.RaiseRemoveEvent), new[] { typeof(RemoveItemEventArgs) });
        }

        private static void Prefix(object __0)
        {
            Item item = __0 is RefreshItemEventArgs refresh ? refresh.Item : (__0 as ItemEventArgs)?.Item;
            if (item == null || item is ContainerCollection || item.Template == null ||
                MoneyPanelPresenter.IsBalanceItem(item.TemplateId))
            {
                MoneyPanelRefresh.InventoryChanged();
            }
        }
    }
}
