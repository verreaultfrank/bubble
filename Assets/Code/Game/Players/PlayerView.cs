using System.Collections.Generic;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using UnityEngine;

namespace Bubbling.Game.Players
{
    /// <summary>
    /// Shows the player: puts the root at the player's feet, upright and facing along the Simulation's tangent frame, blinks them with the
    /// Toon shader's flash while invulnerable (#147), and plays their clips. The Skin's Animator (Player_Default, #50) never runs on its own clock: Animate advances it by
    /// the game's seconds, so Pause and slow motion freeze or slow it with the Simulation (#137).
    /// </summary>
    public sealed class PlayerView : MonoBehaviour
    {
        // Player.controller's parameters (#50).
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");
        private static readonly int FireParameter = Animator.StringToHash("Fire");

        // The Toon shader's flash: lerps the lit colour to _FlashColor (Bubbling/Toon, #51).
        private static readonly int FlashAmountProperty = Shader.PropertyToID("_FlashAmount");

        private Renderer[] _renderers = new Renderer[0];
        private Material[] _flashMaterials = new Material[0];
        private Animator _animator;
        private float _flashAmount;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _flashMaterials = CopyFlashMaterials(_renderers);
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

        /// <summary>Blinks the player with the flash while <paramref name="invulnerableTicksLeft"/> is above 0, ending normal; steady otherwise.</summary>
        public void ShowInvulnerable(int invulnerableTicksLeft)
        {
            float flash = PlayerBlink.FlashFor(invulnerableTicksLeft);
            if (flash == _flashAmount)
            {
                return;
            }

            _flashAmount = flash;
            for (int i = 0; i < _flashMaterials.Length; i++)
            {
                _flashMaterials[i].SetFloat(FlashAmountProperty, flash);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _flashMaterials.Length; i++)
            {
                Destroy(_flashMaterials[i]);
            }
        }

        // Gives the renderers one copy of each flashing material they share (the Skin's), so the blink never changes the asset.
        private static Material[] CopyFlashMaterials(Renderer[] renderers)
        {
            var sources = new List<Material>();
            var copies = new List<Material>();
            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] materials = renderers[r].sharedMaterials;
                bool changed = false;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material source = materials[m];
                    if (source == null || !source.HasProperty(FlashAmountProperty))
                    {
                        continue;
                    }

                    int index = sources.IndexOf(source);
                    if (index < 0)
                    {
                        index = sources.Count;
                        sources.Add(source);
                        var copy = new Material(source) { name = source.name + " (blink)" };
                        copy.SetFloat(FlashAmountProperty, 0f);
                        copies.Add(copy);
                    }

                    materials[m] = copies[index];
                    changed = true;
                }

                if (changed)
                {
                    renderers[r].sharedMaterials = materials;
                }
            }

            return copies.ToArray();
        }
    }
}
