using System.IO;
using Bubbling.Platform.Saves;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class SettingsTests
    {
        private string _folder;
        private SaveService _save;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "BubblingSettingsTests_" + System.Guid.NewGuid().ToString("N"));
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
        public void SoundAndMusic_AreOn_InANewSave()
        {
            var settings = new SettingsService(_save, _save.Load());

            Assert.That(settings.SoundOn, Is.True);
            Assert.That(settings.MusicOn, Is.True);
        }

        [Test]
        [Category("PrePush")]
        public void Toggles_AreSaved_AndReadBackByTheNextLaunch()
        {
            var settings = new SettingsService(_save, _save.Load());

            settings.SetSoundOn(false);
            settings.SetMusicOn(false);

            var nextLaunch = new SettingsService(_save, _save.Load());
            Assert.That(nextLaunch.SoundOn, Is.False);
            Assert.That(nextLaunch.MusicOn, Is.False);

            nextLaunch.SetMusicOn(true);
            var third = new SettingsService(_save, _save.Load());
            Assert.That(third.SoundOn, Is.False);
            Assert.That(third.MusicOn, Is.True);
        }

        [Test]
        [Category("PrePush")]
        public void Toggle_ToTheSameValue_DoesNotWriteTheFile()
        {
            var settings = new SettingsService(_save, _save.Load());

            Assert.That(settings.SetSoundOn(true), Is.False, "already on");
            Assert.That(File.Exists(_save.FilePath), Is.False);
            Assert.That(settings.SetSoundOn(false), Is.True);
            Assert.That(File.Exists(_save.FilePath), Is.True);
        }

        [Test]
        [Category("PrePush")]
        public void Toggle_RaisesChanged_OnlyWhenTheValueChanges()
        {
            var settings = new SettingsService(_save, _save.Load());
            int changed = 0;
            settings.Changed += () => changed++;

            settings.SetMusicOn(true);
            settings.SetMusicOn(false);
            settings.SetSoundOn(false);

            Assert.That(changed, Is.EqualTo(2));
        }

        [Test]
        [Category("PrePush")]
        public void SettingsAndProgress_ShareOneSave_WithoutOverwritingEachOther()
        {
            SaveData data = _save.Load();
            var progress = new ProgressService(_save, data);
            var settings = new SettingsService(_save, data);

            settings.SetSoundOn(false);
            progress.RecordClear(Bubbling.Simulation.Levels.LevelId.First, 2);

            SaveData reloaded = _save.Load();
            Assert.That(reloaded.SoundOn, Is.False, "the progress write kept the sound setting");
            var nextProgress = new ProgressService(_save, reloaded);
            Assert.That(nextProgress.BestStars(Bubbling.Simulation.Levels.LevelId.First), Is.EqualTo(2));
        }
    }
}
