using Bubbling.Game.Audio;
using Bubbling.Platform.Saves;
using Bubbling.Platform.Scenes;

namespace Bubbling.Game.Boot
{
    /// <summary>The services Boot creates once and passes to each scene's entry component.</summary>
    public sealed class BootServices
    {
        /// <summary>Creates the service set.</summary>
        public BootServices(SceneLoader sceneLoader, ProgressService progress, SettingsService settings, AudioService audio)
        {
            SceneLoader = sceneLoader;
            Progress = progress;
            Settings = settings;
            Audio = audio;
        }

        /// <summary>Swaps the Planet map and Level scenes on top of Boot.</summary>
        public SceneLoader SceneLoader { get; }

        /// <summary>The player's unlocks and best Stars, saved to the one save file.</summary>
        public ProgressService Progress { get; }

        /// <summary>The sound and music settings, saved in the same file as the progress.</summary>
        public SettingsService Settings { get; }

        /// <summary>Plays the sound effects and music.</summary>
        public AudioService Audio { get; }
    }
}
