using UnityEngine;

namespace Bubbling.Platform.Saves
{
    /// <summary>One cleared Level in the save file: its Environment by name, its number and its best Stars.</summary>
    [System.Serializable]
    public sealed class LevelRecord
    {
        // The Environment is saved by name, so reordering the enum never moves anyone's progress.
        [SerializeField] private string _environment;
        [SerializeField] private int _number;
        [SerializeField] private int _stars;

        /// <summary>Creates an empty record, for the JSON serializer.</summary>
        public LevelRecord()
        {
        }

        /// <summary>Creates a record.</summary>
        public LevelRecord(string environment, int number, int stars)
        {
            _environment = environment;
            _number = number;
            _stars = stars;
        }

        /// <summary>The Environment's name, e.g. Grass.</summary>
        public string Environment => _environment;

        /// <summary>The Level's number within its Environment, 1 to 6.</summary>
        public int Number => _number;

        /// <summary>The best Stars earned on the Level, 1 to 3.</summary>
        public int Stars => _stars;
    }
}
