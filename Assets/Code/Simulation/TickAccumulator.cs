using UnityEngine;

namespace Bubbling.Simulation
{
    /// <summary>Turns frame time into a whole number of 60 Hz ticks, and says how far the frame is into the next tick so views can interpolate.</summary>
    public sealed class TickAccumulator
    {
        /// <summary>The most ticks one frame may run; a longer hitch drops the rest instead of spiralling.</summary>
        public const int MaxStepsPerFrame = 5;

        private float _seconds;

        /// <summary>While true, no time builds up and no ticks run.</summary>
        public bool Paused { get; set; }

        /// <summary>How far, from 0 to 1, the current frame is between the last tick and the next.</summary>
        public float Alpha => _seconds / SimulationClock.SecondsPerTick;

        /// <summary>Adds a frame's time and returns how many ticks to step now.</summary>
        public int Advance(float deltaSeconds)
        {
            if (Paused)
            {
                return 0;
            }

            _seconds += Mathf.Max(0f, deltaSeconds);
            int steps = 0;
            while (_seconds >= SimulationClock.SecondsPerTick && steps < MaxStepsPerFrame)
            {
                _seconds -= SimulationClock.SecondsPerTick;
                steps++;
            }

            if (_seconds >= SimulationClock.SecondsPerTick)
            {
                _seconds = 0f;
            }

            return steps;
        }
    }
}
