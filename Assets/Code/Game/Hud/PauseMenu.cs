using Bubbling.Game.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Bubbling.Game.Hud
{
    /// <summary>What the player picked on the pause menu this frame.</summary>
    public enum PauseChoice
    {
        None,
        Resume,
        TryAgain,
        BackToMap,
    }

    /// <summary>
    /// The pause menu over the Level: Resume, Try again and Back to map. Escape also resumes. Back to map is a dimmed placeholder until the
    /// Planet map lands (T21). Placeholder look until the UI art lands.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private UnityEngine.UI.Text _title;
        [SerializeField] private HudButton _resume;
        [SerializeField] private HudButton _tryAgain;
        [SerializeField] private HudButton _backToMap;

        /// <summary>Hidden, with its labels from the Strings table.</summary>
        public void Prepare()
        {
            _title.text = Strings.Paused;
            _resume.Prepare(Strings.Resume);
            _tryAgain.Prepare(Strings.TryAgain);
            _backToMap.Prepare(Strings.BackToMap, interactable: false);
            _root.SetActive(false);
        }

        /// <summary>Shows or hides the menu.</summary>
        public void SetVisible(bool visible)
        {
            if (_root.activeSelf != visible)
            {
                _root.SetActive(visible);
            }
        }

        /// <summary>The button pressed this frame; always None while the menu is hidden.</summary>
        public PauseChoice Read()
        {
            if (!_root.activeSelf)
            {
                return PauseChoice.None;
            }

            Keyboard keyboard = Keyboard.current;
            if (_resume.ReadPressed() || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame))
            {
                return PauseChoice.Resume;
            }

            if (_tryAgain.ReadPressed())
            {
                return PauseChoice.TryAgain;
            }

            return _backToMap.ReadPressed() ? PauseChoice.BackToMap : PauseChoice.None;
        }
    }
}
