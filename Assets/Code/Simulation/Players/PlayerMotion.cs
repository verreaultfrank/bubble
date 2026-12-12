using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Players
{
    /// <summary>One tick of walking: instant turning, sharp turns cost momentum, no jump (prototype #9). The feet follow the Relief.</summary>
    public static class PlayerMotion
    {
        /// <summary>The player one tick later, given the move input in world space (length 0 to 1).</summary>
        public static PlayerState Step(in PlayerState player, Vector3 move, in PlayerTuning tuning, Relief relief, float planetRadius)
        {
            TangentFrame frame = player.Frame;
            float speed = player.Speed;

            // The input's length sets the speed; only its direction is laid onto the surface.
            float push = Mathf.Min(move.magnitude, 1f);
            Vector3 tangentMove = SphereMath.ProjectOnTangent(move, frame.Up);
            float targetSpeed = 0f;
            if (push > 0f && tangentMove.sqrMagnitude > SphereMath.Epsilon)
            {
                Vector3 newFacing = tangentMove.normalized;
                float turn = Vector3.Angle(frame.Forward, newFacing);
                if (turn > tuning.SharpTurnDegrees)
                {
                    speed *= Mathf.Max(0f, Mathf.Cos(turn * Mathf.Deg2Rad));
                }

                frame = frame.Facing(newFacing);
                targetSpeed = push * tuning.TopSpeed;
            }

            float rate = targetSpeed > speed ? tuning.Acceleration : tuning.Deceleration;
            speed = Mathf.MoveTowards(speed, targetSpeed, rate * SimulationClock.SecondsPerTick);

            frame = SphereMath.Travel(frame, frame.Forward * (speed * SimulationClock.SecondsPerTick), planetRadius);
            return new PlayerState(frame, speed, relief.HeightAt(frame.Up));
        }
    }
}
