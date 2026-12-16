using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Game.Bubbles
{
    /// <summary>Shows one Bubble: a unit-diameter body scaled to its radius, and its blob Bubble shadow straight under it, resting on the Relief.</summary>
    public sealed class BubbleView : MonoBehaviour
    {
        [SerializeField] private Transform _body;
        [SerializeField] private Transform _shadow;

        [Tooltip("Shadow diameter as a multiple of the Bubble's, on the ground and at the highest apex (prototype #9).")]
        [SerializeField] private Vector2 _shadowScaleLowHigh = new Vector2(1.1f, 0.7f);

        [Tooltip("Height of the Bubble's lowest point above the ground at which the shadow is at its smallest.")]
        [SerializeField] private float _shadowHighHeight = 8f;

        [Tooltip("How far the shadow floats above the surface, so it never sinks into the ground.")]
        [SerializeField] private float _shadowLift = 0.03f;

        [SerializeField] private float _shadowThickness = 0.005f;

        /// <summary>Places the Bubble and its shadow for a spot, the heights of its lowest point and of the Relief under it above the Planet radius, and its radius.</summary>
        public void Show(in TangentFrame frame, float height, Relief relief, float ground, float radius, float planetRadius)
        {
            var upright = Quaternion.LookRotation(frame.Forward, frame.Up);
            _body.SetPositionAndRotation(SphereMath.ToWorld(frame.Up, height + radius, planetRadius), upright);
            _body.localScale = Vector3.one * (radius * 2f);

            float diameter = radius * 2f * Mathf.Lerp(_shadowScaleLowHigh.x, _shadowScaleLowHigh.y, Mathf.Clamp01((height - ground) / _shadowHighHeight));
            // Tilted to the slope and raised to the highest ground under its rim, so no part sinks into dips, slopes or ridges (#154).
            GroundDisc disc = GroundDisc.Fit(relief, frame, ground, diameter * 0.5f, planetRadius);
            Vector3 centre = SphereMath.ToWorld(frame.Up, disc.Height, planetRadius) + (disc.Up * _shadowLift);
            _shadow.SetPositionAndRotation(centre, Quaternion.LookRotation(SphereMath.ProjectOnTangent(frame.Forward, disc.Up), disc.Up));
            _shadow.localScale = new Vector3(diameter, _shadowThickness, diameter);
            SetVisible(true);
        }

        /// <summary>Shows or hides the Bubble and its shadow.</summary>
        public void SetVisible(bool visible)
        {
            if (_body.gameObject.activeSelf != visible)
            {
                _body.gameObject.SetActive(visible);
                _shadow.gameObject.SetActive(visible);
            }
        }
    }
}
