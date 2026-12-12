using System.Collections.Generic;
using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>One Level's gameplay data (ADR 0005); a LevelSimulation is built from it. Holds the Level's Environment and number, the Planet radius step, the Relief features, the Bubble spawns and the Fast-run target so far.</summary>
    [CreateAssetMenu(fileName = "LevelDefinition", menuName = "Bubbling/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private PlanetRadiusStep _planetRadiusStep = PlanetRadiusStep.Large;
        [SerializeField] private ReliefFeature[] _reliefFeatures = new ReliefFeature[0];
        [SerializeField] private BubbleSpawn[] _bubbleSpawns = new BubbleSpawn[0];

        [Tooltip("Fast-run target in whole seconds: how long a practised player takes to clear this Level with its allowed Loadout, playing for speed. "
            + "Sets the Par time for the third Star: 1.5 times this, rounded up to 5 s. 0 means unset, which the Level validator rejects.")]
        [Min(0)]
        [SerializeField] private int _fastRunTargetSeconds;

        [Tooltip("The Environment this Level belongs to. None for a dev test Level, which saves no progress.")]
        [SerializeField] private Environment _environment;

        [Tooltip("The Level's number within its Environment, 1 to 6; it sets the linear unlock order.")]
        [Range(0, LevelId.LevelsPerEnvironment)]
        [SerializeField] private int _levelNumber;

        /// <summary>The Level's place in the campaign, for saving progress; outside the campaign for a dev test Level.</summary>
        public LevelId Id => new LevelId(_environment, _levelNumber);

        /// <summary>The size of this Level's Planet.</summary>
        public PlanetRadiusStep PlanetRadiusStep => _planetRadiusStep;

        /// <summary>The Planet's Relief: hills, ridges, valleys and craters, summed into its height function.</summary>
        public IReadOnlyList<ReliefFeature> ReliefFeatures => _reliefFeatures ?? System.Array.Empty<ReliefFeature>();

        /// <summary>The Bubbles placed at the Level's start.</summary>
        public IReadOnlyList<BubbleSpawn> BubbleSpawns => _bubbleSpawns ?? System.Array.Empty<BubbleSpawn>();

        /// <summary>The Game Designer's Fast-run target in seconds; 0 when unset.</summary>
        public int FastRunTargetSeconds => _fastRunTargetSeconds;

        /// <summary>The Par time in seconds, from the Fast-run target: within it, a clear without losing a Life earns the third Star.</summary>
        public int ParTimeSeconds => StarRules.ParTimeSeconds(_fastRunTargetSeconds);
    }
}
