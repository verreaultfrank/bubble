using System;

namespace Bubbling.Platform.Scenes
{
    /// <summary>Swaps the one scene loaded on top of Boot (the Planet map or a Level); Boot itself is never unloaded.</summary>
    public sealed class SceneLoader
    {
        private readonly ISceneOperations _operations;
        private string _pendingScenePath;

        /// <summary>Creates a loader that drives scenes through <paramref name="operations"/>.</summary>
        public SceneLoader(ISceneOperations operations)
        {
            _operations = operations ?? throw new ArgumentNullException(nameof(operations));
        }

        /// <summary>Raised with the scene's path once a requested scene is loaded and active.</summary>
        public event Action<string> SceneLoaded;

        /// <summary>The scene loaded on top of Boot, or null when none is.</summary>
        public string CurrentScenePath { get; private set; }

        /// <summary>True while a scene is loading.</summary>
        public bool IsLoading { get; private set; }

        /// <summary>Unloads the current scene and loads <paramref name="scenePath"/> on top of Boot. A request made while loading waits, and only the latest one is kept.</summary>
        public void Load(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath))
            {
                throw new ArgumentException("A scene path is required.", nameof(scenePath));
            }

            if (IsLoading)
            {
                _pendingScenePath = scenePath;
                return;
            }

            IsLoading = true;
            if (CurrentScenePath != null)
            {
                _operations.Unload(CurrentScenePath);
                CurrentScenePath = null;
            }

            _operations.LoadAdditive(scenePath, () => OnLoaded(scenePath));
        }

        private void OnLoaded(string scenePath)
        {
            IsLoading = false;
            CurrentScenePath = scenePath;

            if (_pendingScenePath != null)
            {
                // A newer request replaces this scene before anyone uses it.
                string next = _pendingScenePath;
                _pendingScenePath = null;
                Load(next);
                return;
            }

            SceneLoaded?.Invoke(scenePath);
        }
    }
}
