using System.Collections.Generic;
using Bubbling.Game.Audio;
using Bubbling.Game.Boot;
using Bubbling.Game.Bubbles;
using Bubbling.Game.Cameras;
using Bubbling.Game.Hud;
using Bubbling.Game.Input;
using Bubbling.Game.Players;
using Bubbling.Game.Text;
using Bubbling.Game.Weapons;
using Bubbling.Platform.Saves;
using Bubbling.Simulation;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Bubbling.Game.Dev;
using Bubbling.Simulation.Dev;
#endif

namespace Bubbling.Game.Levels
{
    /// <summary>
    /// A Level scene's entry component: builds the LevelSimulation from the scene's LevelDefinition, steps it at 60 Hz from the Move stick
    /// and the fire button, and shows it through the views. Try again starts a new attempt in place. The pause button and Escape pause it.
    /// Back to map, on the pause menu and on both end screens, returns to the Planet map. When the Level is cleared the Cleared camera
    /// rushes down to the player and the Stars pop up beside them.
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
        [SerializeField] private BubbleEffectsView _effects;
        [SerializeField] private RopeView _rope;
        [SerializeField] private BubbleCounter _bubbleCounter;
        [SerializeField] private LevelClearedScreen _levelCleared;
        [SerializeField] private LivesCounter _livesCounter;
        [SerializeField] private TryAgainScreen _tryAgain;
        [SerializeField] private HudButton _pauseButton;
        [SerializeField] private PauseMenu _pauseMenu;
        [SerializeField] private EdgeArrow _edgeArrow;

        private readonly TickAccumulator _accumulator = new TickAccumulator();
        private LevelSimulation _simulation;
        private ProgressService _progress;
        private AudioService _audio;
        private Bubbling.Platform.Scenes.SceneLoader _sceneLoader;
        private bool _leaving;

        // The Cleared camera's path, fixed on the clear tick: from where the Leash camera was to the framing in front of the player.
        private CameraPose _leashPose;
        private ClearedFraming _clearedFraming;

        // A press waits here until a tick takes it, so frames that step no tick never drop it.
        private bool _firePending;

        /// <summary>While true the Simulation does not step, views hold still and the pause menu shows.</summary>
        public bool Paused
        {
            get => _accumulator.Paused;
            set
            {
                _accumulator.Paused = value;
                _firePending = false;
                _pauseMenu.SetVisible(value);
                _pauseButton.SetVisible(!value && !IsAttemptOver);
            }
        }

        private bool IsAttemptOver => _simulation.IsCleared || _simulation.IsFailed;

