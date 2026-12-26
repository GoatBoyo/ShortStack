using System;
using Comfort.Common;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using UnityEngine;

namespace ShortStack
{
    internal sealed class CurrencyIconCache : MonoBehaviour
    {
        public CurrencyIconCache(System.IntPtr pointer) : base(pointer) { }

        private const int MaxAttempts = 5;
        private const float RequestTimeout = 15f;

        internal static readonly Entry Gp = new Entry(CurrencyTotals.GpCoinId, "GP coin");
        internal static readonly Entry Lega = new Entry(CurrencyTotals.LegaMedalId, "Lega medal");
        internal static readonly Entry Bitcoin = new Entry(CurrencyTotals.BitcoinId, "Physical Bitcoin");
        internal static event Action IconReady;

        private void LateUpdate() => Plugin.FlushSettings();

        private void Update()
        {
            if (Plugin.Settings.ShowGpCoins.Value) Gp.TryLoad();
            if (Plugin.Settings.ShowLegaMedals.Value) Lega.TryLoad();
            if (Plugin.Settings.ShowBitcoins.Value) Bitcoin.TryLoad();
        }

        internal sealed class Entry
        {
            private readonly string _templateId;
            private readonly string _name;
            private ItemIcon _iconRequest;
            private float _requestStartedAt;
            private float _nextAttemptAt;
            private int _failures;

            internal Sprite Icon { get; private set; }

            internal Entry(string templateId, string name)
            {
                _templateId = templateId;
                _name = name;
            }

            internal void TryLoad()
            {
                if (Icon != null)
                {
                    return;
                }

                try
                {
                    if (_iconRequest != null)
                    {
                        if (_iconRequest.Sprite != null)
                        {
                            Icon = _iconRequest.Sprite;
                            _iconRequest = null;
                            _failures = 0;
                            Plugin.Logger?.LogInfo("Preloaded Tarkov's native " + _name + " icon.");
                            IconReady?.Invoke();
                            return;
                        }

                        if (Time.unscaledTime - _requestStartedAt < RequestTimeout)
                        {
                            return;
                        }

                        Failed("sprite request timed out");
                        return;
                    }

                    if (Time.unscaledTime < _nextAttemptAt || !Singleton<EFT.ItemFactory>.Instantiated ||
                        !Singleton<ItemIconCreator>.Instantiated)
                    {
                        return;
                    }

                    EFT.ItemFactory itemFactory = Singleton<EFT.ItemFactory>.Instance;
                    Item item = itemFactory.CreateItem(
                        itemFactory.NextId,
                        _templateId,
                        null);

                    _iconRequest = ItemViewFactory.LoadItemIcon(item);
                    _requestStartedAt = Time.unscaledTime;
                    if (_iconRequest == null) Failed("no icon returned");
                }
                catch (Exception exception)
                {
                    Failed(exception.Message);
                }
            }

            private void Failed(string reason)
            {
                _iconRequest = null;
                _failures++;
                if (_failures == MaxAttempts)
                {
                    Plugin.Logger?.LogWarning("Could not load " + _name + " icon after " +
                        MaxAttempts + " attempts: " + reason + ". Retrying in one minute.");
                    _nextAttemptAt = Time.unscaledTime + 60f;
                    _failures = 0;
                    return;
                }
                _nextAttemptAt = Time.unscaledTime + (1 << (_failures - 1));
            }
        }
    }
}
