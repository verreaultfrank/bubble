using System.Collections.Generic;
using UnityEngine;

namespace Bubbling.Simulation.Players
{
    /// <summary>
    /// What the player's Animator is fed from the Simulation (#137): the walking speed for <c>Speed</c>, the <c>Fire</c> trigger on
    /// RopeFired, and how much game time it advances by, so Pause and slow motion freeze or slow it with the Simulation.
    /// </summary>
    public static class PlayerClips
    {
        /// <summary>Above this walking speed, in m/s, the Animator Controller plays Run instead of Idle (Player.controller, #50).</summary>
        public const float RunAboveSpeed = 0.1f;

        /// <summary>The walking speed to show between two ticks, in m/s: the same blend the views use for the player's position.</summary>
        public static float WalkingSpeed(in PlayerState previous, in PlayerState current, float alpha)
        {
            return Mathf.Lerp(previous.Speed, current.Speed, Mathf.Clamp01(alpha));
        }

        /// <summary>True when the tick's events hold a RopeFired: the tick the Fire clip starts on.</summary>
        public static bool FiredRope(IReadOnlyList<LevelEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == LevelEventType.RopeFired)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The seconds the Animator advances this frame: the game's frame time (already slowed by slow motion), or 0 while the
        /// Simulation does not step, that is while paused or once the attempt is over, so the player holds their pose like every other view.
        /// </summary>
        public static float AnimatorSeconds(float gameFrameSeconds, bool simulationStopped)
        {
            return simulationStopped ? 0f : Mathf.Max(0f, gameFrameSeconds);
        }
    }
}
