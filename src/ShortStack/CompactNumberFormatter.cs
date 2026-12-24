using System.Globalization;

namespace ShortStack
{
    internal static class CompactNumberFormatter
    {
        private static readonly NumberFormatInfo ExactNumberFormat = new NumberFormatInfo
        {
            NumberGroupSeparator = " ",
            NumberDecimalDigits = 0
        };

        internal static string Compact(long value)
        {
            if (value >= 1_000_000_000L)
            {
                return WithSingleTruncatedDecimal(value, 1_000_000_000L, "B");
            }

            if (value >= 1_000_000L)
            {
                return WithSingleTruncatedDecimal(value, 1_000_000L, "M");
            }

            if (value >= 1_000L)
            {
                return WithSingleTruncatedDecimal(value, 1_000L, "k");
            }

            return value.ToString(CultureInfo.InvariantCulture);
        }

        internal static string Exact(long value)
        {
            return value.ToString("N0", ExactNumberFormat);
        }

        private static string WithSingleTruncatedDecimal(long value, long divisor, string suffix)
        {
            long whole = value / divisor;
            long fraction = (value % divisor) / (divisor / 10L);

            return fraction == 0L
                ? whole.ToString(CultureInfo.InvariantCulture) + " " + suffix
                : whole.ToString(CultureInfo.InvariantCulture) + "." + fraction.ToString(CultureInfo.InvariantCulture) + " " + suffix;
        }
    }
}
