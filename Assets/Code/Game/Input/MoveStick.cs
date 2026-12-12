using UnityEngine;
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace Bubbling.Game.Input
{
    /// <summary>The floating move stick on the left half of the screen: a touch or mouse drag there, measured from where it started. WASD and the arrow keys also work in the Editor.</summary>
    public sealed class MoveStick : MonoBehaviour
    {
        private const int NoFinger = -1;

        [SerializeField] private float _radiusInScreenHeights = 0.1f;

        private int _fingerId = NoFinger;
        private bool _mouseHeld;
        private Vector2 _origin;

        /// <summary>The stick this frame: x right and y up on the screen, length 0 to 1.</summary>
        public Vector2 Read()
        {
            Vector2 stick = ReadTouch() + ReadMouse() + ReadKeyboard();
            return Vector2.ClampMagnitude(stick, 1f);
        }

        private Vector2 ReadTouch()
        {
            var touches = EnhancedTouch.Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                EnhancedTouch.Touch touch = touches[i];
                if (_fingerId == NoFinger && touch.began && OnLeftHalf(touch.startScreenPosition))
                {
                    _fingerId = touch.finger.index;
                    _origin = touch.startScreenPosition;
                }

                if (touch.finger.index != _fingerId)
                {
                    continue;
                }

                if (touch.ended)
                {
                    _fingerId = NoFinger;
                    return Vector2.zero;
                }

                return Offset(touch.screenPosition);
            }

            _fingerId = NoFinger;
            return Vector2.zero;
        }

        private Vector2 ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return Vector2.zero;
            }

            Vector2 position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && OnLeftHalf(position))
            {
                _mouseHeld = true;
                _origin = position;
            }

            if (!mouse.leftButton.isPressed)
            {
                _mouseHeld = false;
            }

            return _mouseHeld ? Offset(position) : Vector2.zero;
        }

        private static Vector2 ReadKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float x = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed, keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
            float y = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed, keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
            return new Vector2(x, y);
        }

        private static float Axis(bool positive, bool negative)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }

        private Vector2 Offset(Vector2 position)
        {
            return (position - _origin) / (_radiusInScreenHeights * Screen.height);
        }

        private static bool OnLeftHalf(Vector2 position)
        {
            return position.x < Screen.width * 0.5f;
        }
    }
}
