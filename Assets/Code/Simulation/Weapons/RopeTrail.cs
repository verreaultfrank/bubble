using UnityEngine;

namespace Bubbling.Simulation.Weapons
{
    /// <summary>
    /// The points a Rope's tip has passed through since it was fired, the fire point first, and the trail length up to each. Allocated once
    /// per attempt and refilled by every shot; a point never moves once laid down, so an earlier RopeState of the same shot reads a prefix.
    /// </summary>
    public sealed class RopeTrail
    {
        private readonly Vector3[] _points;
        private readonly float[] _lengths;

        /// <summary>Creates an empty trail that holds up to <paramref name="capacity"/> points.</summary>
        public RopeTrail(int capacity)
        {
            _points = new Vector3[capacity];
            _lengths = new float[capacity];
        }

        /// <summary>How many points the current shot has laid down.</summary>
        public int Count { get; private set; }

        /// <summary>The most points the trail holds.</summary>
        public int Capacity => _points.Length;

        /// <summary>Whether no more points fit.</summary>
        public bool IsFull => Count == _points.Length;

        /// <summary>The point at <paramref name="index"/>, 0 being the fire point.</summary>
        public Vector3 Point(int index)
        {
            return _points[index];
        }

        /// <summary>The trail length from the fire point to the point at <paramref name="index"/>, in metres.</summary>
        public float LengthAt(int index)
        {
            return _lengths[index];
        }

        /// <summary>Starts a new shot at the fire point, forgetting the last one.</summary>
        public void Restart(Vector3 firePoint)
        {
            _points[0] = firePoint;
            _lengths[0] = 0f;
            Count = 1;
        }

        /// <summary>Lays down the tip's next position and returns the trail's new length.</summary>
        public float Add(Vector3 tip)
        {
            float length = _lengths[Count - 1] + Vector3.Distance(_points[Count - 1], tip);
            _points[Count] = tip;
            _lengths[Count] = length;
            Count++;
            return length;
        }
    }
}
