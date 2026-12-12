#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.IO;
using Bubbling.Game.Levels;
using Bubbling.Platform.Scenes;
using Bubbling.Simulation;
using Bubbling.Simulation.Dev;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Bubbling.Game.Dev
{
    /// <summary>
    /// The dev overlay: FPS, tick counter, pop all, slow motion and level select, drawn with IMGUI over any scene. It creates itself
    /// the first time a Level attaches and lives on with Boot. Compiled only into the Editor and Development builds; it never ships in a
    /// store build.
    /// </summary>
    public sealed class DevOverlay : MonoBehaviour
    {
        // IMGUI sizes are in points on a 720-point-tall screen, scaled up to the real screen so the buttons are thumb-sized on a phone.
        private const float ReferenceHeight = 720f;
        private const float Margin = 8f;
        private const float PanelWidth = 220f;
        private const float RowHeight = 34f;
        private const float FpsSmoothing = 0.1f;
        private const float LabelRefreshSeconds = 0.25f;

        private static DevOverlay _instance;

        private LevelEntry _level;
        private SceneLoader _sceneLoader;
        private bool _open;
        private Vector2 _levelScroll;
        private float _fps;
        private float _labelAge = LabelRefreshSeconds;
        private string _statusLabel = string.Empty;
        private string[] _levelNames;

        /// <summary>Shows the overlay for <paramref name="level"/>; its pop all and slow motion act on that Level until it detaches.</summary>
        public static void Attach(LevelEntry level, SceneLoader sceneLoader)
        {
            if (_instance == null)
            {
                var host = new GameObject(nameof(DevOverlay));
                DontDestroyOnLoad(host);
                _instance = host.AddComponent<DevOverlay>();
            }

            _instance._level = level;
            _instance._sceneLoader = sceneLoader;
        }

        /// <summary>Stops acting on <paramref name="level"/>, when its scene unloads.</summary>
        public static void Detach(LevelEntry level)
        {
            if (_instance != null && _instance._level == level)
            {
                _instance._level = null;
            }
        }

        private void Awake()
        {
            _levelNames = new string[DevLevelList.ScenePaths.Length];
            for (int i = 0; i < _levelNames.Length; i++)
            {
                _levelNames[i] = Path.GetFileNameWithoutExtension(DevLevelList.ScenePaths[i]);
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.backquoteKey.wasPressedThisFrame)
            {
                _open = !_open;
            }

            float frameSeconds = Time.unscaledDeltaTime;
            if (frameSeconds > 0f)
            {
                _fps = _fps <= 0f ? 1f / frameSeconds : Mathf.Lerp(_fps, 1f / frameSeconds, FpsSmoothing);
            }

            // Building the label allocates, so it is rebuilt a few times a second, not every frame.
            _labelAge += frameSeconds;
            if (_labelAge >= LabelRefreshSeconds)
            {
                _labelAge = 0f;
                _statusLabel = StatusLabel();
            }
        }

        private string StatusLabel()
        {
            LevelSimulation simulation = _level != null ? _level.DevSimulation : null;
            string ticks = simulation != null ? simulation.ElapsedTicks.ToString() : "-";
            string speed = _level != null && _level.DevSlowMotion.IsSlowed ? $"  x{_level.DevSlowMotion.Scale:0.##}" : string.Empty;
            return $"{_fps:0} FPS  tick {ticks}{speed}";
        }

        private void OnGUI()
        {
            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float height = Screen.height / scale;

            var header = new Rect(Margin, Margin, PanelWidth, RowHeight);
            if (GUI.Button(header, _open ? "Dev ▲   " + _statusLabel : "Dev ▼   " + _statusLabel))
            {
                _open = !_open;
            }

            if (!_open)
            {
                return;
            }

            float y = header.yMax + Margin;
            bool hasLevel = _level != null && _level.DevSimulation != null;
            GUI.enabled = hasLevel;
            if (GUI.Button(new Rect(Margin, y, PanelWidth, RowHeight), "Pop all"))
            {
                _level.DevPopAll();
            }

            y += RowHeight + Margin;
            string slowMotion = hasLevel && _level.DevSlowMotion.IsSlowed ? $"Slow motion x{_level.DevSlowMotion.Scale:0.##}" : "Slow motion off";
            if (GUI.Button(new Rect(Margin, y, PanelWidth, RowHeight), slowMotion))
            {
                _level.DevSlowMotion.Next();
            }

            GUI.enabled = _sceneLoader != null && !_sceneLoader.IsLoading;
            y += RowHeight + Margin;
            GUI.Label(new Rect(Margin, y, PanelWidth, RowHeight), "Level select");
            y += RowHeight;

            float listHeight = Mathf.Max(RowHeight, height - y - Margin);
            var view = new Rect(Margin, y, PanelWidth, listHeight);
            var content = new Rect(0f, 0f, PanelWidth - 20f, _levelNames.Length * (RowHeight + 2f));
            _levelScroll = GUI.BeginScrollView(view, _levelScroll, content);
            for (int i = 0; i < _levelNames.Length; i++)
            {
                if (GUI.Button(new Rect(0f, i * (RowHeight + 2f), content.width, RowHeight), _levelNames[i]))
                {
                    _sceneLoader.Load(DevLevelList.ScenePaths[i]);
                }
            }

            GUI.EndScrollView();
            GUI.enabled = true;
        }
    }
}
#endif
