using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShortStack
{
    internal sealed class CharacterMoneyPanelAdapter : MonoBehaviour
    {
        private readonly List<OriginalGroup> _originalVisualGroups = new List<OriginalGroup>();
        private bool _showing;

        internal RectTransform NativeAnchor { get; private set; }

        internal TMP_Text RoublesLabel { get; private set; }
        internal TMP_Text EurosLabel { get; private set; }
        internal TMP_Text DollarsLabel { get; private set; }

        internal void EnsureInitialized(
            TMP_Text originalRoubles,
            TMP_Text originalEuros,
            TMP_Text originalDollars)
        {
            NativeAnchor = originalDollars != null ? originalDollars.rectTransform : null;
            if (RoublesLabel == null || EurosLabel == null || DollarsLabel == null)
            {
                if (originalRoubles == null || originalEuros == null || originalDollars == null)
                {
                    return;
                }

                RoublesLabel = CreateOverlayLabel(originalRoubles, "ShortStack_Roubles");
                EurosLabel = CreateOverlayLabel(originalEuros, "ShortStack_Euros");
                DollarsLabel = CreateOverlayLabel(originalDollars, "ShortStack_Dollars");

                RememberOriginalVisualRoot(originalRoubles);
                RememberOriginalVisualRoot(originalEuros);
                RememberOriginalVisualRoot(originalDollars);
                RememberStandaloneCurrencySymbols();
            }
        }

        internal void ShowOverlay(bool visible)
        {
            if (_showing != visible)
            {
                foreach (OriginalGroup group in _originalVisualGroups)
                    group.SetHidden(visible);
                _showing = visible;
            }

            if (!visible)
            {
                SetVisible(RoublesLabel, false);
                SetVisible(EurosLabel, false);
                SetVisible(DollarsLabel, false);
            }
        }

        private TMP_Text CreateOverlayLabel(TMP_Text source, string objectName)
        {
            RectTransform sourceRect = source.rectTransform;
            Vector3 sourceRightCenter = sourceRect.TransformPoint(
                new Vector3(sourceRect.rect.xMax, sourceRect.rect.center.y, 0f));
            float sourceWidth = Mathf.Max(1f, sourceRect.rect.width);
            float sourceHeight = Mathf.Max(1f, sourceRect.rect.height);

            GameObject overlayObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI),
                typeof(LayoutElement));
            overlayObject.layer = source.gameObject.layer;
            overlayObject.transform.SetParent(transform, worldPositionStays: false);
            overlayObject.SetActive(true);

            TextMeshProUGUI overlay = overlayObject.GetComponent<TextMeshProUGUI>();
            RectTransform overlayRect = overlay.rectTransform;
            overlayRect.anchorMin = new Vector2(1f, 0.5f);
            overlayRect.anchorMax = overlayRect.anchorMin;
            overlayRect.pivot = new Vector2(1f, 0.5f);
            overlayRect.localRotation = Quaternion.identity;
            overlayRect.localScale = Vector3.one;
            overlayRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, sourceWidth);
            overlayRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, sourceHeight);
            overlayRect.position = sourceRightCenter;

            overlay.alignment = TextAlignmentOptions.MidlineRight;
            overlay.overflowMode = TextOverflowModes.Overflow;
            overlay.raycastTarget = true;
            overlay.enableWordWrapping = false;
            overlay.enableAutoSizing = source.enableAutoSizing;
            overlay.fontSizeMin = source.fontSizeMin;
            overlay.fontSizeMax = source.fontSizeMax;
            overlay.font = source.font;
            overlay.fontSharedMaterial = source.fontSharedMaterial;
            overlay.fontSize = source.fontSize;
            overlay.fontStyle = source.fontStyle;
            overlay.fontWeight = source.fontWeight;
            overlay.color = source.color;
            overlay.characterSpacing = source.characterSpacing;
            overlay.wordSpacing = source.wordSpacing;
            overlay.lineSpacing = source.lineSpacing;
            overlay.paragraphSpacing = source.paragraphSpacing;
            overlay.richText = source.richText;
            overlay.parseCtrlCharacters = source.parseCtrlCharacters;
            overlay.margin = Vector4.zero;
            overlay.text = source.text;

            LayoutElement layoutElement = overlayObject.GetComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            return overlay;
        }

        private void RememberOriginalVisualRoot(TMP_Text originalLabel)
        {
            Transform visualRoot = originalLabel.transform;
            while (visualRoot.parent != null && visualRoot.parent != transform)
            {
                visualRoot = visualRoot.parent;
            }

            if (visualRoot.parent == transform)
            {
                RememberOriginalVisualGroup(visualRoot.gameObject);
            }
        }

        private void RememberStandaloneCurrencySymbols()
        {
            string roubleSymbol = EFT.InventoryLogic.CurrencyUtil.GetCurrencyChar(EFT.InventoryLogic.ECurrencyType.RUB);
            string euroSymbol = EFT.InventoryLogic.CurrencyUtil.GetCurrencyChar(EFT.InventoryLogic.ECurrencyType.EUR);
            string dollarSymbol = EFT.InventoryLogic.CurrencyUtil.GetCurrencyChar(EFT.InventoryLogic.ECurrencyType.USD);

            TMP_Text[] labels = gameObject.GetComponentsInChildren<TMP_Text>(includeInactive: true);
            foreach (TMP_Text candidate in labels)
            {
                if (candidate == null || IsOverlay(candidate))
                {
                    continue;
                }

                string text = (candidate.text ?? string.Empty).Trim();
                if (text == roubleSymbol || text == euroSymbol || text == dollarSymbol)
                {
                    RememberOriginalVisualGroup(candidate.gameObject);
                }
            }
        }

        private bool IsOverlay(TMP_Text candidate)
        {
            return candidate == RoublesLabel || candidate == EurosLabel || candidate == DollarsLabel;
        }

        private void RememberOriginalVisualGroup(GameObject originalVisual)
        {
            if (originalVisual == null)
            {
                return;
            }

            CanvasGroup canvasGroup = originalVisual.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = originalVisual.AddComponent<CanvasGroup>();
            }

            foreach (OriginalGroup group in _originalVisualGroups)
                if (group.Canvas == canvasGroup) return;

            _originalVisualGroups.Add(new OriginalGroup(canvasGroup));
        }

        private static void SetVisible(TMP_Text label, bool visible)
        {
            if (label != null && label.gameObject.activeSelf != visible)
                label.gameObject.SetActive(visible);
        }

        private sealed class OriginalGroup
        {
            internal readonly CanvasGroup Canvas;
            private readonly float _alpha;
            private readonly bool _blocksRaycasts;
            private readonly bool _interactable;

            internal OriginalGroup(CanvasGroup canvas)
            {
                Canvas = canvas;
                _alpha = canvas.alpha;
                _blocksRaycasts = canvas.blocksRaycasts;
                _interactable = canvas.interactable;
            }

            internal void SetHidden(bool hidden)
            {
                if (Canvas == null) return;
                Canvas.alpha = hidden ? 0f : _alpha;
                Canvas.blocksRaycasts = !hidden && _blocksRaycasts;
                Canvas.interactable = !hidden && _interactable;
            }
        }
    }
}
