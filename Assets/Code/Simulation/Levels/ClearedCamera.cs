using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>
    /// The Cleared camera (docs/level-framework.md, UI flow: Level end): after the clear tick the camera holds, rushes from its Leash
    /// spot down to frame the player in front of them, and the Stars pop up beside the player, then Back to map shows. Times are in
    /// seconds after the clear tick; lengths in metres.
    /// </summary>
    public static class ClearedCamera
    {
        /// <summary>The Leash camera holds still this long, so the last pop reads.</summary>
        public const float HoldSeconds = 0.25f;

        /// <summary>The rush from the Leash spot to the end framing takes this long.</summary>
        public const float RushSeconds = 0.9f;

        /// <summary>When the camera reaches the end framing and the "Level cleared" title appears.</summary>
        public const float FramedAt = HoldSeconds + RushSeconds;

        /// <summary>When the first Star slot starts to appear.</summary>
        public const float StarsAt = FramedAt;

        /// <summary>The gap between one Star slot starting to appear and the next.</summary>
        public const float StarIntervalSeconds = 0.3f;

        /// <summary>How long a Star slot takes to grow from nothing to full size.</summary>
        public const float StarGrowSeconds = 0.2f;

        /// <summary>When Back to map appears and starts working; the end state.</summary>
        public const float BackToMapAt = 2.05f;

        /// <summary>The distance from the player's chest to the camera at the end framing.</summary>
        public const float Distance = 5.5f;

        /// <summary>The height of the player's chest above their feet, the point the camera's distance and the Relief check use.</summary>
        public const float ChestHeight = 1.0f;

        /// <summary>The camera's height above the player's horizon at the end framing, when no Relief is in the way.</summary>
        public const float ElevationDegrees = 20f;

        /// <summary>The step by which the elevation rises while Relief hides the player.</summary>
        public const float ElevationStepDegrees = 5f;

        /// <summary>The highest elevation the Relief check may raise the camera to.</summary>
        public const float MaxElevationDegrees = 60f;

        /// <summary>The rush path never comes closer than this to the ground.</summary>
        public const float MinGroundClearance = 1.0f;

        /// <summary>The width of one Star slot.</summary>
        public const float StarSize = 0.7f;

        /// <summary>The gap between two Star slots.</summary>
        public const float StarGap = 0.2f;

        /// <summary>Landscape: how far to the player's left (screen right) the Star row is centred.</summary>
        public const float LandscapeRowSide = 2.0f;

        /// <summary>Landscape: how high above the player's feet the Star row is centred.</summary>
        public const float LandscapeRowHeight = 1.6f;

        /// <summary>Portrait: how high above the player's feet the Star row is centred, 1.0 m above their head.</summary>
        public const float PortraitRowHeight = 3.0f;

        // Points sampled along a sight line when checking it against the Relief.
        private const int SightSamples = 24;

        // How far a Star slot overshoots its full size while growing: the "back" ease's usual constant, about 10%.
        private const float Overshoot = 1.70158f;

        /// <summary>Ease-out cubic: fast at first, settling softly. 0 at 0, 1 at 1.</summary>
        public static float EaseOutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        /// <summary>
        /// The end framing for a player standing at <paramref name="player"/> with their feet <paramref name="feetHeight"/> above the Planet
        /// radius: the camera in front of them along their facing, Planet up at the top of the screen, raised in 5° steps while the Relief
        /// hides the player's chest or the Star row; the Stars beside the player in landscape, above their head in portrait.
        /// </summary>
        public static ClearedFraming Frame(in TangentFrame player, float feetHeight, float planetRadius, Relief relief, bool portrait)
        {
            Vector3 feet = SphereMath.ToWorld(player.Up, feetHeight, planetRadius);
            Vector3 chest = feet + player.Up * ChestHeight;

            // The camera faces the player, so the player's left is screen right.
            Vector3 rowRight = -player.Right;
            Vector3 rowCentre = portrait
                ? feet + player.Up * PortraitRowHeight
                : feet + player.Up * LandscapeRowHeight + rowRight * LandscapeRowSide;
            Vector3 lookAt = (chest + rowCentre) * 0.5f;

            float elevation = ElevationDegrees;
            Vector3 position = CameraAt(chest, player, elevation);
            while (elevation < MaxElevationDegrees
                && (!IsInSight(position, chest, relief, planetRadius) || !IsInSight(position, rowCentre, relief, planetRadius)))
            {
                elevation = Mathf.Min(elevation + ElevationStepDegrees, MaxElevationDegrees);
                position = CameraAt(chest, player, elevation);
            }

            return new ClearedFraming(new CameraPose(position, lookAt, player.Up), elevation, rowCentre, rowRight);
        }

        /// <summary>
        /// The camera's pose <paramref name="seconds"/> after the clear tick: the Leash pose through the hold, then eased toward the end
        /// framing (ease-out cubic on position, look-at point and screen up), lifted where it would come within 1.0 m of the ground.
        /// </summary>
        public static CameraPose PoseAt(float seconds, in CameraPose leash, in ClearedFraming end, Relief relief, float planetRadius)
        {
            if (seconds <= HoldSeconds)
            {
                return leash;
            }

            float eased = EaseOutCubic((seconds - HoldSeconds) / RushSeconds);
            Vector3 position = Vector3.Lerp(leash.Position, end.Camera.Position, eased);
            Vector3 lookAt = Vector3.Lerp(leash.LookAt, end.Camera.LookAt, eased);
            Vector3 up = Vector3.Slerp(leash.Up, end.Camera.Up, eased).normalized;
            return new CameraPose(AboveGround(position, relief, planetRadius), lookAt, up);
        }

        /// <summary>When Star slot <paramref name="index"/> starts to appear, in seconds after the clear tick.</summary>
        public static float StarStartsAt(int index)
        {
            return StarsAt + index * StarIntervalSeconds;
        }

        /// <summary>
        /// Whether Star slot <paramref name="index"/> starts to appear as the timeline moves from <paramref name="from"/> to
        /// <paramref name="to"/> seconds: the moment its chime plays (#171). True for exactly one step of a timeline that moves forward.
        /// </summary>
        public static bool StarStartsBetween(float from, float to, int index)
        {
            float start = StarStartsAt(index);
            return from < start && to >= start;
        }

        /// <summary>How big Star slot <paramref name="index"/> is <paramref name="seconds"/> after the clear tick, from 0 (not shown) to 1 (full size), overshooting a little while it grows.</summary>
        public static float StarScale(float seconds, int index)
        {
            float t = (seconds - StarStartsAt(index)) / StarGrowSeconds;
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            // Ease-out back: rises past 1 then settles on it.
            float u = t - 1f;
            return 1f + (Overshoot + 1f) * u * u * u + Overshoot * u * u;
        }

        /// <summary>Whether the "Level cleared" title shows <paramref name="seconds"/> after the clear tick.</summary>
        public static bool ShowsTitle(float seconds)
        {
            return seconds >= FramedAt;
        }

        /// <summary>Whether Back to map shows and works <paramref name="seconds"/> after the clear tick.</summary>
        public static bool ShowsBackToMap(float seconds)
        {
            return seconds >= BackToMapAt;
        }

        /// <summary>How far a world point is above the ground under it: negative inside the Planet or a hill.</summary>
        public static float HeightAboveGround(Vector3 point, Relief relief, float planetRadius)
        {
            return point.magnitude - planetRadius - relief.HeightAt(point);
        }

        private static Vector3 CameraAt(Vector3 chest, in TangentFrame player, float elevationDegrees)
        {
            float radians = elevationDegrees * Mathf.Deg2Rad;
            return chest + (player.Forward * Mathf.Cos(radians) + player.Up * Mathf.Sin(radians)) * Distance;
        }

        // Whether the straight line from the eye to the target stays above the ground, the target itself excepted.
        private static bool IsInSight(Vector3 eye, Vector3 target, Relief relief, float planetRadius)
        {
            for (int i = 0; i < SightSamples; i++)
            {
                Vector3 point = Vector3.Lerp(eye, target, i / (float)SightSamples);
                if (HeightAboveGround(point, relief, planetRadius) < 0f)
                {
                    return false;
                }
            }

            return true;
        }

        private static Vector3 AboveGround(Vector3 point, Relief relief, float planetRadius)
        {
            if (point.sqrMagnitude < SphereMath.Epsilon || HeightAboveGround(point, relief, planetRadius) >= MinGroundClearance)
            {
                return point;
            }

            return SphereMath.ToWorld(point, relief.HeightAt(point) + MinGroundClearance, planetRadius);
        }
    }
}
