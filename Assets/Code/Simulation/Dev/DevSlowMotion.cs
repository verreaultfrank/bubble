#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Bubbling.Simulation.Dev
{
    /// <summary>
    /// The dev overlay's slow motion: scales the frame time fed to the TickAccumulator, so the Simulation still steps whole 60 Hz ticks,
    /// just fewer of them. Compiled only into the Editor and Development builds.
    /// </summary>
    public sealed class DevSlowMotion
    {
        /// <summary>The scales slow motion cycles through, starting at full speed.</summary>
        public static readonly float[] Scales = { 1f, 0.5f, 0.25f, 0.1f };

        private int _index;

        /// <summary>The share of real time the Simulation runs at, from 1 (full speed) down.</summary>
        public float Scale => Scales[_index];

        /// <summary>True while the Simulation runs slower than real time.</summary>
        public bool IsSlowed => _index > 0;

        /// <summary>Moves to the next slower scale, or back to full speed after the slowest.</summary>
        public void Next()
        {
            _index = (_index + 1) % Scales.Length;
        }

        /// <summary>Back to full speed.</summary>
        public void Reset()
        {
            _index = 0;
        }

        /// <summary>The frame time to feed the TickAccumulator for a real frame of <paramref name="deltaSeconds"/>.</summary>
        public float FrameSeconds(float deltaSeconds)
        {
            return deltaSeconds * Scale;
        }
    }
}
#endif
