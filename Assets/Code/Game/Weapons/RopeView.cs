using System.Collections.Generic;
using Bubbling.Simulation.Weapons;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bubbling.Game.Weapons
{
    /// <summary>
    /// Shows the live Ropes, one line per Rope slot, each as its own seeded zigzag around its smooth arc (RopeZigzag), drawn in the Rope
    /// body's material. The body itself, a straight stretched mesh from before the arcing Rope, stays hidden; the lines are built once, on
    /// Awake.
    /// </summary>
    public sealed class RopeView : MonoBehaviour
    {
        [SerializeField] private Transform _body;
        [SerializeField] private float _thickness = 0.14f;

        private readonly LineRenderer[] _lines = new LineRenderer[RopeTuning.MaxLiveRopes];
        private Vector3[] _points;

        private void Awake()
        {
            Renderer bodyRenderer = _body.GetComponentInChildren<Renderer>(true);
            _body.gameObject.SetActive(false);

            for (int i = 0; i < _lines.Length; i++)
            {
                var holder = new GameObject("Rope line " + i);
                holder.transform.SetParent(transform, false);
                LineRenderer line = holder.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.widthMultiplier = _thickness;
                line.numCornerVertices = 2;
                line.numCapVertices = 2;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                if (bodyRenderer != null)
                {
                    line.sharedMaterial = bodyRenderer.sharedMaterial;
                }

                line.positionCount = 0;
                line.enabled = false;
                _lines[i] = line;
            }

            // The view never learns the Weapon; every Rope today is the default one. One buffer serves each line in turn.
            _points = new Vector3[RopeZigzag.MaxPoints(RopeTuning.Default)];
        }

        /// <summary>
        /// Draws each Rope slot a fraction <paramref name="alpha"/> of the way from the previous tick to the latest, its tip partway along
        /// the piece grown that tick; hides a slot with no Rope out.
        /// </summary>
        public void Show(IReadOnlyList<RopeState> previous, IReadOnlyList<RopeState> current, float alpha)
        {
            for (int i = 0; i < _lines.Length; i++)
            {
                Show(_lines[i], previous[i], current[i], alpha);
            }
        }

        private void Show(LineRenderer line, in RopeState previous, in RopeState current, float alpha)
        {
            bool visible = current.IsActive;
            if (line.enabled != visible)
            {
                line.enabled = visible;
            }

            if (!visible)
            {
                return;
            }

            // The previous tick's trail is the start of this one's while it is the same shot.
            float fromLength = previous.IsActive && previous.FiredTick == current.FiredTick ? previous.Length : 0f;
            float length = Mathf.Lerp(fromLength, current.Length, alpha);
            int count = RopeZigzag.Draw(current, length, _points);
            line.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                line.SetPosition(i, _points[i]);
            }
        }
    }
}
