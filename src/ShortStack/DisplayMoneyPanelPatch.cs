using System;
using NativeItems = Il2CppSystem.Collections.Generic.IEnumerable<EFT.InventoryLogic.Item>;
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
        private static void Postfix(DisplayMoneyPanelTMPText __instance, NativeItems __0)
        {
            MoneyPanelPresenter.Update(
                __instance.gameObject,
                __instance._roubles,
                __instance._euros,
                __instance._dollars,
                __0);
        }
    }

    [HarmonyPatch(typeof(DisplayMoneyPanel), nameof(DisplayMoneyPanel.Show))]
    internal static class CharacterMoneyPanelPatch
    {
        private static void Postfix(DisplayMoneyPanel __instance, NativeItems __0)
        {
            CharacterMoneyPanelAdapter adapter = null;
            try
            {
                adapter = __instance.GetComponent<CharacterMoneyPanelAdapter>();
                if (adapter == null)
                    adapter = __instance.gameObject.AddComponent<CharacterMoneyPanelAdapter>();
                adapter.EnsureInitialized(__instance._roubles, __instance._euros, __instance._dollars);
                MoneyPanelPresenter.Update(__instance.gameObject, adapter.RoublesLabel,
                    adapter.EurosLabel, adapter.DollarsLabel, __0, adapter);
            }
            catch (Exception exception)
            {
                if (adapter != null) adapter.ShowOverlay(false);
                Plugin.Logger?.LogError("Could not initialize character balances: " + exception);
            }
        }
    }

    internal static class MoneyPanelPresenter
    {
        internal static void Update(
            UnityEngine.GameObject panelRoot,
            TMP_Text roublesLabel,
            TMP_Text eurosLabel,
            TMP_Text dollarsLabel,
            NativeItems inventoryItems,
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
                        if (!reported) Plugin.Logger?.LogError("Could not refresh balances: " + exception);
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
                Plugin.Logger?.LogError("Could not bind money display: " + exception);
            }
        }

        private static void Render(CurrencyRowDisplay row, TMP_Text roublesLabel,
            TMP_Text eurosLabel, TMP_Text dollarsLabel, NativeItems inventoryItems,
            CharacterMoneyPanelAdapter adapter)
        {
            CurrencyTotals totals = BalanceReader.ReadTotals(inventoryItems);

            ConfigureValue(roublesLabel, ECurrencyType.RUB, totals.Roubles, Plugin.Settings.Roubles, Plugin.Settings.ShowRoubles);
            ConfigureValue(eurosLabel, ECurrencyType.EUR, totals.Euros, Plugin.Settings.Euros, Plugin.Settings.ShowEuros);
            ConfigureValue(dollarsLabel, ECurrencyType.USD, totals.Dollars, Plugin.Settings.Dollars, Plugin.Settings.ShowDollars);
            if (adapter != null) adapter.ShowOverlay(true);
            row.UpdateDisplay(roublesLabel, eurosLabel, dollarsLabel, totals.GpCoins, totals.LegaMedals, totals.Bitcoins,
                adapter != null ? adapter.BalanceEdge : null);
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
    }
}
