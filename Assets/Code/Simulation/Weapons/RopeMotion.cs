using System.Collections.Generic;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using UnityEngine;

namespace Bubbling.Simulation.Weapons
{
    /// <summary>Firing, flight, ground and hit tests for the Rope (docs/design/grass-levels.md, The Rope).</summary>
    public static class RopeMotion
    {
        /// <summary>
        /// A new Rope fired by the player: its trail restarted at the fire point above their feet, its tip launched along the Aim angle toward
        /// their facing. It has not flown yet; Fly moves it on the same tick.
        /// </summary>
        public static RopeState Fire(in PlayerState player, in RopeTuning tuning, float planetRadius, RopeTrail trail, int seed, int firedTick)
        {
            Vector3 origin = SphereMath.ToWorld(player.Frame.Up, player.Height + tuning.FireHeight, planetRadius);
            float aim = tuning.AimDegrees * Mathf.Deg2Rad;
            Vector3 direction = ((player.Frame.Up * Mathf.Sin(aim)) + (player.Frame.Forward * Mathf.Cos(aim))).normalized;
            trail.Restart(origin);
            return new RopeState(trail, 1, direction * tuning.LaunchSpeed, seed, firedTick);
        }

        /// <summary>
        /// The Rope one tick later: the tip's velocity gains the Rope gravity toward the Planet's centre, then the tip moves by it and lays
        /// down the next trail point (semi-implicit Euler).
        /// </summary>
        public static RopeState Fly(in RopeState rope, in RopeTuning tuning)
        {
            Vector3 tip = rope.Tip;
            Vector3 velocity = rope.TipVelocity - (tip.normalized * (tuning.Gravity * SimulationClock.SecondsPerTick));
            rope.Trail.Add(tip + (velocity * SimulationClock.SecondsPerTick));
            return new RopeState(rope.Trail, rope.PointCount + 1, velocity, rope.Seed, rope.FiredTick);
        }

        /// <summary>
        /// How far along the trail the tip reached the ground, Relief included, blocking or not; -1 if the tip is still above it. The ground
        /// point is found on the piece grown this tick, where its height above the surface crosses 0.
        /// </summary>
        public static float GroundDistance(in RopeState rope, Relief relief, float planetRadius)
        {
            int last = rope.PointCount - 1;
            float tipHeight = HeightAboveGround(rope.Point(last), relief, planetRadius);
            if (tipHeight > 0f)
            {
                return -1f;
            }

            if (last == 0)
            {
                return 0f;
            }

            float before = HeightAboveGround(rope.Point(last - 1), relief, planetRadius);
            float t = before > 0f ? Mathf.Clamp01(before / (before - tipHeight)) : 0f;
            return Mathf.Lerp(rope.LengthAt(last - 1), rope.LengthAt(last), t);
        }

        /// <summary>
        /// The Bubble whose sphere comes within the hit radius of the trail nearest the fire point, measured along the trail, and where it
        /// touches; None if no Bubble does. Every Bubble is tested against the whole trail, so Bubbles moving into Rope already drawn pop too.
        /// </summary>
        public static RopeTouch FirstTouched(in RopeState rope, IReadOnlyList<BubbleState> bubbles, float planetRadius, float hitRadius)
        {
            RopeTouch first = RopeTouch.None;
            int last = rope.PointCount - 1;
            for (int i = 0; i < bubbles.Count; i++)
            {
                BubbleState bubble = bubbles[i];
                Vector3 centre = bubble.Centre(planetRadius);
                float reach = bubble.Radius + hitRadius;
                float reachSquared = reach * reach;

                // Pieces are tested from the fire point on, so the first one touched holds the Bubble's touch nearest the fire point.
                for (int piece = 1; piece <= last; piece++)
                {
                    Vector3 from = rope.Point(piece - 1);
                    Vector3 to = rope.Point(piece);
                    float t = ClosestOnPiece(from, to, centre);
                    Vector3 point = Vector3.Lerp(from, to, t);
                    if ((point - centre).sqrMagnitude > reachSquared)
                    {
                        continue;
                    }

                    float along = Mathf.Lerp(rope.LengthAt(piece - 1), rope.LengthAt(piece), t);
                    if (along < first.DistanceAlong)
                    {
                        bool isTipHit = piece == last;
                        first = new RopeTouch(i, point, along, isTipHit, isTipHit ? rope.TipVelocity : Vector3.zero);
                    }

                    break;
                }
            }

            return first;
        }

        // How high a point is above the surface under it, Relief included; 0 or less once it is in the ground.
        private static float HeightAboveGround(Vector3 point, Relief relief, float planetRadius)
        {
            return point.magnitude - planetRadius - relief.HeightAt(point);
        }

        // The fraction along the piece from-to of its point nearest a centre.
        private static float ClosestOnPiece(Vector3 from, Vector3 to, Vector3 centre)
        {
            Vector3 piece = to - from;
            float lengthSquared = piece.sqrMagnitude;
            if (lengthSquared < SphereMath.Epsilon)
            {
                return 0f;
            }

            return Mathf.Clamp01(Vector3.Dot(centre - from, piece) / lengthSquared);
        }
    }
}
