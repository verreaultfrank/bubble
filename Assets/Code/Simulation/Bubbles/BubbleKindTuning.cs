using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>A Bubble kind's tuning copied out of its BubbleKind asset when a LevelSimulation is built, so play never reads the asset (ADR 0007).</summary>
    public sealed class BubbleKindTuning
    {
        private const int SizeCount = 4;

        private readonly float[] _apex = new float[SizeCount];

        /// <summary>Copies the tuning of a Bubble kind asset.</summary>
        public BubbleKindTuning(BubbleKind kind)
        {
            for (int i = 0; i < SizeCount; i++)
            {
                _apex[i] = kind.Apex((BubbleSize)(i + 1));
            }

            BounceGravity = kind.BounceGravity;
        }

        /// <summary>The bounce's downward acceleration, in m/s².</summary>
        public float BounceGravity { get; }

        /// <summary>The height in metres of a Bubble's lowest point at the top of its bounce, for a size.</summary>
        public float Apex(BubbleSize size)
        {
            return _apex[(int)size - 1];
        }

        /// <summary>The upward speed in m/s a Bubble of a size leaves the ground with, so its bounce peaks at its apex.</summary>
        public float LaunchSpeed(BubbleSize size)
        {
            return Mathf.Sqrt(2f * BounceGravity * Apex(size));
        }
    }
}
