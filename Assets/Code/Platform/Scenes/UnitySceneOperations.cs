using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bubbling.Platform.Scenes
{
    /// <summary>Loads and unloads scenes with Unity's SceneManager.</summary>
    public sealed class UnitySceneOperations : ISceneOperations
    {
        /// <inheritdoc />
        public void LoadAdditive(string scenePath, Action onLoaded)
        {
#if UNITY_EDITOR
            // In the Editor a scene opened from the Project window need not be in the build list yet.
            AsyncOperation operation = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                scenePath, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            AsyncOperation operation = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
#endif
            operation.completed += _ =>
            {
                SceneManager.SetActiveScene(SceneManager.GetSceneByPath(scenePath));
                onLoaded?.Invoke();
            };
        }

        /// <inheritdoc />
        public void Unload(string scenePath)
        {
            SceneManager.UnloadSceneAsync(scenePath);
        }
    }
}
