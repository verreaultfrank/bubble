using UnityEngine;

namespace Bubbling.Simulation.Planets
{
    /// <summary>Positions and motion on a spherical Planet centred on the world origin: a unit direction plus a height, moved along great circles. No latitude or longitude.</summary>
    public static class SphereMath
    {
        /// <summary>Squared lengths below this count as zero.</summary>
        public const float Epsilon = 1e-10f;

        /// <summary>The world position of a point at a height above the surface of a Planet of the given radius.</summary>
        public static Vector3 ToWorld(Vector3 direction, float height, float planetRadius)
        {
            return direction.normalized * (planetRadius + height);
        }

        /// <summary>The part of a vector that lies along the surface at a point whose up is <paramref name="up"/>.</summary>
        public static Vector3 ProjectOnTangent(Vector3 vector, Vector3 up)
        {
            return vector - Vector3.Dot(vector, up) * up;
        }

        /// <summary>The angle in degrees at the Planet's centre between two directions.</summary>
        public static float ArcDegrees(Vector3 from, Vector3 to)
        {
            // atan2 stays precise for tiny and near-opposite arcs, where acos does not.
            Vector3 a = from.normalized;
            Vector3 b = to.normalized;
            return Mathf.Atan2(Vector3.Cross(a, b).magnitude, Vector3.Dot(a, b)) * Mathf.Rad2Deg;
        }

        /// <summary>The direction reached by going an arc in degrees from <paramref name="start"/> along the great circle that leaves it toward <paramref name="heading"/>.</summary>
        public static Vector3 AlongGreatCircle(Vector3 start, Vector3 heading, float arcDegrees)
        {
            Vector3 up = start.normalized;
            Vector3 tangent = ProjectOnTangent(heading, up);
            if (tangent.sqrMagnitude < Epsilon)
            {
                return up;
            }

            Vector3 axis = Vector3.Cross(up, tangent).normalized;
            return (Quaternion.AngleAxis(arcDegrees, axis) * up).normalized;
        }

        /// <summary>The rotation about the Planet's centre that moves a point with this up by a displacement along the surface, in metres on a Planet of the given radius.</summary>
        public static Quaternion GreatCircleRotation(Vector3 up, Vector3 displacement, float planetRadius)
        {
            Vector3 tangent = ProjectOnTangent(displacement, up);
            float distance = tangent.magnitude;
            if (distance * distance < Epsilon)
            {
                return Quaternion.identity;
            }

            var axis = Vector3.Cross(up, tangent / distance);
            return Quaternion.AngleAxis(distance / planetRadius * Mathf.Rad2Deg, axis);
        }

        /// <summary>Moves a frame along the great circle of a surface displacement, carrying its facing with it.</summary>
        public static TangentFrame Travel(TangentFrame frame, Vector3 displacement, float planetRadius)
        {
            Quaternion rotation = GreatCircleRotation(frame.Up, displacement, planetRadius);
            return TangentFrame.Create(rotation * frame.Up, rotation * frame.Forward);
        }

        /// <summary>The frame a fraction <paramref name="t"/> of the way from one tick's frame to the next, for views drawn between ticks.</summary>
        public static TangentFrame Interpolate(TangentFrame from, TangentFrame to, float t)
        {
            return TangentFrame.Create(Vector3.Slerp(from.Up, to.Up, t), Vector3.Slerp(from.Forward, to.Forward, t));
        }

        /// <summary>Pulls an anchor direction toward a target just far enough that the target is at most the leash angle away.</summary>
        public static Vector3 Leash(Vector3 anchor, Vector3 target, float leashDegrees)
        {
            float arc = ArcDegrees(anchor, target);
            if (arc <= leashDegrees)
            {
                return anchor;
            }

            return Vector3.RotateTowards(anchor.normalized, target.normalized, (arc - leashDegrees) * Mathf.Deg2Rad, 0f).normalized;
        }

        /// <summary>The unit direction along the surface at <paramref name="from"/> that starts the shortest great circle to <paramref name="to"/>; zero when they are the same or opposite points.</summary>
        public static Vector3 HeadingToward(Vector3 from, Vector3 to)
        {
            Vector3 up = from.normalized;
            Vector3 tangent = ProjectOnTangent(to.normalized, up);
            if (tangent.sqrMagnitude < Epsilon)
            {
                return Vector3.zero;
            }

            return tangent.normalized;
        }

        /// <summary>Whether the straight line from <paramref name="eye"/> to <paramref name="point"/> clears a Planet of the given radius, so the point is not hidden behind it.</summary>
        public static bool IsAboveHorizon(Vector3 point, Vector3 eye, float planetRadius)
        {
            Vector3 line = point - eye;
            float lengthSquared = line.sqrMagnitude;
            float t = lengthSquared < Epsilon ? 0f : Mathf.Clamp01(-Vector3.Dot(eye, line) / lengthSquared);
            return (eye + line * t).sqrMagnitude >= planetRadius * planetRadius;
        }
    }
}
