using BepInEx.Configuration;
using EFT.UI;
using EFT.UI.Ragfair;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShortStack
{
    internal sealed class CurrencyRowDisplay : MonoBehaviour
    {
        private const float GapAfterIcon = 1f;
        private const float MinimumIconSize = 18f;
        private const float MaximumIconSize = 25f;

        private IconSlot _gp;
        private IconSlot _lega;
        private TMP_Text _roublesLabel;
        private TMP_Text _eurosLabel;
        private TMP_Text _dollarsLabel;
        private RectTransform _coordinateSpace;
        private RectTransform _nativeAnchor;
        private Vector3 _rightEndpoint;
        private RectTransform _edgeFrame;
        private RectTransform _rightmost;
        private RectTransform _canvasRect;
        private CurrencyRowAnchor _anchor;
        private float _centerOffset;
        private float _rowHeight;
        private int _measureFrames;
        private bool _ready;

        private void Awake()
        {
            Plugin.DisplaySettingsChanged += RefreshSettings;
            CurrencyIconCache.IconReady += RefreshIcons;
        }

        private void OnEnable()
        {
            _measureFrames = 2;
            Canvas.willRenderCanvases += AlignRenderedRow;
            RefreshSettings();
        }

        private void OnDisable() => Canvas.willRenderCanvases -= AlignRenderedRow;

        private void OnRectTransformDimensionsChange() => _measureFrames = 2;

        private void LateUpdate()
        {
            if (!_ready || _measureFrames == 0) return;
            _measureFrames--;
            if (MeasureGeometry()) RefreshLayout();
        }

        private void RefreshSettings()
        {
            if (!_ready || !isActiveAndEnabled || _dollarsLabel == null ||
                _roublesLabel == null || _eurosLabel == null) return;

            _roublesLabel.GetComponent<CurrencyValueToggle>()?.ApplyState();
            _eurosLabel.GetComponent<CurrencyValueToggle>()?.ApplyState();
            _dollarsLabel.GetComponent<CurrencyValueToggle>()?.ApplyState();
            _gp.Toggle.ApplyState();
            _lega.Toggle.ApplyState();
            MeasureGeometry();
            RefreshLayout();
        }

        internal void Suspend()
        {
            _ready = false;
            if (_gp?.Root != null) _gp.Root.gameObject.SetActive(false);
            if (_lega?.Root != null) _lega.Root.gameObject.SetActive(false);
        }

        internal void UpdateDisplay(
            TMP_Text roublesLabel,
            TMP_Text eurosLabel,
            TMP_Text dollarsLabel,
            long count,
            long legaCount,
            RectTransform nativeAnchor)
        {
            if (roublesLabel == null || eurosLabel == null || dollarsLabel == null)
            {
                return;
            }

            bool initialize = _dollarsLabel != dollarsLabel || _coordinateSpace == null;
            _roublesLabel = roublesLabel;
            _eurosLabel = eurosLabel;
            _dollarsLabel = dollarsLabel;
            _nativeAnchor = nativeAnchor;
            if (initialize)
            {
                _coordinateSpace = transform as RectTransform ?? _dollarsLabel.rectTransform.parent as RectTransform;
                _rowHeight = Mathf.Max(_dollarsLabel.rectTransform.rect.height,
                    Mathf.Max(_eurosLabel.rectTransform.rect.height, _roublesLabel.rectTransform.rect.height));
                Vector3 initial = GetRightCenterInCoordinateSpace(_dollarsLabel.rectTransform);
                BindHorizontalAnchor(initial.x);
                _centerOffset = initial.y - _coordinateSpace.rect.center.y;
            }
            if (_gp == null) _gp = CreateIconSlot("GP_Coins");
            if (_lega == null) _lega = CreateIconSlot("Lega_Medals");

            MeasureGeometry();
            if (initialize) _measureFrames = 2;
            ConfigureSlot(_gp, count, "GP coins", Plugin.Settings.ShowGpCoins, Plugin.Settings.GpCoins);
            ConfigureSlot(_lega, legaCount, "Lega medals", Plugin.Settings.ShowLegaMedals, Plugin.Settings.LegaMedals);
            RefreshIcons();
            RefreshLayout();
            _ready = true;
        }

        private void ConfigureSlot(IconSlot slot, long count, string name,
            ConfigEntry<bool> visible, ConfigEntry<bool> showExact)
        {
            CopyTextAppearance(_dollarsLabel, slot.Label);

            string exact = CompactNumberFormatter.Exact(count);
            slot.Toggle.Configure(slot.Label, CompactNumberFormatter.Compact(count), exact,
                name + ": " + exact, showExact, visible);
        }

        private void BindHorizontalAnchor(float initialRight)
        {
            var offer = GetComponentInParent<AddOfferWindow>();
            if (offer != null && offer.WindowTransform != null)
            {
                _edgeFrame = offer.WindowTransform;
                _canvasRect = null;
                _anchor = new CurrencyRowAnchor(GetRightCenterInCoordinateSpace(_edgeFrame).x, initialRight);
                return;
            }

            _edgeFrame = FindFixedFrame(out bool useGridEdge);
            Canvas canvas = GetComponentInParent<Canvas>();
            _canvasRect = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            _anchor = useGridEdge ? CurrencyRowAnchor.AtGridRight
                : new CurrencyRowAnchor(GetRightCenterInCoordinateSpace(_edgeFrame).x, initialRight);
        }

        private RectTransform FindFixedFrame(out bool useGridEdge)
        {
            useGridEdge = false;
            var stash = GetComponentInParent<SimpleStashPanel>();
            if (stash != null && stash._moneyCountPanel != null && stash._moneyCountPanel.gameObject == gameObject)
            {
                if (stash._stashScroll != null && stash._stashScroll.transform is RectTransform grid)
                {
                    useGridEdge = true;
                    return grid;
                }
                if (stash.transform is RectTransform panel) return panel;
            }

            var trader = GetComponentInParent<TradingPlayerPanel>();
            if (trader != null && trader.transform is RectTransform traderFrame) return traderFrame;
            var flea = GetComponentInParent<RagfairScreen>();
            if (flea != null && flea.transform is RectTransform fleaFrame) return fleaFrame;
            return _coordinateSpace.parent as RectTransform ?? _coordinateSpace;
        }

        private float ResolveRight()
        {
            float frameRight = GetRightCenterInCoordinateSpace(_edgeFrame).x;
            float canvasRight = _canvasRect != null && _canvasRect.rect.width > 0f
                ? GetRightCenterInCoordinateSpace(_canvasRect).x : float.PositiveInfinity;
            return _anchor.Resolve(frameRight, canvasRight);
        }

        private void AlignRenderedRow()
        {
            if (!_ready || _rightmost == null || _coordinateSpace == null || _edgeFrame == null ||
                _roublesLabel == null || _eurosLabel == null || _dollarsLabel == null ||
                !_rightmost.gameObject.activeInHierarchy || _edgeFrame.rect.width <= 0f) return;

            float offset = CurrencyRowAnchor.Correction(ResolveRight(),
                GetRightCenterInCoordinateSpace(_rightmost).x);
            if (offset == 0f) return;

            Vector3 delta = _coordinateSpace.TransformVector(new Vector3(offset, 0f, 0f));
            Shift(_lega.Root, delta);
            Shift(_gp.Root, delta);
            Shift(_dollarsLabel.rectTransform, delta);
            Shift(_eurosLabel.rectTransform, delta);
            Shift(_roublesLabel.rectTransform, delta);
        }

        private static void Shift(RectTransform rect, Vector3 delta)
        {
            if (rect != null && rect.gameObject.activeSelf) rect.position += delta;
        }

        private bool MeasureGeometry()
        {
            float centerY = _nativeAnchor != null
                ? GetRightCenterInCoordinateSpace(_nativeAnchor).y
                : _coordinateSpace.rect.center.y + _centerOffset;
            var endpoint = new Vector3(ResolveRight(), centerY, 0f);
            float height = _nativeAnchor != null && _nativeAnchor.rect.height > 0f
                ? _nativeAnchor.rect.height : _rowHeight;
            bool changed = endpoint != _rightEndpoint || !Mathf.Approximately(height, _rowHeight);
            _rightEndpoint = endpoint;
            _rowHeight = height;
            return changed;
        }

        private void RefreshLayout()
        {
            float iconSize = Mathf.Clamp(_dollarsLabel.fontSize * 1.1f, MinimumIconSize, MaximumIconSize);
            _rightmost = null;
            var layout = new CurrencyRowLayout(_rightEndpoint.x);
            LayoutIconSlot(_lega, ref layout, iconSize);
            LayoutIconSlot(_gp, ref layout, iconSize);
            LayoutNativeLabel(_dollarsLabel, ref layout);
            LayoutNativeLabel(_eurosLabel, ref layout);
            LayoutNativeLabel(_roublesLabel, ref layout);
        }

        private void LayoutIconSlot(IconSlot slot, ref CurrencyRowLayout layout, float iconSize)
        {
            bool visible = slot.Root.gameObject.activeSelf;
            if (visible) slot.Label.margin = Vector4.zero;
            float width = visible ? iconSize + GapAfterIcon + PreferredWidth(slot.Label) : 0f;
            float? right = layout.Place(visible, width);
            if (!right.HasValue) return;

            slot.Label.margin = new Vector4(iconSize + GapAfterIcon, 0f, 0f, 0f);
            SizeAndPlaceRightAnchored(slot.Root, right.Value, width);
            slot.Icon.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, iconSize);
            slot.Icon.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, iconSize);
        }

        private IconSlot CreateIconSlot(string name)
        {
            var slot = new IconSlot();
            GameObject rootObject = new GameObject(
                "ShortStack_" + name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI),
                typeof(LayoutElement));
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
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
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

        private void LayoutNativeLabel(TMP_Text label, ref CurrencyRowLayout layout)
        {
            bool visible = label.gameObject.activeSelf;
            float width = visible ? PreferredWidth(label) : 0f;
            float? right = layout.Place(visible, width);
            if (!right.HasValue) return;

            label.alignment = TextAlignmentOptions.MidlineRight;
            RectTransform rect = label.rectTransform;
            LayoutElement layoutElement = rect.GetComponent<LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = rect.gameObject.AddComponent<LayoutElement>();
            }

            layoutElement.ignoreLayout = true;
            SizeAndPlaceRightAnchored(rect, right.Value, width);
        }

        private void SizeAndPlaceRightAnchored(RectTransform rect, float right, float width)
        {
            if (_rightmost == null) _rightmost = rect;
            rect.pivot = new Vector2(1f, 0.5f);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(1f, width));
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(1f, _rowHeight));
            rect.position = _coordinateSpace.TransformPoint(new Vector3(right, _rightEndpoint.y, 0f));
        }

        private Vector3 GetRightCenterInCoordinateSpace(RectTransform rect)
        {
            Vector3 rightCenterWorld = rect.TransformPoint(new Vector3(rect.rect.xMax, rect.rect.center.y, 0f));
            return _coordinateSpace.InverseTransformPoint(rightCenterWorld);
        }

        private static float PreferredWidth(TMP_Text label)
        {
            return Mathf.Ceil(label.GetPreferredValues(label.text).x);
        }

        private void RefreshIcons()
        {
            _gp?.SetIcon(CurrencyIconCache.Gp.Icon);
            _lega?.SetIcon(CurrencyIconCache.Lega.Icon);
        }

        private void OnDestroy()
        {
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
                Icon.sprite = sprite;
                Icon.enabled = sprite != null;
            }
        }

    }
}
