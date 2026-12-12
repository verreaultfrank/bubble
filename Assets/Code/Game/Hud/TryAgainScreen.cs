using Bubbling.Game.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace Bubbling.Game.Hud
{
    /// <summary>
    /// The screen shown when the last Life is lost: a Try again button that restarts the Level, and a Back to map
    /// button. A tap or click on the button presses it;
    /// Space and Enter also press it in the Editor. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class TryAgainScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private RectTransform _button;
        [SerializeField] private UnityEngine.UI.Text _label;
        [SerializeField] private HudButton _backToMap;

        /// <summary>Hidden, with its button labels from the Strings table.</summary>
        public void Prepare()
        {
            _label.text = Strings.TryAgain;
            _backToMap.Prepare(Strings.BackToMap);
            _root.SetActive(false);
        }

        /// <summary>Shows the screen over the Level.</summary>
        public void Show()
        {
            _root.SetActive(true);
        }

        /// <summary>Hides the screen for a new attempt.</summary>
        public void Hide()
        {
            _root.SetActive(false);
        }

        /// <summary>Whether the Try again button was pressed this frame; always false while the screen is hidden.</summary>
        public bool ReadPressed()
        {
            return _root.activeSelf && (ReadTouch() || ReadMouse() || ReadKeyboard());
        }

        /// <summary>Whether the Back to map button was pressed this frame; always false while the screen is hidden.</summary>
        public bool ReadBackToMap()
        {
            return _root.activeSelf && _backToMap.ReadPressed();
        }

        private bool ReadTouch()
        {
            var touches = EnhancedTouch.Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                EnhancedTouch.Touch touch = touches[i];
                if (touch.began && OnButton(touch.screenPosition))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ReadMouse()
        {
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame && OnButton(mouse.position.ReadValue());
        }

        private static bool ReadKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
        }

        // The HUD Canvas is Screen Space - Overlay, so no camera is needed.
        private bool OnButton(Vector2 screenPosition)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(_button, screenPosition, null);
        }
    }
}
