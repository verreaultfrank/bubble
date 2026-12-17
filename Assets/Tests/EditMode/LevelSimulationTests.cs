using Bubbling.Simulation;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class LevelSimulationTests
    {
        private const float Tolerance = 1e-3f;

        private LevelDefinition _definition;

        [SetUp]
        public void SetUp()
        {
            _definition = MakeDefinition(PlanetRadiusStep.Medium);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
        }

        [TestCase(PlanetRadiusStep.Small, 6f)]
        [TestCase(PlanetRadiusStep.Medium, 10f)]
        [TestCase(PlanetRadiusStep.Large, 15f)]
        [Category("PrePush")]
        public void Planet_HasTheRadiusOfItsRadiusStep(PlanetRadiusStep step, float expectedRadius)
        {
            LevelDefinition definition = MakeDefinition(step);

            var simulation = new LevelSimulation(definition);

            Assert.That(simulation.PlanetRadius, Is.EqualTo(expectedRadius));
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void Player_StartsStill_OnTopOfThePlanet_FacingForward()
        {
            var simulation = new LevelSimulation(_definition);

            Assert.That(simulation.Player.Speed, Is.EqualTo(0f));
            AssertClose(simulation.Player.Frame.Up, Vector3.up);
            AssertClose(simulation.Player.Frame.Forward, Vector3.forward);
            AssertClose(simulation.Player.WorldPosition(simulation.PlanetRadius), new Vector3(0f, PlanetRadii.Medium, 0f));
        }

        [Test]
        [Category("PrePush")]
        public void Step_CountsTicks_AndKeepsThePreviousPlayerState()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, Vector3.forward, 10);
            PlayerState before = simulation.Player;

            simulation.Step(new TickInput(Vector3.forward));

            Assert.That(simulation.ElapsedTicks, Is.EqualTo(11));
            Assert.That(simulation.PreviousPlayer.Speed, Is.EqualTo(before.Speed));
            AssertClose(simulation.PreviousPlayer.Frame.Up, before.Frame.Up);
        }

        [Test]
        [Category("PrePush")]
        public void Player_ReachesTopSpeed_AfterAcceleratingForTopSpeedOverAccelerationSeconds()
        {
            var simulation = new LevelSimulation(_definition);
            PlayerTuning tuning = PlayerTuning.Default;
            int ticks = Mathf.CeilToInt(tuning.TopSpeed / tuning.Acceleration * SimulationClock.TicksPerSecond);

            Walk(simulation, Vector3.forward, ticks - 1);
            Assert.That(simulation.Player.Speed, Is.LessThan(tuning.TopSpeed));

            Walk(simulation, Vector3.forward, 1);
            Assert.That(simulation.Player.Speed, Is.EqualTo(tuning.TopSpeed).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void Player_SlowsToAStop_WhenTheStickIsReleased()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, Vector3.forward, 60);
            PlayerTuning tuning = PlayerTuning.Default;
            int ticks = Mathf.CeilToInt(tuning.TopSpeed / tuning.Deceleration * SimulationClock.TicksPerSecond);

            Walk(simulation, Vector3.zero, ticks);

            Assert.That(simulation.Player.Speed, Is.EqualTo(0f));
            AssertClose(simulation.Player.Frame.Forward, simulation.PreviousPlayer.Frame.Forward);
        }

        [Test]
        [Category("PrePush")]
        public void Player_WalksSlower_WithAHalfPushedStick()
        {
            var simulation = new LevelSimulation(_definition);

            Walk(simulation, Vector3.forward * 0.5f, 120);

            Assert.That(simulation.Player.Speed, Is.EqualTo(PlayerTuning.Default.TopSpeed * 0.5f).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void Player_NeverWalksFasterThanTopSpeed_WhenTheStickIsOverPushed()
        {
            var simulation = new LevelSimulation(_definition);

            Walk(simulation, Vector3.forward * 3f, 120);

            Assert.That(simulation.Player.Speed, Is.EqualTo(PlayerTuning.Default.TopSpeed).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void Player_WalksAlongTheSurfacePartOfTheMove_AtTheSpeedOfItsLength()
        {
            var simulation = new LevelSimulation(_definition);

            Walk(simulation, new Vector3(0.6f, 0.8f, 0f), 1);

            AssertClose(simulation.Player.Frame.Forward, SphereMath.ProjectOnTangent(Vector3.right, simulation.Player.Frame.Up).normalized);
            Assert.That(Vector3.Dot(simulation.Player.Frame.Up, Vector3.right), Is.GreaterThan(0f));
            for (int tick = 0; tick < 120; tick++)
            {
                TangentFrame frame = simulation.Player.Frame;
                simulation.Step(new TickInput(frame.Forward * 0.6f + frame.Up * 0.8f));
            }

            Assert.That(simulation.Player.Speed, Is.EqualTo(PlayerTuning.Default.TopSpeed).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void Player_WalkingStraight_FollowsAGreatCircle_AndCoversSpeedTimesTime()
        {
            var simulation = new LevelSimulation(_definition);
            Vector3 circleNormal = simulation.Player.Frame.Right;
            float distance = 0f;

            for (int tick = 0; tick < 600; tick++)
            {
                // Keep pushing along the facing, which turns with the Planet: walking straight ahead.
                simulation.Step(new TickInput(simulation.Player.Frame.Forward));
                distance += simulation.Player.Speed * SimulationClock.SecondsPerTick;
                Assert.That(Vector3.Dot(simulation.Player.Frame.Up, circleNormal), Is.EqualTo(0f).Within(Tolerance), $"left the great circle at tick {tick}");
            }

            float arcDegrees = distance / simulation.PlanetRadius * Mathf.Rad2Deg;
            Vector3 expected = SphereMath.AlongGreatCircle(Vector3.up, Vector3.forward, arcDegrees);
            AssertClose(simulation.Player.Frame.Up, expected);
        }

        [Test]
        [Category("PrePush")]
        public void Player_WalkingAFixedWorldDirection_StillStaysOnTheSurface()
        {
            var simulation = new LevelSimulation(_definition);

            Walk(simulation, new Vector3(1f, 0f, 1f), 300);

            Assert.That(simulation.Player.Frame.Up.magnitude, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(simulation.Player.WorldPosition(simulation.PlanetRadius).magnitude, Is.EqualTo(simulation.PlanetRadius).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void Player_FacesTheNewDirection_OnTheSameTick_WhenTheStickTurns()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, Vector3.forward, 30);

            simulation.Step(new TickInput(simulation.Player.Frame.Right));

            Vector3 turnedTo = SphereMath.ProjectOnTangent(simulation.PreviousPlayer.Frame.Right, simulation.Player.Frame.Up).normalized;
            AssertClose(simulation.Player.Frame.Forward, turnedTo);
        }

        [Test]
        [Category("PrePush")]
        public void Player_KeepsFullSpeed_ThroughAGentleTurn()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, Vector3.forward, 60);
            PlayerState before = simulation.Player;

            simulation.Step(new TickInput(Turned(before.Frame, PlayerTuning.Default.SharpTurnDegrees - 5f)));

            Assert.That(simulation.Player.Speed, Is.EqualTo(PlayerTuning.Default.TopSpeed).Within(Tolerance));
        }

        [TestCase(60f)]
        [TestCase(45f)]
        [Category("PrePush")]
        public void Player_LosesMomentum_ByTheCosineOfASharpTurn(float turnDegrees)
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, Vector3.forward, 60);
            PlayerState before = simulation.Player;
            PlayerTuning tuning = PlayerTuning.Default;

            simulation.Step(new TickInput(Turned(before.Frame, turnDegrees)));

            float expected = tuning.TopSpeed * Mathf.Cos(turnDegrees * Mathf.Deg2Rad) + tuning.Acceleration * SimulationClock.SecondsPerTick;
            Assert.That(simulation.Player.Speed, Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        [Category("PrePush")]
        public void Player_StopsDead_OnAReversal_ThenWalksBack()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, Vector3.forward, 60);
            Vector3 back = -simulation.Player.Frame.Forward;

            simulation.Step(new TickInput(back));

            Assert.That(simulation.Player.Speed, Is.EqualTo(PlayerTuning.Default.Acceleration * SimulationClock.SecondsPerTick).Within(Tolerance));
            AssertClose(simulation.Player.Frame.Forward, SphereMath.ProjectOnTangent(back, simulation.Player.Frame.Up).normalized);
        }

        [Test]
        [Category("PrePush")]
        public void Player_NeverLeavesTheGround()
        {
            var simulation = new LevelSimulation(_definition);

            for (int tick = 0; tick < 300; tick++)
            {
                Vector3 move = tick % 40 < 20 ? Vector3.forward : Vector3.back;
                simulation.Step(new TickInput(move));
                Assert.That(simulation.Player.Height, Is.EqualTo(0f));
            }
        }

        [Test]
        [Category("PrePush")]
        public void Simulation_RepeatsExactly_ForTheSameInput()
        {
            var first = new LevelSimulation(_definition);
            var second = new LevelSimulation(_definition);

            for (int tick = 0; tick < 200; tick++)
            {
                var input = new TickInput(new Vector3(Mathf.Sin(tick * 0.1f), 0f, Mathf.Cos(tick * 0.05f)));
                first.Step(input);
                second.Step(input);
            }

            Assert.That(second.Player.Frame.Up, Is.EqualTo(first.Player.Frame.Up));
            Assert.That(second.Player.Speed, Is.EqualTo(first.Player.Speed));
        }

        private static Vector3 Turned(TangentFrame frame, float degrees)
        {
            return Quaternion.AngleAxis(degrees, frame.Up) * frame.Forward;
        }

        private static void Walk(LevelSimulation simulation, Vector3 move, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                simulation.Step(new TickInput(move));
            }
        }

        private static LevelDefinition MakeDefinition(PlanetRadiusStep step)
        {
            var definition = ScriptableObject.CreateInstance<LevelDefinition>();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_planetRadiusStep").enumValueIndex = (int)step;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static void AssertClose(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(Tolerance), $"expected {expected:F4}, got {actual:F4}");
        }
    }
}
