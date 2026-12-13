using System.Collections.Generic;
using Bubbling.Simulation;
using Bubbling.Simulation.Dev;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Players;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    /// <summary>What the player's Animator is fed from the Simulation (#137), and the Animator Controller contract it relies on (#50).</summary>
    public class PlayerClipsTests
    {
        public const string PlayerPrefabPath = "Assets/Art/Characters/Player/Player_Default.prefab";
        private const string ControllerPath = "Assets/Art/Characters/Player/Player.controller";

        private LevelDefinition _definition;

        [SetUp]
        public void SetUp()
        {
            _definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
        }

        [Test]
        [Category("PrePush")]
        public void Player_StandingStill_PlaysIdle()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, Vector3.zero, 30);

            Assert.That(WalkingSpeed(simulation), Is.LessThanOrEqualTo(PlayerClips.RunAboveSpeed));
        }

        [Test]
        [Category("PrePush")]
        public void Player_Walking_PlaysRun()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, simulation.Player.Frame.Forward, 30);

            Assert.That(WalkingSpeed(simulation), Is.GreaterThan(PlayerClips.RunAboveSpeed));
        }

        [Test]
        [Category("PrePush")]
        public void Player_LettingGoOfTheStick_ReturnsToIdle()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, simulation.Player.Frame.Forward, 30);
            Walk(simulation, Vector3.zero, 60);

            Assert.That(WalkingSpeed(simulation), Is.LessThanOrEqualTo(PlayerClips.RunAboveSpeed));
        }

        [Test]
        [Category("PrePush")]
        public void WalkingSpeed_BlendsBetweenTicks_LikeThePlayersPosition()
        {
            var simulation = new LevelSimulation(_definition);
            Walk(simulation, simulation.Player.Frame.Forward, 5);
            float previous = simulation.PreviousPlayer.Speed;
            float current = simulation.Player.Speed;

            Assert.That(current, Is.GreaterThan(previous), "still speeding up after 5 ticks");
            Assert.That(PlayerClips.WalkingSpeed(simulation.PreviousPlayer, simulation.Player, 0f), Is.EqualTo(previous));
            Assert.That(PlayerClips.WalkingSpeed(simulation.PreviousPlayer, simulation.Player, 1f), Is.EqualTo(current));
            Assert.That(PlayerClips.WalkingSpeed(simulation.PreviousPlayer, simulation.Player, 0.5f), Is.EqualTo((previous + current) / 2f).Within(1e-5f));
        }

        [Test]
        [Category("PrePush")]
        public void FiringTheRope_SetsFire_OnlyOnTheTickItFires()
        {
            var simulation = new LevelSimulation(_definition);
            simulation.Step(new TickInput(Vector3.zero, false));
            Assert.That(PlayerClips.FiredRope(simulation.Events), Is.False);

            simulation.Step(new TickInput(Vector3.zero, true));
            Assert.That(PlayerClips.FiredRope(simulation.Events), Is.True);

            simulation.Step(new TickInput(Vector3.zero, true));
            Assert.That(PlayerClips.FiredRope(simulation.Events), Is.False, "a press while the Rope is out fires nothing");
        }

        [Test]
        [Category("PrePush")]
        public void Animator_HoldsStill_WhilePausedOrOnceTheAttemptIsOver()
        {
            Assert.That(PlayerClips.AnimatorSeconds(1f / 60f, true), Is.EqualTo(0f));
            Assert.That(PlayerClips.AnimatorSeconds(1f / 60f, false), Is.EqualTo(1f / 60f));
            Assert.That(PlayerClips.AnimatorSeconds(-1f, false), Is.EqualTo(0f));
        }

        [Test]
        [Category("PrePush")]
        public void Animator_SlowsDown_WithSlowMotion()
        {
            var slowMotion = new DevSlowMotion();
            slowMotion.Next();

            Assert.That(PlayerClips.AnimatorSeconds(slowMotion.FrameSeconds(0.02f), false), Is.EqualTo(0.01f).Within(1e-6f));
        }

        [Test]
        [Category("PrePush")]
        public void PlayerController_HasSpeedAndFire_AndRunsAboveRunAboveSpeed()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null, ControllerPath);

            var parameters = new Dictionary<string, AnimatorControllerParameterType>();
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                parameters[parameter.name] = parameter.type;
            }

            Assert.That(parameters.TryGetValue("Speed", out AnimatorControllerParameterType speed) ? speed : (AnimatorControllerParameterType?)null,
                Is.EqualTo(AnimatorControllerParameterType.Float), "Speed float");
            Assert.That(parameters.TryGetValue("Fire", out AnimatorControllerParameterType fire) ? fire : (AnimatorControllerParameterType?)null,
                Is.EqualTo(AnimatorControllerParameterType.Trigger), "Fire trigger");

            bool runsAbove = false;
            foreach (ChildAnimatorState state in controller.layers[0].stateMachine.states)
            {
                foreach (AnimatorStateTransition transition in state.state.transitions)
                {
                    if (transition.destinationState == null || transition.destinationState.name != "Run")
                    {
                        continue;
                    }

                    foreach (AnimatorCondition condition in transition.conditions)
                    {
                        if (condition.parameter == "Speed" && condition.mode == AnimatorConditionMode.Greater)
                        {
                            Assert.That(condition.threshold, Is.EqualTo(PlayerClips.RunAboveSpeed).Within(1e-5f), "PlayerClips.RunAboveSpeed must match Player.controller");
                            runsAbove = true;
                        }
                    }
                }
            }

            Assert.That(runsAbove, Is.True, "no transition into Run on Speed > threshold");
        }

        [Test]
        [Category("PrePush")]
        public void PlayerDefault_DrivenByHand_RunsWhenSpeedIsAboveTheThreshold_AndHoldsWhenNotAdvanced()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null, PlayerPrefabPath);
            GameObject player = Object.Instantiate(prefab);
            try
            {
                Animator animator = player.GetComponentInChildren<Animator>();
                Assert.That(animator, Is.Not.Null);

                // PlayerView drives it this way: never on its own clock, only by Update with the game's seconds.
                animator.enabled = false;
                animator.Rebind();
                animator.Update(0f);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True, "starts in Idle");

                animator.SetFloat("Speed", 3f);
                animator.Update(0f);
                animator.Update(1f);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), Is.True, "runs above the threshold");

                float time = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                animator.Update(0f);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.EqualTo(time), "0 seconds holds the pose");
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        private static void Walk(LevelSimulation simulation, Vector3 move, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                simulation.Step(new TickInput(move, false));
            }
        }

        private static float WalkingSpeed(LevelSimulation simulation)
        {
            return PlayerClips.WalkingSpeed(simulation.PreviousPlayer, simulation.Player, 1f);
        }
    }
}
