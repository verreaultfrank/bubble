using Bubbling.Simulation.Bubbles;
using UnityEngine;

namespace Bubbling.Simulation
{
    /// <summary>Something that happened during a tick, for VFX, audio and the HUD to react to; it never changes gameplay state.</summary>
    public readonly struct LevelEvent
    {
        /// <summary>An event about a Bubble, or about the Level when <paramref name="type"/> is LevelCleared.</summary>
        public LevelEvent(LevelEventType type, BubbleSize size, Vector3 position)
        {
            Type = type;
            Size = size;
            Position = position;
        }

        /// <summary>What happened.</summary>
        public LevelEventType Type { get; }

        /// <summary>The size of the popped Bubble; for LevelCleared, the last Bubble popped.</summary>
        public BubbleSize Size { get; }

        /// <summary>The popped Bubble's centre in world space, where it happened.</summary>
        public Vector3 Position { get; }
    }
}
