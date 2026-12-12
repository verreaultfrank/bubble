namespace Bubbling.Simulation.Levels
{
    /// <summary>The Environments in campaign order (CONTEXT.md, Environment); None marks a dev test Level, which is outside the campaign.</summary>
    public enum Environment
    {
        /// <summary>Not in the campaign: a dev test Level, which saves no progress.</summary>
        None = 0,

        /// <summary>Grass, the first Environment.</summary>
        Grass = 1,

        /// <summary>Earth.</summary>
        Earth = 2,

        /// <summary>Wind.</summary>
        Wind = 3,

        /// <summary>Water.</summary>
        Water = 4,

        /// <summary>Fire.</summary>
        Fire = 5,

        /// <summary>The Final Environment, mixing all the others.</summary>
        Final = 6,
    }
}
