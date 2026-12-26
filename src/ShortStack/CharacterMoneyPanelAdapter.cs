using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Attributes;
using System.Collections.Generic;
using EFT.UI;
using EFT.UI.Ragfair;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShortStack
{
    internal sealed class CharacterMoneyPanelAdapter : MonoBehaviour
    {
        public CharacterMoneyPanelAdapter(System.IntPtr pointer) : base(pointer) { }

        private readonly List<OriginalGroup> _originalVisualGroups = new List<OriginalGroup>();
        private bool _showing;

        internal RectTransform BalanceEdge { get; private set; }
        internal TMP_Text RoublesLabel { get; private set; }
        internal TMP_Text EurosLabel { get; private set; }
        internal TMP_Text DollarsLabel { get; private set; }

        [HideFromIl2Cpp]
        internal void EnsureInitialized(
            TMP_Text originalRoubles,
            TMP_Text originalEuros,
            TMP_Text originalDollars)
        {
            if (RoublesLabel == null || EurosLabel == null || DollarsLabel == null)
            {
                if (originalRoubles == null || originalEuros == null || originalDollars == null)
                {
                    return;
                }

                BalanceEdge = FindBalanceEdge(originalDollars);
                RoublesLabel = CreateOverlayLabel(originalRoubles, "ShortStack_Roubles");
                EurosLabel = CreateOverlayLabel(originalEuros, "ShortStack_Euros");
                DollarsLabel = CreateOverlayLabel(originalDollars, "ShortStack_Dollars");

                RememberOriginalVisualRoot(originalRoubles);
                RememberOriginalVisualRoot(originalEuros);
                RememberOriginalVisualRoot(originalDollars);
                RememberStandaloneCurrencySymbols();
            }
        }

        [HideFromIl2Cpp]
        private RectTransform FindBalanceEdge(TMP_Text originalDollars)
        {
            if (GetComponentInParent<AddOfferWindow>(true) != null)
                return originalDollars.rectTransform;

            var stash = GetComponentInParent<SimpleStashPanel>(true);
            if (stash == null || stash._moneyCountPanel == null || stash._moneyCountPanel.gameObject != gameObject ||
                GetComponentInParent<InventoryScreen>(true) == null)
                return null;

            var scroll = stash._stashScroll;
            if (scroll == null) return null;
            return scroll.viewport != null ? scroll.viewport : scroll.GetComponent<RectTransform>();
        }

        [HideFromIl2Cpp]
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

        [HideFromIl2Cpp]
        private TMP_Text CreateOverlayLabel(TMP_Text source, string objectName)
        {
            GameObject overlayObject = new GameObject(
                objectName,
                Il2CppType.Of<RectTransform>(),
                Il2CppType.Of<CanvasRenderer>(),
                Il2CppType.Of<TextMeshProUGUI>(),
                Il2CppType.Of<LayoutElement>());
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
            overlayRect.anchoredPosition = Vector2.zero;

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

        [HideFromIl2Cpp]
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

        [HideFromIl2Cpp]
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

        [HideFromIl2Cpp]
        private bool IsOverlay(TMP_Text candidate)
        {
            return candidate == RoublesLabel || candidate == EurosLabel || candidate == DollarsLabel;
        }

        [HideFromIl2Cpp]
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

        [HideFromIl2Cpp]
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
