using System;

namespace Bubbling.Platform.Scenes
{
    /// <summary>The engine calls <see cref="SceneLoader"/> needs, kept behind an interface so its rules are testable without Unity scenes.</summary>
    public interface ISceneOperations
    {
        /// <summary>Starts loading a scene additively and calls <paramref name="onLoaded"/> once it is loaded and active.</summary>
        void LoadAdditive(string scenePath, Action onLoaded);

        /// <summary>Starts unloading a loaded scene.</summary>
        void Unload(string scenePath);
    }
}
