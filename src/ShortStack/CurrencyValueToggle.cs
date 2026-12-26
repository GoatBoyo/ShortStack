using EFT.UI;
using Il2CppInterop.Runtime.Attributes;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShortStack
{
    internal sealed class CurrencyValueToggle : MonoBehaviour
    {
        public CurrencyValueToggle(System.IntPtr pointer) : base(pointer) { }

        private ClickTrigger _click;
        private TMP_Text _label;
        private string _compactText;
        private string _exactText;
        private string _tooltipText;
        private ConfigEntry<bool> _showExact;
        private ConfigEntry<bool> _visible;

        [HideFromIl2Cpp]
        internal void Configure(
            TMP_Text label,
            string compactText,
            string exactText,
            string tooltipText,
            ConfigEntry<bool> showExact,
            ConfigEntry<bool> visible)
        {
            _label = label;
            _compactText = compactText;
            _exactText = exactText;
            _tooltipText = tooltipText;
            _showExact = showExact;
            _visible = visible;

            if (_label != null)
            {
                _label.raycastTarget = true;
                if (_click == null)
                {
                    _click = gameObject.AddComponent<ClickTrigger>();
                    _click.Init((System.Action<PointerEventData>)HandleClick);
                }
            }

            ApplyState();
        }

        private void OnDestroy()
        {
            if (_click != null) _click.Init(null);
        }

        [HideFromIl2Cpp]
        private void HandleClick(PointerEventData eventData)
        {
            if (_showExact == null || !_visible.Value || eventData == null || eventData.button != PointerEventData.InputButton.Left || _label == null)
            {
                return;
            }

            _showExact.Value = !_showExact.Value;
        }

        [HideFromIl2Cpp]
        internal void ApplyState()
        {
            if (_label == null || _showExact == null)
            {
                return;
            }

            if (_label.gameObject.activeSelf != _visible.Value)
                _label.gameObject.SetActive(_visible.Value);
            if (!_visible.Value) return;

            _label.text = _showExact.Value ? _exactText : _compactText;
            MoneyPanelPresenter.SetTooltipState(
                _label,
                _tooltipText,
                Plugin.Settings.ShowExactValueTooltips.Value && !_showExact.Value);
        }
    }
}
