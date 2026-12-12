namespace Bubbling.Simulation
{
    /// <summary>What happened in a LevelEvent.</summary>
    public enum LevelEventType
    {
        /// <summary>A Bubble was popped; it is gone.</summary>
        BubblePopped,

        /// <summary>A popped Bubble split into smaller children at its centre.</summary>
        BubbleSplit,

        /// <summary>The last Bubble was popped: the Level is cleared.</summary>
        LevelCleared,

        /// <summary>A Bubble touched the player: one Life is lost and the invulnerability starts.</summary>
        PlayerHit,

        /// <summary>The hit cost the last Life: the attempt is over.</summary>
        LevelFailed,

        /// <summary>The player fired the Rope; the event's position is where it starts.</summary>
        RopeFired,
    }
}
