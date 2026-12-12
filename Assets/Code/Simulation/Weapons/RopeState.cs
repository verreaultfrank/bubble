using UnityEngine;

namespace Bubbling.Simulation.Weapons
{
    /// <summary>The Rope at one tick: a straight segment from where it was fired, growing along the Aim angle. Inactive when no Rope is out.</summary>
    public readonly struct RopeState
    {
        /// <summary>Creates an active Rope.</summary>
        public RopeState(Vector3 origin, Vector3 direction, float length)
        {
            IsActive = true;
            Origin = origin;
            Direction = direction;
            Length = length;
        }

        /// <summary>No Rope out.</summary>
        public static RopeState None => default;

        /// <summary>Whether a Rope is out.</summary>
        public bool IsActive { get; }

        /// <summary>The world position the Rope grows from; it stays where it was fired.</summary>
        public Vector3 Origin { get; }

        /// <summary>The unit world direction the Rope grows in.</summary>
        public Vector3 Direction { get; }

        /// <summary>The Rope's length in metres.</summary>
        public float Length { get; }

        /// <summary>The world position of the Rope's tip.</summary>
        public Vector3 Tip => Origin + (Direction * Length);
    }
}
