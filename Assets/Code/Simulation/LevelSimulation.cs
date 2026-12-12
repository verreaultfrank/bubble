using System.Collections.Generic;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using Bubbling.Simulation.Weapons;
using UnityEngine;

namespace Bubbling.Simulation
{
    /// <summary>One Level attempt's gameplay, built from a LevelDefinition and stepped at 60 Hz: the player, the Bubbles and the Rope.</summary>
    public sealed class LevelSimulation
    {
        private readonly PlayerTuning _playerTuning;
        private readonly RopeTuning _ropeTuning;
        private readonly List<BubbleState> _bubbles;
        private readonly List<BubbleState> _previousBubbles;

        /// <summary>Builds a Level attempt with the default player tuning and the default Weapon.</summary>
        public LevelSimulation(LevelDefinition definition)
            : this(definition, PlayerTuning.Default, RopeTuning.Default)
        {
        }

        /// <summary>Builds a Level attempt with the default Weapon.</summary>
        public LevelSimulation(LevelDefinition definition, PlayerTuning playerTuning)
            : this(definition, playerTuning, RopeTuning.Default)
        {
        }

        /// <summary>Builds a Level attempt.</summary>
        public LevelSimulation(LevelDefinition definition, PlayerTuning playerTuning, RopeTuning ropeTuning)
        {
            _playerTuning = playerTuning;
            _ropeTuning = ropeTuning;
            PlanetRadius = PlanetRadii.For(definition.PlanetRadiusStep);
            Player = new PlayerState(TangentFrame.Create(Vector3.up, Vector3.forward), 0f);
            PreviousPlayer = Player;

            IReadOnlyList<BubbleSpawn> spawns = definition.BubbleSpawns;
            MaxBubbles = MostBubblesAtOnce(spawns);
            _bubbles = new List<BubbleState>(MaxBubbles);
            _previousBubbles = new List<BubbleState>(MaxBubbles);
            var kinds = new List<BubbleKind>();
            var tunings = new List<BubbleKindTuning>();
            for (int i = 0; i < spawns.Count; i++)
            {
                BubbleState bubble = BubbleMotion.Spawn(spawns[i], TuningFor(spawns[i].Kind, kinds, tunings), Player.Frame, PlanetRadius);
                _bubbles.Add(bubble);
                _previousBubbles.Add(bubble);
            }
        }

        /// <summary>The Planet's radius in metres.</summary>
        public float PlanetRadius { get; }

        /// <summary>The player after the latest tick.</summary>
        public PlayerState Player { get; private set; }

        /// <summary>The player one tick earlier, for views to interpolate from.</summary>
        public PlayerState PreviousPlayer { get; private set; }

        /// <summary>The Bubbles after the latest tick.</summary>
        public IReadOnlyList<BubbleState> Bubbles => _bubbles;

        /// <summary>The same Bubbles one tick earlier, index for index, for views to interpolate from.</summary>
        public IReadOnlyList<BubbleState> PreviousBubbles => _previousBubbles;

        /// <summary>The most Bubbles this attempt can ever have at once, counting splits; views pool this many.</summary>
        public int MaxBubbles { get; }

        /// <summary>The Rope after the latest tick; inactive when no Rope is out.</summary>
        public RopeState Rope { get; private set; }

        /// <summary>The Rope one tick earlier, for views to interpolate from.</summary>
        public RopeState PreviousRope { get; private set; }

        /// <summary>Ticks stepped since the attempt started.</summary>
        public int ElapsedTicks { get; private set; }

        /// <summary>Advances the attempt by one 60 Hz tick.</summary>
        public void Step(in TickInput input)
        {
            PreviousPlayer = Player;
            Player = PlayerMotion.Step(Player, input.Move, _playerTuning, PlanetRadius);

            for (int i = 0; i < _bubbles.Count; i++)
            {
                _previousBubbles[i] = _bubbles[i];
                _bubbles[i] = BubbleMotion.Step(_bubbles[i], PlanetRadius);
            }

            StepRope(input.Fire);
            ElapsedTicks++;
        }

        private void StepRope(bool fire)
        {
            PreviousRope = Rope;
            if (!Rope.IsActive)
            {
                if (!fire)
                {
                    return;
                }

                Rope = RopeMotion.Fire(Player, _ropeTuning, PlanetRadius);
            }

            Rope = RopeMotion.Grow(Rope, _ropeTuning);
            int touched = RopeMotion.FirstTouched(Rope, _bubbles, PlanetRadius);
            if (touched >= 0)
            {
                Pop(touched);
                Rope = RopeState.None;
            }
            else if (RopeMotion.AtMaxLength(Rope, _ropeTuning))
            {
                Rope = RopeState.None;
            }
        }

        // A popped Bubble is gone at once; splitting comes with #38.
        private void Pop(int index)
        {
            _bubbles.RemoveAt(index);
            _previousBubbles.RemoveAt(index);
        }

        // The asset is read only here; Bubbles of one kind share one copy of its tuning.
        private static BubbleKindTuning TuningFor(BubbleKind kind, List<BubbleKind> kinds, List<BubbleKindTuning> tunings)
        {
            int index = kinds.IndexOf(kind);
            if (index >= 0)
            {
                return tunings[index];
            }

            var tuning = new BubbleKindTuning(kind);
            kinds.Add(kind);
            tunings.Add(tuning);
            return tuning;
        }

        // A size-n Bubble that splits in two puts at most 2^(n-1) Bubbles on the Planet at once (docs/design/bubbles.md, 1.5).
        private static int MostBubblesAtOnce(IReadOnlyList<BubbleSpawn> spawns)
        {
            int count = 0;
            for (int i = 0; i < spawns.Count; i++)
            {
                count += 1 << ((int)spawns[i].Size - 1);
            }

            return count;
        }
    }
}
