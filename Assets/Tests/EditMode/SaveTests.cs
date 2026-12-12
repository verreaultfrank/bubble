using System.IO;
using Bubbling.Platform.Saves;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class SaveTests
    {
        private string _folder;
        private SaveService _save;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "BubblingSaveTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _save = new SaveService(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        [Category("PrePush")]
        public void Load_GivesAnEmptyCurrentVersionSave_WhenNoFileExists()
        {
            SaveData data = _save.Load();

            Assert.That(data.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(data.Levels, Is.Empty);
        }

        [Test]
        [Category("PrePush")]
        public void Save_WritesOneVersionedJsonFile_AndLeavesNoTempFile()
        {
            SaveData data = _save.Load();
            data.Levels.Add(new LevelRecord("Grass", 1, 2));

            Assert.That(_save.Save(data), Is.True);
            Assert.That(_save.Save(data), Is.True, "the second write replaces the first");

            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { _save.FilePath }));
            string json = File.ReadAllText(_save.FilePath);
            Assert.That(json, Does.Contain("\"_version\":" + SaveData.CurrentVersion));
        }

        [Test]
        [Category("PrePush")]
        public void Load_ReadsBackWhatWasSaved()
        {
            SaveData data = _save.Load();
            data.Levels.Add(new LevelRecord("Grass", 1, 3));
            data.Levels.Add(new LevelRecord("Grass", 2, 1));
            _save.Save(data);

            SaveData loaded = new SaveService(_folder).Load();

            Assert.That(loaded.Levels.Count, Is.EqualTo(2));
            Assert.That(loaded.Levels[0].Environment, Is.EqualTo("Grass"));
            Assert.That(loaded.Levels[0].Number, Is.EqualTo(1));
            Assert.That(loaded.Levels[0].Stars, Is.EqualTo(3));
            Assert.That(loaded.Levels[1].Stars, Is.EqualTo(1));
        }

        [Test]
        [Category("PrePush")]
        public void Load_GivesAnEmptySave_WhenTheFileIsCorrupt()
        {
            File.WriteAllText(_save.FilePath, "{ not json");

            SaveData data = _save.Load();

            Assert.That(data.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(data.Levels, Is.Empty);
        }

        [Test]
        [Category("PrePush")]
        public void Migrate_UpgradesAVersion1Save_ToVersion2_WithSoundAndMusicOn()
        {
            File.WriteAllText(_save.FilePath, "{\"_version\":1,\"_levels\":[{\"_environment\":\"Grass\",\"_number\":1,\"_stars\":2}]}");

            SaveData data = _save.Load();

            Assert.That(data.Version, Is.EqualTo(2));
            Assert.That(data.SoundOn, Is.True, "a version 1 file had no sound setting: sound starts on");
            Assert.That(data.MusicOn, Is.True, "a version 1 file had no music setting: music starts on");
            Assert.That(data.Levels.Count, Is.EqualTo(1));
            Assert.That(data.Levels[0].Environment, Is.EqualTo("Grass"));
            Assert.That(data.Levels[0].Number, Is.EqualTo(1));
            Assert.That(data.Levels[0].Stars, Is.EqualTo(2));
        }

        [Test]
        [Category("PrePush")]
        public void Migrate_LeavesAVersion2SaveUnchanged()
        {
            File.WriteAllText(_save.FilePath, "{\"_version\":2,\"_levels\":[],\"_soundOn\":false,\"_musicOn\":true}");

            SaveData data = _save.Load();

            Assert.That(data.Version, Is.EqualTo(2));
            Assert.That(data.SoundOn, Is.False);
            Assert.That(data.MusicOn, Is.True);
        }

        [Test]
        [Category("PrePush")]
        public void Migrate_UpgradesASaveWithNoVersion_ToTheCurrentVersion()
        {
            File.WriteAllText(_save.FilePath, "{\"_levels\":[{\"_environment\":\"Grass\",\"_number\":1,\"_stars\":2}]}");

            SaveData data = _save.Load();

            Assert.That(data.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(data.Levels.Count, Is.EqualTo(1));
        }
    }
}
