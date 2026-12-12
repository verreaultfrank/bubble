using Bubbling.Platform.Saves;
using Bubbling.Simulation.Levels;

namespace Bubbling.Platform.Map
{
    /// <summary>How a Level node looks on the Planet map.</summary>
    public enum MapNodeState
    {
        /// <summary>Not playable yet: the Level before it is not cleared.</summary>
        Locked,

        /// <summary>Playable and not cleared yet.</summary>
        Open,

        /// <summary>Cleared at least once; shows its best Stars and can be replayed.</summary>
        Cleared,
    }

    /// <summary>
    /// The Planet map's rules (docs/level-framework.md, Structure), read from the player's progress: each Level node's state and best Stars,
    /// which Environments are open, the Star total, which node a tap plays, and the Environment the map opens on. Purchases are not
    /// checked here (T43).
    /// </summary>
    public sealed class PlanetMap
    {
        private readonly ProgressService _progress;
        private readonly System.Func<LevelId, bool> _hasScene;

        /// <summary>
        /// Creates the map over <paramref name="progress"/>. <paramref name="hasScene"/> says whether a Level's scene exists in this build; a
        /// node with none shows its state but plays nothing.
        /// </summary>
        public PlanetMap(ProgressService progress, System.Func<LevelId, bool> hasScene)
        {
            _progress = progress ?? throw new System.ArgumentNullException(nameof(progress));
            _hasScene = hasScene ?? throw new System.ArgumentNullException(nameof(hasScene));
        }

        /// <summary>The sum of the best Stars of every cleared Level.</summary>
        public int StarTotal => _progress.StarTotal;

        /// <summary>The Environment the map shows first: the one last played, Grass before any.</summary>
        public Environment OpeningEnvironment => _progress.LastEnvironment;

        /// <summary>The node's look: Cleared, Open or Locked.</summary>
        public MapNodeState NodeState(LevelId id)
        {
            if (_progress.IsCleared(id))
            {
                return MapNodeState.Cleared;
            }

            return _progress.IsUnlocked(id) ? MapNodeState.Open : MapNodeState.Locked;
        }

        /// <summary>The best Stars the node shows, 1 to 3; 0 while it is not cleared.</summary>
        public int NodeStars(LevelId id)
        {
            return _progress.BestStars(id);
        }

        /// <summary>True once the Environment's Level 1 is open; a locked Environment shows locked.</summary>
        public bool IsEnvironmentUnlocked(Environment environment)
        {
            return _progress.IsUnlocked(new LevelId(environment, 1));
        }

        /// <summary>True when a tap on the node plays it: the Level is open or cleared, and its scene exists.</summary>
        public bool CanPlay(LevelId id)
        {
            return _progress.IsUnlocked(id) && _hasScene(id);
        }

        /// <summary>
        /// A tap on the node: when it can be played, records its Environment as the last played (saved) and returns true, and the caller
        /// loads its scene. Otherwise nothing changes.
        /// </summary>
        public bool TryPlay(LevelId id)
        {
            if (!CanPlay(id))
            {
                return false;
            }

            _progress.RecordPlayed(id);
            return true;
        }
    }
}
