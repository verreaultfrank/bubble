using Bubbling.Game.Text;
using Bubbling.Simulation.Levels;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Bubbling.Game.Hud
{
    /// <summary>
    /// The end screen shown when the last Bubble is popped: its title, the attempt's 1 to 3 Stars (earned ones lit, the rest
    /// dim) and a Back to map button; Space and Enter also press it. Nothing of it shows during play. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class LevelClearedScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private UnityEngine.UI.Text _title;
        [SerializeField] private HudButton _backToMap;

        [Tooltip("The Star slots, left to right; there must be 3.")]
        [SerializeField] private UnityEngine.UI.Graphic[] _stars = new UnityEngine.UI.Graphic[StarRules.MaxStars];

        [Tooltip("Colour of an earned Star.")]
        [SerializeField] private Color _earned = new Color(1f, 0.82f, 0.2f, 1f);

        [Tooltip("Colour of a Star slot not earned.")]
        [SerializeField] private Color _notEarned = new Color(1f, 1f, 1f, 0.25f);

        /// <summary>Hidden, with its title and button label from the Strings table.</summary>
        public void Prepare()
        {
            _title.text = Strings.LevelCleared;
            _backToMap.Prepare(Strings.BackToMap);
            _root.SetActive(false);
        }

        /// <summary>Shows the screen over the Level with <paramref name="stars"/> of its Star slots lit.</summary>
        public void Show(int stars)
        {
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i].color = i < stars ? _earned : _notEarned;
            }

            _root.SetActive(true);
        }

        /// <summary>Whether the Back to map button was pressed this frame; always false while the screen is hidden.</summary>
        public bool ReadBackToMap()
        {
            if (!_root.activeSelf)
            {
                return false;
            }

            Keyboard keyboard = Keyboard.current;
            return _backToMap.ReadPressed() || (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame));
        }
    }
}
