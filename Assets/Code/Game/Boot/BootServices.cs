using Bubbling.Platform.Saves;
using Bubbling.Platform.Scenes;

namespace Bubbling.Game.Boot
{
    /// <summary>The services Boot creates once and passes to each scene's entry component.</summary>
    public sealed class BootServices
    {
        /// <summary>Creates the service set.</summary>
        public BootServices(SceneLoader sceneLoader, ProgressService progress)
        {
            SceneLoader = sceneLoader;
            Progress = progress;
        }

        /// <summary>Swaps the Planet map and Level scenes on top of Boot.</summary>
        public SceneLoader SceneLoader { get; }

        /// <summary>The player's unlocks and best Stars, saved to the one save file.</summary>
        public ProgressService Progress { get; }
    }
}
