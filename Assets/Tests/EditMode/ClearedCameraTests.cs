using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    /// <summary>The Cleared camera's path, end framing and timeline (#168, docs/level-framework.md, UI flow: Level end).</summary>
    public class ClearedCameraTests
    {
        private const float Tolerance = 1e-3f;

        // The Leash camera's height in the Level scenes: 2.5 Planet radii plus 10 m.
        private static CameraPose LeashPose(Vector3 anchor, float planetRadius)
        {
            TangentFrame frame = TangentFrame.Create(anchor, Vector3.forward);
            return new CameraPose(frame.Up * (planetRadius * 2.5f + 10f), Vector3.zero, frame.Forward);
        }

        private static readonly PlanetRadiusStep[] AllRadii = { PlanetRadiusStep.Small, PlanetRadiusStep.Medium, PlanetRadiusStep.Large };

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_EndFraming_IsInFrontOfThePlayer_5Point5MetresFromTheirChest_20DegreesUp([ValueSource(nameof(AllRadii))] PlanetRadiusStep step)
        {
            float radius = PlanetRadii.For(step);
            TangentFrame player = PlayerStart.Frame;
            ClearedFraming framing = ClearedCamera.Frame(player, 0f, radius, Relief.Flat, false);

            Vector3 chest = SphereMath.ToWorld(player.Up, ClearedCamera.ChestHeight, radius);
            Vector3 toCamera = framing.Camera.Position - chest;
            Assert.That(toCamera.magnitude, Is.EqualTo(ClearedCamera.Distance).Within(Tolerance));
            Assert.That(Vector3.Dot(toCamera.normalized, player.Forward), Is.GreaterThan(0f), "the camera is in front of the player, so they face the screen");
            float elevation = Mathf.Asin(Vector3.Dot(toCamera.normalized, player.Up)) * Mathf.Rad2Deg;
            Assert.That(elevation, Is.EqualTo(ClearedCamera.ElevationDegrees).Within(Tolerance));
            Assert.That(framing.ElevationDegrees, Is.EqualTo(ClearedCamera.ElevationDegrees));
            Assert.That(Vector3.Dot(framing.Camera.Up, player.Up), Is.EqualTo(1f).Within(Tolerance), "Planet up is at the top of the screen");
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_Landscape_PutsTheStarsAtThePlayersLeft_AndLooksMidwayBetweenThemAndTheChest()
        {
            float radius = PlanetRadii.Medium;
            TangentFrame player = PlayerStart.Frame;
            ClearedFraming framing = ClearedCamera.Frame(player, 0f, radius, Relief.Flat, false);

            Vector3 feet = SphereMath.ToWorld(player.Up, 0f, radius);
            Vector3 expectedRow = feet + player.Up * 1.6f - player.Right * 2.0f;
            Assert.That(Vector3.Distance(framing.StarRowCentre, expectedRow), Is.LessThan(Tolerance));
            Vector3 chest = feet + player.Up * ClearedCamera.ChestHeight;
            Assert.That(Vector3.Distance(framing.Camera.LookAt, (chest + expectedRow) * 0.5f), Is.LessThan(Tolerance));

            // Seen from the camera, the player's left is screen right, and the row runs left to right with 0.9 m between Star centres.
            Vector3 cameraRight = Vector3.Cross(framing.Camera.Up, framing.Camera.LookAt - framing.Camera.Position).normalized;
            Assert.That(Vector3.Dot(framing.StarRowCentre - chest, cameraRight), Is.GreaterThan(0f));
            Assert.That(Vector3.Distance(framing.StarAt(0), framing.StarAt(2)), Is.EqualTo(2f * (ClearedCamera.StarSize + ClearedCamera.StarGap)).Within(Tolerance));
            Assert.That(Vector3.Dot(framing.StarAt(2) - framing.StarAt(0), cameraRight), Is.GreaterThan(0f));
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_Portrait_PutsTheStars1MetreAboveThePlayersHead()
        {
            float radius = PlanetRadii.Medium;
            TangentFrame player = PlayerStart.Frame;
            ClearedFraming framing = ClearedCamera.Frame(player, 0f, radius, Relief.Flat, true);

            Vector3 feet = SphereMath.ToWorld(player.Up, 0f, radius);
            Assert.That(Vector3.Distance(framing.StarRowCentre, feet + player.Up * 3.0f), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(framing.Camera.LookAt, feet + player.Up * 2.0f), Is.LessThan(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_HoldsTheLeashView_ThenReachesTheEndFramingAt1Point15Seconds()
        {
            float radius = PlanetRadii.Medium;
            CameraPose leash = LeashPose(PlayerStart.Frame.Up, radius);
            ClearedFraming framing = ClearedCamera.Frame(PlayerStart.Frame, 0f, radius, Relief.Flat, false);

            CameraPose held = ClearedCamera.PoseAt(ClearedCamera.HoldSeconds, leash, framing, Relief.Flat, radius);
            Assert.That(held.Position, Is.EqualTo(leash.Position));
            Assert.That(held.LookAt, Is.EqualTo(leash.LookAt));

            CameraPose framed = ClearedCamera.PoseAt(1.15f, leash, framing, Relief.Flat, radius);
            Assert.That(Vector3.Distance(framed.Position, framing.Camera.Position), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(framed.LookAt, framing.Camera.LookAt), Is.LessThan(Tolerance));
            Assert.That(Vector3.Dot(framed.Up, framing.Camera.Up), Is.EqualTo(1f).Within(Tolerance));

            CameraPose later = ClearedCamera.PoseAt(10f, leash, framing, Relief.Flat, radius);
            Assert.That(Vector3.Distance(later.Position, framing.Camera.Position), Is.LessThan(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_Rush_IsEasedOut_FastAtFirstThenSettling()
        {
            Assert.That(ClearedCamera.EaseOutCubic(0f), Is.EqualTo(0f));
            Assert.That(ClearedCamera.EaseOutCubic(1f), Is.EqualTo(1f));
            Assert.That(ClearedCamera.EaseOutCubic(0.5f), Is.EqualTo(0.875f).Within(Tolerance));

            float previous = 0f;
            float previousStep = float.MaxValue;
            for (int i = 1; i <= 10; i++)
            {
                float value = ClearedCamera.EaseOutCubic(i / 10f);
                float step = value - previous;
                Assert.That(step, Is.GreaterThan(0f));
                Assert.That(step, Is.LessThan(previousStep));
                previous = value;
                previousStep = step;
            }
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_Rush_NeverPassesThroughThePlanet_OrComesWithin1MetreOfTheGround([ValueSource(nameof(AllRadii))] PlanetRadiusStep step)
        {
            float radius = PlanetRadii.For(step);

            // The Leash camera can trail the player by up to its 18° leash angle, on any side of them.
            TangentFrame player = PlayerStart.Frame;
            for (int side = 0; side < 8; side++)
            {
                Vector3 heading = Quaternion.AngleAxis(side * 45f, player.Up) * player.Forward;
                CameraPose leash = LeashPose(SphereMath.AlongGreatCircle(player.Up, heading, 18f), radius);
                ClearedFraming framing = ClearedCamera.Frame(player, 0f, radius, Relief.Flat, false);
                for (int frame = 0; frame <= 120; frame++)
                {
                    CameraPose pose = ClearedCamera.PoseAt(frame / 60f, leash, framing, Relief.Flat, radius);
                    Assert.That(ClearedCamera.HeightAboveGround(pose.Position, Relief.Flat, radius), Is.GreaterThanOrEqualTo(ClearedCamera.MinGroundClearance - Tolerance),
                        $"side {side}, frame {frame}");
                }
            }
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_RisesAboveAHillInFront_UntilThePlayerAndStarsAreInSight()
        {
            float radius = PlanetRadii.Medium;
            TangentFrame player = PlayerStart.Frame;

            // A 3 m hill 3 m in front of the player, right where the 20° sight line runs.
            float arc = 3f / radius * Mathf.Rad2Deg;
            var relief = new Relief(new[] { new ReliefFeature(ReliefShape.Hill, arc, 0f, 0f, 0f, 2.5f, 3f, false) }, player, radius);
            ClearedFraming framing = ClearedCamera.Frame(player, relief.HeightAt(player.Up), radius, relief, false);

            Assert.That(framing.ElevationDegrees, Is.GreaterThan(ClearedCamera.ElevationDegrees));
            Assert.That(framing.ElevationDegrees, Is.LessThanOrEqualTo(ClearedCamera.MaxElevationDegrees));
            Assert.That((framing.ElevationDegrees - ClearedCamera.ElevationDegrees) % ClearedCamera.ElevationStepDegrees, Is.EqualTo(0f).Within(Tolerance));

            Vector3 chest = SphereMath.ToWorld(player.Up, relief.HeightAt(player.Up) + ClearedCamera.ChestHeight, radius);
            AssertInSight(framing.Camera.Position, chest, relief, radius);
            AssertInSight(framing.Camera.Position, framing.StarRowCentre, relief, radius);
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_StarSlots_GrowOneAtATime_WithASmallOvershoot()
        {
            for (int i = 0; i < StarRules.MaxStars; i++)
            {
                float start = 1.15f + 0.3f * i;
                Assert.That(ClearedCamera.StarScale(start - 0.001f, i), Is.EqualTo(0f), $"slot {i} not yet shown");
                Assert.That(ClearedCamera.StarScale(start + 0.2f, i), Is.EqualTo(1f).Within(Tolerance), $"slot {i} full size");
                Assert.That(ClearedCamera.StarScale(ClearedCamera.BackToMapAt, i), Is.EqualTo(1f), $"slot {i} at the end state");

                float peak = 0f;
                for (int frame = 1; frame < 12; frame++)
                {
                    peak = Mathf.Max(peak, ClearedCamera.StarScale(start + frame / 60f, i));
                }

                Assert.That(peak, Is.GreaterThan(1f).And.LessThan(1.2f), $"slot {i} overshoots a little");
            }

            Assert.That(ClearedCamera.StarScale(1.4f, 1), Is.EqualTo(0f), "the second slot waits 0.3 s after the first");
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_EachStarSlotStarts_InExactlyOneFrameOfTheTimeline_AndASkipStartsNone()
        {
            for (int i = 0; i < StarRules.MaxStars; i++)
            {
                Assert.That(ClearedCamera.StarStartsAt(i), Is.EqualTo(1.15f + 0.3f * i).Within(Tolerance));

                int starts = 0;
                float seconds = 0f;
                while (seconds < ClearedCamera.BackToMapAt)
                {
                    float next = Mathf.Min(seconds + 1f / 60f, ClearedCamera.BackToMapAt);
                    if (ClearedCamera.StarStartsBetween(seconds, next, i))
                    {
                        starts++;
                        Assert.That(ClearedCamera.StarScale(seconds, i), Is.EqualTo(0f), $"slot {i} chimes on the frame it starts to appear");
                        Assert.That(ClearedCamera.StarScale(next + 1e-4f, i), Is.GreaterThan(0f));
                    }

                    seconds = next;
                }

                Assert.That(starts, Is.EqualTo(1), $"slot {i} starts once, so its chime plays once");

                // A skip jumps Seconds straight to the end state; the steps after it never cross a start.
                Assert.That(ClearedCamera.StarStartsBetween(ClearedCamera.BackToMapAt, ClearedCamera.BackToMapAt, i), Is.False);
            }
        }

        [Test]
        [Category("PrePush")]
        public void ClearedCamera_TitleShowsAt1Point15Seconds_AndBackToMapAt2Point05Seconds()
        {
            Assert.That(ClearedCamera.ShowsTitle(1.14f), Is.False);
            Assert.That(ClearedCamera.ShowsTitle(1.15f), Is.True);
            Assert.That(ClearedCamera.ShowsBackToMap(2.04f), Is.False);
            Assert.That(ClearedCamera.ShowsBackToMap(2.05f), Is.True);
        }

        private static void AssertInSight(Vector3 eye, Vector3 target, Relief relief, float radius)
        {
            for (int i = 0; i < 50; i++)
            {
                Vector3 point = Vector3.Lerp(eye, target, i / 50f);
                Assert.That(ClearedCamera.HeightAboveGround(point, relief, radius), Is.GreaterThanOrEqualTo(0f), $"sight line blocked at {i / 50f:0.00}");
            }
        }
    }
}
