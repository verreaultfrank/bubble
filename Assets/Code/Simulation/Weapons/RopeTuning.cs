using UnityEngine;

namespace Bubbling.Simulation.Weapons
{
    /// <summary>
    /// How a Rope Weapon fires: its fire height, Aim angle, launch speed, Rope gravity, maximum trail length and hit radius. Range belongs to
    /// the Weapon, never the Level.
    /// </summary>
    public readonly struct RopeTuning
    {
        // The tip never moves slower along its trail than its launch speed's part along the horizon, except near the top of the arc on the
        // Small Planet; this share of it is a safe floor for sizing the trail's buffer.
        private const float SlowestTrailShare = 0.5f;

        /// <summary>The most Ropes out at once (docs/design/grass-levels.md, The Rope, Two live Ropes).</summary>
        public const int MaxLiveRopes = 2;

        /// <summary>The fewest ticks from one shot to the next, 0.25 s, whether or not the first Rope is still out.</summary>
        public const int FireCooldownTicks = 15;

        /// <summary>Creates a tuning.</summary>
        public RopeTuning(float fireHeight, float aimDegrees, float launchSpeed, float gravity, float maxLength, float hitRadius)
        {
            FireHeight = fireHeight;
            AimDegrees = aimDegrees;
            LaunchSpeed = launchSpeed;
            Gravity = gravity;
            MaxLength = maxLength;
            HitRadius = hitRadius;
        }

        /// <summary>
        /// The default Weapon: fired from 1.2 m above the feet at 45° above the horizon and 12 m/s, pulled down at 20 m/s², at most 13 m of
        /// trail, popping Bubbles within 0.15 m of it (docs/design/grass-levels.md, The Rope).
        /// </summary>
        public static RopeTuning Default => new RopeTuning(1.2f, 45f, 12f, 20f, 13f, 0.15f);

        /// <summary>Height above the player's feet the Rope starts from, in metres.</summary>
        public float FireHeight { get; }

        /// <summary>The Aim angle: degrees above the horizon, leaning toward the player's facing.</summary>
        public float AimDegrees { get; }

        /// <summary>The tip's speed when fired, in m/s.</summary>
        public float LaunchSpeed { get; }

        /// <summary>The Rope gravity: how fast the tip's velocity turns toward the Planet's centre, in m/s².</summary>
        public float Gravity { get; }

        /// <summary>The trail length at which the Rope retracts, in metres.</summary>
        public float MaxLength { get; }

        /// <summary>How close a Bubble's sphere must come to the trail to pop, in metres.</summary>
        public float HitRadius { get; }

        /// <summary>The most tip positions one shot can lay down, fire point included: the size of the trail's buffer.</summary>
        public int MaxTrailPoints
        {
            get
            {
                float slowest = LaunchSpeed * Mathf.Cos(AimDegrees * Mathf.Deg2Rad) * SlowestTrailShare * SimulationClock.SecondsPerTick;
                return Mathf.CeilToInt(MaxLength / Mathf.Max(slowest, 1e-3f)) + 2;
            }
        }
    }
}
