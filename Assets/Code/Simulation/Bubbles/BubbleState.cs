using Bubbling.Simulation.Planets;
using UnityEngine;

namespace Bubbling.Simulation.Bubbles
{
    /// <summary>One Bubble at one tick: its kind and size, where it is and travels on the Planet, and its bounce.</summary>
    public readonly struct BubbleState
    {
        /// <summary>Creates a Bubble state.</summary>
        public BubbleState(BubbleKindTuning kind, BubbleSize size, TangentFrame frame, float height, float verticalSpeed, float travelSpeed)
        {
            Kind = kind;
            Size = size;
            Frame = frame;
            Height = height;
            VerticalSpeed = verticalSpeed;
            TravelSpeed = travelSpeed;
        }

        /// <summary>The Bubble kind's tuning, which sets its apex and bounce gravity.</summary>
        public BubbleKindTuning Kind { get; }

        /// <summary>The Bubble size, which sets its radius.</summary>
        public BubbleSize Size { get; }

        /// <summary>The spot under the Bubble (Up) and its travel direction (Forward).</summary>
        public TangentFrame Frame { get; }

        /// <summary>Height of the Bubble's lowest point above the Planet radius, in metres; the Relief under it is at Relief.HeightAt(Frame.Up).</summary>
        public float Height { get; }

        /// <summary>Upward speed of the bounce, in m/s; negative while falling.</summary>
        public float VerticalSpeed { get; }

        /// <summary>Travel speed along its great circle, measured along the surface, in m/s.</summary>
        public float TravelSpeed { get; }

        /// <summary>The Bubble's radius in metres.</summary>
        public float Radius => BubbleRadii.For(Size);

        /// <summary>The world position of the Bubble's centre.</summary>
        public Vector3 Centre(float planetRadius)
        {
            return SphereMath.ToWorld(Frame.Up, Height + Radius, planetRadius);
        }
    }
}
