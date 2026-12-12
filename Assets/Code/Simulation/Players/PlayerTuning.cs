namespace Bubbling.Simulation.Players
{
    /// <summary>How the player walks: top speed, acceleration and the sharp-turn threshold.</summary>
    public readonly struct PlayerTuning
    {
        /// <summary>Creates a tuning.</summary>
        public PlayerTuning(float topSpeed, float acceleration, float deceleration, float sharpTurnDegrees)
        {
            TopSpeed = topSpeed;
            Acceleration = acceleration;
            Deceleration = deceleration;
            SharpTurnDegrees = sharpTurnDegrees;
        }

        /// <summary>The default Boots: 7 m/s top speed (docs/design/grass-levels.md); acceleration, deceleration and the 20° sharp turn from prototype #9.</summary>
        public static PlayerTuning Default => new PlayerTuning(7f, 30f, 40f, 20f);

        /// <summary>Speed with the stick fully pushed, in m/s.</summary>
        public float TopSpeed { get; }

        /// <summary>Speed gained per second toward a faster target, in m/s².</summary>
        public float Acceleration { get; }

        /// <summary>Speed lost per second toward a slower target, in m/s².</summary>
        public float Deceleration { get; }

        /// <summary>A change of direction above this many degrees in one tick multiplies speed by its cosine.</summary>
        public float SharpTurnDegrees { get; }
    }
}
