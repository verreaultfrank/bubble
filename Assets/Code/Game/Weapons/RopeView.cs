using Bubbling.Simulation.Weapons;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bubbling.Game.Weapons
{
    /// <summary>
    /// Shows the Rope as its seeded zigzag around the smooth arc (RopeZigzag), with a line drawn in the Rope body's material. The body itself,
    /// a straight stretched mesh from before the arcing Rope, stays hidden; the line is built once, on Awake.
    /// </summary>
    public sealed class RopeView : MonoBehaviour
    {
        [SerializeField] private Transform _body;
        [SerializeField] private float _thickness = 0.14f;

        private LineRenderer _line;
        private Vector3[] _points;

        private void Awake()
        {
            Renderer bodyRenderer = _body.GetComponentInChildren<Renderer>(true);
            _body.gameObject.SetActive(false);

            _line = gameObject.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.widthMultiplier = _thickness;
            _line.numCornerVertices = 2;
            _line.numCapVertices = 2;
            _line.shadowCastingMode = ShadowCastingMode.Off;
            _line.receiveShadows = false;
            if (bodyRenderer != null)
            {
                _line.sharedMaterial = bodyRenderer.sharedMaterial;
            }

            _line.positionCount = 0;
            _line.enabled = false;

            // The view never learns the Weapon; every Rope today is the default one.
            _points = new Vector3[RopeZigzag.MaxPoints(RopeTuning.Default)];
        }

        /// <summary>
        /// Draws the Rope a fraction <paramref name="alpha"/> of the way from the previous tick to the latest, its tip partway along the
        /// piece grown that tick; hides it when none is out.
        /// </summary>
        public void Show(in RopeState previous, in RopeState current, float alpha)
        {
            bool visible = current.IsActive;
            if (_line.enabled != visible)
            {
                _line.enabled = visible;
            }

            if (!visible)
            {
                return;
            }

            // The previous tick's trail is the start of this one's while it is the same shot.
            float fromLength = previous.IsActive && previous.Origin == current.Origin ? previous.Length : 0f;
            float length = Mathf.Lerp(fromLength, current.Length, alpha);
            int count = RopeZigzag.Draw(current, length, _points);
            _line.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                _line.SetPosition(i, _points[i]);
            }
        }
    }
}
