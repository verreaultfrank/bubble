using Bubbling.Simulation.Weapons;
using UnityEngine;

namespace Bubbling.Game.Weapons
{
    /// <summary>Shows the Rope: a body whose mesh runs one unit along its local up from its pivot, stretched from where the Rope was fired to its tip.</summary>
    public sealed class RopeView : MonoBehaviour
    {
        [SerializeField] private Transform _body;
        [SerializeField] private float _thickness = 0.14f;

        /// <summary>Draws the Rope a fraction <paramref name="alpha"/> of the way from the previous tick to the latest; hides it when none is out.</summary>
        public void Show(in RopeState previous, in RopeState current, float alpha)
        {
            bool visible = current.IsActive;
            if (_body.gameObject.activeSelf != visible)
            {
                _body.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            float fromLength = previous.IsActive && previous.Origin == current.Origin ? previous.Length : 0f;
            float length = Mathf.Lerp(fromLength, current.Length, alpha);
            _body.SetPositionAndRotation(current.Origin, Quaternion.FromToRotation(Vector3.up, current.Direction));
            _body.localScale = new Vector3(_thickness, length, _thickness);
        }
    }
}
