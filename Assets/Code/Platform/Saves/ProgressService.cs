using System.Collections.Generic;
using Bubbling.Simulation.Levels;

namespace Bubbling.Platform.Saves
{
    /// <summary>
    /// The player's progress through the campaign (docs/level-framework.md, Structure): linear unlocks, each Level's best Stars and the
    /// Star total, plus the last Environment played for the Planet map. Loads from the SaveService once and saves after every clear or
    /// start that changes something. Purchases are not checked here (T43).
    /// </summary>
    public sealed class ProgressService
    {
        private readonly SaveService _save;
        private readonly SaveData _data;
        private readonly Dictionary<LevelId, int> _bestStars = new Dictionary<LevelId, int>();

        /// <summary>Creates the service and loads the progress saved by <paramref name="save"/>.</summary>
        public ProgressService(SaveService save)
            : this(save, save?.Load())
        {
        }

        /// <summary>
        /// Creates the service on a save already loaded by <paramref name="save"/>, shared with the other services that keep their data in
        /// the same file (SettingsService), so each write keeps the others' data.
        /// </summary>
        public ProgressService(SaveService save, SaveData data)
        {
            _save = save ?? throw new System.ArgumentNullException(nameof(save));
            _data = data ?? throw new System.ArgumentNullException(nameof(data));
            ReadLevels();
            LastEnvironment = ReadEnvironment(_data.LastEnvironment);
        }

        /// <summary>The Environment of the Level last started from the Planet map; Grass before any, or when the save names none we know.</summary>
        public Environment LastEnvironment { get; private set; }

        /// <summary>The sum of the best Stars of every cleared Level.</summary>
        public int StarTotal { get; private set; }

        /// <summary>True once the Level has been cleared at least once.</summary>
        public bool IsCleared(LevelId id)
        {
            return _bestStars.ContainsKey(id);
        }

        /// <summary>The best Stars earned on the Level, 1 to 3; 0 while it is not cleared.</summary>
        public int BestStars(LevelId id)
        {
            return _bestStars.TryGetValue(id, out int stars) ? stars : 0;
        }

        /// <summary>
        /// True when the Level can be played: Grass 1, and any Level whose previous Level in campaign order is cleared, so clearing an
        /// Environment's Level 6 opens the next Environment's Level 1. A cleared Level stays playable. Stars never gate progress.
        /// </summary>
        public bool IsUnlocked(LevelId id)
        {
            if (!id.IsCampaignLevel)
            {
                return false;
            }

            if (id.Equals(LevelId.First) || IsCleared(id))
            {
                return true;
            }

            return id.TryGetPrevious(out LevelId previous) && IsCleared(previous);
        }

        /// <summary>
        /// Records a clear with <paramref name="stars"/> (clamped to 1 to 3) and saves when it is the first clear or beats the best Stars;
        /// a worse replay changes nothing. A dev test Level's clear is ignored. True when the progress changed.
        /// </summary>
        public bool RecordClear(LevelId id, int stars)
        {
            if (!id.IsCampaignLevel)
            {
                return false;
            }

            int clamped = stars < 1 ? 1 : stars > StarRules.MaxStars ? StarRules.MaxStars : stars;
            int best = BestStars(id);
            if (clamped <= best)
            {
                return false;
            }

            _bestStars[id] = clamped;
            StarTotal += clamped - best;
            WriteLevels();
            _save.Save(_data);
            return true;
        }

        /// <summary>
        /// Records that a Level was started, so the Planet map opens on its Environment next time, and saves when that Environment changes.
        /// A dev test Level is ignored. True when the progress changed.
        /// </summary>
        public bool RecordPlayed(LevelId id)
        {
            if (!id.IsCampaignLevel || id.Environment == LastEnvironment)
            {
                return false;
            }

            LastEnvironment = id.Environment;
            _data.LastEnvironment = id.Environment.ToString();
            _save.Save(_data);
            return true;
        }

        // A campaign Environment by name; Grass for an empty, unknown or non-campaign name (numbers are refused too).
        private static Environment ReadEnvironment(string name)
        {
            if (string.IsNullOrEmpty(name) || char.IsDigit(name[0]) || !System.Enum.TryParse(name, out Environment environment)
                || environment < Environment.Grass || environment > Environment.Final)
            {
                return Environment.Grass;
            }

            return environment;
        }

        private void ReadLevels()
        {
            List<LevelRecord> records = _data.Levels;
            for (int i = 0; i < records.Count; i++)
            {
                LevelRecord record = records[i];
                if (record == null || !System.Enum.TryParse(record.Environment, out Environment environment))
                {
                    continue;
                }

                var id = new LevelId(environment, record.Number);
                if (!id.IsCampaignLevel || record.Stars < 1)
                {
                    continue;
                }

                int stars = record.Stars > StarRules.MaxStars ? StarRules.MaxStars : record.Stars;
                int best = BestStars(id);
                if (stars > best)
                {
                    _bestStars[id] = stars;
                    StarTotal += stars - best;
                }
            }
        }

        // Rewrites the records in campaign order, so the file reads the same way whatever order the Levels were cleared in.
        private void WriteLevels()
        {
            List<LevelRecord> records = _data.Levels;
            records.Clear();
            for (Environment environment = Environment.Grass; environment <= Environment.Final; environment++)
            {
                for (int number = 1; number <= LevelId.LevelsPerEnvironment; number++)
                {
                    var id = new LevelId(environment, number);
                    if (_bestStars.TryGetValue(id, out int stars))
                    {
                        records.Add(new LevelRecord(environment.ToString(), number, stars));
                    }
                }
            }
        }
    }
}
