using System.Collections.Generic;
using Bubbling.Platform.Saves;
using Bubbling.Simulation;
using UnityEngine;

namespace Bubbling.Game.Audio
{
    /// <summary>
    /// Plays the game's sounds and music. Boot creates it once, with two AudioSources on a child of the Boot object, and scenes reach it
    /// through BootServices. Sound effects come from the Simulation's Level events; the sound and music settings mute it.
    /// </summary>
    public sealed class AudioService
    {
        private readonly AudioLibrary _library;
        private readonly SettingsService _settings;
        private readonly AudioSource _sfx;
        private readonly AudioSource _music;
        private MusicTrack _track;
        private int _nextPop;

        /// <summary>Creates the service and its AudioSources under <paramref name="parent"/>.</summary>
        public AudioService(AudioLibrary library, SettingsService settings, Transform parent)
        {
            _library = library;
            _settings = settings;

            var host = new GameObject("Audio");
            host.transform.SetParent(parent, false);
            _sfx = host.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _music = host.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;

            _settings.Changed += ApplySettings;
            ApplySettings();
        }

        /// <summary>Plays the sound of each of a tick's Level events.</summary>
        public void Play(IReadOnlyList<LevelEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                PlayOneShot(ClipFor(events[i].Type));
            }
        }

        /// <summary>The Try again sound.</summary>
        public void PlayTryAgain()
        {
            PlayOneShot(_library != null ? _library.TryAgain : null);
        }

        /// <summary>The chime of Star slot <paramref name="index"/> as it starts to appear in the Cleared camera.</summary>
        public void PlayStarChime(int index)
        {
            PlayOneShot(_library != null ? _library.StarChime(index) : null);
        }

        /// <summary>A menu button tap.</summary>
        public void PlayUiTap()
        {
            PlayOneShot(_library != null ? _library.UiTap : null);
        }

        /// <summary>Starts <paramref name="track"/> looping; a track already playing carries on from where it is.</summary>
        public void PlayMusic(MusicTrack track)
        {
            if (track == _track)
            {
                return;
            }

            _track = track;
            _music.Stop();
            _music.clip = MusicClip(track);
            if (_music.clip != null)
            {
                _music.Play();
            }
        }

        private AudioClip MusicClip(MusicTrack track)
        {
            if (_library == null)
            {
                return null;
            }

            return track == MusicTrack.Map ? _library.MapMusic : track == MusicTrack.Level ? _library.LevelMusic : null;
        }

        private AudioClip ClipFor(LevelEventType type)
        {
            if (_library == null)
            {
                return null;
            }

            switch (type)
            {
                case LevelEventType.RopeFired:
                    return _library.RopeFire;
                case LevelEventType.BubblePopped:
                    return NextPop();
                case LevelEventType.BubbleSplit:
                    return _library.Split;
                case LevelEventType.PlayerHit:
                    return _library.PlayerHit;
                case LevelEventType.LevelCleared:
                    return _library.LevelCleared;
                default:
                    return null;
            }
        }

        // The pop variants in turn, so pops in a row don't all sound the same.
        private AudioClip NextPop()
        {
            if (_library.PopCount == 0)
            {
                return null;
            }

            AudioClip clip = _library.Pop(_nextPop);
            _nextPop = (_nextPop + 1) % _library.PopCount;
            return clip;
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (clip != null && _settings.SoundOn)
            {
                _sfx.PlayOneShot(clip);
            }
        }

        // Muting keeps the music's place, so turning it back on resumes the loop where it was.
        private void ApplySettings()
        {
            _sfx.mute = !_settings.SoundOn;
            _music.mute = !_settings.MusicOn;
        }
    }
}
