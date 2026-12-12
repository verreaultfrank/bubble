using Bubbling.Platform.Scenes;

namespace Bubbling.Game.Boot
{
    /// <summary>The services Boot creates once and passes to each scene's entry component.</summary>
    public sealed class BootServices
    {
        /// <summary>Creates the service set.</summary>
        public BootServices(SceneLoader sceneLoader)
        {
            SceneLoader = sceneLoader;
        }

        /// <summary>Swaps the Planet map and Level scenes on top of Boot.</summary>
        public SceneLoader SceneLoader { get; }
    }
}
