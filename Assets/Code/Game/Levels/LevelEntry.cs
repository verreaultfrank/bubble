using Bubbling.Game.Boot;
using Bubbling.Game.Cameras;
using Bubbling.Game.Input;
using Bubbling.Game.Players;
using Bubbling.Simulation;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

namespace Bubbling.Game.Levels
{
    /// <summary>A Level scene's entry component: builds the LevelSimulation from the scene's LevelDefinition, steps it at 60 Hz and shows it through the views.</summary>
    public sealed class LevelEntry : MonoBehaviour, ISceneEntry
    {
        [SerializeField] private LevelDefinition _definition;
        [SerializeField] private PlanetView _planet;
        [SerializeField] private PlayerView _player;
        [SerializeField] private LeashCamera _camera;
        [SerializeField] private MoveStick _moveStick;

        private readonly TickAccumulator _accumulator = new TickAccumulator();
        private LevelSimulation _simulation;

        /// <summary>While true the Simulation does not step; views hold still.</summary>
        public bool Paused
        {
            get => _accumulator.Paused;
            set => _accumulator.Paused = value;
        }

        /// <inheritdoc />
        public void Init(BootServices services)
        {
            _simulation = new LevelSimulation(_definition);
            _planet.Show(_simulation.PlanetRadius);
            _player.Show(_simulation.Player.Frame, _simulation.Player.Height, _simulation.PlanetRadius);
            _camera.Snap(_simulation.Player.Frame, _simulation.PlanetRadius);
        }

        private void Update()
        {
            if (_simulation == null)
            {
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.pKey.wasPressedThisFrame)
            {
                Paused = !Paused;
            }
#endif

            var input = new TickInput(WorldMove(_moveStick.Read()));
            int steps = _accumulator.Advance(Time.deltaTime);
            for (int i = 0; i < steps; i++)
            {
                _simulation.Step(input);
            }

            TangentFrame frame = SphereMath.Interpolate(_simulation.PreviousPlayer.Frame, _simulation.Player.Frame, _accumulator.Alpha);
            _player.Show(frame, _simulation.Player.Height, _simulation.PlanetRadius);
            _camera.Follow(frame.Up, _simulation.PlanetRadius);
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
