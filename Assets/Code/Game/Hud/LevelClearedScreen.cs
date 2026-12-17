using Bubbling.Game.Audio;
using Bubbling.Game.Text;
using Bubbling.Simulation.Levels;
using UnityEngine;
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace Bubbling.Game.Hud
{
    /// <summary>
    /// The Level cleared end state, played by the Cleared camera's timeline (docs/level-framework.md, UI flow: Level end): the title at the
    /// top of the screen once the camera is framed, the attempt's 1 to 3 Stars (earned ones lit, the rest dim) popping up one at a time
    /// beside the player, and last the Back to map button; Space and Enter also press it. A tap, Space or Enter before then skips to the
    /// end state without pressing Back to map. Each lit Star chimes as it starts to appear; a skip plays no chime. The Star slots are HUD images pinned each frame over their spot in the world, sized as
    /// 0.7 m across there. Nothing of it shows during play. Placeholder look until the UI art lands.
    /// </summary>
    public sealed class LevelClearedScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private UnityEngine.UI.Text _title;
        [SerializeField] private HudButton _backToMap;

        [Tooltip("The Star slots, left to right; there must be 3.")]
        [SerializeField] private UnityEngine.UI.Graphic[] _stars = new UnityEngine.UI.Graphic[StarRules.MaxStars];

        [Tooltip("Colour of an earned Star.")]
        [SerializeField] private Color _earned = new Color(1f, 0.82f, 0.2f, 1f);

        [Tooltip("Colour of a Star slot not earned.")]
        [SerializeField] private Color _notEarned = new Color(1f, 1f, 1f, 0.25f);

        private AudioService _audio;
        private ClearedFraming _framing;
        private int _lit;
        private int _skippedOnFrame = -1;

        /// <summary>Seconds since the clear tick, as far as the timeline goes; jumps to the end state on a skip.</summary>
        public float Seconds { get; private set; }

        /// <summary>Hidden, with its title and button label from the Strings table; the Star chimes play through <paramref name="audio"/>.</summary>
        public void Prepare(AudioService audio)
        {
            _audio = audio;
            _title.text = Strings.LevelCleared;
            _backToMap.Prepare(Strings.BackToMap);

            // The world shows through: the Cleared camera's swoop to the player is the screen now, not a dimmed backdrop.
            if (_root.TryGetComponent(out UnityEngine.UI.Graphic backdrop))
            {
                backdrop.enabled = false;
            }

            _root.SetActive(false);
        }

        /// <summary>Starts the timeline on the clear tick with <paramref name="stars"/> of the Star slots lit, the row placed by <paramref name="framing"/>.</summary>
        public void Show(int stars, in ClearedFraming framing)
        {
            _framing = framing;
            _lit = stars;
            Seconds = 0f;
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i].color = i < stars ? _earned : _notEarned;
            }

            _root.SetActive(true);
            ShowTimeline();
        }

        /// <summary>Moves the timeline on by <paramref name="seconds"/> of game time.</summary>
        public void Advance(float seconds)
        {
            if (!_root.activeSelf)
            {
                return;
            }

            float from = Seconds;
            Seconds = Mathf.Min(Seconds + Mathf.Max(0f, seconds), ClearedCamera.BackToMapAt);
            for (int i = 0; i < _lit && i < _stars.Length; i++)
            {
                if (_audio != null && ClearedCamera.StarStartsBetween(from, Seconds, i))
                {
                    _audio.PlayStarChime(i);
                }
            }

            ShowTimeline();
        }

        /// <summary>Pins each Star slot over its spot in the world as <paramref name="view"/> sees it this frame; call after the camera moved.</summary>
        public void PlaceStars(Camera view)
        {
            if (!_root.activeSelf || view == null)
            {
                return;
            }

            for (int i = 0; i < _stars.Length; i++)
            {
                var rect = (RectTransform)_stars[i].transform;
                Vector3 world = _framing.StarAt(i);
                Vector3 screen = view.WorldToScreenPoint(world);
                float scale = ClearedCamera.StarScale(Seconds, i);
                if (screen.z <= 0f || scale <= 0f)
                {
                    rect.localScale = Vector3.zero;
                    continue;
                }

                // The HUD Canvas is Screen Space - Overlay, so a RectTransform's position is in screen pixels.
                rect.position = new Vector3(screen.x, screen.y, 0f);
                float pixelsPerMetre = view.pixelHeight / (2f * screen.z * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad));
                float slotPixels = rect.rect.width * rect.lossyScale.x / Mathf.Max(rect.localScale.x, 1e-4f);
                float fullScale = slotPixels > 0f ? ClearedCamera.StarSize * pixelsPerMetre / slotPixels : 1f;
                rect.localScale = Vector3.one * (fullScale * scale);
            }
        }

        /// <summary>
        /// Whether the Back to map button was pressed this frame. False while the screen is hidden and before the end state; a tap, Space
        /// or Enter before the end state skips to it instead, and that press never also counts as Back to map.
        /// </summary>
        public bool ReadBackToMap()
        {
            if (!_root.activeSelf)
            {
                return false;
            }

            if (!ClearedCamera.ShowsBackToMap(Seconds))
            {
                if (SkipPressed())
                {
                    Seconds = ClearedCamera.BackToMapAt;
                    _skippedOnFrame = Time.frameCount;
                    ShowTimeline();
                }

                return false;
            }

            if (_skippedOnFrame == Time.frameCount)
            {
                return false;
            }

            Keyboard keyboard = Keyboard.current;
            return _backToMap.ReadPressed() || (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame));
        }

        private void ShowTimeline()
        {
            SetActive(_title.gameObject, ClearedCamera.ShowsTitle(Seconds));
            _backToMap.SetVisible(ClearedCamera.ShowsBackToMap(Seconds));
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }

        private static bool SkipPressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            {
                return true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                return true;
            }

            var touches = EnhancedTouch.Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].began)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
