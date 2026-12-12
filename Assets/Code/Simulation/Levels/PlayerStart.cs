using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>Where every Level's player starts: the Planet's top, facing world forward. Bubble spawns and Relief features are placed from it.</summary>
    public static class PlayerStart
    {
        /// <summary>The player start's frame.</summary>
        public static TangentFrame Frame { get; } = TangentFrame.Create(Vector3.up, Vector3.forward);
    }
}
