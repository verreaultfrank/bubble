using System.Collections.Generic;
using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using UnityEngine;

namespace Bubbling.Game.Bubbles
{
    /// <summary>
    /// Plays the rubber Bubble's pop and split effects (#51, #147) from the Level scene's one <c>Vfx_BubblePop</c> and one
    /// <c>Vfx_BubbleSplit</c>: pools of world-space particles that never spawn. Each effect moves its pool to the event and emits into it,
    /// so particles already out fly on. The pools never run on Unity's clock: <see cref="Advance"/> moves them by the game's seconds, so
    /// Pause and slow motion freeze or slow them with the Simulation.
    /// </summary>
    public sealed class BubbleEffectsView : MonoBehaviour
    {
        // The children of the effect prefabs, one ParticleSystem each (BubbleKitBuilder.ShardsName, RingName, PuffsName).
        private const string ShardsName = "Shards";
        private const string RingName = "Ring";
        private const string PuffsName = "Puffs";

        [Tooltip("The scene's Vfx_BubblePop instance (children Shards and Ring).")]
        [SerializeField] private Transform _pop;

        [Tooltip("The scene's Vfx_BubbleSplit instance (child Puffs).")]
        [SerializeField] private Transform _split;

        private ParticleSystem _shards;
        private ParticleSystem _ring;
        private ParticleSystem _puffs;

        /// <summary>Caches the particle systems and takes them off Unity's clock, empty.</summary>
        public void Prepare()
        {
            _shards = System(_pop, ShardsName);
            _ring = System(_pop, RingName);
            _puffs = System(_split, PuffsName);
            Clear();
        }

        /// <summary>Plays the effect of every BubblePopped and BubbleSplit in a tick's events, each where its Bubble was.</summary>
        public void Play(IReadOnlyList<LevelEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (!BubbleEffects.TryFor(events[i], out BubbleEffect effect))
                {
                    continue;
                }

                if (effect.Kind == BubbleEffectKind.Pop)
                {
                    Place(_pop, effect);
                    _shards.Emit(effect.Count);
                    _ring.Emit(new ParticleSystem.EmitParams { startSize = effect.Diameter }, BubbleEffects.RingsPerPop);
                }
                else
                {
                    Place(_split, effect);
                    _puffs.Emit(effect.Count);
                }
            }
        }

        /// <summary>Moves every particle on by <paramref name="seconds"/> of game time; 0 holds them still.</summary>
        public void Advance(float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }

            _shards.Simulate(seconds, false, false, false);
            _ring.Simulate(seconds, false, false, false);
            _puffs.Simulate(seconds, false, false, false);
        }

        /// <summary>Removes every particle, for a new attempt.</summary>
        public void Clear()
        {
            Reset(_shards);
            Reset(_ring);
            Reset(_puffs);
        }

        // Simulate leaves a system paused, so it renders but no longer updates by itself; only Advance moves it.
        private static void Reset(ParticleSystem system)
        {
            system.Simulate(0f, false, true, false);
            system.Clear(false);
        }

        private static void Place(Transform pool, in BubbleEffect effect)
        {
            pool.SetPositionAndRotation(effect.Position, effect.Upright);
            pool.localScale = Vector3.one * effect.Diameter;
        }

        private static ParticleSystem System(Transform pool, string child)
        {
            Transform found = pool.Find(child);
            ParticleSystem system = found != null ? found.GetComponent<ParticleSystem>() : null;
            if (system == null)
            {
                Debug.LogError($"BubbleEffectsView: {pool.name} has no {child} particle system", pool);
            }

            return system;
        }
    }
}
