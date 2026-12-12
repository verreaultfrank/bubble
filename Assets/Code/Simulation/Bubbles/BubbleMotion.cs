using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>Baseline Bubble motion: spawn at apex, travel along a great circle and bounce to a fixed apex (docs/design/bubbles.md, 1.2 to 1.5).</summary>
    public static class BubbleMotion
    {
        /// <summary>A Bubble of a kind placed by a spawn, measured from the player start: at its apex, still vertically, already travelling.</summary>
        public static BubbleState Spawn(in BubbleSpawn spawn, BubbleKindTuning kind, in TangentFrame start, float planetRadius)
        {
            Vector3 bearing = Quaternion.AngleAxis(spawn.BearingDegrees, start.Up) * start.Forward;
            var frame = TangentFrame.Create(start.Up, bearing);

            // Travel out along the bearing's great circle, so Forward ends up pointing away from the start.
            frame = SphereMath.Travel(frame, frame.Forward * (spawn.ArcDegrees * Mathf.Deg2Rad * planetRadius), planetRadius);
            frame = frame.Facing(Quaternion.AngleAxis(spawn.HeadingDegrees, frame.Up) * frame.Forward);

            return new BubbleState(kind, spawn.Size, frame, kind.Apex(spawn.Size), 0f, BubbleSpeeds.For(spawn.SpeedStep));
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

        /// <summary>The Bubble one tick later on flat ground.</summary>
        public static BubbleState Step(in BubbleState bubble, float planetRadius)
        {
            const float Dt = SimulationClock.SecondsPerTick;
            TangentFrame frame = SphereMath.Travel(bubble.Frame, bubble.Frame.Forward * (bubble.TravelSpeed * Dt), planetRadius);

            // Exact constant-gravity kinematics, so every bounce peaks at the apex without drifting.
            float gravity = bubble.Kind.BounceGravity;
            float height = bubble.Height + (bubble.VerticalSpeed * Dt) - (0.5f * gravity * Dt * Dt);
            float verticalSpeed = bubble.VerticalSpeed - (gravity * Dt);
            if (height <= 0f)
            {
                // Reflect off the ground, keeping the energy of a bounce that peaks at the apex.
                height = -height;
                float launch = bubble.Kind.LaunchSpeed(bubble.Size);
                verticalSpeed = Mathf.Sqrt(Mathf.Max(0f, (launch * launch) - (2f * gravity * height)));
            }

            return new BubbleState(bubble.Kind, bubble.Size, frame, height, verticalSpeed, bubble.TravelSpeed);
        }
    }
}
