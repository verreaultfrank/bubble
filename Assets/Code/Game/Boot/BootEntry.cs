using System.Collections.Generic;
using Bubbling.Platform.Saves;
using Bubbling.Platform.Scenes;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.SceneManagement;

namespace Bubbling.Game.Boot
{
    /// <summary>The Boot scene's entry component: creates the services once, then loads the first scene on top and hands it the services.</summary>
    public sealed class BootEntry : MonoBehaviour
    {
        private const int FirstSceneBuildIndex = 1;

        private readonly List<GameObject> _rootObjects = new List<GameObject>();
        private readonly List<ISceneEntry> _entries = new List<ISceneEntry>();
        private BootServices _services;

        private void Awake()
        {
            EnhancedTouchSupport.Enable();

            var sceneLoader = new SceneLoader(new UnitySceneOperations());
            sceneLoader.SceneLoaded += OnSceneLoaded;
            var progress = new ProgressService(new SaveService(Application.persistentDataPath));
            _services = new BootServices(sceneLoader, progress);

            string firstScenePath = FirstScenePath();
            if (!string.IsNullOrEmpty(firstScenePath))
            {
                sceneLoader.Load(firstScenePath);
            }
        }

        private void OnDestroy()
        {
            if (_services != null)
            {
                _services.SceneLoader.SceneLoaded -= OnSceneLoaded;
            }

            EnhancedTouchSupport.Disable();
        }

        private static string FirstScenePath()
        {
#if UNITY_EDITOR
            // Play pressed in another scene: load that one, not the build's first scene.
            string editorScenePath = EditorStartScene.Take();
            if (!string.IsNullOrEmpty(editorScenePath))
            {
                return editorScenePath;
            }
#endif
            return SceneUtility.GetScenePathByBuildIndex(FirstSceneBuildIndex);
        }

        private void OnSceneLoaded(string scenePath)
        {
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            scene.GetRootGameObjects(_rootObjects);
            foreach (GameObject root in _rootObjects)
            {
                root.GetComponents(_entries);
                foreach (ISceneEntry entry in _entries)
                {
                    entry.Init(_services);
                }
            }

            _rootObjects.Clear();
            _entries.Clear();
        }
    }
}
