using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Players
{
    /// <summary>The player at one tick: where they stand and face, and how fast they walk along their facing.</summary>
    public readonly struct PlayerState
    {
        /// <summary>Creates a player state.</summary>
        public PlayerState(TangentFrame frame, float speed)
        {
            Frame = frame;
            Speed = speed;
        }

        /// <summary>The player's spot (Up) and facing on the Planet.</summary>
        public TangentFrame Frame { get; }

        /// <summary>Walking speed along the facing, in m/s.</summary>
        public float Speed { get; }

        /// <summary>Height of the player's feet above the surface; always 0, as there is no jump.</summary>
        public float Height => 0f;

        /// <summary>The world position of the player's feet.</summary>
        public Vector3 WorldPosition(float planetRadius)
        {
            return SphereMath.ToWorld(Frame.Up, Height, planetRadius);
        }
    }
}
