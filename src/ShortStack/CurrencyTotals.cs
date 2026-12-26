namespace ShortStack
{
    internal struct CurrencyTotals
    {
        internal const string RoubleId = "5449016a4bdc2d6f028b456f";
        internal const string EuroId = "569668774bdc2da2298b4568";
        internal const string DollarId = "5696686a4bdc2da3298b456a";
        internal const string GpCoinId = "5d235b4d86f7742e017bc88a";
        internal const string LegaMedalId = "6656560053eaaa7a23349c86";
        internal const string BitcoinId = "59faff1d86f7746c51718c9c";

        internal long Roubles, Euros, Dollars, GpCoins, LegaMedals, Bitcoins;

        internal static bool IsBalanceItem(string id) =>
            id is RoubleId or EuroId or DollarId or GpCoinId or LegaMedalId or BitcoinId;

        internal void Add(string id, int amount, bool locked, bool inStash)
        {
            if (locked || amount <= 0) return;
            switch (id)
            {
                case RoubleId: Roubles += amount; break;
                case EuroId: Euros += amount; break;
                case DollarId: Dollars += amount; break;
                case GpCoinId: GpCoins += amount; break;
                case LegaMedalId: LegaMedals += amount; break;
                case BitcoinId when inStash: Bitcoins += amount; break;
            }
        }
    }
}
