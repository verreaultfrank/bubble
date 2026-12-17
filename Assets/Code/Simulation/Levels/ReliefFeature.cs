using System;
using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>
    /// One authored piece of Relief in a LevelDefinition: a hill, ridge, valley or crater, placed from the player start like a Bubble spawn,
    /// with a size, a height and a blocking flag (ADR 0005). The Planet's height is the sum of its features.
    /// </summary>
    [Serializable]
    public struct ReliefFeature
    {
        [SerializeField] private ReliefShape _shape;

        [Tooltip("Angle at the Planet's centre between the player start and the feature's centre; 0 is the start, 180 the far side.")]
        [SerializeField] private float _arcDegrees;

        [Tooltip("Compass direction from the player start, seen from above: 0 ahead along the start facing, 90 right, 180 behind, 270 left.")]
        [SerializeField] private float _bearingDegrees;

        [Tooltip("Ridge and valley only: the direction of the arc through the centre, from the direction pointing away from the player start: 0 away, 90 right.")]
        [SerializeField] private float _headingDegrees;

        [Tooltip("Ridge and valley only: the arc's length along the surface, in metres. Its ends are rounded.")]
        [Min(0f)]
        [SerializeField] private float _length;

        [Tooltip("Hill and crater: the radius along the surface, in metres. Ridge and valley: the half-width either side of the arc. A crater's rim reaches out a third further.")]
        [Min(0f)]
        [SerializeField] private float _radius;

        [Tooltip("Hill and ridge: how high the top rises, in metres. Valley and crater: how deep the floor sinks.")]
        [Min(0f)]
        [SerializeField] private float _height;

        [Tooltip("Blocking Relief is a wall to Bubbles (docs/design/bubbles.md, 1.7), and has the blocking look. The Rope stops on any ground, blocking or not.")]
        [SerializeField] private bool _blocking;

        /// <summary>Creates a feature, for tests and tools.</summary>
        public ReliefFeature(ReliefShape shape, float arcDegrees, float bearingDegrees, float headingDegrees, float length, float radius, float height, bool blocking)
        {
            _shape = shape;
            _arcDegrees = arcDegrees;
            _bearingDegrees = bearingDegrees;
            _headingDegrees = headingDegrees;
            _length = length;
            _radius = radius;
            _height = height;
            _blocking = blocking;
        }

        /// <summary>The feature's shape.</summary>
        public ReliefShape Shape => _shape;

        /// <summary>Arc from the player start to the feature's centre, in degrees.</summary>
        public float ArcDegrees => _arcDegrees;

        /// <summary>Bearing from the player start, in degrees clockwise from the start facing.</summary>
        public float BearingDegrees => _bearingDegrees;

        /// <summary>Ridge and valley: the arc's heading in degrees clockwise from the direction away from the player start.</summary>
        public float HeadingDegrees => _headingDegrees;

        /// <summary>Ridge and valley: the arc's length along the surface, in metres.</summary>
        public float Length => _length;

        /// <summary>Hill and crater radius, or ridge and valley half-width, in metres along the surface.</summary>
        public float Radius => _radius;

        /// <summary>Height of a hill or ridge, or depth of a valley or crater, in metres.</summary>
        public float Height => _height;

        /// <summary>Whether the feature blocks Bubbles; the Rope stops on any Relief either way.</summary>
        public bool Blocking => _blocking;
    }
}
