using Bubbling.Simulation.Levels;
using UnityEngine;

namespace Bubbling.Simulation.Weapons
{
    /// <summary>
    /// The drawn Rope: a zigzag around the smooth arc, a point every 0.5 m of trail moved off it, square to it, by 0.05 to 0.15 m in a seeded
    /// random direction around it (docs/design/grass-levels.md, The Rope, Look). Drawn only: the hit test never reads it.
    /// </summary>
    public static class RopeZigzag
    {
        /// <summary>The trail length between two zigzag points, in metres.</summary>
        public const float Spacing = 0.5f;

        /// <summary>The smallest offset of a zigzag point from the arc, in metres.</summary>
        public const float MinOffset = 0.05f;

        /// <summary>The largest offset of a zigzag point from the arc, in metres.</summary>
        public const float MaxOffset = 0.15f;

        private const float UintToUnit = 1f / 4294967296f;

        /// <summary>The seed of a shot fired on <paramref name="firedTick"/> of a Level: the same shot always draws the same zigzag.</summary>
        public static int Seed(LevelId level, int firedTick)
        {
            uint levelKey = Hash(((uint)level.Environment * 64u) + (uint)level.Number);
            return (int)Hash(levelKey ^ (uint)firedTick);
        }

        /// <summary>The most points Draw lays down for a Rope of this Weapon: the fire point, one every Spacing and the drawn end.</summary>
        public static int MaxPoints(in RopeTuning tuning)
        {
            return Mathf.FloorToInt(tuning.MaxLength / Spacing) + 2;
        }

        /// <summary>
        /// Fills <paramref name="output"/> with the zigzag of the Rope's trail from the fire point to <paramref name="drawnLength"/> along it,
        /// and returns how many points it laid down. The fire point and the drawn end sit on the arc; points past the output's size are dropped.
        /// </summary>
        public static int Draw(in RopeState rope, float drawnLength, Vector3[] output)
        {
            if (!rope.IsActive || output.Length == 0)
            {
                return 0;
            }

            drawnLength = Mathf.Clamp(drawnLength, 0f, rope.Length);
            output[0] = rope.Origin;
            int count = 1;
            int piece = 1;
            for (int index = 1; count < output.Length - 1; index++)
            {
                float along = index * Spacing;
                if (along >= drawnLength)
                {
                    break;
                }

                Vector3 point = OnTrail(rope, along, ref piece, out Vector3 tangent);
                output[count++] = point + Offset(rope.Seed, index, tangent, point);
            }

            if (count < output.Length && drawnLength > 0f)
            {
                output[count++] = OnTrail(rope, drawnLength, ref piece, out _);
            }

            return count;
        }

        /// <summary>
        /// The zigzag offset of point <paramref name="index"/> of a shot: square to the trail's unit <paramref name="tangent"/>, MinOffset to
        /// MaxOffset long, around it at a seeded angle measured from the Planet's up at <paramref name="position"/>.
        /// </summary>
        public static Vector3 Offset(int seed, int index, Vector3 tangent, Vector3 position)
        {
            uint key = Hash((uint)seed ^ Hash((uint)index));
            float length = Mathf.Lerp(MinOffset, MaxOffset, Hash(key) * UintToUnit);
            float angle = Hash(key + 1u) * UintToUnit * 2f * Mathf.PI;

            Vector3 side = Vector3.Cross(tangent, position);
            if (side.sqrMagnitude < 1e-8f)
            {
                side = Vector3.Cross(tangent, Mathf.Abs(tangent.x) < 0.9f ? Vector3.right : Vector3.forward);
            }

            side.Normalize();
            Vector3 normal = Vector3.Cross(side, tangent);
            return ((side * Mathf.Cos(angle)) + (normal * Mathf.Sin(angle))) * length;
        }

        // The point at a length along the trail, searching on from a piece; the piece's unit direction is the tangent there.
        private static Vector3 OnTrail(in RopeState rope, float along, ref int piece, out Vector3 tangent)
        {
            int last = rope.PointCount - 1;
            while (piece < last && rope.LengthAt(piece) < along)
            {
                piece++;
            }

            Vector3 from = rope.Point(piece - 1);
            Vector3 to = rope.Point(piece);
            float start = rope.LengthAt(piece - 1);
            float span = rope.LengthAt(piece) - start;
            tangent = span > 0f ? (to - from) / span : Vector3.up;
            return span > 0f ? Vector3.Lerp(from, to, Mathf.Clamp01((along - start) / span)) : to;
        }

        // A 32-bit integer hash (lowbias32): deterministic on every device, unlike UnityEngine.Random.
        private static uint Hash(uint x)
        {
            x ^= x >> 16;
            x *= 0x7feb352du;
            x ^= x >> 15;
            x *= 0x846ca68bu;
            x ^= x >> 16;
            return x;
        }
    }
}
