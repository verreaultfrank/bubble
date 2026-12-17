using UnityEngine;

namespace Bubbling.Simulation.Levels
{
    /// <summary>The Cleared camera's end framing: the camera's pose in front of the player and the row of Stars beside them.</summary>
    public readonly struct ClearedFraming
    {
        /// <summary>A framing with the camera at <paramref name="camera"/>, <paramref name="elevationDegrees"/> above the player's horizon, and the Star row centred on <paramref name="starRowCentre"/> running along <paramref name="starRowRight"/>.</summary>
        public ClearedFraming(in CameraPose camera, float elevationDegrees, Vector3 starRowCentre, Vector3 starRowRight)
        {
            Camera = camera;
            ElevationDegrees = elevationDegrees;
            StarRowCentre = starRowCentre;
            StarRowRight = starRowRight;
        }

        /// <summary>The camera's pose at the end of the rush.</summary>
        public CameraPose Camera { get; }

        /// <summary>The camera's height above the player's horizon, in degrees: 20° unless Relief was in the way.</summary>
        public float ElevationDegrees { get; }

        /// <summary>The world centre of the row of Stars.</summary>
        public Vector3 StarRowCentre { get; }

        /// <summary>The unit direction from the row's first Star to its last: screen right.</summary>
        public Vector3 StarRowRight { get; }

        /// <summary>The world centre of Star slot <paramref name="index"/>, 0 to 2 from screen left to screen right.</summary>
        public Vector3 StarAt(int index)
        {
            float step = ClearedCamera.StarSize + ClearedCamera.StarGap;
            return StarRowCentre + StarRowRight * (step * (index - (StarRules.MaxStars - 1) * 0.5f));
        }
    }
}
