using UnityEngine;

namespace Bubbling.Simulation.Planets
{
    /// <summary>An object's orthonormal frame on the Planet: up away from the centre, forward and right along the surface.</summary>
    public readonly struct TangentFrame
    {
        private TangentFrame(Vector3 up, Vector3 forward)
        {
            Up = up;
            Forward = forward;
            Right = Vector3.Cross(up, forward);
        }

        /// <summary>The unit direction from the Planet's centre; "up" for the object.</summary>
        public Vector3 Up { get; }

        /// <summary>The unit facing along the surface.</summary>
        public Vector3 Forward { get; }

        /// <summary>The unit direction to the object's right along the surface.</summary>
        public Vector3 Right { get; }

        /// <summary>Builds a frame from an up direction and a forward hint, which is projected onto the surface; any perpendicular is used if the hint is along up.</summary>
        public static TangentFrame Create(Vector3 up, Vector3 forwardHint)
        {
            Vector3 unitUp = up.normalized;
            Vector3 forward = SphereMath.ProjectOnTangent(forwardHint, unitUp);
            if (forward.sqrMagnitude < SphereMath.Epsilon)
            {
                Vector3 fallback = Mathf.Abs(unitUp.y) < 0.9f ? Vector3.up : Vector3.forward;
                forward = SphereMath.ProjectOnTangent(fallback, unitUp);
            }

            return new TangentFrame(unitUp, forward.normalized);
        }

        /// <summary>This frame with a new facing on the same spot.</summary>
        public TangentFrame Facing(Vector3 forwardHint)
        {
            return Create(Up, forwardHint);
        }
    }
}
