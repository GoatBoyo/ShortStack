using System;

namespace ShortStack
{
    internal readonly struct CurrencyRowAnchor
    {
        private readonly float _inset;
        internal static CurrencyRowAnchor AtGridRight => default;

        internal static float Correction(float target, float actual)
        {
            float delta = target - actual;
            return Math.Abs(delta) > 0.05f ? delta : 0f;
        }

        internal CurrencyRowAnchor(float frameRight, float initialRight)
        {
            _inset = frameRight - initialRight;
        }

        internal float Resolve(float frameRight, float canvasRight) =>
            Math.Min(frameRight - _inset, canvasRight - 8f);
    }

    internal struct CurrencyRowLayout
    {
        internal const float Gap = 16f;
        private float _nextRight;

        internal CurrencyRowLayout(float right) => _nextRight = right;

        internal float? Place(bool visible, float width)
        {
            if (!visible) return null;
            float right = _nextRight;
            _nextRight -= width + Gap;
            return right;
        }
    }
}
