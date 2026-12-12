using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Game.Cameras
{
    /// <summary>The Leash camera: sits on a high sphere around the Planet, looks at its centre, and follows the player only once they move past the leash angle.</summary>
    public sealed class LeashCamera : MonoBehaviour
    {
        [SerializeField] private float _leashDegrees = 18f;
        [SerializeField] private float _heightInRadii = 2.5f;
        [SerializeField] private float _extraHeight = 10f;
        [SerializeField] private Light _sun;
        [SerializeField] private Vector3 _sunOffsetEuler = new Vector3(25f, -30f, 0f);

        private Vector3 _anchor = Vector3.up;

        /// <summary>The camera's right, for turning the stick into a walking direction.</summary>
        public Vector3 Right => transform.right;

        /// <summary>The camera's up (the top of the screen), for turning the stick into a walking direction.</summary>
        public Vector3 Up => transform.up;

        /// <summary>Centres the camera over the player, with the top of the screen along their facing.</summary>
        public void Snap(in TangentFrame player, float planetRadius)
        {
            _anchor = player.Up;
            Place(planetRadius, player.Forward);
        }

        /// <summary>Keeps the player within the leash angle of the camera's spot, moving the camera only when they go past it.</summary>
        public void Follow(Vector3 playerUp, float planetRadius)
        {
            _anchor = SphereMath.Leash(_anchor, playerUp, _leashDegrees);
            Place(planetRadius, transform.up);
        }

        private void Place(float planetRadius, Vector3 screenUpHint)
        {
            // Carrying the previous screen-up keeps the view from spinning as the camera moves.
            TangentFrame frame = TangentFrame.Create(_anchor, screenUpHint);
            Quaternion rotation = Quaternion.LookRotation(-frame.Up, frame.Forward);
            transform.SetPositionAndRotation(frame.Up * (planetRadius * _heightInRadii + _extraHeight), rotation);
            if (_sun != null)
            {
                _sun.transform.rotation = rotation * Quaternion.Euler(_sunOffsetEuler);
            }
        }
    }
}
