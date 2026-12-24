using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using TMPro;

namespace ShortStack
{
    [HarmonyPatch(typeof(DisplayMoneyPanelTMPText), nameof(DisplayMoneyPanelTMPText.Show))]
    internal static class TraderMoneyPanelPatch
    {

        private static void Postfix(DisplayMoneyPanelTMPText __instance, IEnumerable<Item> inventoryItems)
        {
            MoneyPanelPresenter.Update(
                __instance.gameObject,
                __instance._roubles,
                __instance._euros,
                __instance._dollars,
                inventoryItems);
        }
    }

    [HarmonyPatch(typeof(DisplayMoneyPanel), nameof(DisplayMoneyPanel.Show))]
    internal static class CharacterMoneyPanelPatch
    {

        private static void Postfix(DisplayMoneyPanel __instance, IEnumerable<Item> inventoryItems)
        {
            TMP_Text originalRoubles = __instance._roubles;
            TMP_Text originalEuros = __instance._euros;
            TMP_Text originalDollars = __instance._dollars;

            CharacterMoneyPanelAdapter adapter = __instance.GetComponent<CharacterMoneyPanelAdapter>();
            if (adapter == null)
            {
                adapter = __instance.gameObject.AddComponent<CharacterMoneyPanelAdapter>();
            }

            try
            {
                adapter.EnsureInitialized(originalRoubles, originalEuros, originalDollars);
                MoneyPanelPresenter.Update(__instance.gameObject, adapter.RoublesLabel,
                    adapter.EurosLabel, adapter.DollarsLabel, inventoryItems, adapter);
            }
            catch (Exception exception)
            {
                adapter.ShowOverlay(false);
                Plugin.Log?.LogError("Could not initialize character balances: " + exception);
            }
        }
    }

    internal static class MoneyPanelPresenter
    {
        internal const string GpCoinTemplateId = "5d235b4d86f7742e017bc88a";
        internal const string LegaMedalTemplateId = "6656560053eaaa7a23349c86";

        private static readonly MongoID GpId = new MongoID(GpCoinTemplateId);
        private static readonly MongoID LegaId = new MongoID(LegaMedalTemplateId);

        internal static bool IsBalanceItem(MongoID id) =>
            id == GpId || id == LegaId || CurrencyUtil.IsCurrencyId(id);

        internal static void Update(
            UnityEngine.GameObject panelRoot,
            TMP_Text roublesLabel,
            TMP_Text eurosLabel,
            TMP_Text dollarsLabel,
            IEnumerable<Item> inventoryItems,
            CharacterMoneyPanelAdapter adapter = null)
        {
            if (roublesLabel == null || eurosLabel == null || dollarsLabel == null) return;
            try
            {
                MoneyPanelRefresh refresh = panelRoot.GetComponent<MoneyPanelRefresh>();
                if (refresh == null)
                    refresh = panelRoot.AddComponent<MoneyPanelRefresh>();

                CurrencyRowDisplay row = panelRoot.GetComponent<CurrencyRowDisplay>();
                if (row == null)
                    row = panelRoot.AddComponent<CurrencyRowDisplay>();

                bool reported = false;
                refresh.Configure(() =>
                {
                    try
                    {
                        Render(row, roublesLabel, eurosLabel, dollarsLabel, inventoryItems, adapter);
                        reported = false;
                        return true;
                    }
                    catch (Exception exception)
                    {
                        if (!reported) Plugin.Log?.LogError("Could not refresh balances: " + exception);
                        reported = true;
                        row.Suspend();
                        if (adapter != null) adapter.ShowOverlay(false);
                        return false;
                    }
                });
            }
            catch (Exception exception)
            {
                if (adapter != null) adapter.ShowOverlay(false);
                Plugin.Log?.LogError("Could not bind money display: " + exception);
            }
        }

        private static void Render(CurrencyRowDisplay row, TMP_Text roublesLabel,
            TMP_Text eurosLabel, TMP_Text dollarsLabel, IEnumerable<Item> inventoryItems,
            CharacterMoneyPanelAdapter adapter)
        {
            CurrencyTotals totals = ReadTotals(inventoryItems);

            ConfigureValue(roublesLabel, ECurrencyType.RUB, totals.Roubles, Plugin.Settings.Roubles, Plugin.Settings.ShowRoubles);
            ConfigureValue(eurosLabel, ECurrencyType.EUR, totals.Euros, Plugin.Settings.Euros, Plugin.Settings.ShowEuros);
            ConfigureValue(dollarsLabel, ECurrencyType.USD, totals.Dollars, Plugin.Settings.Dollars, Plugin.Settings.ShowDollars);
            if (adapter != null) adapter.ShowOverlay(true);
            row.UpdateDisplay(roublesLabel, eurosLabel, dollarsLabel, totals.GpCoins, totals.LegaMedals,
                adapter != null ? adapter.NativeAnchor : null);
        }

        internal static void SetTooltipState(TMP_Text label, string exactValue, bool enabled)
        {
            if (label == null)
            {
                return;
            }

            HoverTooltipArea tooltip = label.GetComponent<HoverTooltipArea>();
            if (!enabled)
            {
                if (tooltip != null)
                {
                    tooltip.enabled = false;
                }

                return;
            }

            label.raycastTarget = true;
            if (tooltip == null)
            {
                tooltip = label.gameObject.AddComponent<HoverTooltipArea>();
            }

            tooltip.enabled = true;
            tooltip.SetMessageText(exactValue, rawText: true);
        }

        private static void ConfigureValue(TMP_Text label, ECurrencyType currency, long value,
            ConfigEntry<bool> showExact, ConfigEntry<bool> visible)
        {
            string prefix = CurrencyUtil.GetCurrencyChar(currency) + " ";
            CurrencyValueToggle toggle = label.GetComponent<CurrencyValueToggle>();
            if (toggle == null)
                toggle = label.gameObject.AddComponent<CurrencyValueToggle>();

            string exact = prefix + CompactNumberFormatter.Exact(value);
            toggle.Configure(label, prefix + CompactNumberFormatter.Compact(value), exact, exact, showExact, visible);
        }

        private static CurrencyTotals ReadTotals(IEnumerable<Item> inventoryItems)
        {
            CurrencyTotals totals = new CurrencyTotals();

            foreach (Item rootItem in inventoryItems)
            {
                if (rootItem == null) continue;
                foreach (Item item in EFT.InventoryLogic.ItemExtensions.GetAllItems(rootItem))
                {
                    if (item == null || item.PinLockState == EItemPinLockState.Locked)
                    {
                        continue;
                    }

                    MongoID id = item.TemplateId;
                    if (id == GpId)
                    {
                        totals.GpCoins += item.StackObjectsCount;
                    }
                    else if (id == LegaId)
                    {
                        totals.LegaMedals += item.StackObjectsCount;
                    }
                    else if (CurrencyUtil.TryGetCurrencyType(id, out ECurrencyType currencyType))
                    {
                        switch (currencyType)
                        {
                            case ECurrencyType.RUB:
                                totals.Roubles += item.StackObjectsCount;
                                break;
                            case ECurrencyType.EUR:
                                totals.Euros += item.StackObjectsCount;
                                break;
                            case ECurrencyType.USD:
                                totals.Dollars += item.StackObjectsCount;
                                break;
                        }
                    }
                }
            }

            return totals;
        }

        private struct CurrencyTotals
        {
            internal long Roubles;
            internal long Euros;
            internal long Dollars;
            internal long GpCoins;
            internal long LegaMedals;
        }
    }
}
