using System.Collections.Generic;
using Bubbling.Simulation.Bubbles;
using UnityEngine;

namespace Bubbling.Simulation.Players
{
    /// <summary>
    /// The player's touch shape: a line from 0.4 m to 1.6 m above the feet, thickened by 0.4 m (docs/design/bubbles.md, 1.8).
    /// A Bubble touches the player when its sphere overlaps it.
    /// </summary>
    public static class PlayerCapsule
    {
        /// <summary>Height of the capsule line's bottom above the player's feet, in metres.</summary>
        public const float Bottom = 0.4f;

        /// <summary>Height of the capsule line's top above the player's feet, in metres.</summary>
        public const float Top = 1.6f;

        /// <summary>How far the capsule reaches out from its line, in metres.</summary>
        public const float Radius = 0.4f;

        /// <summary>Whether a Bubble's sphere overlaps the player's capsule.</summary>
        public static bool Touches(in PlayerState player, in BubbleState bubble, float planetRadius)
        {
            Vector3 up = player.Frame.Up;
            Vector3 bottom = up * (planetRadius + player.Height + Bottom);
            Vector3 centre = bubble.Centre(planetRadius);
            float along = Mathf.Clamp(Vector3.Dot(centre - bottom, up), 0f, Top - Bottom);
            Vector3 closest = bottom + (up * along);
            float reach = bubble.Radius + Radius;
            return (centre - closest).sqrMagnitude <= reach * reach;
        }

        /// <summary>The index of the first Bubble touching the player, or -1 if none is.</summary>
        public static int FirstTouching(in PlayerState player, IReadOnlyList<BubbleState> bubbles, float planetRadius)
        {
            for (int i = 0; i < bubbles.Count; i++)
            {
                if (Touches(player, bubbles[i], planetRadius))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
