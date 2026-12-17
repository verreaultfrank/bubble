using Bubbling.Game.Text;
using UnityEngine;

namespace Bubbling.Game.Hud
{
    /// <summary>The HUD's remaining-Bubbles counter: how many Bubbles are on the Planet now.</summary>
    public sealed class BubbleCounter : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Text _label;

        // Every label the attempt can need, built once at setup so play builds no strings.
        private string[] _labels = new string[0];
        private int _shown = -1;

        /// <summary>Builds the labels for 0 to <paramref name="maxBubbles"/> Bubbles.</summary>
        public void Prepare(int maxBubbles)
        {
            _labels = new string[maxBubbles + 1];
            for (int i = 0; i <= maxBubbles; i++)
            {
                _labels[i] = string.Format(Strings.BubblesRemaining, i);
            }

            _shown = -1;
        }

        /// <summary>Shows or hides the counter; it hides when the Level is cleared.</summary>
        public void SetVisible(bool visible)
        {
            if (_label.gameObject.activeSelf != visible)
            {
                _label.gameObject.SetActive(visible);
            }
        }

        /// <summary>Shows <paramref name="remaining"/> Bubbles left; changes the label only when the count changes.</summary>
        public void Show(int remaining)
        {
            if (remaining == _shown)
            {
                return;
            }

            _shown = remaining;
            _label.text = _labels[Mathf.Clamp(remaining, 0, _labels.Length - 1)];
        }
    }
}
