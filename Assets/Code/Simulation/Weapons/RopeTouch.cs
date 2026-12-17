using UnityEngine;

namespace Bubbling.Simulation.Weapons
{
    /// <summary>
    /// Where the Rope touches a Bubble on one tick: the impact the split reads (docs/design/bubbles.md, 1.5.1). None when nothing touched.
    /// </summary>
    public readonly struct RopeTouch
    {
        /// <summary>Creates a touch.</summary>
        public RopeTouch(int bubbleIndex, Vector3 point, float distanceAlong, bool isTipHit, Vector3 ropeVelocity)
        {
            BubbleIndex = bubbleIndex;
            Point = point;
            DistanceAlong = distanceAlong;
            IsTipHit = isTipHit;
            RopeVelocity = ropeVelocity;
        }

        /// <summary>No touch.</summary>
        public static RopeTouch None => new RopeTouch(-1, Vector3.zero, float.MaxValue, false, Vector3.zero);

        /// <summary>Whether a Bubble touched the Rope.</summary>
        public bool IsTouch => BubbleIndex >= 0;

        /// <summary>The index of the touching Bubble in the tick's Bubbles, or -1.</summary>
        public int BubbleIndex { get; }

        /// <summary>The point of the smooth arc nearest the Bubble's centre, on the touching piece of Rope: the hit point.</summary>
        public Vector3 Point { get; }

        /// <summary>How far along the trail from the fire point the hit point is, in metres.</summary>
        public float DistanceAlong { get; }

        /// <summary>True when the touch is on the piece of Rope grown this tick; false for Rope drawn on an earlier tick.</summary>
        public bool IsTipHit { get; }

        /// <summary>The Rope's velocity at the hit point, in m/s: the tip's for a tip hit, zero for a trail hit, which lies still.</summary>
        public Vector3 RopeVelocity { get; }
    }
}
