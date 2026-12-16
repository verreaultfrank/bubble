using UnityEngine;

namespace Bubbling.Simulation.Planets
{
    /// <summary>
    /// A flat disc resting on the Relief without sinking into it: tilted to the ground's slope under it and raised to its highest point
    /// above that slope. Places the Bubble shadow over dips, slopes and ridges (#154).
    /// </summary>
    public readonly struct GroundDisc
    {
        /// <summary>Relief height lookups on the disc's rim; one more is taken at its centre.</summary>
        public const int RimSamples = 12;

        private static readonly float[] _cos = RimTable(true);
        private static readonly float[] _sin = RimTable(false);

        // Main-thread scratch for the rim heights, so a fit allocates nothing.
        private static readonly float[] _rim = new float[RimSamples];

        private GroundDisc(Vector3 up, float height)
        {
            Up = up;
            Height = height;
        }

        /// <summary>The disc's unit normal: the spot's up, tilted to the ground's slope.</summary>
        public Vector3 Up { get; }

        /// <summary>The height of the disc's centre above the Planet radius, in metres.</summary>
        public float Height { get; }

        /// <summary>Fits a disc of a radius in metres on the Relief at a spot on a Planet of the given radius, from a fixed number of height lookups.</summary>
        public static GroundDisc Fit(Relief relief, in TangentFrame frame, float radius, float planetRadius)
        {
            return Fit(relief, frame, relief.HeightAt(frame.Up), radius, planetRadius);
        }

        /// <summary>As <see cref="Fit(Relief, in TangentFrame, float, float)"/>, reusing the Relief height already read at the spot's centre.</summary>
        public static GroundDisc Fit(Relief relief, in TangentFrame frame, float centre, float radius, float planetRadius)
        {
            if (radius <= 0f)
            {
                return new GroundDisc(frame.Up, centre);
            }

            // Rim heights, read in the spot's tangent plane; the Planet curving away under the rim only leaves the disc higher.
            Vector3 middle = frame.Up * planetRadius;
            float sumCos = 0f;
            float sumSin = 0f;
            for (int i = 0; i < RimSamples; i++)
            {
                float g = relief.HeightAt(middle + (radius * ((_cos[i] * frame.Forward) + (_sin[i] * frame.Right))));
                sumCos += g * _cos[i];
                sumSin += g * _sin[i];
                _rim[i] = g;
            }

            // The least-squares slope through an even ring of samples; exact on a plane.
            float slopeForward = 2f * sumCos / (RimSamples * radius);
            float slopeRight = 2f * sumSin / (RimSamples * radius);

            float height = centre;
            for (int i = 0; i < RimSamples; i++)
            {
                height = Mathf.Max(height, _rim[i] - (radius * ((slopeForward * _cos[i]) + (slopeRight * _sin[i]))));
            }

            Vector3 up = (frame.Up - (slopeForward * frame.Forward) - (slopeRight * frame.Right)).normalized;
            return new GroundDisc(up, height);
        }

        private static float[] RimTable(bool cosine)
        {
            var table = new float[RimSamples];
            for (int i = 0; i < RimSamples; i++)
            {
                float angle = i * 2f * Mathf.PI / RimSamples;
                table[i] = cosine ? Mathf.Cos(angle) : Mathf.Sin(angle);
            }

            return table;
        }
    }
}
