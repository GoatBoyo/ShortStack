using BepInEx.Configuration;

namespace ShortStack
{
    internal sealed class CurrencyPreferences
    {
        private const string Overlap =
            " Large balances or extra currencies may overlap nearby controls at some resolutions and UI scales.";

        internal ConfigEntry<bool> ShowRoubles { get; }
        internal ConfigEntry<bool> ShowEuros { get; }
        internal ConfigEntry<bool> ShowDollars { get; }
        internal ConfigEntry<bool> ShowGpCoins { get; }
        internal ConfigEntry<bool> ShowLegaMedals { get; }
        internal ConfigEntry<bool> ShowBitcoins { get; }
        internal ConfigEntry<bool> Bitcoins { get; }
        internal ConfigEntry<bool> ShowExactValueTooltips { get; }
        internal ConfigEntry<bool> Roubles { get; }
        internal ConfigEntry<bool> Euros { get; }
        internal ConfigEntry<bool> Dollars { get; }
        internal ConfigEntry<bool> GpCoins { get; }
        internal ConfigEntry<bool> LegaMedals { get; }

        internal CurrencyPreferences(ConfigFile config)
        {
            config.SaveOnConfigSet = true;
            ShowRoubles = Visibility(config, "Roubles", true, 6);
            ShowEuros = Visibility(config, "Euros", true, 5);
            ShowDollars = Visibility(config, "Dollars", true, 4);
            ShowGpCoins = Visibility(config, "GP coins", true, 3, true);
            ShowLegaMedals = Visibility(config, "Lega medals", false, 2, true);
            ShowBitcoins = Visibility(config, "Bitcoins", false, 1, true);
            Roubles = Full(config, "Roubles", 6);
            Euros = Full(config, "Euros", 5);
            Dollars = Full(config, "Dollars", 4);
            GpCoins = Full(config, "GP coins", 3);
            LegaMedals = Full(config, "Lega medals", 2);
            Bitcoins = Full(config, "Bitcoins", 1);
            ShowExactValueTooltips = config.Bind("Display", "Show exact values on hover", true,
                Description("3. General", 1, "Hover over a shortened balance to see its full value."));
        }

        private static ConfigEntry<bool> Visibility(ConfigFile config, string name, bool enabled,
            int order, bool warnAboutOverlap = false)
        {
            string text = "Show your available " + name + "."
                + " Hiding this balance keeps your inventory and full value preference unchanged.";
            return config.Bind("Display", "Show " + name, enabled,
                Description("1. Display Currencies", order, warnAboutOverlap ? text + Overlap : text));
        }

        private static ConfigEntry<bool> Full(ConfigFile config, string name, int order)
        {
            return config.Bind("Full values", name, false, Description("2. Full Currency Values", order,
                "Show the exact balance. Left click a balance in game to switch between full and short values." + Overlap));
        }

        private static ConfigDescription Description(string category, int order, string text) =>
            new ConfigDescription(text, null, new ConfigurationManagerAttributes { Category = category, Order = order });

        private sealed class ConfigurationManagerAttributes
        {
            public string Category;
            public int Order;
        }
    }
}
