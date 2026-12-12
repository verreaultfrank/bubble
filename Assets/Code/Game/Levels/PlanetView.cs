using UnityEngine;

namespace Bubbling.Game.Levels
{
    /// <summary>Shows the Planet: scales a unit-diameter sphere, and the props parented to it, to the Simulation's Planet radius.</summary>
    public sealed class PlanetView : MonoBehaviour
    {
        /// <summary>Sizes the Planet for a radius in metres.</summary>
        public void Show(float planetRadius)
        {
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one * (planetRadius * 2f);
        }
    }
}
