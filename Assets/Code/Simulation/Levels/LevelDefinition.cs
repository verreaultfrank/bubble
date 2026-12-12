using System.Collections.Generic;
using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>One Level's gameplay data (ADR 0005); a LevelSimulation is built from it. Holds the Planet radius step and the Bubble spawns so far.</summary>
    [CreateAssetMenu(fileName = "LevelDefinition", menuName = "Bubbling/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private PlanetRadiusStep _planetRadiusStep = PlanetRadiusStep.Large;
        [SerializeField] private BubbleSpawn[] _bubbleSpawns = new BubbleSpawn[0];

        /// <summary>The size of this Level's Planet.</summary>
        public PlanetRadiusStep PlanetRadiusStep => _planetRadiusStep;

        /// <summary>The Bubbles placed at the Level's start.</summary>
        public IReadOnlyList<BubbleSpawn> BubbleSpawns => _bubbleSpawns ?? System.Array.Empty<BubbleSpawn>();
    }
}
