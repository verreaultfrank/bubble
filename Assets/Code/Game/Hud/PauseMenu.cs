using Bubbling.Game.Audio;
using Bubbling.Game.Text;
using Bubbling.Platform.Saves;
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
    /// The pause menu over the Level: Resume, Try again, Back to map, and the sound and music toggles. Escape also resumes. Back to map returns to the Planet map.
    /// Placeholder look until the UI art lands.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private UnityEngine.UI.Text _title;
        [SerializeField] private HudButton _resume;
        [SerializeField] private HudButton _tryAgain;
        [SerializeField] private HudButton _backToMap;
        [SerializeField] private AudioToggles _audioToggles;

        /// <summary>Hidden, with its labels from the Strings table and the sound and music toggles showing the settings.</summary>
        public void Prepare(SettingsService settings, AudioService audio)
        {
            _audioToggles.Prepare(settings, audio);
            _title.text = Strings.Paused;
            _resume.Prepare(Strings.Resume);
            _tryAgain.Prepare(Strings.TryAgain);
            _backToMap.Prepare(Strings.BackToMap);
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

            // A tap on a toggle flips its setting and picks nothing else.
            if (_audioToggles.Tick())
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
