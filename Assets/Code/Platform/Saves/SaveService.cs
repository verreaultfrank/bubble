using System;
using System.IO;
using UnityEngine;

namespace Bubbling.Platform.Saves
{
    /// <summary>
    /// Reads and writes the one save file (docs/architecture.md, Save data): versioned JSON in a folder, Application.persistentDataPath in
    /// the game. Writes are atomic: the JSON goes to a temp file, which then replaces the old file.
    /// </summary>
    public sealed class SaveService
    {
        /// <summary>The save file's name in its folder.</summary>
        public const string FileName = "save.json";

        private const string TempSuffix = ".tmp";

        /// <summary>Creates a service that keeps the save file in <paramref name="folder"/>.</summary>
        public SaveService(string folder)
        {
            if (string.IsNullOrEmpty(folder))
            {
                throw new ArgumentException("A save folder is needed.", nameof(folder));
            }

            FilePath = Path.Combine(folder, FileName);
        }

        /// <summary>The save file's full path.</summary>
        public string FilePath { get; }

        /// <summary>The save, migrated to the current version. An empty save when there is no file yet, or when it cannot be read.</summary>
        public SaveData Load()
        {
            if (!File.Exists(FilePath))
            {
                return new SaveData();
            }

            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                Debug.LogWarning("The save file could not be read, so progress starts empty: " + exception.Message);
                return new SaveData();
            }

            return data == null ? new SaveData() : SaveMigrations.Migrate(data);
        }

        /// <summary>Writes <paramref name="data"/> atomically; false, with a warning logged, when the file system refuses.</summary>
        public bool Save(SaveData data)
        {
            string tempPath = FilePath + TempSuffix;
            try
            {
                File.WriteAllText(tempPath, JsonUtility.ToJson(data));
                if (File.Exists(FilePath))
                {
                    File.Replace(tempPath, FilePath, null);
                }
                else
                {
                    File.Move(tempPath, FilePath);
                }

                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("The save file could not be written: " + exception.Message);
                return false;
            }
        }
    }
}
