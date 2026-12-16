using System.Collections.Generic;
using Bubbling.Editor.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bubbling.Tests.EditMode
{
    /// <summary>
    /// Each committed Grass Level scene keeps to the dressing budgets (#160; ADR 0010, docs/performance-budget.md): the
    /// Planet's Dressing child has at most 40,000 triangles, and the world draws at most 50 passes before Bubbles spawn.
    /// GrassLevelDresser checks its cap when it runs; this catches a hand edit or a kit change after it. It counts assets only.
    /// </summary>
    public class GrassDressingBudgetTests
    {
        // docs/performance-budget.md: "Environment dressing ... ≤ 40,000" triangles, one pass.
        private const int DressingTriangleBudget = 40000;

        // docs/performance-budget.md: ≤ 100 world draw passes with Bubbles; the Grass Levels keep under about 50 before them (#52).
        private const int WorldDrawPassBudget = 50;

        private const string GrassScenesFolder = "Assets/Levels/Grass/";
        private const string DressingName = "Dressing"; // GrassLevelDresser.DressingName (Bubbling.Art.Editor is not referenced here)
        private const string OutlinePass = "SRPDefaultUnlit";
        private const string ToonShader = "Bubbling/Toon";

        [Test]
        [Category("PrePush")]
        public void EveryGrassLevelScene_KeepsItsDressing_AndWorldDrawPasses_WithinBudget()
        {
            List<string> paths = LevelProjectScan.FindLevelScenePaths().FindAll(p => p.StartsWith(GrassScenesFolder));
            Assert.That(paths.Count, Is.EqualTo(6), "Grass 1-6");

            var problems = new List<string>();
            var counts = new List<string>();
            foreach (string path in paths)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    Transform planet = PlanetOf(scene);
                    if (planet == null)
                    {
                        problems.Add($"{path}: its LevelEntry has no Planet");
                        continue;
                    }

                    Transform dressing = planet.Find(DressingName);
                    if (dressing == null)
                    {
                        problems.Add($"{path}: the Planet has no {DressingName} child");
                        continue;
                    }

                    GameObject[] roots = scene.GetRootGameObjects();
                    int triangles = Triangles(dressing);
                    int passes = WorldDrawPasses(roots);
                    counts.Add($"{path}: dressing {triangles} triangles, {passes} world draw passes");
                    problems.AddRange(OverBudget(path, triangles, passes));
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems) + "\n" + string.Join("\n", counts));
        }

        [Test]
        [Category("PrePush")]
        public void OverBudgetDressing_AndTooManyWorldDrawPasses_AreReported()
        {
            var created = new List<Object>();
            try
            {
                var material = new Material(Shader.Find(ToonShader));
                material.SetShaderPassEnabled(OutlinePass, true);
                created.Add(material);

                var planet = new GameObject("Planet");
                created.Add(planet);
                Mesh heavy = Quads(DressingTriangleBudget / 2 + 1); // 40,002 triangles
                created.Add(heavy);
                var dressing = new GameObject(DressingName);
                dressing.transform.SetParent(planet.transform, false);
                dressing.AddComponent<MeshFilter>().sharedMesh = heavy;
                dressing.AddComponent<MeshRenderer>().sharedMaterial = material;

                // 25 more outlined renderers: 26 x 2 = 52 passes. A disabled one and an inactive one draw nothing.
                Mesh quad = Quads(1);
                created.Add(quad);
                for (int i = 0; i < 27; i++)
                {
                    var prop = new GameObject($"Prop{i}");
                    prop.transform.SetParent(planet.transform, false);
                    prop.AddComponent<MeshFilter>().sharedMesh = quad;
                    var renderer = prop.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.enabled = i != 25;
                    prop.SetActive(i != 26);
                }

                int triangles = Triangles(dressing.transform);
                int passes = WorldDrawPasses(new[] { planet });

                Assert.That(triangles, Is.EqualTo(DressingTriangleBudget + 2));
                Assert.That(passes, Is.EqualTo(52));
                List<string> problems = OverBudget("Over budget", triangles, passes);
                Assert.That(problems.Count, Is.EqualTo(2), string.Join("\n", problems));
                Assert.That(OverBudget("At budget", DressingTriangleBudget, WorldDrawPassBudget), Is.Empty);
            }
            finally
            {
                foreach (Object o in created)
                {
                    Object.DestroyImmediate(o);
                }
            }
        }

        private static List<string> OverBudget(string label, int dressingTriangles, int worldDrawPasses)
        {
            var problems = new List<string>();
            if (dressingTriangles > DressingTriangleBudget)
            {
                problems.Add($"{label}: the dressing has {dressingTriangles} triangles, over the budget of {DressingTriangleBudget}");
            }

            if (worldDrawPasses > WorldDrawPassBudget)
            {
                problems.Add($"{label}: the world draws {worldDrawPasses} passes before Bubbles, over the budget of {WorldDrawPassBudget}");
            }

            return problems;
        }

        // The Planet the scene's LevelEntry names (matched by name: this assembly does not reference Bubbling.Game).
        private static Transform PlanetOf(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour != null && behaviour.GetType().Name == "LevelEntry")
                    {
                        var planet = new SerializedObject(behaviour).FindProperty("_planet").objectReferenceValue as Component;
                        return planet != null ? planet.transform : null;
                    }
                }
            }

            return null;
        }

        // Triangles, one pass, of every mesh under the Dressing, active or not: a hidden prop still ships.
        private static int Triangles(Transform dressing)
        {
            int triangles = 0;
            foreach (MeshFilter filter in dressing.GetComponentsInChildren<MeshFilter>(true))
            {
                triangles += filter.sharedMesh != null ? TrianglesOf(filter.sharedMesh) : 0;
            }

            foreach (SkinnedMeshRenderer skinned in dressing.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                triangles += skinned.sharedMesh != null ? TrianglesOf(skinned.sharedMesh) : 0;
            }

            return triangles;
        }

        // As GrassLevelDresser.Stats counts them: each enabled, active mesh renderer draws one pass per material, two with
        // the outline pass on; an empty submesh draws nothing. Particles (the effect pools) are left out, as Bubbles are.
        private static int WorldDrawPasses(IEnumerable<GameObject> roots)
        {
            int passes = 0;
            foreach (GameObject root in roots)
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is ParticleSystemRenderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    Mesh mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                        : renderer.GetComponent<MeshFilter>() is MeshFilter filter ? filter.sharedMesh : null;
                    if (mesh == null)
                    {
                        continue;
                    }

                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        if (materials[i] == null || (i < mesh.subMeshCount && mesh.GetSubMesh(i).indexCount == 0))
                        {
                            continue;
                        }

                        passes += materials[i].GetShaderPassEnabled(OutlinePass) ? 2 : 1;
                    }
                }
            }

            return passes;
        }

        private static int TrianglesOf(Mesh mesh)
        {
            long indices = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                indices += mesh.GetIndexCount(i);
            }

            return (int)(indices / 3);
        }

        // count quads (two triangles each) sharing four vertices.
        private static Mesh Quads(int count)
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.one };
            var indices = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                indices[i * 6] = 0;
                indices[i * 6 + 1] = 2;
                indices[i * 6 + 2] = 1;
                indices[i * 6 + 3] = 1;
                indices[i * 6 + 4] = 2;
                indices[i * 6 + 5] = 3;
            }

            mesh.triangles = indices;
            return mesh;
        }
    }
}
