using Bubbling.Game.Audio;
using Bubbling.Game.Boot;
using Bubbling.Game.Hud;
using Bubbling.Game.Text;
using Bubbling.Platform.Map;
using Bubbling.Platform.Scenes;
using Bubbling.Simulation.Levels;
using UnityEngine;

namespace Bubbling.Game.Map
{
    /// <summary>
    /// The Planet map scene's entry component: the row of six Environment Planets, the shown Environment's six Level nodes and the Star
    /// total, all read from the PlanetMap rules, plus the sound and music toggles. It opens on the last Environment played. Tapping a Planet shows its Levels; tapping an open
    /// Level node loads its scene. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class PlanetMapEntry : MonoBehaviour, ISceneEntry
    {
        private const int EnvironmentCount = (int)Environment.Final - (int)Environment.Grass + 1;

        // Node labels, made once: the map formats nothing while it runs.
        private static readonly string[] NodeNumbers = { "1", "2", "3", "4", "5", "6" };

        [Tooltip("The scene behind each Level; a Level missing here, or with an empty path, shows on the map but plays nothing yet.")]
        [SerializeField] private MapLevelScene[] _levels = new MapLevelScene[0];

        [Tooltip("The Environment Planets, Grass to Final; there must be 6.")]
        [SerializeField] private MapEnvironmentButton[] _environments = new MapEnvironmentButton[EnvironmentCount];

        [Tooltip("The Environment Planets' colours, Grass to Final; there must be 6.")]
        [SerializeField] private Color[] _environmentColors = new Color[EnvironmentCount];

        [Tooltip("The shown Environment's Level nodes, Level 1 to 6; there must be 6.")]
        [SerializeField] private MapLevelNode[] _nodes = new MapLevelNode[LevelId.LevelsPerEnvironment];

        [Tooltip("The big Planet the shown Environment's Level nodes sit on.")]
        [SerializeField] private UnityEngine.UI.Graphic _shownPlanet;

        [SerializeField] private UnityEngine.UI.Text _starTotal;

        [Tooltip("The sound and music toggles, outside any Parental gate.")]
        [SerializeField] private AudioToggles _audioToggles;

        private PlanetMap _map;
        private SceneLoader _sceneLoader;
        private Environment _shown;
        private bool _leaving;

        /// <inheritdoc />
        public void Init(BootServices services)
        {
            _sceneLoader = services.SceneLoader;
            _map = new PlanetMap(services.Progress, HasScene);
            _starTotal.text = string.Format(Strings.StarTotal, _map.StarTotal);
            _audioToggles.Prepare(services.Settings, services.Audio);
            services.Audio.PlayMusic(MusicTrack.Map);
            Show(_map.OpeningEnvironment);
        }

        private void Update()
        {
            if (_map == null || _leaving)
            {
                return;
            }

            if (_audioToggles.Tick())
            {
                return;
            }

            for (int i = 0; i < _environments.Length; i++)
            {
                if (_environments[i].ReadPressed())
                {
                    Show(Environment.Grass + i);
                    return;
                }
            }

            for (int i = 0; i < _nodes.Length; i++)
            {
                var id = new LevelId(_shown, i + 1);
                if (_nodes[i].ReadPressed() && _map.TryPlay(id))
                {
                    _leaving = true;
                    _sceneLoader.Load(ScenePath(id));
                    return;
                }
            }
        }

        private void Show(Environment environment)
        {
            _shown = environment;
            for (int i = 0; i < _environments.Length; i++)
            {
                Environment each = Environment.Grass + i;
                _environments[i].Show(_environmentColors[i], _map.IsEnvironmentUnlocked(each), each == environment);
            }

            _shownPlanet.color = _map.IsEnvironmentUnlocked(environment)
                ? _environmentColors[environment - Environment.Grass]
                : new Color(0.35f, 0.35f, 0.38f, 1f);

            for (int i = 0; i < _nodes.Length; i++)
            {
                var id = new LevelId(environment, i + 1);
                _nodes[i].Show(NodeNumbers[i], _map.NodeState(id), _map.NodeStars(id));
            }
        }

        private string ScenePath(LevelId id)
        {
            for (int i = 0; i < _levels.Length; i++)
            {
                if (_levels[i].Id.Equals(id))
                {
                    return _levels[i].ScenePath;
                }
            }

            return string.Empty;
        }

        private bool HasScene(LevelId id)
        {
            string path = ScenePath(id);
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

#if UNITY_EDITOR
            // The Editor loads any scene by path; a build loads only scenes in the build list.
            return true;
#else
            return UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(path) >= 0;
#endif
        }
    }
}
