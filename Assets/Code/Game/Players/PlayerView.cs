using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Game.Players
{
    /// <summary>Shows the player: puts the root at the player's feet, upright and facing along the Simulation's tangent frame.</summary>
    public sealed class PlayerView : MonoBehaviour
    {
        /// <summary>Places the player for a frame, height and Planet radius.</summary>
        public void Show(in TangentFrame frame, float height, float planetRadius)
        {
            transform.SetPositionAndRotation(
                SphereMath.ToWorld(frame.Up, height, planetRadius),
                Quaternion.LookRotation(frame.Forward, frame.Up));
        }
    }
}
