using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>
    /// What the Rope did to a Bubble it popped, as the split reads it (docs/design/bubbles.md, 1.5.1): the Rope's velocity at the hit, zero
    /// for a trail hit, and the hit point. None for a pop without a Rope (the dev overlay's pop all, tests): the children then keep the
    /// parent's speed in the widest fan.
    /// </summary>
    public readonly struct BubbleImpact
    {
        /// <summary>Creates an impact.</summary>
        public BubbleImpact(Vector3 ropeVelocity, Vector3 hitPoint)
        {
            HasHit = true;
            RopeVelocity = ropeVelocity;
            HitPoint = hitPoint;
        }

        /// <summary>No Rope hit.</summary>
        public static BubbleImpact None => default;

        /// <summary>Whether a Rope hit the Bubble.</summary>
        public bool HasHit { get; }

        /// <summary>The Rope's velocity at the hit, `u`, in m/s: the tip's for a tip hit, zero for a trail hit.</summary>
        public Vector3 RopeVelocity { get; }

        /// <summary>The nearest point of the touching Rope piece to the Bubble's centre, in world space.</summary>
        public Vector3 HitPoint { get; }
    }
}
