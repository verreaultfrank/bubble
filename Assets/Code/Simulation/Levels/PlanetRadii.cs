namespace Bubbling.Simulation.Levels
{
    /// <summary>The Planet radius in metres for each radius step.</summary>
    public static class PlanetRadii
    {
        /// <summary>The radius of a Small Planet, in metres.</summary>
        public const float Small = 12f;

        /// <summary>The radius of a Medium Planet, in metres.</summary>
        public const float Medium = 20f;

        /// <summary>The radius of a Large Planet, in metres.</summary>
        public const float Large = 30f;

        /// <summary>The radius in metres of a radius step.</summary>
        public static float For(PlanetRadiusStep step)
        {
            switch (step)
            {
                case PlanetRadiusStep.Small:
                    return Small;
                case PlanetRadiusStep.Medium:
                    return Medium;
                default:
                    return Large;
            }
        }
    }
}
