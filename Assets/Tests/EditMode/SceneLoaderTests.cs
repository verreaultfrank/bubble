using System;
using System.Collections.Generic;
using Bubbling.Platform.Scenes;
using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    public class SceneLoaderTests
    {
        private const string Map = "Assets/Scenes/PlanetMap.unity";
        private const string Grass1 = "Assets/Levels/Grass/Grass1.unity";
        private const string Grass2 = "Assets/Levels/Grass/Grass2.unity";

        private FakeSceneOperations _operations;
        private SceneLoader _loader;
        private List<string> _loadedEvents;

        [SetUp]
        public void SetUp()
        {
            _operations = new FakeSceneOperations();
            _loader = new SceneLoader(_operations);
            _loadedEvents = new List<string>();
            _loader.SceneLoaded += path => _loadedEvents.Add(path);
        }

        [Test]
        [Category("PrePush")]
        public void Load_LoadsSceneAdditively_AndUnloadsNothing_WhenOnlyBootIsLoaded()
        {
            _loader.Load(Map);
            _operations.CompleteLoad();

            Assert.That(_operations.Loads, Is.EqualTo(new[] { Map }));
            Assert.That(_operations.Unloads, Is.Empty);
            Assert.That(_loader.CurrentScenePath, Is.EqualTo(Map));
        }

        [Test]
        [Category("PrePush")]
        public void SceneLoaded_IsRaised_OnlyWhenTheLoadCompletes()
        {
            _loader.Load(Grass1);
            Assert.That(_loadedEvents, Is.Empty);
            Assert.That(_loader.IsLoading, Is.True);

            _operations.CompleteLoad();

            Assert.That(_loadedEvents, Is.EqualTo(new[] { Grass1 }));
            Assert.That(_loader.IsLoading, Is.False);
        }

        [Test]
        [Category("PrePush")]
        public void Load_UnloadsThePreviousScene_WhenSwappingScenes()
        {
            _loader.Load(Map);
            _operations.CompleteLoad();

            _loader.Load(Grass1);
            _operations.CompleteLoad();

            Assert.That(_operations.Unloads, Is.EqualTo(new[] { Map }));
            Assert.That(_loader.CurrentScenePath, Is.EqualTo(Grass1));
        }

        [Test]
        [Category("PrePush")]
        public void Load_WhileLoading_LoadsOnlyTheLatestRequestAfterwards()
        {
            _loader.Load(Map);
            _loader.Load(Grass1);
            _loader.Load(Grass2);
            Assert.That(_operations.Loads, Is.EqualTo(new[] { Map }));

            _operations.CompleteLoad();
            _operations.CompleteLoad();

            Assert.That(_operations.Loads, Is.EqualTo(new[] { Map, Grass2 }));
            Assert.That(_operations.Unloads, Is.EqualTo(new[] { Map }));
            Assert.That(_loadedEvents, Is.EqualTo(new[] { Grass2 }));
            Assert.That(_loader.CurrentScenePath, Is.EqualTo(Grass2));
        }

        [Test]
        [Category("PrePush")]
        public void Load_Throws_WhenScenePathIsEmpty()
        {
            Assert.Throws<ArgumentException>(() => _loader.Load(string.Empty));
        }

        private sealed class FakeSceneOperations : ISceneOperations
        {
            private readonly Queue<Action> _pendingLoads = new Queue<Action>();

            public List<string> Loads { get; } = new List<string>();

            public List<string> Unloads { get; } = new List<string>();

            public void LoadAdditive(string scenePath, Action onLoaded)
            {
                Loads.Add(scenePath);
                _pendingLoads.Enqueue(onLoaded);
            }

            public void Unload(string scenePath)
            {
                Unloads.Add(scenePath);
            }

            public void CompleteLoad()
            {
                _pendingLoads.Dequeue().Invoke();
            }
        }
    }
}
