namespace Bubbling.Simulation.Levels
{
    /// <summary>
    /// Where the Leash camera sits: on a sphere 2.0 x Planet radius + 20 m from the Planet's centre, following the player once they pass
    /// 18° of arc from its spot (docs/level-framework.md, Leash camera; restated in #183 for the half-size Planets).
    /// </summary>
    public static class LeashFraming
    {
        /// <summary>The camera's distance from the centre, per metre of Planet radius.</summary>
        public const float DistanceInRadii = 2f;

        /// <summary>The camera's distance from the centre on top of the radius share, in metres.</summary>
        public const float ExtraDistance = 20f;

        /// <summary>The arc in degrees the player may move from the camera's spot before the camera follows.</summary>
        public const float LeashDegrees = 18f;

        /// <summary>The camera's distance from the Planet's centre, in metres, for a Planet radius.</summary>
        public static float DistanceFromCentre(float planetRadius)
        {
            return (planetRadius * DistanceInRadii) + ExtraDistance;
        }
    }
}
