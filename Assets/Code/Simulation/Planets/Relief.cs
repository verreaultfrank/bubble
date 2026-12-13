using System.Collections.Generic;
using Bubbling.Simulation.Levels;
using UnityEngine;

namespace Bubbling.Simulation.Planets
{
    /// <summary>
    /// A Planet's height function: the sum of its Relief features (ADR 0005). The surface at a direction is the Planet radius plus
    /// <see cref="HeightAt"/>. Built once from a LevelDefinition; read-only afterwards.
    /// </summary>
    public sealed class Relief
    {
        /// <summary>A crater's rim rises this share of its depth.</summary>
        public const float CraterRimShare = 0.25f;

        /// <summary>A crater's rim is a ring at the crater's radius, this share of the radius wide either side.</summary>
        public const float CraterRimWidthShare = 1f / 3f;

        private readonly Piece[] _pieces;

        /// <summary>Builds the height function of features placed from a player start on a Planet of the given radius.</summary>
        public Relief(IReadOnlyList<ReliefFeature> features, in TangentFrame start, float planetRadius)
        {
            _pieces = new Piece[features.Count];
            for (int i = 0; i < features.Count; i++)
            {
                _pieces[i] = new Piece(features[i], start, planetRadius);
            }
        }

        /// <summary>No Relief: the surface is the Planet radius everywhere.</summary>
        public static Relief Flat { get; } = new Relief(System.Array.Empty<ReliefFeature>(), TangentFrame.Create(Vector3.up, Vector3.forward), 1f);

        /// <summary>The Relief of a Level, placed from its player start.</summary>
        public static Relief For(LevelDefinition definition)
        {
            return new Relief(definition.ReliefFeatures, PlayerStart.Frame, PlanetRadii.For(definition.PlanetRadiusStep));
        }

        /// <summary>The height of the surface above the Planet radius at a direction from the centre, in metres; negative in valleys and craters.</summary>
        public float HeightAt(Vector3 direction)
        {
            Vector3 unit = direction.normalized;
            float height = 0f;
            for (int i = 0; i < _pieces.Length; i++)
            {
                height += _pieces[i].HeightAt(unit);
            }

            return height;
        }

        /// <summary>Whether a direction lies on a blocking feature: inside its outline, where it shapes the ground.</summary>
        public bool IsBlockingAt(Vector3 direction)
        {
            Vector3 unit = direction.normalized;
            for (int i = 0; i < _pieces.Length; i++)
            {
                if (_pieces[i].Blocking && _pieces[i].Covers(unit))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a point at a height above the Planet radius is inside blocking Relief: on a blocking feature and below the surface.</summary>
        public bool IsInsideBlocking(Vector3 direction, float height)
        {
            return height < HeightAt(direction) && IsBlockingAt(direction);
        }

        // (1 - t²)³: a soft rounded top and a long, gentle foot that meets the ground with no crease (slope and curvature both zero) at t = 1.
        private static float Bump(float t)
        {
            float a = t * t;
            if (a >= 1f)
            {
                return 0f;
            }

            float b = 1f - a;
            return b * b * b;
        }

        // A feature in the Planet's frame, with its sizes as angles at the centre.
        private readonly struct Piece
        {
            private readonly ReliefShape _shape;
            private readonly Vector3 _centre;
            private readonly Vector3 _along;
            private readonly float _halfLength;
            private readonly float _radius;
            private readonly float _height;
            private readonly float _cosReach;

            public Piece(in ReliefFeature feature, in TangentFrame start, float planetRadius)
            {
                _shape = feature.Shape;
                Blocking = feature.Blocking;
                _height = feature.Height;
                _radius = Mathf.Max(feature.Radius, 1e-3f) / planetRadius;
                bool isBand = feature.Shape == ReliefShape.Ridge || feature.Shape == ReliefShape.Valley;
                _halfLength = isBand ? 0.5f * feature.Length / planetRadius : 0f;

                // Placed as a Bubble spawn is: out along the bearing's great circle, then turned by the heading.
                Vector3 bearing = Quaternion.AngleAxis(feature.BearingDegrees, start.Up) * start.Forward;
                TangentFrame frame = TangentFrame.Create(start.Up, bearing);
                frame = SphereMath.Travel(frame, frame.Forward * (feature.ArcDegrees * Mathf.Deg2Rad * planetRadius), planetRadius);
                frame = frame.Facing(Quaternion.AngleAxis(feature.HeadingDegrees, frame.Up) * frame.Forward);
                _centre = frame.Up;
                _along = frame.Forward;

                float extent = feature.Shape == ReliefShape.Crater ? _radius * (1f + CraterRimWidthShare) : _radius;
                _cosReach = Mathf.Cos(Mathf.Min(Mathf.PI, extent + _halfLength));
            }

            public bool Blocking { get; }

            public bool Covers(Vector3 unit)
            {
                if (Vector3.Dot(unit, _centre) < _cosReach)
                {
                    return false;
                }

                float t = Distance(unit) / _radius;
                return _shape == ReliefShape.Crater ? t < 1f + CraterRimWidthShare : t < 1f;
            }

            public float HeightAt(Vector3 unit)
            {
                if (Vector3.Dot(unit, _centre) < _cosReach)
                {
                    return 0f;
                }

                float t = Distance(unit) / _radius;
                switch (_shape)
                {
                    case ReliefShape.Hill:
                    case ReliefShape.Ridge:
                        return _height * Bump(t);
                    case ReliefShape.Valley:
                        return -_height * Bump(t);
                    default:
                        return (-_height * Bump(t)) + (CraterRimShare * _height * Bump((t - 1f) / CraterRimWidthShare));
                }
            }

            // The angle from a direction to the feature's centre, or for a ridge or valley to the nearest point of its arc.
            private float Distance(Vector3 unit)
            {
                Vector3 nearest = _centre;
                if (_halfLength > 0f)
                {
                    float angle = Mathf.Clamp(Mathf.Atan2(Vector3.Dot(unit, _along), Vector3.Dot(unit, _centre)), -_halfLength, _halfLength);
                    nearest = (_centre * Mathf.Cos(angle)) + (_along * Mathf.Sin(angle));
                }

                return Mathf.Atan2(Vector3.Cross(unit, nearest).magnitude, Vector3.Dot(unit, nearest));
            }
        }
    }
}
