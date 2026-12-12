using System.Collections.Generic;
using Bubbling.Game.Boot;
using Bubbling.Game.Bubbles;
using Bubbling.Game.Cameras;
using Bubbling.Game.Hud;
using Bubbling.Game.Input;
using Bubbling.Game.Players;
using Bubbling.Game.Weapons;
using Bubbling.Platform.Saves;
using Bubbling.Simulation;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

namespace Bubbling.Game.Levels
{
    /// <summary>
    /// A Level scene's entry component: builds the LevelSimulation from the scene's LevelDefinition, steps it at 60 Hz from the Move stick
    /// and the fire button, and shows it through the views. Try again starts a new attempt in place.
    /// </summary>
    public sealed class LevelEntry : MonoBehaviour, ISceneEntry
    {
        [SerializeField] private LevelDefinition _definition;
        [SerializeField] private PlanetView _planet;
        [SerializeField] private PlayerView _player;
        [SerializeField] private LeashCamera _camera;
        [SerializeField] private MoveStick _moveStick;
        [SerializeField] private FireButton _fireButton;
        [SerializeField] private BubblesView _bubbles;
        [SerializeField] private RopeView _rope;
        [SerializeField] private BubbleCounter _bubbleCounter;
        [SerializeField] private LevelClearedScreen _levelCleared;
        [SerializeField] private LivesCounter _livesCounter;
        [SerializeField] private TryAgainScreen _tryAgain;

        private readonly TickAccumulator _accumulator = new TickAccumulator();
        private LevelSimulation _simulation;
        private ProgressService _progress;

        // A press waits here until a tick takes it, so frames that step no tick never drop it.
        private bool _firePending;

        /// <summary>While true the Simulation does not step; views hold still.</summary>
        public bool Paused
        {
            get => _accumulator.Paused;
            set => _accumulator.Paused = value;
        }

        /// <inheritdoc />
        public void Init(BootServices services)
        {
            _progress = services.Progress;
            _simulation = new LevelSimulation(_definition);
            _planet.Show(_simulation.PlanetRadius);
            _bubbles.Prepare(_simulation.MaxBubbles);
            _bubbleCounter.Prepare(_simulation.MaxBubbles);
            _livesCounter.Prepare(LifeRules.StartingLives);
            _levelCleared.Prepare();
            _tryAgain.Prepare();
            ShowNewAttempt();
        }

        // Try again: a fresh attempt from the same LevelDefinition, with 3 Lives and every Bubble back at its spawn. No penalty.
        private void TryAgain()
        {
            _simulation = new LevelSimulation(_definition);
            _tryAgain.Hide();
            _firePending = false;
            ShowNewAttempt();
        }

        private void ShowNewAttempt()
        {
            _player.Show(_simulation.Player.Frame, _simulation.Player.Height, _simulation.PlanetRadius);
            _player.ShowInvulnerable(_simulation.InvulnerableTicksLeft);
            _camera.Snap(_simulation.Player.Frame, _simulation.PlanetRadius);
            _bubbles.Show(_simulation, 1f);
            _rope.Show(_simulation.PreviousRope, _simulation.Rope, 1f);
            _bubbleCounter.Show(_simulation.BubblesRemaining);
            _livesCounter.Show(_simulation.Lives);
        }

        private void Update()
        {
            if (_simulation == null)
            {
                return;
            }

            if (_simulation.IsFailed && _tryAgain.ReadPressed())
            {
                // The press that restarts never also fires the Rope.
                TryAgain();
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.pKey.wasPressedThisFrame)
            {
                Paused = !Paused;
            }
#endif

            Vector3 move = WorldMove(_moveStick.Read());
            bool firePressed = _fireButton.ReadPressed();
            if (Paused)
            {
                _firePending = false;
            }
            else if (firePressed)
            {
                _firePending = true;
            }

            // Once the Level is cleared or failed the attempt is over: nothing steps, and the views hold their last state.
            int steps = _simulation.IsCleared || _simulation.IsFailed ? 0 : _accumulator.Advance(Time.deltaTime);
            for (int i = 0; i < steps; i++)
            {
                _simulation.Step(new TickInput(move, _firePending));
                _firePending = false;
                if (React(_simulation.Events))
                {
                    break;
                }
            }

            TangentFrame frame = SphereMath.Interpolate(_simulation.PreviousPlayer.Frame, _simulation.Player.Frame, _accumulator.Alpha);
            _player.Show(frame, _simulation.Player.Height, _simulation.PlanetRadius);
            _player.ShowInvulnerable(_simulation.InvulnerableTicksLeft);
            _camera.Follow(frame.Up, _simulation.PlanetRadius);
            _bubbles.Show(_simulation, _accumulator.Alpha);
            _rope.Show(_simulation.PreviousRope, _simulation.Rope, _accumulator.Alpha);
            _bubbleCounter.Show(_simulation.BubblesRemaining);
            _livesCounter.Show(_simulation.Lives);
        }

        // Reacts to a tick's events; true when the Level was cleared or failed and stepping should stop.
        private bool React(IReadOnlyList<LevelEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == LevelEventType.LevelCleared)
                {
                    _progress.RecordClear(_definition.Id, _simulation.Stars);
                    _levelCleared.Show(_simulation.Stars);
                    return true;
                }

                if (events[i].Type == LevelEventType.LevelFailed)
                {
                    _tryAgain.Show();
                    return true;
                }
            }

            return false;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                Paused = true;
            }
        }

        // The stick is screen-relative: up on the stick walks toward the top of the screen.
        private Vector3 WorldMove(Vector2 stick)
        {
            float push = stick.magnitude;
            if (push <= 0f)
            {
                return Vector3.zero;
            }

            Vector3 screenMove = _camera.Right * stick.x + _camera.Up * stick.y;
            Vector3 tangent = SphereMath.ProjectOnTangent(screenMove, _simulation.Player.Frame.Up);
            if (tangent.sqrMagnitude < SphereMath.Epsilon)
            {
                return Vector3.zero;
            }

            return tangent.normalized * push;
        }
    }
}
