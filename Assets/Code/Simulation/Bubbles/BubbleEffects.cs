using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>Which of the two pooled Bubble effects a Level event plays (#51, #147).</summary>
    public enum BubbleEffectKind
    {
        /// <summary><c>Vfx_BubblePop</c>: shards and one ring, on every BubblePopped.</summary>
        Pop,

        /// <summary><c>Vfx_BubbleSplit</c>: puffs, on every BubbleSplit (sizes 2 to 4).</summary>
        Split,
    }

    /// <summary>One play of a Bubble effect: where its pool goes, how it is turned and scaled, and how many particles it emits.</summary>
    public readonly struct BubbleEffect
    {
        public BubbleEffect(BubbleEffectKind kind, Vector3 position, Quaternion upright, float diameter, int count)
        {
            Kind = kind;
            Position = position;
            Upright = upright;
            Diameter = diameter;
            Count = count;
        }

        /// <summary>The effect to play.</summary>
        public BubbleEffectKind Kind { get; }

        /// <summary>The popped Bubble's centre in world space.</summary>
        public Vector3 Position { get; }

        /// <summary>The pool's rotation: its up points away from the Planet centre.</summary>
        public Quaternion Upright { get; }

        /// <summary>The popped Bubble's diameter in metres: the pool's uniform scale, and the ring's start size.</summary>
        public float Diameter { get; }

        /// <summary>Shards for a Pop, puffs for a Split; a Pop also always emits one ring.</summary>
        public int Count { get; }
    }

    /// <summary>
    /// The emit contract of the rubber Bubble's effects (#51, <c>tools/blender/README.md</c>): what a view plays for a Level event. The
    /// numbers are copied from <c>BubbleKitBuilder</c>, which gameplay code may not reference (ADR 0008).
    /// </summary>
    public static class BubbleEffects
    {
        /// <summary>Rings a pop emits, whatever the size.</summary>
        public const int RingsPerPop = 1;

        /// <summary>Rubber shards a pop throws: 6, 8, 10 and 12 for sizes 1 to 4.</summary>
        public static int ShardsFor(BubbleSize size)
        {
            switch (size)
            {
                case BubbleSize.Small:
                    return 6;
                case BubbleSize.Medium:
                    return 8;
                case BubbleSize.Large:
                    return 10;
                default:
                    return 12;
            }
        }

        /// <summary>Puffs a split leaves: 5, 6 and 8 for sizes 2 to 4; a size-1 Bubble never splits.</summary>
        public static int PuffsFor(BubbleSize size)
        {
            switch (size)
            {
                case BubbleSize.Small:
                    return 0;
                case BubbleSize.Medium:
                    return 5;
                case BubbleSize.Large:
                    return 6;
                default:
                    return 8;
            }
        }

        /// <summary>A Bubble's diameter in metres.</summary>
        public static float Diameter(BubbleSize size)
        {
            return 2f * BubbleRadii.For(size);
        }

        /// <summary>A rotation whose up points away from the Planet centre at <paramref name="position"/>.</summary>
        public static Quaternion Upright(Vector3 position)
        {
            if (position.sqrMagnitude < 1e-12f)
            {
                return Quaternion.identity;
            }

            return Quaternion.FromToRotation(Vector3.up, position.normalized);
        }

        /// <summary>The effect a Level event plays: one for BubblePopped and BubbleSplit (sizes 2 to 4), none for any other event.</summary>
        public static bool TryFor(in LevelEvent levelEvent, out BubbleEffect effect)
        {
            BubbleSize size = levelEvent.Size;
            if (levelEvent.Type == LevelEventType.BubblePopped)
            {
                effect = new BubbleEffect(BubbleEffectKind.Pop, levelEvent.Position, Upright(levelEvent.Position), Diameter(size), ShardsFor(size));
                return true;
            }

            if (levelEvent.Type == LevelEventType.BubbleSplit && PuffsFor(size) > 0)
            {
                effect = new BubbleEffect(BubbleEffectKind.Split, levelEvent.Position, Upright(levelEvent.Position), Diameter(size), PuffsFor(size));
                return true;
            }

            effect = default;
            return false;
        }

        /// <summary>
        /// The seconds the effects advance this frame: the game's frame time (already slowed by slow motion), or 0 while paused. Unlike
        /// the Simulation they keep playing once the attempt is over, so the last pop finishes behind the Level cleared screen.
        /// </summary>
        public static float Seconds(float gameFrameSeconds, bool paused)
        {
            return paused ? 0f : Mathf.Max(0f, gameFrameSeconds);
        }
    }
}
