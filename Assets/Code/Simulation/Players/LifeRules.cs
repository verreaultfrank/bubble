namespace Bubbling.Simulation.Players
{
    /// <summary>The player's Lives: how many each Level attempt starts with, and how long a hit protects them (CONTEXT.md, Life).</summary>
    public static class LifeRules
    {
        /// <summary>Lives at the start of every Level attempt.</summary>
        public const int StartingLives = 3;

        /// <summary>How long a hit makes the player invulnerable, in seconds.</summary>
        public const float InvulnerabilitySeconds = 1.5f;

        /// <summary>The invulnerability in ticks: 90 at 60 Hz.</summary>
        public static int InvulnerabilityTicks => SimulationClock.SecondsToTicks(InvulnerabilitySeconds);
    }
}
