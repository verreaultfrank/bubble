using UnityEngine;

namespace Bubbling.Simulation.Planets
{
    /// <summary>
    /// A flat disc resting on the Relief without sinking into it: tilted to the ground's slope under it and raised to its highest point
    /// above that slope. Places the Bubble shadow over dips, slopes and ridges (#154).
    /// </summary>
    public readonly struct GroundDisc
    {
        /// <summary>
        /// The most distance in metres between two Relief height lookups, along the rim and between rings. The disc is sampled on
        /// its rim, its centre and evenly spaced rings between, so a wide disc (a Giant Bubble shadow, 3.5 m across its radius
        /// since #164) is read as densely as a small one and no bump pokes through it between samples.
        /// </summary>
        public const float SampleSpacing = 0.8f;

        /// <summary>The fewest lookups on the rim, whatever the radius.</summary>
        public const int MinRimSamples = 12;

        /// <summary>The most lookups on the rim; past the radius that needs them the spacing grows.</summary>
        public const int MaxRimSamples = 64;

        // Main-thread scratch for the rim heights, so a fit allocates nothing.
        private static readonly float[] _rim = new float[MaxRimSamples];

        private GroundDisc(Vector3 up, float height)
        {
            Up = up;
            Height = height;
        }

        /// <summary>The disc's unit normal: the spot's up, tilted to the ground's slope.</summary>
        public Vector3 Up { get; }

        /// <summary>The height of the disc's centre above the Planet radius, in metres.</summary>
        public float Height { get; }

        /// <summary>Lookups on the rim of a disc of a radius in metres.</summary>
        public static int RimSamples(float radius)
        {
            return Mathf.Clamp(Mathf.CeilToInt(2f * Mathf.PI * radius / SampleSpacing), MinRimSamples, MaxRimSamples);
        }

        /// <summary>Fits a disc of a radius in metres on the Relief at a spot on a Planet of the given radius, from a bounded number of height lookups.</summary>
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
            int rimSamples = RimSamples(radius);
            float step = 2f * Mathf.PI / rimSamples;
            float sumCos = 0f;
            float sumSin = 0f;
            for (int i = 0; i < rimSamples; i++)
            {
                float cos = Mathf.Cos(i * step);
                float sin = Mathf.Sin(i * step);
                float g = relief.HeightAt(middle + (radius * ((cos * frame.Forward) + (sin * frame.Right))));
                sumCos += g * cos;
                sumSin += g * sin;
                _rim[i] = g;
            }

            // The least-squares slope through an even ring of samples; exact on a plane.
            float slopeForward = 2f * sumCos / (rimSamples * radius);
            float slopeRight = 2f * sumSin / (rimSamples * radius);

            // Raised to the highest ground above that slope: the centre, the rim, then the rings between.
            float height = centre;
            for (int i = 0; i < rimSamples; i++)
            {
                height = Mathf.Max(height, _rim[i] - (radius * ((slopeForward * Mathf.Cos(i * step)) + (slopeRight * Mathf.Sin(i * step)))));
            }

            int rings = Mathf.CeilToInt(radius / SampleSpacing);
            for (int ring = 1; ring < rings; ring++)
            {
                float r = radius * ring / rings;
                int samples = Mathf.Max(3, Mathf.CeilToInt(2f * Mathf.PI * r / SampleSpacing));
                float ringStep = 2f * Mathf.PI / samples;
                float offset = (ring % 2) * 0.5f;
                for (int i = 0; i < samples; i++)
                {
                    float angle = (i + offset) * ringStep;
                    float x = r * Mathf.Cos(angle);
                    float y = r * Mathf.Sin(angle);
                    float g = relief.HeightAt(middle + (x * frame.Forward) + (y * frame.Right));
                    height = Mathf.Max(height, g - ((slopeForward * x) + (slopeRight * y)));
                }
            }

            Vector3 up = (frame.Up - (slopeForward * frame.Forward) - (slopeRight * frame.Right)).normalized;
            return new GroundDisc(up, height);
        }
    }
}
