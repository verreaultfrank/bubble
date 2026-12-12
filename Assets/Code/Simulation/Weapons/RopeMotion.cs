using System.Collections.Generic;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using UnityEngine;

namespace Bubbling.Simulation.Weapons
{
    /// <summary>Firing, growing and hit tests for the Rope.</summary>
    public static class RopeMotion
    {
        // Growth that ends within this of the maximum length counts as reaching it, despite float error.
        private const float LengthTolerance = 1e-4f;

        // The Rope is tested against blocking Relief at points this far apart along its length, in metres.
        private const float ReliefProbeSpacing = 0.2f;

        /// <summary>A new Rope fired by the player: from above their feet along the Aim angle, toward their facing.</summary>
        public static RopeState Fire(in PlayerState player, in RopeTuning tuning, float planetRadius)
        {
            Vector3 origin = SphereMath.ToWorld(player.Frame.Up, player.Height + tuning.FireHeight, planetRadius);
            float aim = tuning.AimDegrees * Mathf.Deg2Rad;
            Vector3 direction = (player.Frame.Up * Mathf.Sin(aim)) + (player.Frame.Forward * Mathf.Cos(aim));
            return new RopeState(origin, direction.normalized, 0f);
        }

        /// <summary>The Rope grown by one tick, never past its maximum length.</summary>
        public static RopeState Grow(in RopeState rope, in RopeTuning tuning)
        {
            float length = rope.Length + (tuning.Speed * SimulationClock.SecondsPerTick);
            return new RopeState(rope.Origin, rope.Direction, length >= tuning.MaxLength - LengthTolerance ? tuning.MaxLength : length);
        }

        /// <summary>Whether the Rope has reached its maximum length and retracts.</summary>
        public static bool AtMaxLength(in RopeState rope, in RopeTuning tuning)
        {
            return rope.Length >= tuning.MaxLength;
        }

        /// <summary>The index of the first Bubble the Rope touches, counted from its origin, or -1 if it touches none.</summary>
        public static int FirstTouched(in RopeState rope, IReadOnlyList<BubbleState> bubbles, float planetRadius)
        {
            return FirstTouched(rope, bubbles, planetRadius, out _);
        }

        /// <summary>The index of the first Bubble the Rope touches and how far along the Rope it touches it, or -1 if it touches none.</summary>
        public static int FirstTouched(in RopeState rope, IReadOnlyList<BubbleState> bubbles, float planetRadius, out float firstDistance)
        {
            int first = -1;
            firstDistance = float.MaxValue;
            for (int i = 0; i < bubbles.Count; i++)
            {
                BubbleState bubble = bubbles[i];
                if (TryTouch(rope, bubble.Centre(planetRadius), bubble.Radius, out float distance) && distance < firstDistance)
                {
                    first = i;
                    firstDistance = distance;
                }
            }

            return first;
        }

        /// <summary>
        /// How far along the Rope, from its origin, it first goes into blocking Relief (on a blocking feature, below the surface), or -1 if it
        /// does not. Non-blocking Relief never stops the Rope.
        /// </summary>
        public static float FirstBlockedDistance(in RopeState rope, Relief relief, float planetRadius)
        {
            int probes = Mathf.CeilToInt(rope.Length / ReliefProbeSpacing);
            for (int i = 1; i <= probes; i++)
            {
                float distance = Mathf.Min(i * ReliefProbeSpacing, rope.Length);
                Vector3 point = rope.Origin + (rope.Direction * distance);
                if (relief.IsInsideBlocking(point, point.magnitude - planetRadius))
                {
                    return distance;
                }
            }

            return -1f;
        }

        // Where along the Rope, from its origin, the segment first enters a sphere.
        private static bool TryTouch(in RopeState rope, Vector3 centre, float radius, out float distance)
        {
            Vector3 toCentre = centre - rope.Origin;
            float along = Vector3.Dot(toCentre, rope.Direction);
            float offSquared = toCentre.sqrMagnitude - (along * along);
            float radiusSquared = radius * radius;
            if (offSquared > radiusSquared)
            {
                distance = 0f;
                return false;
            }

            float halfChord = Mathf.Sqrt(radiusSquared - offSquared);
            distance = Mathf.Max(0f, along - halfChord);
            return along + halfChord >= 0f && distance <= rope.Length;
        }
    }
}
