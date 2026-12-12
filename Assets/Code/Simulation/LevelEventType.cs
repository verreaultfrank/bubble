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
    }
}
