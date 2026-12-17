using UnityEngine;

namespace Bubbling.Simulation
{
    /// <summary>The player's input for one tick.</summary>
    public readonly struct TickInput
    {
        /// <summary>Creates the input for one tick.</summary>
        public TickInput(Vector3 move, bool fire = false)
        {
            Move = move;
            Fire = fire;
        }

        /// <summary>Where the player wants to walk, in world space, length 0 (still) to 1 (full speed). Its direction is laid onto the surface; its length sets the speed.</summary>
        public Vector3 Move { get; }

        /// <summary>Whether the fire button was pressed for this tick. Ignored while two Ropes are out or within 15 ticks of the last shot.</summary>
        public bool Fire { get; }
    }
}
