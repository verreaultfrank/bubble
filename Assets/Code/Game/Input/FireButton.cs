using UnityEngine;
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace Bubbling.Game.Input
{
    /// <summary>The fire button: a touch or mouse click that starts on the right half of the screen. Space, F and Enter also fire in the Editor.</summary>
    public sealed class FireButton : MonoBehaviour
    {
        /// <summary>Whether the fire button was pressed this frame.</summary>
        public bool ReadPressed()
        {
            return ReadTouch() || ReadMouse() || ReadKeyboard();
        }

        private static bool ReadTouch()
        {
            var touches = EnhancedTouch.Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                EnhancedTouch.Touch touch = touches[i];
                if (touch.began && OnRightHalf(touch.startScreenPosition))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ReadMouse()
        {
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame && OnRightHalf(mouse.position.ReadValue());
        }

        private static bool ReadKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null
                && (keyboard.spaceKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
        }

        private static bool OnRightHalf(Vector2 position)
        {
            return position.x >= Screen.width * 0.5f;
        }
    }
}
