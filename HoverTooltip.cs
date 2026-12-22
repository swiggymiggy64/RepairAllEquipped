using System;
using EFT.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RepairAllEquipped
{
    /// <summary>Shows the game's simple tooltip while the pointer is over this object.</summary>
    public class HoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>Builds the text each time the tooltip opens, so it is never stale.</summary>
        public Func<string> GetText;

        private bool _showing;

        public HoverTooltip(IntPtr pointer) : base(pointer)
        {
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            SimpleTooltip tooltip = ItemUiContext.Instance?.Tooltip;
            string text = GetText?.Invoke();
            if (tooltip == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            tooltip.Show(text);
            _showing = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Hide();
        }

        private void OnDisable()
        {
            Hide();
        }

        public void Hide()
        {
            if (!_showing)
            {
                return;
            }

            _showing = false;
            ItemUiContext.Instance?.Tooltip?.Close();
        }
    }
}
