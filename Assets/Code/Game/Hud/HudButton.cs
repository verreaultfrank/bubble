using UnityEngine;
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace Bubbling.Game.Hud
{
    /// <summary>
    /// A HUD button read like the fire button, with no EventSystem: a touch that starts on it, or a mouse click on it, presses it.
    /// A button that is not interactable shows dimmed and is never pressed. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class HudButton : MonoBehaviour
    {
        private const float DimmedAlpha = 0.35f;

        [SerializeField] private RectTransform _rect;
        [SerializeField] private UnityEngine.UI.Text _label;

        private bool _interactable = true;

        /// <summary>Sets the label from the Strings table, and whether the button can be pressed.</summary>
        public void Prepare(string label, bool interactable = true)
        {
            _label.text = label;
            _interactable = interactable;
            Color color = _label.color;
            color.a = interactable ? 1f : DimmedAlpha;
            _label.color = color;
        }

        /// <summary>Shows or hides the button.</summary>
        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }

        /// <summary>Whether the button was pressed this frame; always false while it is hidden or not interactable.</summary>
        public bool ReadPressed()
        {
            return _interactable && gameObject.activeInHierarchy && (ReadTouch() || ReadMouse());
        }

        private bool ReadTouch()
        {
            var touches = EnhancedTouch.Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                EnhancedTouch.Touch touch = touches[i];
                if (touch.began && Contains(touch.screenPosition))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ReadMouse()
        {
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame && Contains(mouse.position.ReadValue());
        }

        // The HUD Canvas is Screen Space - Overlay, so no camera is needed.
        private bool Contains(Vector2 screenPosition)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(_rect, screenPosition, null);
        }
    }
}
