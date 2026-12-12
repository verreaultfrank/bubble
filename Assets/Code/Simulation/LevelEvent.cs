using Bubbling.Simulation.Bubbles;
using UnityEngine;

namespace Bubbling.Simulation
{
    /// <summary>Something that happened during a tick, for VFX, audio and the HUD to react to; it never changes gameplay state.</summary>
    public readonly struct LevelEvent
    {
        /// <summary>An event about a Bubble: the one popped, or for PlayerHit and LevelFailed the one that touched the player.</summary>
        public LevelEvent(LevelEventType type, BubbleSize size, Vector3 position)
        {
            Type = type;
            Size = size;
            Position = position;
        }

        /// <summary>What happened.</summary>
        public LevelEventType Type { get; }

        /// <summary>The size of the popped Bubble (for LevelCleared, the last one popped), or of the Bubble that touched the player; unset for RopeFired.</summary>
        public BubbleSize Size { get; }

        /// <summary>That Bubble's centre in world space, where it happened.</summary>
        public Vector3 Position { get; }
    }
}
