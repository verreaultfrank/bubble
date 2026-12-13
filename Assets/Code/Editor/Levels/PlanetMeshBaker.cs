using System.Collections.Generic;
using System.IO;
using Bubbling.Game.Levels;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Bubbling.Editor.Levels
{
    /// <summary>
    /// Bakes a Level's Planet mesh from its Relief features (ADR 0005): a sphere displaced by the height function, with the triangles on
    /// blocking features in a second submesh, so the Environment kit gives them a distinct material in slot 1.
    /// </summary>
    public static class PlanetMeshBaker
    {
        /// <summary>The submesh, and material slot, of ground that only shapes the surface.</summary>
        public const int GroundSubmesh = 0;

        /// <summary>The submesh, and material slot, of blocking Relief.</summary>
        public const int BlockingSubmesh = 1;

        /// <summary>Grid cells along each edge of the cube the sphere is made from.</summary>
        public const int DefaultResolution = 64;

        private const string MeshSuffix = "_Planet.asset";

        /// <summary>
        /// The Planet mesh of a Level, in the unit-diameter space of Unity's sphere: PlanetView scales it by twice the Planet radius, so each
        /// vertex then sits at the Planet radius plus the Relief height in its direction.
        /// </summary>
        public static Mesh Build(LevelDefinition definition, int resolution = DefaultResolution)
        {
            float planetRadius = PlanetRadii.For(definition.PlanetRadiusStep);
            Relief relief = Relief.For(definition);
            float scale = 0.5f / planetRadius;
            int side = resolution + 1;
            var vertices = new Vector3[6 * side * side];
            var normals = new Vector3[vertices.Length];
            var ground = new List<int>();
            var blocking = new List<int>();

            for (int face = 0; face < 6; face++)
            {
                CubeFace(face, out Vector3 normal, out Vector3 axisA, out Vector3 axisB);
                int first = face * side * side;
                for (int y = 0; y < side; y++)
                {
                    for (int x = 0; x < side; x++)
                    {
                        Vector3 direction = CubeToSphere(normal, axisA, axisB, (float)x / resolution, (float)y / resolution);
                        vertices[first + (y * side) + x] = Surface(relief, direction, planetRadius) * scale;
                        normals[first + (y * side) + x] = SurfaceNormal(relief, direction, planetRadius);
                    }
                }

                for (int y = 0; y < resolution; y++)
                {
                    for (int x = 0; x < resolution; x++)
                    {
                        int a = first + (y * side) + x;
                        int b = a + 1;
                        int c = a + side;
                        int d = c + 1;
                        AddTriangle(relief, vertices, a, c, b, ground, blocking);
                        AddTriangle(relief, vertices, b, c, d, ground, blocking);
                    }
                }
            }

            var mesh = new Mesh
            {
                name = definition.name + "_Planet",
                indexFormat = vertices.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = vertices,
                normals = normals,
                subMeshCount = 2,
            };
            mesh.SetTriangles(ground, GroundSubmesh);
            mesh.SetTriangles(blocking, BlockingSubmesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The path of a Level's baked Planet mesh file: <c>&lt;Level&gt;_Planet.asset</c> next to its LevelDefinition.</summary>
        public static string AssetPath(LevelDefinition definition)
        {
            return Path.ChangeExtension(AssetDatabase.GetAssetPath(definition), null) + MeshSuffix;
        }

        /// <summary>
        /// Bakes a Level's Planet mesh into the binary <see cref="BakedPlanetMesh"/> file next to its LevelDefinition (ADR 0009), keeping the
        /// file's GUID and the Mesh's file ID when it already exists. A text-YAML Mesh from before ADR 0009 is replaced.
        /// </summary>
        public static Mesh BakeAsset(LevelDefinition definition)
        {
            string path = AssetPath(definition);
            Mesh baked = Build(definition);
            var container = AssetDatabase.LoadMainAssetAtPath(path) as BakedPlanetMesh;
            if (container != null && container.Mesh != null)
            {
                Mesh existing = container.Mesh;
                EditorUtility.CopySerialized(baked, existing);
                Object.DestroyImmediate(baked);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            container = ScriptableObject.CreateInstance<BakedPlanetMesh>();
            container.name = baked.name;
            AssetDatabase.CreateAsset(container, path);
            AssetDatabase.AddObjectToAsset(baked, container);
            var serialized = new SerializedObject(container);
            serialized.FindProperty("_mesh").objectReferenceValue = baked;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return baked;
        }

        /// <summary>Bakes the open Level scene's Planet mesh and puts it on the scene's Planet, with a second material slot for blocking Relief.</summary>
        [MenuItem("Bubbling/Bake Planet Mesh")]
        public static void BakeOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!BakeScene(scene, out string message))
            {
                Debug.LogError(message);
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log(message);
        }

        /// <summary>
        /// Bakes every Level scene under Assets/Levels/ whose LevelDefinition has Relief features, and saves the scenes. Scenes without Relief
        /// keep Unity's sphere. For batchmode: <c>-executeMethod Bubbling.Editor.Levels.PlanetMeshBaker.BakeAllLevelScenes</c>.
        /// </summary>
        [MenuItem("Bubbling/Bake Planet Meshes of All Levels With Relief")]
        public static void BakeAllLevelScenes()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string levelFolder = LevelValidator.LevelFolder.TrimEnd('/');
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { levelFolder }))
            {
                Scene scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid), OpenSceneMode.Single);
                LevelEntry entry = FindEntry(scene);
                LevelDefinition definition = entry == null ? null : Definition(entry);
                if (definition == null || definition.ReliefFeatures.Count == 0)
                {
                    continue;
                }

                bool baked = BakeScene(scene, out string message);
                Debug.Log(message);
                if (baked)
                {
                    EditorSceneManager.SaveScene(scene);
                }
            }
        }

        private static bool BakeScene(Scene scene, out string message)
        {
            LevelEntry entry = FindEntry(scene);
            if (entry == null)
            {
                message = "Bake Planet Mesh: the open scene " + scene.path + " has no LevelEntry.";
                return false;
            }

            var serializedEntry = new SerializedObject(entry);
            var definition = serializedEntry.FindProperty("_definition").objectReferenceValue as LevelDefinition;
            var planet = serializedEntry.FindProperty("_planet").objectReferenceValue as PlanetView;
            MeshFilter filter = planet == null ? null : planet.GetComponent<MeshFilter>();
            MeshRenderer renderer = planet == null ? null : planet.GetComponent<MeshRenderer>();
            if (definition == null || filter == null || renderer == null)
            {
                message = "Bake Planet Mesh: " + scene.path + "'s LevelEntry needs a LevelDefinition and a Planet with a MeshFilter and MeshRenderer.";
                return false;
            }

            Mesh mesh = BakeAsset(definition);
            Undo.RecordObject(filter, "Bake Planet Mesh");
            filter.sharedMesh = mesh;

            // Slot 1 is blocking Relief. A missing one shows the ground material until the Environment kit gives it the blocking look.
            Material[] materials = renderer.sharedMaterials;
            if (materials.Length < 2)
            {
                Undo.RecordObject(renderer, "Bake Planet Mesh");
                var slots = new Material[2];
                slots[GroundSubmesh] = materials.Length > 0 ? materials[0] : null;
                slots[BlockingSubmesh] = slots[GroundSubmesh];
                renderer.sharedMaterials = slots;
            }

            message = "Bake Planet Mesh: baked " + AssetDatabase.GetAssetPath(mesh) + " for " + scene.path + ".";
            return true;
        }

        private static LevelEntry FindEntry(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var entry = root.GetComponentInChildren<LevelEntry>(true);
                if (entry != null)
                {
                    return entry;
                }
            }

            return null;
        }

        private static LevelDefinition Definition(LevelEntry entry)
        {
            return new SerializedObject(entry).FindProperty("_definition").objectReferenceValue as LevelDefinition;
        }

        private static void AddTriangle(Relief relief, Vector3[] vertices, int a, int b, int c, List<int> ground, List<int> blocking)
        {
            Vector3 centre = vertices[a] + vertices[b] + vertices[c];
            List<int> target = relief.IsBlockingAt(centre) ? blocking : ground;

            // Unity draws the side that cross(b - a, c - a) points to: keep it facing out, whatever the cube face's orientation.
            bool facesOut = Vector3.Dot(Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]), centre) > 0f;
            target.Add(a);
            target.Add(facesOut ? b : c);
            target.Add(facesOut ? c : b);
        }

        private static Vector3 Surface(Relief relief, Vector3 direction, float planetRadius)
        {
            return direction * (planetRadius + relief.HeightAt(direction));
        }

        // The normal from the height function's slope, so cube-face seams get matching normals and stay invisible.
        private static Vector3 SurfaceNormal(Relief relief, Vector3 direction, float planetRadius)
        {
            const float Step = 0.02f;
            Vector3 tangentA = Vector3.Cross(direction, Mathf.Abs(direction.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 tangentB = Vector3.Cross(direction, tangentA);
            float angle = Step / planetRadius;
            Vector3 alongA = Surface(relief, direction + (tangentA * angle), planetRadius) - Surface(relief, direction - (tangentA * angle), planetRadius);
            Vector3 alongB = Surface(relief, direction + (tangentB * angle), planetRadius) - Surface(relief, direction - (tangentB * angle), planetRadius);
            Vector3 normal = Vector3.Cross(alongB, alongA).normalized;
            return Vector3.Dot(normal, direction) < 0f ? -normal : normal;
        }

        private static void CubeFace(int face, out Vector3 normal, out Vector3 axisA, out Vector3 axisB)
        {
            switch (face)
            {
                case 0: normal = Vector3.up; break;
                case 1: normal = Vector3.down; break;
                case 2: normal = Vector3.left; break;
                case 3: normal = Vector3.right; break;
                case 4: normal = Vector3.forward; break;
                default: normal = Vector3.back; break;
            }

            axisA = new Vector3(normal.y, normal.z, normal.x);
            axisB = Vector3.Cross(normal, axisA);
        }

        // An even spread of cube points onto the sphere, so cells stay close in size.
        private static Vector3 CubeToSphere(Vector3 normal, Vector3 axisA, Vector3 axisB, float u, float v)
        {
            Vector3 p = normal + ((u - 0.5f) * 2f * axisA) + ((v - 0.5f) * 2f * axisB);
            float x2 = p.x * p.x;
            float y2 = p.y * p.y;
            float z2 = p.z * p.z;
            return new Vector3(
                p.x * Mathf.Sqrt(1f - (y2 / 2f) - (z2 / 2f) + (y2 * z2 / 3f)),
                p.y * Mathf.Sqrt(1f - (x2 / 2f) - (z2 / 2f) + (x2 * z2 / 3f)),
                p.z * Mathf.Sqrt(1f - (x2 / 2f) - (y2 / 2f) + (x2 * y2 / 3f))).normalized;
        }
    }
}
