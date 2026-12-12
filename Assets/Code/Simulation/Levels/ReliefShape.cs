namespace Bubbling.Simulation.Levels
{
    /// <summary>The shape of a Relief feature (ADR 0005).</summary>
    public enum ReliefShape
    {
        /// <summary>A round bump.</summary>
        Hill,

        /// <summary>A raised band along a great-circle arc.</summary>
        Ridge,

        /// <summary>A sunken band along a great-circle arc.</summary>
        Valley,

        /// <summary>A round bowl with a raised rim.</summary>
        Crater,
    }
}
