using System.Collections.Generic;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using Bubbling.Simulation.Players;
using Bubbling.Simulation.Weapons;
using UnityEngine;

namespace Bubbling.Simulation
{
    /// <summary>One Level attempt's gameplay, built from a LevelDefinition and stepped at 60 Hz: the player and their Lives, the Bubbles and the Rope.</summary>
    public sealed class LevelSimulation
    {
        // A tick hits the player at most once (player hit, Level failed) and pops at most one Bubble (popped, split, Level cleared).
        private const int EventCapacity = 6;

        private readonly PlayerTuning _playerTuning;
        private readonly RopeTuning _ropeTuning;
        private readonly RopeTrail _ropeTrail;
        private readonly LevelId _levelId;
        private readonly List<BubbleState> _bubbles;
        private readonly List<BubbleState> _previousBubbles;
        private readonly List<LevelEvent> _events = new List<LevelEvent>(EventCapacity);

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
            _ropeTrail = new RopeTrail(ropeTuning.MaxTrailPoints);
            _levelId = definition.Id;
            PlanetRadius = PlanetRadii.For(definition.PlanetRadiusStep);
            Relief = Relief.For(definition);
            ParTimeTicks = definition.ParTimeSeconds * SimulationClock.TicksPerSecond;
            Player = new PlayerState(PlayerStart.Frame, 0f, Relief.HeightAt(PlayerStart.Frame.Up));
            PreviousPlayer = Player;

            IReadOnlyList<BubbleSpawn> spawns = definition.BubbleSpawns;
            MaxBubbles = MostBubblesAtOnce(spawns);
            _bubbles = new List<BubbleState>(MaxBubbles);
            _previousBubbles = new List<BubbleState>(MaxBubbles);
            var kinds = new List<BubbleKind>();
            var tunings = new List<BubbleKindTuning>();
            for (int i = 0; i < spawns.Count; i++)
            {
                BubbleState bubble = BubbleMotion.Spawn(spawns[i], TuningFor(spawns[i].Kind, kinds, tunings), Player.Frame, Relief, PlanetRadius);
                _bubbles.Add(bubble);
                _previousBubbles.Add(bubble);
            }
        }

        /// <summary>The Planet's radius in metres.</summary>
        public float PlanetRadius { get; }

        /// <summary>The Planet's Relief: the surface at a direction is PlanetRadius plus Relief.HeightAt.</summary>
        public Relief Relief { get; }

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

        /// <summary>How many Bubbles are on the Planet now, for the HUD's remaining-Bubbles counter.</summary>
        public int BubblesRemaining => _bubbles.Count;

        /// <summary>True once the last Bubble has been popped.</summary>
        public bool IsCleared { get; private set; }

        /// <summary>The player's Lives left in this attempt; starts at 3.</summary>
        public int Lives { get; private set; } = LifeRules.StartingLives;

        /// <summary>Ticks of invulnerability left after a hit; 0 when the player can be hit.</summary>
        public int InvulnerableTicksLeft { get; private set; }

        /// <summary>True while a hit's invulnerability lasts: Bubbles touching the player cost no Life.</summary>
        public bool IsInvulnerable => InvulnerableTicksLeft > 0;

        /// <summary>True once the last Life is lost: the attempt is over and Try again restarts the Level.</summary>
        public bool IsFailed => Lives == 0;

        /// <summary>What happened during the latest tick, oldest first; cleared when the next tick starts.</summary>
        public IReadOnlyList<LevelEvent> Events => _events;

        /// <summary>The Rope after the latest tick; inactive when no Rope is out.</summary>
        public RopeState Rope { get; private set; }

        /// <summary>The Rope one tick earlier, for views to interpolate from.</summary>
        public RopeState PreviousRope { get; private set; }

        /// <summary>
        /// Where the Rope touched the Bubble it popped on the latest tick, with the Rope's velocity there, for the impact split
        /// (docs/design/bubbles.md, 1.5.1); None on a tick the Rope popped nothing.
        /// </summary>
        public RopeTouch RopeHit { get; private set; } = RopeTouch.None;

        /// <summary>Ticks stepped since the attempt started, counting the tick being stepped.</summary>
        public int ElapsedTicks { get; private set; }

        /// <summary>The Level's Par time in ticks. Only the Stars read it: it is never shown during play and never causes failure.</summary>
        public int ParTimeTicks { get; }

        /// <summary>The clear time: ElapsedTicks on the tick the last Bubble was popped; 0 until the Level is cleared.</summary>
        public int ClearTicks { get; private set; }

        /// <summary>Lives lost in this attempt.</summary>
        public int LivesLost => LifeRules.StartingLives - Lives;

        /// <summary>The attempt's Stars, for the end screen: 0 until the Level is cleared, then 1 to 3 (StarRules).</summary>
        public int Stars => StarRules.StarsFor(IsCleared, LivesLost, ClearTicks, ParTimeTicks);

