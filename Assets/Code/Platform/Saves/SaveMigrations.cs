namespace Bubbling.Platform.Saves
{
    /// <summary>Upgrades a loaded save to SaveData.CurrentVersion, one version at a time. Each step has a PrePush test (SaveTests).</summary>
    public static class SaveMigrations
    {
        /// <summary>Applies every step from the save's version up to the current one. A save from a newer build is left as it is.</summary>
        public static SaveData Migrate(SaveData data)
        {
            if (data.Version < 1)
            {
                data = FromVersion0(data);
            }

            // Add the next step here when CurrentVersion goes to 2: if (data.Version < 2) { data = FromVersion1(data); }
            return data;
        }

        // Version 0 is a file with no version field. Version 1 has the same contents, so the step only sets the version.
        private static SaveData FromVersion0(SaveData data)
        {
            data.Version = 1;
            return data;
        }
    }
}
