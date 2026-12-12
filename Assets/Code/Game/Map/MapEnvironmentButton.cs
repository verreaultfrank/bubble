using Bubbling.Game.Hud;
using UnityEngine;

namespace Bubbling.Game.Map
{
    /// <summary>
    /// One Environment's Planet in the Planet map's row of six: its colour while open, grey with a lock while locked, and a ring while it is
    /// the one shown. Any of them can be tapped to look at its Levels. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class MapEnvironmentButton : MonoBehaviour
    {
        [SerializeField] private HudButton _button;
        [SerializeField] private UnityEngine.UI.Graphic _planet;
        [SerializeField] private GameObject _lock;
        [SerializeField] private GameObject _selected;
        [SerializeField] private Color _locked = new Color(0.35f, 0.35f, 0.38f, 1f);

        /// <summary>Shows the Planet in <paramref name="color"/>, or locked; and whether it is the Environment shown.</summary>
        public void Show(Color color, bool unlocked, bool selected)
        {
            _button.Prepare(string.Empty);
            _planet.color = unlocked ? color : _locked;
            _lock.SetActive(!unlocked);
            _selected.SetActive(selected);
        }

        /// <summary>Whether the Planet was tapped this frame.</summary>
        public bool ReadPressed()
        {
            return _button.ReadPressed();
        }
    }
}
