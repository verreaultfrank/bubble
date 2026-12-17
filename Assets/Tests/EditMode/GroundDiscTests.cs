using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class GroundDiscTests
    {
        private const float PlanetRadius = 20f;

        // The largest Bubble shadow: a Giant Bubble's 3.2 m radius at the 1.1 ground scale.
        private const float DiscRadius = 3.5f;

        // The Bubble shadow floats this high above its disc (BubbleView); deeper than this and part of it is hidden.
        private const float Lift = 0.03f;

        [Test]
        [Category("PrePush")]
        public void GroundDisc_LiesOnTheSurface_FacingUp_OnFlatGround()
        {
            TangentFrame frame = TangentFrame.Create(new Vector3(0.3f, 0.9f, -0.2f), Vector3.forward);

            GroundDisc disc = GroundDisc.Fit(Relief.Flat, frame, DiscRadius, PlanetRadius);

            Assert.That(disc.Height, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(Vector3.Angle(disc.Up, frame.Up), Is.LessThan(0.01f));
        }

        [Test]
        [Category("PrePush")]
        public void GroundDisc_TiltsDownhill_OnASlope()
        {
            // Halfway down the near side of a hill ahead: the ground rises toward the hill, along forward.
            Relief relief = Make(Feature(ReliefShape.Hill, 30f, 8f, 0.6f));
            TangentFrame frame = At(30f, -4f);

            GroundDisc disc = GroundDisc.Fit(relief, frame, DiscRadius, PlanetRadius);

            Assert.That(Vector3.Dot(disc.Up, frame.Forward), Is.LessThan(-0.01f), "leans away from the uphill side");
        }

        [TestCase(ReliefShape.Valley, 0f, TestName = "GroundDisc_StaysAboveTheGround_InTheBottomOfAValley")]
        [TestCase(ReliefShape.Valley, -3f, TestName = "GroundDisc_StaysAboveTheGround_OnTheSideOfAValley")]
        [TestCase(ReliefShape.Ridge, 0f, TestName = "GroundDisc_StaysAboveTheGround_OnTheCrestOfARidge")]
        [TestCase(ReliefShape.Ridge, 3f, TestName = "GroundDisc_StaysAboveTheGround_OnTheSideOfARidge")]
        [TestCase(ReliefShape.Crater, 0f, TestName = "GroundDisc_StaysAboveTheGround_InTheBottomOfACrater")]
        [TestCase(ReliefShape.Crater, -2.5f, TestName = "GroundDisc_StaysAboveTheGround_OnTheWallOfACrater")]
        [TestCase(ReliefShape.Crater, -5f, TestName = "GroundDisc_StaysAboveTheGround_OnTheRimOfACrater")]
        [TestCase(ReliefShape.Hill, 0f, TestName = "GroundDisc_StaysAboveTheGround_OnTopOfAHill")]
        [Category("PrePush")]
        public void GroundDisc_StaysAboveTheGround(ReliefShape shape, float metres)
        {
            // Steeper than any Grass Level or ReliefTest feature: 0.6 m over a 5 m radius.
            Relief relief = Make(Feature(shape, 30f, 5f, 0.6f));
            TangentFrame frame = At(30f, metres);

            GroundDisc disc = GroundDisc.Fit(relief, frame, DiscRadius, PlanetRadius);

            float slopeForward = -Vector3.Dot(disc.Up, frame.Forward) / Vector3.Dot(disc.Up, frame.Up);
            float slopeRight = -Vector3.Dot(disc.Up, frame.Right) / Vector3.Dot(disc.Up, frame.Up);
            float deepest = float.MinValue;
            for (int ring = 0; ring <= 6; ring++)
            {
                float r = DiscRadius * ring / 6f;
                for (int step = 0; step < 72; step++)
                {
                    float angle = step * 5f * Mathf.Deg2Rad;
                    float x = r * Mathf.Cos(angle);
                    float y = r * Mathf.Sin(angle);
                    Vector3 point = (frame.Up * PlanetRadius) + (x * frame.Forward) + (y * frame.Right);
                    float below = relief.HeightAt(point) - (disc.Height + (slopeForward * x) + (slopeRight * y));
                    deepest = Mathf.Max(deepest, below);
                }
            }

            Assert.That(deepest, Is.LessThan(Lift * 0.5f), "no part of the disc sinks into the ground");
            // Raised no higher than the ground under it needs: some sampled point of the disc touches the ground. A flat disc wider
            // than a dip must still bridge it (a 3.5 m Giant shadow over a 5 m-radius valley sits about 0.5 m above its floor).
            Assert.That(deepest, Is.GreaterThan(-0.02f), "and it rests on the ground, not floating above it");
        }

        private static Relief Make(params ReliefFeature[] features)
        {
            return new Relief(features, PlayerStart.Frame, PlanetRadius);
        }

        // A feature on the bearing line ahead of the player start; ridges and valleys run across it.
        private static ReliefFeature Feature(ReliefShape shape, float arcDegrees, float radius, float height)
        {
            bool isBand = shape == ReliefShape.Ridge || shape == ReliefShape.Valley;
            return new ReliefFeature(shape, arcDegrees, 0f, isBand ? 90f : 0f, isBand ? 20f : 0f, radius, height, false);
        }

        // A frame on the bearing line, an arc from the player start plus metres along the surface, facing along it.
        private static TangentFrame At(float arcDegrees, float metres)
        {
            Vector3 up = SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, arcDegrees + (metres / PlanetRadius * Mathf.Rad2Deg));
            return TangentFrame.Create(up, Vector3.forward);
        }
    }
}
