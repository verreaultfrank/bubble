using UnityEngine;

namespace Bubbling.Simulation.Weapons
{
    /// <summary>
    /// The Rope at one tick: a tip flying like a thrown ball and the trail it has drawn from the fire point, the first PointCount points of
    /// its RopeTrail. Inactive when no Rope is out. A state reads its shot's trail, so it is valid only until the next shot is fired.
    /// </summary>
    public readonly struct RopeState
    {
        /// <summary>Creates an active Rope that has laid down the first <paramref name="pointCount"/> points of <paramref name="trail"/>.</summary>
        public RopeState(RopeTrail trail, int pointCount, Vector3 tipVelocity, int seed, int firedTick)
        {
            IsActive = true;
            Trail = trail;
            PointCount = pointCount;
            TipVelocity = tipVelocity;
            Seed = seed;
            FiredTick = firedTick;
        }

        /// <summary>No Rope out.</summary>
        public static RopeState None => default;

        /// <summary>Whether a Rope is out.</summary>
        public bool IsActive { get; }

        /// <summary>The shot's trail; read only its first PointCount points.</summary>
        public RopeTrail Trail { get; }

        /// <summary>How many trail points this Rope has, the fire point and the tip included.</summary>
        public int PointCount { get; }

        /// <summary>The tip's velocity in m/s, after this tick's Rope gravity.</summary>
        public Vector3 TipVelocity { get; }

        /// <summary>The shot's zigzag seed, from the Level and the tick it was fired (RopeZigzag).</summary>
        public int Seed { get; }

        /// <summary>The tick the Rope was fired on: of two live Ropes, the one with the smaller is the older.</summary>
        public int FiredTick { get; }

        /// <summary>The world position the Rope was fired from; it stays where it was fired.</summary>
        public Vector3 Origin => Trail.Point(0);

        /// <summary>The world position of the Rope's tip.</summary>
        public Vector3 Tip => Trail.Point(PointCount - 1);

        /// <summary>The trail's length from the fire point to the tip, in metres.</summary>
        public float Length => Trail.LengthAt(PointCount - 1);

        /// <summary>The trail point at <paramref name="index"/>, 0 being the fire point.</summary>
        public Vector3 Point(int index)
        {
            return Trail.Point(index);
        }

        /// <summary>The trail length from the fire point to the point at <paramref name="index"/>, in metres.</summary>
        public float LengthAt(int index)
        {
            return Trail.LengthAt(index);
        }
    }
}
