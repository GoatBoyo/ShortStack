using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Attributes;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShortStack
{
    internal sealed class CurrencyRowDisplay : MonoBehaviour
    {
        public CurrencyRowDisplay(System.IntPtr pointer) : base(pointer) { }

        private const float GapAfterIcon = 1f;
        private const float MinimumIconSize = 18f;
        private const float MaximumIconSize = 25f;

        private IconSlot _gp;
        private IconSlot _lega;
        private IconSlot _bitcoin;
        private HorizontalLayoutGroup _panelLayout;
        private RectTransform _panel;
        private RectTransform _balanceEdge;
        private Canvas.WillRenderCanvases _afterLayout;
        private bool _measurePending;
        private float? _lastInset;
        private TMP_Text _roublesLabel;
        private TMP_Text _eurosLabel;
        private TMP_Text _dollarsLabel;
        private bool _ready;

        private void Awake()
        {
            Plugin.DisplaySettingsChanged += RefreshSettings;
            CurrencyIconCache.IconReady += RefreshIcons;
        }

        private void OnEnable() => RefreshSettings();

        [HideFromIl2Cpp]
        private void RefreshSettings()
        {
            if (!_ready || !isActiveAndEnabled || _dollarsLabel == null ||
                _roublesLabel == null || _eurosLabel == null) return;

            _roublesLabel.GetComponent<CurrencyValueToggle>()?.ApplyState();
            _eurosLabel.GetComponent<CurrencyValueToggle>()?.ApplyState();
            _dollarsLabel.GetComponent<CurrencyValueToggle>()?.ApplyState();
            _gp.Toggle.ApplyState();
            _lega.Toggle.ApplyState();
            _bitcoin.Toggle.ApplyState();
            RefreshLayout();
        }

        [HideFromIl2Cpp]
        internal void Suspend()
        {
            _ready = false;
            if (_gp?.Root != null) _gp.Root.gameObject.SetActive(false);
            if (_lega?.Root != null) _lega.Root.gameObject.SetActive(false);
            if (_bitcoin?.Root != null) _bitcoin.Root.gameObject.SetActive(false);
        }

        [HideFromIl2Cpp]
        internal void UpdateDisplay(
            TMP_Text roublesLabel,
            TMP_Text eurosLabel,
            TMP_Text dollarsLabel,
            long count,
            long legaCount,
            long bitcoinCount,
            RectTransform balanceEdge)
        {
            if (roublesLabel == null || eurosLabel == null || dollarsLabel == null)
            {
                return;
            }

            _roublesLabel = roublesLabel;
            _eurosLabel = eurosLabel;
            _dollarsLabel = dollarsLabel;
            _balanceEdge = balanceEdge;
            if (_panel == null) _panel = GetComponent<RectTransform>();
            if (_panelLayout == null) _panelLayout = GetComponent<HorizontalLayoutGroup>();
            if (_gp == null) _gp = CreateIconSlot("GP_Coins");
            if (_lega == null) _lega = CreateIconSlot("Lega_Medals");
            if (_bitcoin == null) _bitcoin = CreateIconSlot("Bitcoins");

            ConfigureSlot(_gp, count, "GP coins", Plugin.Settings.ShowGpCoins, Plugin.Settings.GpCoins);
            ConfigureSlot(_lega, legaCount, "Lega medals", Plugin.Settings.ShowLegaMedals, Plugin.Settings.LegaMedals);
            ConfigureSlot(_bitcoin, bitcoinCount, "Bitcoins", Plugin.Settings.ShowBitcoins, Plugin.Settings.Bitcoins);
            RefreshIcons();
            RefreshLayout();
            _ready = true;
        }

        [HideFromIl2Cpp]
        private void ConfigureSlot(IconSlot slot, long count, string name,
            ConfigEntry<bool> visible, ConfigEntry<bool> showExact)
        {
            CopyTextAppearance(_dollarsLabel, slot.Label);

            string exact = CompactNumberFormatter.Exact(count);
            slot.Toggle.Configure(slot.Label, CompactNumberFormatter.Compact(count), exact,
                name + ": " + exact, showExact, visible);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_ready) QueueMeasurement();
        }

        private void OnDisable()
        {
            CancelMeasurement();
        }

        [HideFromIl2Cpp]
        private void QueueMeasurement()
        {
            if (_measurePending || _balanceEdge == null || !isActiveAndEnabled) return;
            if (_afterLayout == null) _afterLayout = (Action)AfterLayout;
            Canvas.add_willRenderCanvases(_afterLayout);
            _measurePending = true;
        }

        [HideFromIl2Cpp]
        private void CancelMeasurement()
        {
            if (!_measurePending) return;
            Canvas.remove_willRenderCanvases(_afterLayout);
            _measurePending = false;
        }

        [HideFromIl2Cpp]
        private float? MeasureInset()
        {
            if (_panel == null || _balanceEdge == null || !_balanceEdge.gameObject.activeInHierarchy)
                return null;

            Rect edge = _balanceEdge.rect;
            Vector3 point = _balanceEdge.TransformPoint(new Vector3(edge.xMax, edge.center.y, 0f));
            return CurrencyRowLayout.MeasureInset(_panel.rect.xMax, _panel.InverseTransformPoint(point).x, edge.width);
        }

        [HideFromIl2Cpp]
        private void AfterLayout()
        {
            CancelMeasurement();
            if (!_ready || !isActiveAndEnabled) return;
            float? inset = MeasureInset();
            if (inset != _lastInset) ApplyLayout(inset);
        }

        [HideFromIl2Cpp]
        private void RefreshLayout()
        {
            ApplyLayout(MeasureInset());
            QueueMeasurement();
        }

        [HideFromIl2Cpp]
        private void ApplyLayout(float? inset)
        {
            _lastInset = inset;
            float iconSize = Mathf.Clamp(_dollarsLabel.fontSize * 1.1f, MinimumIconSize, MaximumIconSize);
            ReadOnlySpan<float> widths = stackalloc float[]
            {
                MeasureIcon(_bitcoin, iconSize),
                MeasureIcon(_lega, iconSize),
                MeasureIcon(_gp, iconSize),
                MeasureLabel(_dollarsLabel),
                MeasureLabel(_eurosLabel),
                MeasureLabel(_roublesLabel)
            };

            var padding = _panelLayout != null ? _panelLayout.padding : null;
            bool centered = _panelLayout != null && _panelLayout.childAlignment == TextAnchor.MiddleCenter;
            var layout = new CurrencyRowLayout(centered, padding?.left ?? 0, padding?.right ?? 0,
                padding?.top ?? 0, padding?.bottom ?? 0, widths, inset);

            Place(_bitcoin.Root, widths[0], ref layout);
            Place(_lega.Root, widths[1], ref layout);
            Place(_gp.Root, widths[2], ref layout);
            Place(_dollarsLabel.rectTransform, widths[3], ref layout);
            Place(_eurosLabel.rectTransform, widths[4], ref layout);
            Place(_roublesLabel.rectTransform, widths[5], ref layout);
        }

        [HideFromIl2Cpp]
        private static float MeasureIcon(IconSlot slot, float iconSize)
        {
            if (!slot.Root.gameObject.activeSelf) return 0f;
            slot.Label.margin = Vector4.zero;
            float width = iconSize + GapAfterIcon + PreferredWidth(slot.Label);
            slot.Label.margin = new Vector4(iconSize + GapAfterIcon, 0f, 0f, 0f);
            slot.Icon.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
            return width;
        }

        [HideFromIl2Cpp]
        private IconSlot CreateIconSlot(string name)
        {
            var slot = new IconSlot();
            GameObject rootObject = new GameObject(
                "ShortStack_" + name,
                Il2CppType.Of<RectTransform>(),
                Il2CppType.Of<CanvasRenderer>(),
                Il2CppType.Of<TextMeshProUGUI>(),
                Il2CppType.Of<LayoutElement>());
            rootObject.layer = _dollarsLabel.gameObject.layer;
            rootObject.transform.SetParent(_dollarsLabel.transform.parent, worldPositionStays: false);
            rootObject.transform.SetSiblingIndex(_dollarsLabel.transform.GetSiblingIndex() + 1);

            slot.Root = rootObject.GetComponent<RectTransform>();
            slot.Root.anchorMin = new Vector2(1f, 0.5f);
            slot.Root.anchorMax = slot.Root.anchorMin;
            slot.Root.pivot = new Vector2(1f, 0.5f);
            rootObject.GetComponent<LayoutElement>().ignoreLayout = true;

            slot.Toggle = rootObject.AddComponent<CurrencyValueToggle>();
            slot.Label = rootObject.GetComponent<TextMeshProUGUI>();
            slot.Label.raycastTarget = true;
            slot.Label.overflowMode = TextOverflowModes.Overflow;
            slot.Label.alignment = TextAlignmentOptions.MidlineRight;
            slot.Label.enableWordWrapping = false;

            GameObject iconObject = new GameObject(
                name + "_Icon",
                Il2CppType.Of<RectTransform>(),
                Il2CppType.Of<CanvasRenderer>(),
                Il2CppType.Of<Image>());
            iconObject.layer = rootObject.layer;
            iconObject.transform.SetParent(slot.Root, worldPositionStays: false);

            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;

            slot.Icon = iconObject.GetComponent<Image>();
            slot.Icon.preserveAspect = true;
            slot.Icon.raycastTarget = false;
            slot.Icon.enabled = false;
            return slot;
        }

        [HideFromIl2Cpp]
        private static void CopyTextAppearance(TMP_Text source, TMP_Text target)
        {
            target.font = source.font;
            target.fontSharedMaterial = source.fontSharedMaterial;
            target.fontSize = source.fontSize;
            target.fontStyle = source.fontStyle;
            target.color = source.color;
            target.alignment = TextAlignmentOptions.MidlineRight;
            target.characterSpacing = source.characterSpacing;
            target.wordSpacing = source.wordSpacing;
            target.richText = source.richText;
        }

        [HideFromIl2Cpp]
        private static float MeasureLabel(TMP_Text label)
        {
            if (!label.gameObject.activeSelf) return 0f;
            label.alignment = TextAlignmentOptions.MidlineRight;
            var element = label.GetComponent<LayoutElement>();
            if (element == null) element = label.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            return Mathf.Max(1f, PreferredWidth(label));
        }

        [HideFromIl2Cpp]
        private static void Place(RectTransform rect, float width, ref CurrencyRowLayout layout)
        {
            float? right = layout.Place(width);
            if (!right.HasValue) return;
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchorMin = new Vector2(layout.AnchorX, 0f);
            rect.anchorMax = new Vector2(layout.AnchorX, 1f);
            rect.sizeDelta = new Vector2(width, layout.HeightDelta);
            rect.anchoredPosition = new Vector2(right.Value, layout.CenterY);
        }

        [HideFromIl2Cpp]
        private static float PreferredWidth(TMP_Text label)
        {
            return Mathf.Ceil(label.GetPreferredValues(label.text).x);
        }

        [HideFromIl2Cpp]
        private void RefreshIcons()
        {
            _gp?.SetIcon(CurrencyIconCache.Gp.Icon);
            _lega?.SetIcon(CurrencyIconCache.Lega.Icon);
            _bitcoin?.SetIcon(CurrencyIconCache.Bitcoin.Icon);
        }

        private void OnDestroy()
        {
            CancelMeasurement();
            _afterLayout = null;
            Plugin.DisplaySettingsChanged -= RefreshSettings;
            CurrencyIconCache.IconReady -= RefreshIcons;
        }

        private sealed class IconSlot
        {
            internal RectTransform Root;
            internal TextMeshProUGUI Label;
            internal Image Icon;
            internal CurrencyValueToggle Toggle;

            internal void SetIcon(Sprite sprite)
            {
                if (Icon == null) return;
                Icon.sprite = sprite;
                Icon.enabled = sprite != null;
            }
        }

    }
}
