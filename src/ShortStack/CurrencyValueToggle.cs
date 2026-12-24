using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShortStack
{
    internal sealed class CurrencyValueToggle : MonoBehaviour, IPointerClickHandler
    {
        private TMP_Text _label;
        private string _compactText;
        private string _exactText;
        private string _tooltipText;
        private ConfigEntry<bool> _showExact;
        private ConfigEntry<bool> _visible;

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
            }

            ApplyState();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || _label == null)
            {
                return;
            }

            _showExact.Value = !_showExact.Value;
        }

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
