using Bubbling.Game.Hud;
using Bubbling.Platform.Map;
using Bubbling.Simulation.Levels;
using UnityEngine;

namespace Bubbling.Game.Map
{
    /// <summary>
    /// One Level node on the Planet map: its number and best Stars once open, a lock and grey look with no text while locked. A tap on it
    /// reads like a HUD button. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class MapLevelNode : MonoBehaviour
    {
        [SerializeField] private HudButton _button;
        [SerializeField] private UnityEngine.UI.Graphic _background;
        [SerializeField] private GameObject _lock;

        [Tooltip("The Star slots, left to right; there must be 3.")]
        [SerializeField] private UnityEngine.UI.Graphic[] _stars = new UnityEngine.UI.Graphic[StarRules.MaxStars];

        [SerializeField] private Color _open = new Color(0.45f, 0.8f, 0.35f, 1f);
        [SerializeField] private Color _locked = new Color(0.35f, 0.35f, 0.38f, 1f);
        [SerializeField] private Color _earned = new Color(1f, 0.82f, 0.2f, 1f);
        [SerializeField] private Color _notEarned = new Color(1f, 1f, 1f, 0.25f);

        /// <summary>Shows the node in <paramref name="state"/>, labelled <paramref name="number"/>, with <paramref name="stars"/> of its Star slots lit.</summary>
        public void Show(string number, MapNodeState state, int stars)
        {
            bool locked = state == MapNodeState.Locked;
            _button.Prepare(locked ? string.Empty : number, interactable: !locked);
            _background.color = locked ? _locked : _open;
            _lock.SetActive(locked);
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i].gameObject.SetActive(!locked);
                _stars[i].color = i < stars ? _earned : _notEarned;
            }
        }

        /// <summary>Whether the node was tapped this frame; never while it is locked.</summary>
        public bool ReadPressed()
        {
            return _button.ReadPressed();
        }
    }
}
