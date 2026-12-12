namespace Bubbling.Simulation.Levels
{
    /// <summary>The Star rules (CONTEXT.md, Star and Par time): how a cleared attempt earns 1 to 3 Stars, and how a Level's Par time follows from its Fast-run target.</summary>
    public static class StarRules
    {
        /// <summary>The most Stars a Level attempt can earn.</summary>
        public const int MaxStars = 3;

        /// <summary>Par time is rounded up to a whole number of this many seconds.</summary>
        public const int ParTimeStepSeconds = 5;

        /// <summary>
        /// The Par time in seconds for a Fast-run target in seconds: 1.5 times it, rounded up to the next 5 s (docs/design/grass-levels.md,
        /// Par time and fast-run target). 20 s gives 30 s and 60 s gives 90 s.
        /// </summary>
        public static int ParTimeSeconds(int fastRunTargetSeconds)
        {
            if (fastRunTargetSeconds <= 0)
            {
                return 0;
            }

            // 1.5 x target / 5 s, rounded up, in whole numbers: ceil(3 x target / 10).
            int steps = (fastRunTargetSeconds * 3 + 9) / 10;
            return steps * ParTimeStepSeconds;
        }

        /// <summary>
        /// The Stars for an attempt: 0 until it is cleared, then 1 for clearing, 2 for clearing without losing a Life, and 3 for that within
        /// the Par time. A clear on the Par time's last tick is within it.
        /// </summary>
        public static int StarsFor(bool cleared, int livesLost, int clearTicks, int parTimeTicks)
        {
            if (!cleared)
            {
                return 0;
            }

            if (livesLost > 0)
            {
                return 1;
            }

            return clearTicks <= parTimeTicks ? MaxStars : 2;
        }
    }
}
