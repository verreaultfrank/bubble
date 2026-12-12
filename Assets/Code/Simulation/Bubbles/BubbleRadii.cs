namespace Bubbling.Simulation.Bubbles
{
    /// <summary>The radius in metres of each Bubble size, the same for every Bubble kind (docs/design/bubbles.md, 1.1).</summary>
    public static class BubbleRadii
    {
        /// <summary>The radius in metres of a Bubble size.</summary>
        public static float For(BubbleSize size)
        {
            switch (size)
            {
                case BubbleSize.Small:
                    return 0.45f;
                case BubbleSize.Medium:
                    return 0.75f;
                case BubbleSize.Large:
                    return 1.15f;
                default:
                    return 1.6f;
            }
        }
    }
}
