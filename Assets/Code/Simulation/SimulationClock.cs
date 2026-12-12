using UnityEngine;

namespace Bubbling.Simulation
{
    /// <summary>The Simulation's fixed tick rate and conversions between seconds and ticks.</summary>
    public static class SimulationClock
    {
        /// <summary>Ticks per second; the Simulation always steps at this fixed rate.</summary>
        public const int TicksPerSecond = 60;

        /// <summary>The length of one tick, in seconds.</summary>
        public const float SecondsPerTick = 1f / TicksPerSecond;

        /// <summary>The number of whole ticks closest to a duration in seconds, so design values such as 1.5 s map to exact tick counts.</summary>
        public static int SecondsToTicks(float seconds)
        {
            return Mathf.RoundToInt(seconds * TicksPerSecond);
        }
    }
}
