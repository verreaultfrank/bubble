using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Game.Cameras
{
    /// <summary>
    /// The Leash camera: sits on a high sphere around the Planet, looks at its centre, and follows the player only once they move past the
    /// leash angle. When the Level is cleared it is posed along the Cleared camera's path instead.
    /// </summary>
    public sealed class LeashCamera : MonoBehaviour
    {
        [SerializeField] private float _leashDegrees = 18f;
        [SerializeField] private float _heightInRadii = 2.5f;
        [SerializeField] private float _extraHeight = 10f;
        [SerializeField] private Light _sun;
        [SerializeField] private Vector3 _sunOffsetEuler = new Vector3(25f, -30f, 0f);

        private Vector3 _anchor = Vector3.up;
        private Camera _view;

        /// <summary>The Camera this component moves, for projecting world points to the screen.</summary>
        public Camera View => _view != null ? _view : _view = GetComponent<Camera>();

        /// <summary>The Leash pose the camera is in now: looking at the Planet's centre, with the top of the screen along its up.</summary>
        public CameraPose LeashPose => new CameraPose(transform.position, Vector3.zero, transform.up);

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

        /// <summary>Puts the camera at <paramref name="pose"/>; the sun is left where the Leash view put it.</summary>
        public void ShowPose(in CameraPose pose)
        {
            Vector3 forward = pose.LookAt - pose.Position;
            if (forward.sqrMagnitude < SphereMath.Epsilon)
            {
                return;
            }

            transform.SetPositionAndRotation(pose.Position, Quaternion.LookRotation(forward, pose.Up));
        }

        private void Place(float planetRadius, Vector3 screenUpHint)
        {
            // Carrying the previous screen-up keeps the view from spinning as the camera moves.
            var frame = TangentFrame.Create(_anchor, screenUpHint);
            var rotation = Quaternion.LookRotation(-frame.Up, frame.Forward);
            transform.SetPositionAndRotation(frame.Up * (planetRadius * _heightInRadii + _extraHeight), rotation);
            if (_sun != null)
            {
                _sun.transform.rotation = rotation * Quaternion.Euler(_sunOffsetEuler);
            }
        }
    }
}
