using System;

namespace ShortStack
{
    internal struct CurrencyRowLayout
    {
        internal const float Gap = 16f;
        internal readonly float AnchorX;
        internal readonly float HeightDelta;
        internal readonly float CenterY;
        private float _nextRight;

        internal static float? MeasureInset(float panelRight, float edgeRight, float edgeWidth)
        {
            if (edgeWidth <= 0f || !float.IsFinite(edgeWidth)) return null;
            float inset = panelRight - edgeRight;
            return float.IsFinite(inset) ? Math.Max(0f, inset) : null;
        }

        internal CurrencyRowLayout(bool centered, int left, int right, int top, int bottom, ReadOnlySpan<float> widths,
            float? measuredInset = null)
        {
            centered = centered && !measuredInset.HasValue;
            AnchorX = centered ? 0.5f : 1f;
            HeightDelta = -(top + bottom);
            CenterY = (bottom - top) * 0.5f;
            _nextRight = -Math.Max(right, measuredInset ?? 0f);
            if (!centered) return;

            float total = 0f;
            foreach (float width in widths)
            {
                if (width <= 0f) continue;
                if (total > 0f) total += Gap;
                total += width;
            }
            _nextRight = (total + left - right) * 0.5f;
        }

        internal float? Place(float width)
        {
            if (width <= 0f) return null;
            float right = _nextRight;
            _nextRight -= width + Gap;
            return right;
        }
    }
}
