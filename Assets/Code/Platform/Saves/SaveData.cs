using System.Collections.Generic;
using UnityEngine;

namespace Bubbling.Platform.Saves
{
    /// <summary>
    /// The save file's contents (docs/architecture.md, Save data), serialized as JSON. Holds the cleared Levels and their best Stars so far;
    /// the Loadout, Skin and settings join it as their Tickets land, each bumping the version with a migration.
    /// </summary>
    [System.Serializable]
    public sealed class SaveData
    {
        /// <summary>The version this build writes. A file with a lower version is migrated on load (SaveMigrations).</summary>
        public const int CurrentVersion = 1;

        [SerializeField] private int _version;
        [SerializeField] private List<LevelRecord> _levels = new List<LevelRecord>();

        /// <summary>Creates an empty save at the current version.</summary>
        public SaveData()
        {
            _version = CurrentVersion;
        }

        /// <summary>The file format's version; 0 when the file had none.</summary>
        public int Version
        {
            get => _version;
            set => _version = value;
        }

        /// <summary>The cleared Levels, one record each.</summary>
        public List<LevelRecord> Levels => _levels ?? (_levels = new List<LevelRecord>());
    }
}
