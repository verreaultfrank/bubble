namespace Bubbling.Simulation.Levels
{
    /// <summary>A LevelDefinition asset found in the project, with its asset path and GUID, for the Level validator.</summary>
    public readonly struct LevelDefinitionEntry
    {
        /// <summary>Creates an entry.</summary>
        public LevelDefinitionEntry(string path, string guid, LevelDefinition definition)
        {
            Path = path;
            Guid = guid;
            Definition = definition;
        }

        /// <summary>The asset path, e.g. Assets/Levels/Grass/Grass1.asset.</summary>
        public string Path { get; }

        /// <summary>The asset's GUID, which a Level scene's LevelEntry references.</summary>
        public string Guid { get; }

        /// <summary>The loaded asset.</summary>
        public LevelDefinition Definition { get; }
    }
}
