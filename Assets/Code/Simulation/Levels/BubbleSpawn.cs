using System;
using Bubbling.Simulation.Bubbles;
using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>One Bubble a Level places at its start, measured from the player start (docs/design/grass-levels.md, Positions). It starts at its apex.</summary>
    [Serializable]
    public struct BubbleSpawn
    {
        [SerializeField] private BubbleKind _kind;
        [SerializeField] private BubbleSize _size;

        [Tooltip("Angle at the Planet's centre between the player start and the Bubble; 0 is the start, 180 the far side.")]
        [SerializeField] private float _arcDegrees;

        [Tooltip("Compass direction from the player start, seen from above: 0 ahead along the start facing, 90 right, 180 behind, 270 left.")]
        [SerializeField] private float _bearingDegrees;

        [Tooltip("First travel direction, from the direction pointing away from the player start: 0 away, 90 right, 180 toward the start, 270 left.")]
        [SerializeField] private float _headingDegrees;

        [SerializeField] private BubbleSpeedStep _speedStep;

        /// <summary>The Bubble kind.</summary>
        public BubbleKind Kind => _kind;

        /// <summary>The Bubble size.</summary>
        public BubbleSize Size => _size;

        /// <summary>Arc from the player start, in degrees.</summary>
        public float ArcDegrees => _arcDegrees;

        /// <summary>Bearing from the player start, in degrees clockwise from the start facing.</summary>
        public float BearingDegrees => _bearingDegrees;

        /// <summary>Heading in degrees clockwise from the direction away from the player start.</summary>
        public float HeadingDegrees => _headingDegrees;

        /// <summary>The travel speed step.</summary>
        public BubbleSpeedStep SpeedStep => _speedStep;
    }
}
