using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>One Level's gameplay data (ADR 0005); a LevelSimulation is built from it. Holds only the Planet radius step so far.</summary>
    [CreateAssetMenu(fileName = "LevelDefinition", menuName = "Bubbling/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private PlanetRadiusStep _planetRadiusStep = PlanetRadiusStep.Large;

        /// <summary>The size of this Level's Planet.</summary>
        public PlanetRadiusStep PlanetRadiusStep => _planetRadiusStep;
    }
}
