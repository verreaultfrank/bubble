using Bubbling.Game.Text;
using UnityEngine;

namespace Bubbling.Game.Hud
{
    /// <summary>The HUD's Lives counter: how many Lives the player has left in this attempt.</summary>
    public sealed class LivesCounter : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Text _label;

        // Every label the attempt can need, built once at setup so play builds no strings.
        private string[] _labels = new string[0];
        private int _shown = -1;

        /// <summary>Builds the labels for 0 to <paramref name="startingLives"/> Lives.</summary>
        public void Prepare(int startingLives)
        {
            _labels = new string[startingLives + 1];
            for (int i = 0; i <= startingLives; i++)
            {
                _labels[i] = string.Format(Strings.Lives, i);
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

        /// <summary>Shows <paramref name="lives"/> Lives left; changes the label only when the count changes.</summary>
        public void Show(int lives)
        {
            if (lives == _shown)
            {
                return;
            }

            _shown = lives;
            _label.text = _labels[Mathf.Clamp(lives, 0, _labels.Length - 1)];
        }
    }
}
