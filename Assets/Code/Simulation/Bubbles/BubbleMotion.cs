using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>
    /// Baseline Bubble motion: spawn at apex, travel along a great circle and bounce to a fixed apex above the ground it landed on,
    /// turning back at blocking Relief, and the impact-driven split (docs/design/bubbles.md, 1.2 to 1.5 and 1.7).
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

        /// <summary>The closing speed at which a factor of 1 becomes 0 or 2: twice the Rope tip's speed along the surface, in m/s (1.5.2).</summary>
        public const float ImpactSpeedScale = 20f;

        /// <summary>The smallest speed factor a head-on hit gives (1.5.2).</summary>
        public const float MinSpeedFactor = 0.5f;

        /// <summary>The largest speed factor a same-direction hit gives (1.5.2).</summary>
        public const float MaxSpeedFactor = 1.5f;

        /// <summary>The slowest a split child travels, in m/s, so children always move on (1.5.2).</summary>
        public const float MinChildSpeed = 0.5f;

        /// <summary>The fastest a split child travels, in m/s: the Fast step and the Outrun limit (1.5.2, 1.9).</summary>
        public const float MaxChildSpeed = 4.5f;

        /// <summary>The fan half-angle of a dead-centre hit, in degrees (1.5.3).</summary>
        public const float CentreFanHalfAngle = 75f;

        /// <summary>How much a grazing hit narrows the fan half-angle, in degrees (1.5.3).</summary>
        public const float GrazeFanNarrowing = 55f;

        /// <summary>A Rope velocity relative to the Bubble shorter than this, in m/s, reads as a dead-centre hit (1.5.1).</summary>
        public const float MinRelativeSpeed = 0.1f;

        /// <summary>
        /// The two children of a popped baseline Bubble of size 2 to 4: one size smaller, of the same kind, centred where the parent's
        /// centre was, both hopping up. Their speed comes from the impact's closing speed and their fan from its offset; the fan is
        /// centred on the parent's travel direction, one child turned each way (docs/design/bubbles.md, 1.5).
        /// </summary>
        public static void Split(in BubbleState parent, in BubbleImpact impact, float planetRadius, out BubbleState clockwise, out BubbleState anticlockwise)
        {
            var size = (BubbleSize)((int)parent.Size - 1);
            float height = parent.Height + parent.Radius - BubbleRadii.For(size);
            float gravity = parent.Kind.BounceGravity;
            float hopSpeed = Mathf.Sqrt(2f * gravity * HopShare * parent.Kind.Apex(size));

            float closing = ClosingSpeed(parent, impact);
            float speed = ChildSpeed(parent.TravelSpeed, closing);
            float halfAngle = FanHalfAngle(ImpactOffset(parent, impact, planetRadius));

            Vector3 up = parent.Frame.Up;
            Vector3 travel = parent.Frame.Forward;
            clockwise = new BubbleState(parent.Kind, size, parent.Frame.Facing(Quaternion.AngleAxis(halfAngle, up) * travel), height, hopSpeed, speed);
            anticlockwise = new BubbleState(parent.Kind, size, parent.Frame.Facing(Quaternion.AngleAxis(-halfAngle, up) * travel), height, hopSpeed, speed);
        }

        /// <summary>
        /// The closing speed `c`: the part of the Rope's velocity along the surface in the parent's travel direction, in m/s. Positive when
        /// the Rope moves the Bubble's way, negative head-on, 0 for a trail hit or no hit (1.5.1).
        /// </summary>
        public static float ClosingSpeed(in BubbleState parent, in BubbleImpact impact)
        {
            return impact.HasHit ? Vector3.Dot(impact.RopeVelocity, parent.Frame.Forward) : 0f;
        }

        /// <summary>
        /// The impact offset `b`, from 0 (dead centre) to 1 (grazing the rim): the sine of the angle between the Rope's velocity relative to
        /// the parent and the line from the parent's centre to the hit point. 0 with no hit or when the relative speed is under 0.1 m/s (1.5.1).
        /// </summary>
        public static float ImpactOffset(in BubbleState parent, in BubbleImpact impact, float planetRadius)
        {
            if (!impact.HasHit)
            {
                return 0f;
            }

            Vector3 velocity = (parent.Frame.Forward * parent.TravelSpeed) + (parent.Frame.Up * parent.VerticalSpeed);
            Vector3 relative = impact.RopeVelocity - velocity;
            Vector3 toHit = impact.HitPoint - parent.Centre(planetRadius);
            if (relative.magnitude < MinRelativeSpeed || toHit.sqrMagnitude < SphereMath.Epsilon)
            {
                return 0f;
            }

            float along = Vector3.Dot(toHit.normalized, relative.normalized);
            return Mathf.Sqrt(Mathf.Clamp01(1f - (along * along)));
        }

        /// <summary>The speed factor `f = clamp(1 + c / 20 m/s, 0.5, 1.5)` for a closing speed (1.5.2).</summary>
        public static float SpeedFactor(float closingSpeed)
        {
            return Mathf.Clamp(1f + (closingSpeed / ImpactSpeedScale), MinSpeedFactor, MaxSpeedFactor);
        }

        /// <summary>A child's travel speed, `clamp(f × s, 0.5, 4.5)` m/s, from its parent's speed and the closing speed (1.5.2).</summary>
        public static float ChildSpeed(float parentSpeed, float closingSpeed)
        {
            return Mathf.Clamp(SpeedFactor(closingSpeed) * parentSpeed, MinChildSpeed, MaxChildSpeed);
        }

        /// <summary>The two-child fan half-angle `α = 75° − 55° × b`, in degrees, for an impact offset (1.5.3).</summary>
        public static float FanHalfAngle(float impactOffset)
        {
            return CentreFanHalfAngle - (GrazeFanNarrowing * Mathf.Clamp01(impactOffset));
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
