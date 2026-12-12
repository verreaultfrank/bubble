using Bubbling.Simulation.Planets;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class SphereMathTests
    {
        private const float Tolerance = 1e-4f;
        private const float Radius = 20f;

        [Test]
        [Category("PrePush")]
        public void ToWorld_PlacesAPointAtRadiusPlusHeight_AlongItsDirection()
        {
            Vector3 world = SphereMath.ToWorld(Vector3.right, 2f, Radius);

            AssertClose(world, new Vector3(22f, 0f, 0f));
        }

        [Test]
        [Category("PrePush")]
        public void ToWorld_NormalizesTheDirection()
        {
            Vector3 world = SphereMath.ToWorld(new Vector3(0f, 3f, 0f), 0f, Radius);

            AssertClose(world, new Vector3(0f, Radius, 0f));
        }

        [Test]
        [Category("PrePush")]
        public void ProjectOnTangent_RemovesTheComponentAlongUp()
        {
            Vector3 tangent = SphereMath.ProjectOnTangent(new Vector3(1f, 5f, 2f), Vector3.up);

            AssertClose(tangent, new Vector3(1f, 0f, 2f));
        }

        [TestCase(0f, 0f, 1f, 0f, 0f, 1f, 0f)]
        [TestCase(0f, 1f, 0f, 0f, 0f, 1f, 90f)]
        [TestCase(0f, 1f, 0f, 0f, -1f, 0f, 180f)]
        [TestCase(1f, 0f, 0f, 1f, 1f, 0f, 45f)]
        [Category("PrePush")]
        public void ArcDegrees_IsTheAngleAtThePlanetCentre(float ax, float ay, float az, float bx, float by, float bz, float expected)
        {
            float arc = SphereMath.ArcDegrees(new Vector3(ax, ay, az), new Vector3(bx, by, bz));

            Assert.That(arc, Is.EqualTo(expected).Within(1e-3f));
        }

        [TestCase(90f, 0f, 0f, 1f)]
        [TestCase(180f, 0f, -1f, 0f)]
        [TestCase(270f, 0f, 0f, -1f)]
        [TestCase(360f, 0f, 1f, 0f)]
        [Category("PrePush")]
        public void AlongGreatCircle_ReachesThePointAtThatArc_AlongTheHeading(float arcDegrees, float x, float y, float z)
        {
            Vector3 point = SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, arcDegrees);

            AssertClose(point, new Vector3(x, y, z));
        }

        [Test]
        [Category("PrePush")]
        public void AlongGreatCircle_IgnoresTheRadialPartOfTheHeading()
        {
            Vector3 point = SphereMath.AlongGreatCircle(Vector3.up, new Vector3(0f, 4f, 1f), 90f);

            AssertClose(point, Vector3.forward);
        }

        [Test]
        [Category("PrePush")]
        public void TangentFrame_IsOrthonormal_FromAnUnnormalizedUpAndAHintOffTheTangentPlane()
        {
            var frame = TangentFrame.Create(new Vector3(0f, 2f, 0f), new Vector3(0f, 3f, 1f));

            AssertClose(frame.Up, Vector3.up);
            AssertClose(frame.Forward, Vector3.forward);
            AssertClose(frame.Right, Vector3.right);
        }

        [Test]
        [Category("PrePush")]
        public void TangentFrame_StillHasAForward_WhenTheHintIsAlongUp()
        {
            var frame = TangentFrame.Create(Vector3.up, Vector3.up);

            AssertOrthonormal(frame);
        }

        [Test]
        [Category("PrePush")]
        public void Travel_QuarterOfTheCircumferenceForward_ReachesTheHorizon()
        {
            var start = TangentFrame.Create(Vector3.up, Vector3.forward);
            float quarter = Mathf.PI * Radius / 2f;

            TangentFrame end = SphereMath.Travel(start, Vector3.forward * quarter, Radius);

            AssertClose(end.Up, Vector3.forward);
            AssertClose(end.Forward, Vector3.down);
            AssertClose(end.Right, Vector3.right);
        }

        [Test]
        [Category("PrePush")]
        public void Travel_Sideways_KeepsTheFacing()
        {
            var start = TangentFrame.Create(Vector3.up, Vector3.forward);
            float quarter = Mathf.PI * Radius / 2f;

            TangentFrame end = SphereMath.Travel(start, Vector3.right * quarter, Radius);

            AssertClose(end.Up, Vector3.right);
            AssertClose(end.Forward, Vector3.forward);
        }

        [Test]
        [Category("PrePush")]
        public void Travel_WithNoDisplacement_LeavesTheFrameUnchanged()
        {
            var start = TangentFrame.Create(Vector3.up, Vector3.forward);

            TangentFrame end = SphereMath.Travel(start, Vector3.zero, Radius);

            AssertClose(end.Up, start.Up);
            AssertClose(end.Forward, start.Forward);
        }

        [Test]
        [Category("PrePush")]
        public void Travel_IgnoresTheRadialPartOfTheDisplacement()
        {
            var start = TangentFrame.Create(Vector3.up, Vector3.forward);

            TangentFrame end = SphereMath.Travel(start, new Vector3(0f, 7f, 0f), Radius);

            AssertClose(end.Up, Vector3.up);
        }

        [Test]
        [Category("PrePush")]
        public void Travel_InManySmallSteps_FollowsOneGreatCircle_AndComesBackToTheStart()
        {
            var frame = TangentFrame.Create(Vector3.up, new Vector3(1f, 0f, 1f));
            Vector3 circleNormal = frame.Right;
            const int Steps = 1000;
            float stepLength = 2f * Mathf.PI * Radius / Steps;

            for (int i = 0; i < Steps; i++)
            {
                frame = SphereMath.Travel(frame, frame.Forward * stepLength, Radius);
                Assert.That(Vector3.Dot(frame.Up, circleNormal), Is.EqualTo(0f).Within(1e-3f), $"left the great circle at step {i}");
                AssertOrthonormal(frame);
            }

            Assert.That(SphereMath.ArcDegrees(frame.Up, Vector3.up), Is.LessThan(0.1f));
        }

        [Test]
        [Category("PrePush")]
        public void Travel_MovesByArcLengthOverRadius()
        {
            var start = TangentFrame.Create(Vector3.up, Vector3.forward);

            TangentFrame end = SphereMath.Travel(start, Vector3.forward * 1f, Radius);

            Assert.That(SphereMath.ArcDegrees(start.Up, end.Up), Is.EqualTo(Mathf.Rad2Deg / Radius).Within(1e-3f));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.5f, 5f)]
        [TestCase(1f, 10f)]
        [Category("PrePush")]
        public void Interpolate_PlacesTheFrameThatFarAlongTheArcBetweenTwoTicks(float t, float expectedArc)
        {
            var from = TangentFrame.Create(Vector3.up, Vector3.forward);
            TangentFrame to = SphereMath.Travel(from, Vector3.forward * (10f * Mathf.Deg2Rad * Radius), Radius);

            TangentFrame between = SphereMath.Interpolate(from, to, t);

            Assert.That(SphereMath.ArcDegrees(from.Up, between.Up), Is.EqualTo(expectedArc).Within(1e-2f));
            AssertOrthonormal(between);
        }

        [Test]
        [Category("PrePush")]
        public void Leash_LeavesTheAnchor_WhileTheTargetIsInsideTheLeashAngle()
        {
            Vector3 target = SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, 10f);

            Vector3 anchor = SphereMath.Leash(Vector3.up, target, 18f);

            AssertClose(anchor, Vector3.up);
        }

        [Test]
        [Category("PrePush")]
        public void Leash_PullsTheAnchor_ToTheLeashAngle_AlongTheGreatCircleToTheTarget()
        {
            Vector3 target = SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, 30f);

            Vector3 anchor = SphereMath.Leash(Vector3.up, target, 18f);

            Assert.That(SphereMath.ArcDegrees(anchor, target), Is.EqualTo(18f).Within(1e-2f));
            AssertClose(anchor, SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, 12f));
        }

        private static void AssertOrthonormal(TangentFrame frame)
        {
            Assert.That(frame.Up.magnitude, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(frame.Forward.magnitude, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(frame.Right.magnitude, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(Vector3.Dot(frame.Up, frame.Forward), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(Vector3.Dot(frame.Up, frame.Right), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(Vector3.Dot(frame.Forward, frame.Right), Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void HeadingToward_PointsAlongTheSurface_TowardTheTarget()
        {
            Vector3 heading = SphereMath.HeadingToward(Vector3.up, new Vector3(0f, 1f, 1f));

            AssertClose(heading, Vector3.forward);
        }

        [Test]
        [Category("PrePush")]
        public void HeadingToward_PointsTowardATargetBehindTheHorizon()
        {
            Vector3 heading = SphereMath.HeadingToward(Vector3.up, new Vector3(1f, -1f, 0f));

            AssertClose(heading, Vector3.right);
        }

        [Test]
        [Category("PrePush")]
        public void HeadingToward_IsZero_ForTheSamePoint()
        {
            AssertClose(SphereMath.HeadingToward(Vector3.up, Vector3.up * 3f), Vector3.zero);
        }

        [Test]
        [Category("PrePush")]
        public void IsAboveHorizon_IsTrue_ForAPointOnTheNearSide()
        {
            Assert.That(SphereMath.IsAboveHorizon(new Vector3(0f, 21f, 0f), new Vector3(0f, 60f, 0f), Radius), Is.True);
        }

        [Test]
        [Category("PrePush")]
        public void IsAboveHorizon_IsFalse_ForAPointOnTheFarSide()
        {
            Assert.That(SphereMath.IsAboveHorizon(new Vector3(0f, -21f, 0f), new Vector3(0f, 60f, 0f), Radius), Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void IsAboveHorizon_IsFalse_JustPastTheHorizon_AndTrue_JustBeforeIt()
        {
            // From 60 up on a radius 20 Planet, a point 0.01 above the surface drops behind it at acos(20 / 60) + acos(20 / 20.01),
            // about 72.3 degrees from the top.
            Vector3 eye = new Vector3(0f, 60f, 0f);
            Vector3 before = SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, 68f) * (Radius + 0.01f);
            Vector3 past = SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, 76f) * (Radius + 0.01f);

            Assert.That(SphereMath.IsAboveHorizon(before, eye, Radius), Is.True);
            Assert.That(SphereMath.IsAboveHorizon(past, eye, Radius), Is.False);
        }

        private static void AssertClose(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(Tolerance), $"expected {expected:F4}, got {actual:F4}");
        }
    }
}
