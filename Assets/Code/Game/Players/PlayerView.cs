using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Game.Players
{
    /// <summary>
    /// Shows the player: puts the root at the player's feet, upright and facing along the Simulation's tangent frame, blinks them while
    /// invulnerable, and plays their clips. The Skin's Animator (Player_Default, #50) never runs on its own clock: Animate advances it by
    /// the game's seconds, so Pause and slow motion freeze or slow it with the Simulation (#137).
    /// </summary>
    public sealed class PlayerView : MonoBehaviour
    {
        // Each blink phase lasts this many ticks: 5 blinks a second at 60 Hz.
        private const int BlinkTicks = 6;

        // Player.controller's parameters (#50).
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");
        private static readonly int FireParameter = Animator.StringToHash("Fire");

        private Renderer[] _renderers = new Renderer[0];
        private Animator _animator;
        private bool _visible = true;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                // Disabled, the Animator only moves when Animate calls Update; PlayerView places the root, so no root motion.
                _animator.enabled = false;
                _animator.applyRootMotion = false;
                _animator.Rebind();
                _animator.Update(0f);
            }
        }

        /// <summary>Places the player for a frame, height and Planet radius.</summary>
        public void Show(in TangentFrame frame, float height, float planetRadius)
        {
            transform.SetPositionAndRotation(
                SphereMath.ToWorld(frame.Up, height, planetRadius),
                Quaternion.LookRotation(frame.Forward, frame.Up));
        }

        /// <summary>Back to Idle with no Fire pending, for a new attempt.</summary>
        public void ResetClips()
        {
            if (_animator == null)
            {
                return;
            }

            _animator.Rebind();
            _animator.Update(0f);
        }

        /// <summary>Starts the Fire clip on the next Animate: the Rope was fired.</summary>
        public void Fire()
        {
            if (_animator != null)
            {
                _animator.SetTrigger(FireParameter);
            }
        }

        /// <summary>Sets the walking speed (m/s; Run above PlayerClips.RunAboveSpeed) and advances the clips by <paramref name="seconds"/> of game time; 0 holds the pose.</summary>
        public void Animate(float walkingSpeed, float seconds)
        {
            if (_animator == null || seconds <= 0f)
            {
                return;
            }

            _animator.SetFloat(SpeedParameter, walkingSpeed);
            _animator.Update(seconds);
        }

        /// <summary>Blinks the player while <paramref name="invulnerableTicksLeft"/> is above 0, ending visible; steady otherwise.</summary>
        public void ShowInvulnerable(int invulnerableTicksLeft)
        {
            bool visible = invulnerableTicksLeft <= 0 || (invulnerableTicksLeft / BlinkTicks) % 2 == 0;
            if (visible == _visible)
            {
                return;
            }

            _visible = visible;
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].enabled = visible;
            }
        }
    }
}
