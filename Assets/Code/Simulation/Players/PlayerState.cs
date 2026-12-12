using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Players
{
    /// <summary>The player at one tick: where they stand and face, and how fast they walk along their facing.</summary>
    public readonly struct PlayerState
    {
        /// <summary>Creates a player state standing on the Planet radius, with no Relief under them.</summary>
        public PlayerState(TangentFrame frame, float speed)
            : this(frame, speed, 0f)
        {
        }

        /// <summary>Creates a player state whose feet are at a height above the Planet radius: the Relief height under them.</summary>
        public PlayerState(TangentFrame frame, float speed, float height)
        {
            Frame = frame;
            Speed = speed;
            Height = height;
        }

        /// <summary>The player's spot (Up) and facing on the Planet.</summary>
        public TangentFrame Frame { get; }

        /// <summary>Walking speed along the facing, in m/s.</summary>
        public float Speed { get; }

        /// <summary>Height of the player's feet above the Planet radius: always the Relief height under them, as there is no jump.</summary>
        public float Height { get; }

        /// <summary>The world position of the player's feet.</summary>
        public Vector3 WorldPosition(float planetRadius)
        {
            return SphereMath.ToWorld(Frame.Up, Height, planetRadius);
        }
    }
}
