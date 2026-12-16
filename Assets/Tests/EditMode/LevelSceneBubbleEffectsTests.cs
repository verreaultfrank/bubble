using System.Collections.Generic;
using Bubbling.Editor.Levels;
using Bubbling.Simulation.Bubbles;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bubbling.Tests.EditMode
{
    /// <summary>
    /// The Level scenes show the rubber Bubble and hold one pool of each effect (#147), and the effect prefabs (#51) keep to the VFX
    /// budget (docs/performance-budget.md) and emit each play where its pool was put.
    /// </summary>
    public class LevelSceneBubbleEffectsTests
    {
        private const string BubblePrefabPath = "Assets/Art/Grass/Bubbles/Bubble_Rubber.prefab";
        private const string PopPrefabPath = "Assets/Art/Grass/Bubbles/Vfx_BubblePop.prefab";
        private const string SplitPrefabPath = "Assets/Art/Grass/Bubbles/Vfx_BubbleSplit.prefab";
        private const string GrassScenesFolder = "Assets/Levels/Grass/";

        // Matched by name: this test assembly does not reference Bubbling.Game.
        private const string EffectsViewTypeName = "Bubbling.Game.Bubbles.BubbleEffectsView";
        private const string BubbleViewTypeName = "Bubbling.Game.Bubbles.BubbleView";

        // docs/performance-budget.md: "VFX and HUD ≤ 10,000" triangles. The pools may take at most this share, leaving the rest to the HUD.
        private const int VfxTriangleBudget = 8000;

        [Test]
        [Category("PrePush")]
        public void EveryLevelScene_HasOnePopPool_AndOneSplitPool_WiredToItsEffectsView()
        {
            List<string> paths = LevelProjectScan.FindLevelScenePaths();
            Assert.That(paths, Is.Not.Empty, "no Level scenes found, so this check proves nothing");
            var pop = AssetDatabase.LoadAssetAtPath<GameObject>(PopPrefabPath);
            var split = AssetDatabase.LoadAssetAtPath<GameObject>(SplitPrefabPath);
            Assert.That(pop, Is.Not.Null, PopPrefabPath);
            Assert.That(split, Is.Not.Null, SplitPrefabPath);

            var problems = new List<string>();
            ForEachScene(paths, (path, scene) =>
            {
                List<GameObject> pops = InstancesOf(scene, pop);
                List<GameObject> splits = InstancesOf(scene, split);
                List<MonoBehaviour> views = Behaviours(scene, EffectsViewTypeName);
                if (pops.Count != 1 || splits.Count != 1 || views.Count != 1)
                {
                    problems.Add($"{path}: {pops.Count} Vfx_BubblePop, {splits.Count} Vfx_BubbleSplit, {views.Count} BubbleEffectsView; expected 1 each");
                    return;
                }

                var serialized = new SerializedObject(views[0]);
                if (serialized.FindProperty("_pop").objectReferenceValue != pops[0].transform)
                {
                    problems.Add($"{path}: BubbleEffectsView._pop is not the scene's Vfx_BubblePop");
                }

                if (serialized.FindProperty("_split").objectReferenceValue != splits[0].transform)
                {
                    problems.Add($"{path}: BubbleEffectsView._split is not the scene's Vfx_BubbleSplit");
                }
            });

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        [Category("PrePush")]
        public void EveryGrassLevelScene_ShowsBubbles_AsTheRubberBubble()
        {
            List<string> paths = LevelProjectScan.FindLevelScenePaths().FindAll(p => p.StartsWith(GrassScenesFolder));
            Assert.That(paths.Count, Is.EqualTo(6), "Grass 1-6");
            var bubble = AssetDatabase.LoadAssetAtPath<GameObject>(BubblePrefabPath);
            Assert.That(bubble, Is.Not.Null, BubblePrefabPath);

            var problems = new List<string>();
            ForEachScene(paths, (path, scene) =>
            {
                List<MonoBehaviour> views = Behaviours(scene, BubbleViewTypeName);
                if (views.Count != 1)
                {
                    problems.Add($"{path}: {views.Count} BubbleView templates, expected 1");
                    return;
                }

                var body = new SerializedObject(views[0]).FindProperty("_body").objectReferenceValue as Transform;
                if (body == null || !PrefabUtility.IsAnyPrefabInstanceRoot(body.gameObject)
                    || PrefabUtility.GetCorrespondingObjectFromSource(body.gameObject) != bubble)
                {
                    problems.Add($"{path}: the BubbleView body is not a Bubble_Rubber instance");
                    return;
                }

                if (body.localPosition != Vector3.zero || body.localRotation != Quaternion.identity || body.localScale != Vector3.one)
                {
                    problems.Add($"{path}: the Bubble_Rubber body is not at local origin and unit scale");
                }
            });

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        [Category("PrePush")]
        public void EffectPools_AreWorldSpace_AndFull_StayWithinTheVfxTriangleBudget()
        {
            int triangles = 0;
            var lines = new List<string>();
            foreach (string path in new[] { PopPrefabPath, SplitPrefabPath })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, path);
                foreach (ParticleSystem system in prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Assert.That(system.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.World), $"{system.name}: particles already out stay put when the pool moves");
                    Mesh mesh = system.GetComponent<ParticleSystemRenderer>().mesh;
                    int perParticle = mesh != null ? (int)mesh.GetIndexCount(0) / 3 : 2;
                    int full = system.main.maxParticles * perParticle;
                    triangles += full;
                    lines.Add($"{system.name}: {system.main.maxParticles} x {perParticle} = {full}");
                }
            }

            Assert.That(triangles, Is.LessThanOrEqualTo(VfxTriangleBudget), string.Join("\n", lines));
        }

        [Test]
        [Category("PrePush")]
        public void TwoPopsInOneTick_EachEmit_WhereTheirPoolWasPlaced()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopPrefabPath);
            var pool = (GameObject)Object.Instantiate(prefab);
            try
            {
                ParticleSystem shards = pool.transform.Find("Shards").GetComponent<ParticleSystem>();
                shards.Simulate(0f, false, true, false);
                shards.Clear(false);
                Vector3 first = Vector3.up * 20f;
                Vector3 second = Vector3.right * 20f;

                Emit(pool.transform, shards, first, BubbleSize.Small);
                Emit(pool.transform, shards, second, BubbleSize.Giant);
                shards.Simulate(0f, false, false, false);

                var particles = new ParticleSystem.Particle[shards.main.maxParticles];
                int count = shards.GetParticles(particles);
                Assert.That(count, Is.EqualTo(BubbleEffects.ShardsFor(BubbleSize.Small) + BubbleEffects.ShardsFor(BubbleSize.Giant)));
                int nearFirst = 0;
                int nearSecond = 0;
                for (int i = 0; i < count; i++)
                {
                    if (Vector3.Distance(particles[i].position, first) <= BubbleEffects.Diameter(BubbleSize.Small))
                    {
                        nearFirst++;
                    }
                    else if (Vector3.Distance(particles[i].position, second) <= BubbleEffects.Diameter(BubbleSize.Giant))
                    {
                        nearSecond++;
                    }
                }

                Assert.That(nearFirst, Is.EqualTo(BubbleEffects.ShardsFor(BubbleSize.Small)), "the first pop's shards stayed at the first Bubble");
                Assert.That(nearSecond, Is.EqualTo(BubbleEffects.ShardsFor(BubbleSize.Giant)), "the second pop's shards are at the second Bubble");
            }
            finally
            {
                Object.DestroyImmediate(pool);
            }
        }

        // As BubbleEffectsView places a pool and emits into it.
        private static void Emit(Transform pool, ParticleSystem shards, Vector3 position, BubbleSize size)
        {
            pool.SetPositionAndRotation(position, BubbleEffects.Upright(position));
            pool.localScale = Vector3.one * BubbleEffects.Diameter(size);
            shards.Emit(BubbleEffects.ShardsFor(size));
        }

        private static void ForEachScene(List<string> paths, System.Action<string, Scene> check)
        {
            foreach (string path in paths)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    check(path, scene);
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static List<GameObject> InstancesOf(Scene scene, GameObject prefab)
        {
            var found = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) == prefab)
                    {
                        found.Add(t.gameObject);
                    }
                }
            }

            return found;
        }

        private static List<MonoBehaviour> Behaviours(Scene scene, string typeName)
        {
            var found = new List<MonoBehaviour>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour != null && behaviour.GetType().FullName == typeName)
                    {
                        found.Add(behaviour);
                    }
                }
            }

            return found;
        }
    }
}
