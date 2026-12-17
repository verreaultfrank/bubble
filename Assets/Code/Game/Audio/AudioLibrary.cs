using UnityEngine;

namespace Bubbling.Game.Audio
{
    /// <summary>
    /// The game's sound effects and music, from the licensed set in Assets/Art/Audio (#53). Game-side art references (ADR 0007): the
    /// Simulation never sees them. Boot hands it to the AudioService.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Bubbling/Audio Library")]
    public sealed class AudioLibrary : ScriptableObject
    {
        [Tooltip("Played when the player fires the Rope.")]
        [SerializeField] private AudioClip _ropeFire;

        [Tooltip("Pop variants, played in turn for each popped Bubble.")]
        [SerializeField] private AudioClip[] _pops = new AudioClip[0];

        [Tooltip("Played when a popped Bubble splits.")]
        [SerializeField] private AudioClip _split;

        [Tooltip("Played when a Bubble touches the player.")]
        [SerializeField] private AudioClip _playerHit;

        [Tooltip("Played when the last Bubble is popped.")]
        [SerializeField] private AudioClip _levelCleared;

        [Tooltip("Played when the player taps Try again.")]
        [SerializeField] private AudioClip _tryAgain;

        [Tooltip("The Star chimes of the Cleared camera, one per Star slot left to right, rising in pitch (#171).")]
        [SerializeField] private AudioClip[] _starChimes = new AudioClip[0];

        [Tooltip("Played for taps on menu buttons.")]
        [SerializeField] private AudioClip _uiTap;

        [Tooltip("The Planet map's music loop.")]
        [SerializeField] private AudioClip _mapMusic;

        [Tooltip("The Level music loop.")]
        [SerializeField] private AudioClip _levelMusic;

        /// <summary>The Rope fire sound.</summary>
        public AudioClip RopeFire => _ropeFire;

        /// <summary>How many pop variants there are.</summary>
        public int PopCount => _pops.Length;

        /// <summary>The pop variant at <paramref name="index"/>, 0 to PopCount - 1.</summary>
        public AudioClip Pop(int index)
        {
            return _pops[index];
        }

        /// <summary>The split sound.</summary>
        public AudioClip Split => _split;

        /// <summary>The player hit sound.</summary>
        public AudioClip PlayerHit => _playerHit;

        /// <summary>The Level cleared jingle.</summary>
        public AudioClip LevelCleared => _levelCleared;

        /// <summary>The Try again sound.</summary>
        public AudioClip TryAgain => _tryAgain;

        /// <summary>The chime of Star slot <paramref name="index"/>, 0 for the leftmost; null when there is none.</summary>
        public AudioClip StarChime(int index)
        {
            return index >= 0 && index < _starChimes.Length ? _starChimes[index] : null;
        }

        /// <summary>The menu button tap.</summary>
        public AudioClip UiTap => _uiTap;

        /// <summary>The Planet map's music.</summary>
        public AudioClip MapMusic => _mapMusic;

        /// <summary>The Level music.</summary>
        public AudioClip LevelMusic => _levelMusic;
    }
}
