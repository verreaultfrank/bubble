using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using UnityEngine;

namespace Bubbling.Simulation
{
    /// <summary>One Level attempt's gameplay, built from a LevelDefinition and stepped at 60 Hz. Holds the player on the Planet so far.</summary>
    public sealed class LevelSimulation
    {
        private readonly PlayerTuning _playerTuning;

        /// <summary>Builds a Level attempt with the default player tuning.</summary>
        public LevelSimulation(LevelDefinition definition)
            : this(definition, PlayerTuning.Default)
        {
        }

        /// <summary>Builds a Level attempt.</summary>
        public LevelSimulation(LevelDefinition definition, PlayerTuning playerTuning)
        {
            _playerTuning = playerTuning;
            PlanetRadius = PlanetRadii.For(definition.PlanetRadiusStep);
            Player = new PlayerState(TangentFrame.Create(Vector3.up, Vector3.forward), 0f);
            PreviousPlayer = Player;
        }

        /// <summary>The Planet's radius in metres.</summary>
        public float PlanetRadius { get; }

        /// <summary>The player after the latest tick.</summary>
        public PlayerState Player { get; private set; }

        /// <summary>The player one tick earlier, for views to interpolate from.</summary>
        public PlayerState PreviousPlayer { get; private set; }

        /// <summary>Ticks stepped since the attempt started.</summary>
        public int ElapsedTicks { get; private set; }

        /// <summary>Advances the attempt by one 60 Hz tick.</summary>
        public void Step(in TickInput input)
        {
            PreviousPlayer = Player;
            Player = PlayerMotion.Step(Player, input.Move, _playerTuning, PlanetRadius);
            ElapsedTicks++;
        }
    }
}
