using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Game.Hud
{
    /// <summary>
    /// The HUD's edge arrow: when no Bubble is on screen, an arrow at the screen's edge points along the Planet's surface toward the Bubble
    /// nearest the player. Hidden while any Bubble is on screen. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class EdgeArrow : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private RectTransform _area;
        [SerializeField] private RectTransform _arrow;
        [SerializeField] private float _inset = 64f;

        private bool _shown = true;

        /// <summary>Hides the arrow.</summary>
        public void Hide()
        {
            SetShown(false);
        }

        /// <summary>Shows the arrow toward the nearest Bubble if none is on screen, or hides it.</summary>
        public void Show(LevelSimulation simulation)
        {
            if (simulation.BubblesRemaining == 0 || AnyOnScreen(simulation))
            {
                SetShown(false);
                return;
            }

            BubbleState nearest = simulation.Bubbles[NearestBubble.Index(simulation.Player.Frame.Up, simulation.Bubbles)];

            // The screen's centre looks straight down at the camera's spot, so the surface heading from there maps onto the screen's axes.
            Transform view = _camera.transform;
            Vector3 heading = SphereMath.HeadingToward(view.position, nearest.Frame.Up);
            var direction = new Vector2(Vector3.Dot(heading, view.right), Vector3.Dot(heading, view.up));
            if (direction.sqrMagnitude < SphereMath.Epsilon)
            {
                // Straight through the Planet: every way is as short, so point up.
                direction = Vector2.up;
            }

            direction.Normalize();
            Vector2 half = _area.rect.size * 0.5f - new Vector2(_inset, _inset);
            float reach = Mathf.Min(
                Mathf.Abs(direction.x) > 1e-5f ? half.x / Mathf.Abs(direction.x) : float.MaxValue,
                Mathf.Abs(direction.y) > 1e-5f ? half.y / Mathf.Abs(direction.y) : float.MaxValue);

            _arrow.anchoredPosition = direction * reach;

            // The arrow sprite points up.
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            SetShown(true);
        }

        // On screen: inside the camera's view and not hidden behind the Planet.
        private bool AnyOnScreen(LevelSimulation simulation)
        {
            Vector3 eye = _camera.transform.position;
            for (int i = 0; i < simulation.Bubbles.Count; i++)
            {
                Vector3 centre = simulation.Bubbles[i].Centre(simulation.PlanetRadius);
                Vector3 viewport = _camera.WorldToViewportPoint(centre);
                bool inView = viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
                if (inView && SphereMath.IsAboveHorizon(centre, eye, simulation.PlanetRadius))
                {
                    return true;
                }
            }

            return false;
        }

        private void SetShown(bool shown)
        {
            if (_shown == shown)
            {
                return;
            }

            _shown = shown;
            _arrow.gameObject.SetActive(shown);
        }
    }
}
