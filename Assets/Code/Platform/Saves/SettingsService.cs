using System;

namespace Bubbling.Platform.Saves
{
    /// <summary>
    /// The player's sound and music settings, kept in the one save file next to the progress. The toggles sit on the Planet map and the
    /// pause screen, outside any Parental gate (docs/monetization.md). Saves only when a setting changes.
    /// </summary>
    public sealed class SettingsService
    {
        private readonly SaveService _save;
        private readonly SaveData _data;

        /// <summary>Creates the service on a save already loaded by <paramref name="save"/>, shared with ProgressService.</summary>
        public SettingsService(SaveService save, SaveData data)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }

        /// <summary>Raised after a setting changes; the AudioService mutes or unmutes on it.</summary>
        public event Action Changed;

        /// <summary>Whether sound effects play.</summary>
        public bool SoundOn => _data.SoundOn;

        /// <summary>Whether music plays.</summary>
        public bool MusicOn => _data.MusicOn;

        /// <summary>Turns sound effects on or off and saves; true when the setting changed.</summary>
        public bool SetSoundOn(bool on)
        {
            if (_data.SoundOn == on)
            {
                return false;
            }

            _data.SoundOn = on;
            return Commit();
        }

        /// <summary>Turns music on or off and saves; true when the setting changed.</summary>
        public bool SetMusicOn(bool on)
        {
            if (_data.MusicOn == on)
            {
                return false;
            }

            _data.MusicOn = on;
            return Commit();
        }

        private bool Commit()
        {
            _save.Save(_data);
            Changed?.Invoke();
            return true;
        }
    }
}