        /// <inheritdoc />
        public void Init(BootServices services)
        {
            _progress = services.Progress;
            _sceneLoader = services.SceneLoader;
            _audio = services.Audio;
            _audio.PlayMusic(MusicTrack.Level);
            _simulation = new LevelSimulation(_definition);
            _planet.Show(_simulation.PlanetRadius);
            _bubbles.Prepare(_simulation.MaxBubbles);
            _effects.Prepare();
            _bubbleCounter.Prepare(_simulation.MaxBubbles);
            _livesCounter.Prepare(LifeRules.StartingLives);
            _levelCleared.Prepare(services.Audio);
            _tryAgain.Prepare();
            _pauseButton.Prepare(Strings.PauseButton);
            _pauseMenu.Prepare(services.Settings, services.Audio);
            ShowNewAttempt();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DevOverlay.Attach(this, services.SceneLoader);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>The dev overlay's view of the attempt: it reads the tick counter here.</summary>
        internal LevelSimulation DevSimulation => _simulation;

        /// <summary>The dev overlay's slow motion; it scales the frame time this Level feeds its TickAccumulator.</summary>
        internal DevSlowMotion DevSlowMotion { get; } = new DevSlowMotion();

        /// <summary>
        /// The dev overlay's pop all: clears the Level as if the Rope had popped every Bubble, closes the pause menu, and shows the Level
        /// cleared screen. The clear is saved like any other, which helps when testing unlocks.
        /// </summary>
        internal void DevPopAll()
        {
            if (IsAttemptOver)
            {
                return;
            }

            if (Paused)
            {
                Paused = false;
            }

            DevCommands.PopAll(_simulation);
            React(_simulation.Events);
        }

        private void OnDestroy()
        {
            DevOverlay.Detach(this);
        }
#endif

        // Try again: a fresh attempt from the same LevelDefinition, with 3 Lives and every Bubble back at its spawn. No penalty.
        private void TryAgain()
        {
            _audio.PlayTryAgain();
            _simulation = new LevelSimulation(_definition);
            _tryAgain.Hide();
            Paused = false;
            ShowNewAttempt();
        }

        // Leaves the Level for the Planet map; the attempt is dropped and nothing more is read or stepped.
        private void BackToMap()
        {
            _leaving = true;
            _sceneLoader.Load(GameScenes.PlanetMap);
        }

        private void ShowNewAttempt()
        {
            _player.Show(_simulation.Player.Frame, _simulation.Player.Height, _simulation.PlanetRadius);
            _player.ShowInvulnerable(_simulation.InvulnerableTicksLeft);
            _player.ResetClips();
            _camera.Snap(_simulation.Player.Frame, _simulation.PlanetRadius);
            _bubbles.Show(_simulation, 1f);
            _effects.Clear();
            _rope.Show(_simulation.PreviousRopes, _simulation.Ropes, 1f);
            _bubbleCounter.Show(_simulation.BubblesRemaining);
            _livesCounter.Show(_simulation.Lives);
            _edgeArrow.Show(_simulation);
        }

        private void Update()
        {
            if (_simulation == null || _leaving)
            {
                return;
            }

            if ((_simulation.IsFailed && _tryAgain.ReadBackToMap()) || (_simulation.IsCleared && _levelCleared.ReadBackToMap()))
            {
                BackToMap();
                return;
            }

            if (_simulation.IsFailed && _tryAgain.ReadPressed())
            {
                // The press that restarts never also fires the Rope.
                TryAgain();
                return;
            }

            // A press on the pause button or the pause menu never also fires the Rope.
            bool hudPressed = false;
            if (Paused)
            {
                PauseChoice choice = _pauseMenu.Read();
                if (choice == PauseChoice.TryAgain)
                {
                    TryAgain();
                    return;
                }

                if (choice == PauseChoice.BackToMap)
                {
                    BackToMap();
                    return;
                }

                if (choice == PauseChoice.Resume)
                {
                    Paused = false;
                    hudPressed = true;
                }
            }
            else if (!IsAttemptOver && (_pauseButton.ReadPressed() || EscapePressed()))
            {
                Paused = true;
                hudPressed = true;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Keyboard keyboard = Keyboard.current;
            if (!hudPressed && !IsAttemptOver && keyboard != null && keyboard.pKey.wasPressedThisFrame)
            {
                Paused = !Paused;
            }
#endif

            Vector3 move = WorldMove(_moveStick.Read());
            bool firePressed = _fireButton.ReadPressed();
            if (!Paused && !hudPressed && firePressed)
            {
                _firePending = true;
            }

            // Once the Level is cleared or failed the attempt is over: nothing steps, and the views hold their last state.
            float frameSeconds = Time.deltaTime;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            frameSeconds = DevSlowMotion.FrameSeconds(frameSeconds);
#endif
            int steps = IsAttemptOver ? 0 : _accumulator.Advance(frameSeconds);
            for (int i = 0; i < steps; i++)
            {
                _simulation.Step(new TickInput(move, _firePending));
                _firePending = false;
                if (PlayerClips.FiredRope(_simulation.Events))
                {
                    _player.Fire();
                }

                if (React(_simulation.Events))
                {
                    break;
                }
            }

            // Once cleared, the player stands exactly where the clear tick left them, where the Cleared camera frames them.
            bool cleared = _simulation.IsCleared;
            float alpha = cleared ? 1f : _accumulator.Alpha;
            TangentFrame frame = SphereMath.Interpolate(_simulation.PreviousPlayer.Frame, _simulation.Player.Frame, alpha);
            _player.Show(frame, Mathf.Lerp(_simulation.PreviousPlayer.Height, _simulation.Player.Height, alpha), _simulation.PlanetRadius);
            _player.ShowInvulnerable(_simulation.InvulnerableTicksLeft);

            // A cleared player stands idle through the Cleared camera; a failed attempt holds its pose under Try again, as before.
            _player.Animate(
                cleared ? 0f : PlayerClips.WalkingSpeed(_simulation.PreviousPlayer, _simulation.Player, _accumulator.Alpha),
                PlayerClips.AnimatorSeconds(frameSeconds, Paused || _simulation.IsFailed));
            if (cleared)
            {
                _levelCleared.Advance(frameSeconds);
                _camera.ShowPose(ClearedCamera.PoseAt(_levelCleared.Seconds, _leashPose, _clearedFraming, _simulation.Relief, _simulation.PlanetRadius));
                _levelCleared.PlaceStars(_camera.View);
            }
            else
            {
                _camera.Follow(frame.Up, _simulation.PlanetRadius);
            }

            _bubbles.Show(_simulation, _accumulator.Alpha);
            _effects.Advance(BubbleEffects.Seconds(frameSeconds, Paused));
            _rope.Show(_simulation.PreviousRopes, _simulation.Ropes, _accumulator.Alpha);
            _bubbleCounter.Show(_simulation.BubblesRemaining);
            _livesCounter.Show(_simulation.Lives);
            if (IsAttemptOver)
            {
                _edgeArrow.Hide();
            }
            else
            {
                _edgeArrow.Show(_simulation);
            }
        }

        // Reacts to a tick's events; true when the Level was cleared or failed and stepping should stop.
        private bool React(IReadOnlyList<LevelEvent> events)
        {
            _audio.Play(events);
            _effects.Play(events);
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == LevelEventType.LevelCleared)
                {
                    _progress.RecordClear(_definition.Id, _simulation.Stars);
                    _leashPose = _camera.LeashPose;
                    _clearedFraming = ClearedCamera.Frame(
                        _simulation.Player.Frame, _simulation.Player.Height, _simulation.PlanetRadius, _simulation.Relief, Screen.height > Screen.width);
                    _levelCleared.Show(_simulation.Stars, _clearedFraming);
                    _pauseButton.SetVisible(false);
                    _livesCounter.SetVisible(false);
                    _bubbleCounter.SetVisible(false);
                    return true;
                }

                if (events[i].Type == LevelEventType.LevelFailed)
                {
                    _tryAgain.Show();
                    _pauseButton.SetVisible(false);
                    return true;
                }
            }

            return false;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _simulation != null && !IsAttemptOver)
            {
                Paused = true;
            }
        }

        private static bool EscapePressed()
        {
            // Escape is also the Android back button.
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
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
