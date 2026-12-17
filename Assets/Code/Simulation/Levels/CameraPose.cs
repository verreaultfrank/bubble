using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>Where a camera is, the point it looks at and the direction it keeps at the top of the screen.</summary>
    public readonly struct CameraPose
    {
        /// <summary>A pose at <paramref name="position"/> looking at <paramref name="lookAt"/>, with <paramref name="up"/> toward the top of the screen.</summary>
        public CameraPose(Vector3 position, Vector3 lookAt, Vector3 up)
        {
            Position = position;
            LookAt = lookAt;
            Up = up;
        }

        /// <summary>The camera's world position.</summary>
        public Vector3 Position { get; }

        /// <summary>The world point at the centre of the screen.</summary>
        public Vector3 LookAt { get; }

        /// <summary>The unit direction kept toward the top of the screen.</summary>
        public Vector3 Up { get; }
    }
}
