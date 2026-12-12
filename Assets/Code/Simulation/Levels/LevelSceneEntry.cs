using System.Collections.Generic;

namespace Bubbling.Simulation.Levels
{
    /// <summary>A Level scene found in the project, with the GUIDs of the LevelDefinitions it references, for the Level validator.</summary>
    public readonly struct LevelSceneEntry
    {
        /// <summary>Creates an entry.</summary>
        public LevelSceneEntry(string path, IReadOnlyList<string> definitionGuids)
        {
            Path = path;
            DefinitionGuids = definitionGuids;
        }

        /// <summary>The scene's asset path, e.g. Assets/Levels/Grass/Grass1.unity.</summary>
        public string Path { get; }

        /// <summary>The GUIDs of the LevelDefinitions the scene references.</summary>
        public IReadOnlyList<string> DefinitionGuids { get; }
    }
}
