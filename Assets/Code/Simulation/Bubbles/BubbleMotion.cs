using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>
    /// Baseline Bubble motion: spawn at apex, travel along a great circle and bounce to a fixed apex above the ground it landed on,
    /// turning back at blocking Relief (docs/design/bubbles.md, 1.2 to 1.5 and 1.7).
    /// </summary>
    public static class BubbleMotion
    {
        // Points along the sphere's travel direction, as shares of its radius, where its underside is tested against blocking Relief.
        private static readonly float[] _blockProbes = { 0f, 0.5f, 0.866f };

        /// <summary>A Bubble of a kind placed by a spawn, measured from the player start: at its apex above the ground under it, still vertically, already travelling.</summary>
        public static BubbleState Spawn(in BubbleSpawn spawn, BubbleKindTuning kind, in TangentFrame start, Relief relief, float planetRadius)
        {
            Vector3 bearing = Quaternion.AngleAxis(spawn.BearingDegrees, start.Up) * start.Forward;
            var frame = TangentFrame.Create(start.Up, bearing);

            // Travel out along the bearing's great circle, so Forward ends up pointing away from the start.
            frame = SphereMath.Travel(frame, frame.Forward * (spawn.ArcDegrees * Mathf.Deg2Rad * planetRadius), planetRadius);
            frame = frame.Facing(Quaternion.AngleAxis(spawn.HeadingDegrees, frame.Up) * frame.Forward);

            return new BubbleState(kind, spawn.Size, frame, relief.HeightAt(frame.Up) + kind.Apex(spawn.Size), 0f, BubbleSpeeds.For(spawn.SpeedStep));
        }

        /// <summary>The share of its own apex a split child rises above the split point before falling (docs/design/bubbles.md, 1.5).</summary>
        public const float HopShare = 0.4f;

        /// <summary>
        /// The two children of a popped baseline Bubble of size 2 to 4: one size smaller, of the same kind, centred where the parent's
        /// centre was, one travelling on along the parent's great circle and the other back the way it came, at the parent's speed,
        /// both hopping up (docs/design/bubbles.md, 1.5).
        /// </summary>
        public static void Split(in BubbleState parent, out BubbleState ahead, out BubbleState behind)
        {
            var size = (BubbleSize)((int)parent.Size - 1);
            float height = parent.Height + parent.Radius - BubbleRadii.For(size);
            float gravity = parent.Kind.BounceGravity;
            float hopSpeed = Mathf.Sqrt(2f * gravity * HopShare * parent.Kind.Apex(size));

            ahead = new BubbleState(parent.Kind, size, parent.Frame, height, hopSpeed, parent.TravelSpeed);
            behind = new BubbleState(parent.Kind, size, parent.Frame.Facing(-parent.Frame.Forward), height, hopSpeed, parent.TravelSpeed);
        }

        /// <summary>The Bubble one tick later over the Planet's Relief.</summary>
        public static BubbleState Step(in BubbleState bubble, Relief relief, float planetRadius)
        {
            const float Dt = SimulationClock.SecondsPerTick;
            TangentFrame frame = Travelled(bubble, planetRadius);
            if (IsBlocked(frame, bubble.Height, bubble.Radius, relief, planetRadius))
            {
                // A wall: go back along the same great circle at the same speed, from where it was; the bounce is unchanged (1.7).
                frame = bubble.Frame.Facing(-bubble.Frame.Forward);
            }

            // Exact constant-gravity kinematics, so every bounce peaks at the apex without drifting.
            float gravity = bubble.Kind.BounceGravity;
            float height = bubble.Height + (bubble.VerticalSpeed * Dt) - (0.5f * gravity * Dt * Dt);
            float verticalSpeed = bubble.VerticalSpeed - (gravity * Dt);
            float ground = relief.HeightAt(frame.Up);
            if (height <= ground)
            {
                float launch = bubble.Kind.LaunchSpeed(bubble.Size);
                if (verticalSpeed < 0f)
                {
                    // Reflect off the ground, keeping the energy of a bounce that peaks at the apex above it.
                    float below = ground - height;
                    height = ground + below;
                    verticalSpeed = Mathf.Sqrt(Mathf.Max(0f, (launch * launch) - (2f * gravity * below)));
                }
                else
                {
                    // Rising ground met it on the way up: it lands there and then, on the higher ground (1.2).
                    height = ground;
                    verticalSpeed = launch;
                }
            }

            return new BubbleState(bubble.Kind, bubble.Size, frame, height, verticalSpeed, bubble.TravelSpeed);
        }

        /// <summary>Whether blocking Relief turns the Bubble back on its next tick: <see cref="Step"/>'s wall test, without stepping it.</summary>
        public static bool TurnsBackOnNextTick(in BubbleState bubble, Relief relief, float planetRadius)
        {
            return IsBlocked(Travelled(bubble, planetRadius), bubble.Height, bubble.Radius, relief, planetRadius);
        }

        /// <summary>
        /// Whether a Bubble whose lowest point is at <paramref name="height"/> above the Planet radius, moved to <paramref name="frame"/>, would sit
        /// in blocking Relief: its underside is tested under its centre and at points ahead of it along its travel direction.
        /// </summary>
        public static bool IsBlocked(in TangentFrame frame, float height, float radius, Relief relief, float planetRadius)
        {
            for (int i = 0; i < _blockProbes.Length; i++)
            {
                float ahead = _blockProbes[i] * radius;
                Vector3 direction = SphereMath.AlongGreatCircle(frame.Up, frame.Forward, ahead / planetRadius * Mathf.Rad2Deg);
                float underside = height + radius - Mathf.Sqrt(Mathf.Max(0f, (radius * radius) - (ahead * ahead)));
                if (relief.IsInsideBlocking(direction, underside))
                {
                    return true;
                }
            }

            return false;
        }

        // Where one tick of travel along its great circle takes the Bubble, before any wall turns it back.
        private static TangentFrame Travelled(in BubbleState bubble, float planetRadius)
        {
            return SphereMath.Travel(bubble.Frame, bubble.Frame.Forward * (bubble.TravelSpeed * SimulationClock.SecondsPerTick), planetRadius);
        }
    }
}
