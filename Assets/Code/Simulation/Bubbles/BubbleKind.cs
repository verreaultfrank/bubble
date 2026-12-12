using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>A Bubble kind's tuning (docs/design/bubbles.md). The baseline kind is this asset with no behavior class.</summary>
    [CreateAssetMenu(fileName = "BubbleKind", menuName = "Bubbling/Bubble Kind")]
    public sealed class BubbleKind : ScriptableObject
    {
        [Tooltip("Apex in metres for sizes Small, Medium, Large, Giant: the height of the Bubble's lowest point at the top of every bounce.")]
        [SerializeField] private float[] _apex = { 3.5f, 5f, 6.5f, 8f };

        [Tooltip("Downward acceleration of the bounce, in m/s².")]
        [SerializeField] private float _bounceGravity = 14f;

        /// <summary>The bounce's downward acceleration, in m/s².</summary>
        public float BounceGravity => _bounceGravity;

        /// <summary>The height in metres of a Bubble's lowest point at the top of its bounce, for a size.</summary>
        public float Apex(BubbleSize size)
        {
            return _apex[(int)size - 1];
        }

        /// <summary>The upward speed in m/s a Bubble of a size leaves the ground with, so its bounce peaks at its apex.</summary>
        public float LaunchSpeed(BubbleSize size)
        {
            return Mathf.Sqrt(2f * _bounceGravity * Apex(size));
        }
    }
}
