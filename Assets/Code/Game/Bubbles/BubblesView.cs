using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Game.Bubbles
{
    /// <summary>Shows every Bubble of the Simulation from a pool of BubbleViews, filled once at setup from a template.</summary>
    public sealed class BubblesView : MonoBehaviour
    {
        [SerializeField] private BubbleView _template;

        private BubbleView[] _pool = new BubbleView[0];

        /// <summary>Fills the pool with enough views for the most Bubbles the attempt can have at once.</summary>
        public void Prepare(int count)
        {
            _template.SetVisible(false);
            _pool = new BubbleView[count];
            for (int i = 0; i < count; i++)
            {
                _pool[i] = Instantiate(_template, transform);
            }
        }

        /// <summary>Draws the Bubbles a fraction <paramref name="alpha"/> of the way from the previous tick to the latest.</summary>
        public void Show(LevelSimulation simulation, float alpha)
        {
            int count = Mathf.Min(simulation.Bubbles.Count, _pool.Length);
            for (int i = 0; i < count; i++)
            {
                BubbleState previous = simulation.PreviousBubbles[i];
                BubbleState current = simulation.Bubbles[i];
                TangentFrame frame = SphereMath.Interpolate(previous.Frame, current.Frame, alpha);
                float ground = simulation.Relief.HeightAt(frame.Up);
                _pool[i].Show(frame, Mathf.Lerp(previous.Height, current.Height, alpha), simulation.Relief, ground, current.Radius, simulation.PlanetRadius);
            }

            for (int i = count; i < _pool.Length; i++)
            {
                _pool[i].SetVisible(false);
            }
        }
    }
}
