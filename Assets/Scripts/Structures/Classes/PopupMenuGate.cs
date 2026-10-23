using System;
using UnityEngine.InputSystem;

namespace Hydrosphere.Structures
{
    // Owner Type is for only active per one type.
    public class PopupMenuGate<TOwner>
    {
        private static PopupMenuGate<TOwner> _active;

        private readonly Func<FloatingPopupUIS> _getPopup;
        private readonly Action _showMenu;
        private readonly Action _showTooltip;
        private readonly Action _onMouseExit;
        private readonly bool _toggleOnRightClick;

        private bool _isHovered;
        public bool IsMenuOpen { get; private set; }

        // getPopup get instance of what popUp, use func since order between this structure and the popup singleton isnot guaranteed.
        // toggleOnRightClick true lets right-click also close an already-open menu
        // false makes right-click open-only, so only a click outside the panel closes it
        // onMouseExit call after mouse exit
        public PopupMenuGate(Func<FloatingPopupUIS> getPopup, Action showMenu, Action showTooltip = null, Action onMouseExit = null, bool toggleOnRightClick = false)
        {
            _getPopup = getPopup;
            _showMenu = showMenu;
            _showTooltip = showTooltip;
            _onMouseExit = onMouseExit;
            _toggleOnRightClick = toggleOnRightClick;
        }

        public void OnMouseEnter()
        {
            _isHovered = true;

            // only active on hover
            if (_showTooltip != null) Activate();
        }

        public void OnMouseExit()
        {
            _isHovered = false;

            if (IsMenuOpen) return;
            ReleaseIfActive();
        }

        public void OnMouseOver(bool isAnyModeActive)
        {
            if (isAnyModeActive) return;
            if (Mouse.current == null || !Mouse.current.rightButton.wasPressedThisFrame) return;

            if (_toggleOnRightClick && IsMenuOpen)
            {
                IsMenuOpen = false;
                return;
            }

            Activate();
            IsMenuOpen = true;
        }

        public void Update(bool isAnyModeActive)
        {
            if (_active != this) return;

            FloatingPopupUIS popup = _getPopup();
            if (popup == null) return;

            if (isAnyModeActive)
            {
                Close();
                return;
            }

            if (IsMenuOpen)
            {
                _showMenu?.Invoke();
                CheckDismissClick(popup);
            }
            else if (_isHovered && _showTooltip != null)
            {
                _showTooltip.Invoke();
            }
            else
            {
                ReleaseIfActive();
            }
        }

        // close whenever other instance menu/tooltip was active.
        public void Activate()
        {
            if (_active != null && _active != this) _active.Close();
            _active = this;
        }

        public void Close()
        {
            IsMenuOpen = false;
            ReleaseIfActive();
        }

        private void ReleaseIfActive()
        {
            if (_active != this) return;

            _getPopup()?.Hide();
            _onMouseExit?.Invoke();
            _active = null;
        }

        private void CheckDismissClick(FloatingPopupUIS popup)
        {
            if (Mouse.current == null)
            {
                Close();
                return;
            }

            bool dismissClick = Mouse.current.leftButton.wasPressedThisFrame
                              || (Mouse.current.rightButton.wasPressedThisFrame && !_isHovered);

            if (dismissClick && !popup.ContainsScreenPoint(Mouse.current.position.ReadValue()))
                Close();
        }
    }
}
