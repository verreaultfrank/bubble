namespace Bubbling.Platform.Quality
{
    /// <summary>A quality tier (docs/performance-budget.md, ADR 0010). Each value is the index of the quality level of the same name in QualitySettings.</summary>
    public enum QualityTier
    {
        /// <summary>30 fps, 0.75 render scale, no HDR, 2 bone weights: for a hot or low-battery phone.</summary>
        BatterySaver = 0,

        /// <summary>60 fps at native resolution: the default on every platform.</summary>
        Standard = 1,
    }
}
