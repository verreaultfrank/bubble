namespace Bubbling.Simulation.Bubbles
{
    /// <summary>The travel speed along the surface of each speed step, in m/s (docs/design/bubbles.md, 1.3).</summary>
    public static class BubbleSpeeds
    {
        /// <summary>The travel speed in m/s of a speed step.</summary>
        public static float For(BubbleSpeedStep step)
        {
            switch (step)
            {
                case BubbleSpeedStep.Slow:
                    return 1.9f;
                case BubbleSpeedStep.Normal:
                    return 3.2f;
                default:
                    return 4.5f;
            }
        }
    }
}
