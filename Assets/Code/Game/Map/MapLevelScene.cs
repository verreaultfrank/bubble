using Bubbling.Simulation.Levels;
using UnityEngine;

namespace Bubbling.Game.Map
{
    /// <summary>One row of the Planet map's scene table: a Level's id and the path of the scene that plays it, empty while it has none.</summary>
    [System.Serializable]
    public struct MapLevelScene
    {
        [SerializeField] private Environment _environment;
        [SerializeField] private int _number;
        [SerializeField] private string _scenePath;

        /// <summary>Creates a row.</summary>
        public MapLevelScene(LevelId id, string scenePath)
        {
            _environment = id.Environment;
            _number = id.Number;
            _scenePath = scenePath;
        }

        /// <summary>The Level's place in the campaign.</summary>
        public LevelId Id => new LevelId(_environment, _number);

        /// <summary>The scene's asset path, e.g. Assets/Levels/Grass/Grass1.unity; empty while the Level has no scene.</summary>
        public string ScenePath => _scenePath;
    }
}