        /// <summary>Advances the attempt by one 60 Hz tick.</summary>
        public void Step(in TickInput input)
        {
            _events.Clear();
            RopeHit = RopeTouch.None;
            ElapsedTicks++;
            PreviousPlayer = Player;
            Player = PlayerMotion.Step(Player, input.Move, _playerTuning, Relief, PlanetRadius);

            for (int i = 0; i < _bubbles.Count; i++)
            {
                _previousBubbles[i] = _bubbles[i];
                _bubbles[i] = BubbleMotion.Step(_bubbles[i], Relief, PlanetRadius);
            }

            StepHits();
            if (!IsFailed)
            {
                StepRope(input.Fire);
            }
        }

        // A touching Bubble costs one Life and starts the invulnerability, which runs out on time whatever still overlaps (CONTEXT.md, Life).
        private void StepHits()
        {
            if (InvulnerableTicksLeft > 0)
            {
                InvulnerableTicksLeft--;
                if (InvulnerableTicksLeft > 0)
                {
                    return;
                }
            }

            if (IsFailed)
            {
                return;
            }

            int touching = PlayerCapsule.FirstTouching(Player, _bubbles, PlanetRadius);
            if (touching < 0)
            {
                return;
            }

            // The Bubble keeps moving: it is not popped or pushed (docs/design/bubbles.md, 1.8).
            BubbleState bubble = _bubbles[touching];
            Vector3 position = bubble.Centre(PlanetRadius);
            Lives--;
            InvulnerableTicksLeft = LifeRules.InvulnerabilityTicks;
            _events.Add(new LevelEvent(LevelEventType.PlayerHit, bubble.Size, position));
            if (IsFailed)
            {
                _events.Add(new LevelEvent(LevelEventType.LevelFailed, bubble.Size, position));
            }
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

                Rope = RopeMotion.Fire(Player, _ropeTuning, PlanetRadius, _ropeTrail, RopeZigzag.Seed(_levelId, ElapsedTicks));
                _events.Add(new LevelEvent(LevelEventType.RopeFired, default, Rope.Origin));
            }

            // The Rope retracts on the first tick its tip reaches the ground, any Relief included, or its trail reaches the maximum length;
            // a Bubble touching it that tick pops only if its touch is nearer the fire point than where the Rope ended
            // (docs/design/grass-levels.md, The Rope, Retracting).
            Rope = RopeMotion.Fly(Rope, _ropeTuning);
            float end = float.MaxValue;
            float ground = RopeMotion.GroundDistance(Rope, Relief, PlanetRadius);
            if (ground >= 0f)
            {
                end = ground;
            }

            if (Rope.Length >= _ropeTuning.MaxLength)
            {
                end = Mathf.Min(end, _ropeTuning.MaxLength);
            }

            RopeTouch touch = RopeMotion.FirstTouched(Rope, _bubbles, PlanetRadius, _ropeTuning.HitRadius);
            if (touch.IsTouch && touch.DistanceAlong < end)
            {
                RopeHit = touch;
                Pop(touch.BubbleIndex, new BubbleImpact(touch.RopeVelocity, touch.Point));
                Rope = RopeState.None;
            }
            else if (end < float.MaxValue || _ropeTrail.IsFull)
            {
                Rope = RopeState.None;
            }
        }

        /// <summary>
        /// Pops the Bubble at <paramref name="index"/> without a Rope hit: it splits, its children keeping its speed in the widest fan, or
        /// vanishes if it is the smallest, and the events are added to this tick's. Tests and the dev overlay's pop-all call it.
        /// </summary>
        public void PopBubble(int index)
        {
            Pop(index, BubbleImpact.None);
        }

        // Pops a Bubble; the impact sets the split children's speed and fan (docs/design/bubbles.md, 1.5).
        private void Pop(int index, in BubbleImpact impact)
        {
            BubbleState popped = _bubbles[index];
            Vector3 position = popped.Centre(PlanetRadius);
            _events.Add(new LevelEvent(LevelEventType.BubblePopped, popped.Size, position));

            if (popped.Size > BubbleSize.Small)
            {
                // A new child has no earlier state: its previous state is itself, so views never draw it sliding in from elsewhere.
                BubbleMotion.Split(popped, impact, PlanetRadius, out BubbleState clockwise, out BubbleState anticlockwise);
                _bubbles[index] = clockwise;
                _previousBubbles[index] = clockwise;
                _bubbles.Add(anticlockwise);
                _previousBubbles.Add(anticlockwise);
                _events.Add(new LevelEvent(LevelEventType.BubbleSplit, popped.Size, position));
                return;
            }

            _bubbles.RemoveAt(index);
            _previousBubbles.RemoveAt(index);
            if (_bubbles.Count == 0)
            {
                IsCleared = true;
                ClearTicks = ElapsedTicks;
                _events.Add(new LevelEvent(LevelEventType.LevelCleared, popped.Size, position));
            }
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
