using Bubbling.Game.Audio;
using Bubbling.Game.Text;
using Bubbling.Platform.Saves;
using UnityEngine;

namespace Bubbling.Game.Hud
{
    /// <summary>
    /// The sound and music toggles, on the Planet map and the pause screen, outside any Parental gate (docs/monetization.md). Each tap
    /// flips its setting, which saves it. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class AudioToggles : MonoBehaviour
    {
        [SerializeField] private HudButton _sound;
        [SerializeField] private HudButton _music;

        private SettingsService _settings;
        private AudioService _audio;

        /// <summary>Shows the current settings; taps change them from now on.</summary>
        public void Prepare(SettingsService settings, AudioService audio)
        {
            _settings = settings;
            _audio = audio;
            ShowLabels();
        }

        /// <summary>Reads this frame's taps and flips a setting for each; true when a toggle was tapped.</summary>
        public bool Tick()
        {
            if (_settings == null)
            {
                return false;
            }

            bool tapped = false;
            if (_sound.ReadPressed())
            {
                _settings.SetSoundOn(!_settings.SoundOn);
                tapped = true;
            }

            if (_music.ReadPressed())
            {
                _settings.SetMusicOn(!_settings.MusicOn);
                tapped = true;
            }

            if (tapped)
            {
                ShowLabels();
                _audio?.PlayUiTap();
            }

            return tapped;
        }

        private void ShowLabels()
        {
            _sound.Prepare(_settings.SoundOn ? Strings.SoundOn : Strings.SoundOff);
            _music.Prepare(_settings.MusicOn ? Strings.MusicOn : Strings.MusicOff);
        }
    }
}
