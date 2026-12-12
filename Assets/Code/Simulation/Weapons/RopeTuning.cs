namespace Bubbling.Simulation.Weapons
{
    /// <summary>How a Rope Weapon fires: its maximum length, growth speed, fire height and Aim angle. Range belongs to the Weapon, never the Level.</summary>
    public readonly struct RopeTuning
    {
        /// <summary>Creates a tuning.</summary>
        public RopeTuning(float maxLength, float speed, float fireHeight, float aimDegrees)
        {
            MaxLength = maxLength;
            Speed = speed;
            FireHeight = fireHeight;
            AimDegrees = aimDegrees;
        }

        /// <summary>The default Weapon: 14 m long, 30 m/s, fired from 1.2 m above the feet at 80° above the horizon (docs/design/grass-levels.md, prototype #9).</summary>
        public static RopeTuning Default => new RopeTuning(14f, 30f, 1.2f, 80f);

        /// <summary>The length at which the Rope retracts, in metres.</summary>
        public float MaxLength { get; }

        /// <summary>How fast the Rope grows, in m/s.</summary>
        public float Speed { get; }

        /// <summary>Height above the player's feet the Rope starts from, in metres.</summary>
        public float FireHeight { get; }

        /// <summary>The Aim angle: degrees above the horizon, leaning toward the player's facing.</summary>
        public float AimDegrees { get; }
    }
}
