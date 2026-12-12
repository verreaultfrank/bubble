using System.Collections.Generic;
using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>Finds the Bubble nearest a point on the Planet, measured along the surface, for the HUD's edge arrow.</summary>
    public static class NearestBubble
    {
        /// <summary>The index of the Bubble with the smallest arc from <paramref name="up"/>, the first one on a tie; -1 when there are none.</summary>
        public static int Index(Vector3 up, IReadOnlyList<BubbleState> bubbles)
        {
            int nearest = -1;
            float nearestArc = float.MaxValue;
            for (int i = 0; i < bubbles.Count; i++)
            {
                float arc = SphereMath.ArcDegrees(up, bubbles[i].Frame.Up);
                if (arc < nearestArc)
                {
                    nearest = i;
                    nearestArc = arc;
                }
            }

            return nearest;
        }
    }
}
