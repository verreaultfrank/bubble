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
        // A tick hits the player at most once (player hit, Level failed), fires at most one Rope, and pops at most one Bubble per live
        // Rope (popped, split, or popped and Level cleared).
        private const int EventCapacity = 3 + (2 * RopeTuning.MaxLiveRopes);

        private readonly PlayerTuning _playerTuning;
        private readonly RopeTuning _ropeTuning;
        private readonly RopeState[] _ropes = new RopeState[RopeTuning.MaxLiveRopes];
        private readonly RopeState[] _previousRopes = new RopeState[RopeTuning.MaxLiveRopes];
        private readonly RopeTouch[] _ropeHits = new RopeTouch[RopeTuning.MaxLiveRopes];
        private readonly RopeTouch[] _touches = new RopeTouch[RopeTuning.MaxLiveRopes];
        private readonly RopeTrail[] _ropeTrails = new RopeTrail[RopeTuning.MaxLiveRopes];
        private int _lastFireTick = -RopeTuning.FireCooldownTicks;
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
            for (int i = 0; i < RopeTuning.MaxLiveRopes; i++)
            {
                _ropeTrails[i] = new RopeTrail(ropeTuning.MaxTrailPoints);
                _ropeHits[i] = RopeTouch.None;
            }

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

        /// <summary>
        /// The Rope slots after the latest tick, RopeTuning.MaxLiveRopes of them; a slot is inactive when no Rope is out in it. A new shot
        /// takes the first free slot, so slot order is not age order: compare RopeState.FiredTick.
        /// </summary>
        public IReadOnlyList<RopeState> Ropes => _ropes;

        /// <summary>The same Rope slots one tick earlier, slot for slot, for views to interpolate from.</summary>
        public IReadOnlyList<RopeState> PreviousRopes => _previousRopes;

        /// <summary>
        /// For each Rope slot, where its Rope touched the Bubble it popped on the latest tick, with the Rope's velocity there, for the impact
        /// split (docs/design/bubbles.md, 1.5.1); None in a slot whose Rope popped nothing.
        /// </summary>
        public IReadOnlyList<RopeTouch> RopeHits => _ropeHits;

        /// <summary>How many Ropes are out after the latest tick.</summary>
        public int LiveRopes
        {
            get
            {
                int live = 0;
                for (int i = 0; i < _ropes.Length; i++)
                {
                    live += _ropes[i].IsActive ? 1 : 0;
                }

                return live;
            }
        }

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
            for (int i = 0; i < _ropeHits.Length; i++)
            {
                _ropeHits[i] = RopeTouch.None;
            }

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
                StepRopes(input.Fire);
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

        // Up to two Ropes, each its own shot following every Rope rule; a shot needs a free slot and 15 ticks since the last one
        // (docs/design/grass-levels.md, The Rope, Two live Ropes).
        private void StepRopes(bool fire)
        {
            for (int i = 0; i < _ropes.Length; i++)
            {
                _previousRopes[i] = _ropes[i];
            }

            int free = FreeRopeSlot();
            if (fire && free >= 0 && ElapsedTicks - _lastFireTick >= RopeTuning.FireCooldownTicks)
            {
                _ropes[free] = RopeMotion.Fire(Player, _ropeTuning, PlanetRadius, _ropeTrails[free], RopeZigzag.Seed(_levelId, ElapsedTicks), ElapsedTicks);
                _lastFireTick = ElapsedTicks;
                _events.Add(new LevelEvent(LevelEventType.RopeFired, default, _ropes[free].Origin));
            }

            // Read before flying: a Rope that lands this tick is cleared from its slot, yet its touch still counts.
            int older = OlderRopeSlot();
            int younger = 1 - older;
            for (int i = 0; i < _ropes.Length; i++)
            {
                _touches[i] = _ropes[i].IsActive ? FlyAndTouch(i) : RopeTouch.None;
            }

            // Both Ropes on one Bubble: the older pops it; the younger popped nothing and stays out, free to pop a child next tick.
            if (_touches[older].IsTouch && _touches[younger].IsTouch && _touches[older].BubbleIndex == _touches[younger].BubbleIndex)
            {
                _touches[younger] = RopeTouch.None;
            }

            // The higher index first: a vanishing Smallest is removed from the list, which would shift the other touch's index.
            int first = _touches[younger].BubbleIndex > _touches[older].BubbleIndex ? younger : older;
            PopByRope(first);
            PopByRope(1 - first);
        }

        // Flies one Rope a tick and returns the Bubble it pops, if any, retracting it when it ends. The Rope retracts on the first tick its
        // tip reaches the ground, any Relief included, or its trail reaches the maximum length; a Bubble touching it that tick pops only if
        // its touch is nearer the fire point than where the Rope ended (docs/design/grass-levels.md, The Rope, Retracting).
        private RopeTouch FlyAndTouch(int slot)
        {
            RopeState rope = RopeMotion.Fly(_ropes[slot], _ropeTuning);
            float end = float.MaxValue;
            float ground = RopeMotion.GroundDistance(rope, Relief, PlanetRadius);
            if (ground >= 0f)
            {
                end = ground;
            }

            if (rope.Length >= _ropeTuning.MaxLength)
            {
                end = Mathf.Min(end, _ropeTuning.MaxLength);
            }

            RopeTouch touch = RopeMotion.FirstTouched(rope, _bubbles, PlanetRadius, _ropeTuning.HitRadius);
            bool ends = end < float.MaxValue || rope.Trail.IsFull;
            _ropes[slot] = ends ? RopeState.None : rope;
            return touch.IsTouch && touch.DistanceAlong < end ? touch : RopeTouch.None;
        }

        // Pops the Bubble a Rope's touch names, with its impact, and retracts that Rope.
        private void PopByRope(int slot)
        {
            RopeTouch touch = _touches[slot];
            if (!touch.IsTouch)
            {
                return;
            }

            _ropeHits[slot] = touch;
            _ropes[slot] = RopeState.None;
            Pop(touch.BubbleIndex, new BubbleImpact(touch.RopeVelocity, touch.Point));
        }

        private int FreeRopeSlot()
        {
            for (int i = 0; i < _ropes.Length; i++)
            {
                if (!_ropes[i].IsActive)
                {
                    return i;
                }
            }

            return -1;
        }

        // The slot of the live Rope fired first; slot 0 when fewer than two are out. The two-slot steps above assume MaxLiveRopes is 2.
        private int OlderRopeSlot()
        {
            return _ropes[0].IsActive && _ropes[1].IsActive && _ropes[1].FiredTick < _ropes[0].FiredTick ? 1 : 0;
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
