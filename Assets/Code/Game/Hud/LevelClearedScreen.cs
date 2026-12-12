using Bubbling.Game.Text;
using UnityEngine;

namespace Bubbling.Game.Hud
{
    /// <summary>The screen shown when the last Bubble is popped. Placeholder look until the end screen lands with Stars (#40).</summary>
    public sealed class LevelClearedScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private UnityEngine.UI.Text _title;

        /// <summary>Hidden, with its title from the Strings table.</summary>
        public void Prepare()
        {
            _title.text = Strings.LevelCleared;
            _root.SetActive(false);
        }

        /// <summary>Shows the screen over the Level.</summary>
        public void Show()
        {
            _root.SetActive(true);
        }
    }
}
