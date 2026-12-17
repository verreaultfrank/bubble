using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Bubbling.Art.Editor
{
    /// <summary>
    /// Dresses the six Grass Level scenes (#52): the Planet gets its baked mesh with the kit's Planet materials, and the
    /// placeholder Stones and Flowers make way for one combined mesh of Grass kit props per Level, laid out from a seeded
    /// layout of its own. Scenes hold art only: the LevelDefinition is read, never written.
    /// Menu: Bubbling > Art > Dress Grass Levels. Batchmode: -executeMethod Bubbling.Art.Editor.GrassLevelDresser.DressAll
    /// Screenshots and stats (with graphics): Bubbling > Art > Capture Grass Levels, or
    /// -executeMethod Bubbling.Art.Editor.GrassLevelDresser.CaptureAll
    /// </summary>
    public static class GrassLevelDresser
    {
        public const string LevelFolder = "Assets/Levels/Grass";
        public const string DressingFolder = "Assets/Art/Grass/Levels";
        public const string DressingName = "Dressing";
        public const string DressingModelFolder = "Assets/Art/Grass/Models/Levels";
        public const string LayoutFile = "tools/blender/grass_levels.json";

        /// <summary>The most triangles (one pass) a Level's dressing may have: the budget is 40,000 (ADR 0010); this keeps headroom.</summary>
        public const int DressingTriangleCap = 30000;

        // PlanetMeshBaker (Bubbling.Editor) bakes the open scene's Planet. Bubbling.Art.Editor references none of our
        // assemblies (ADR 0008), so it runs the bake through its menu item.
        private const string BakeMenu = "Bubbling/Bake Planet Mesh";
        private const string GrassFolder = "Assets/Art/Grass";
        private const string OutputFolder = "Assets/Art/Reference/Captures~";
        private const string OutlinePass = "SRPDefaultUnlit";
        private const int Width = 1170;
        private const int Height = 2532;
        private const string DefaultBlender = "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe";

        private const string Pink = "Grass_FlowerPink";
        private const string Yellow = "Grass_FlowerYellow";
        private const string Bush = "Grass_Bush";

        // The placeholder dressing #48 put on each Planet.
        private static readonly string[] Placeholders = { "Stone", "Flower" };

        /// <summary>The tallest a prop may stand, in metres, so on the Leash camera none hides a Bubble shadow (grass-levels.md, Level data, #183).</summary>
        public const float MaxPropHeight = 1f;

        // Each prop's height in metres at scale 1 (tools/blender/grass_kit.py): a prop's scale is capped to MaxPropHeight.
        private static readonly Dictionary<string, float> Heights = new Dictionary<string, float>
        {
            [Pink] = 0.86f,
            [Yellow] = 0.86f,
            [Bush] = 1.3f,
        };

        // Each prop's footprint radius in metres at scale 1, for spacing.
        private static readonly Dictionary<string, float> Footprints = new Dictionary<string, float>
        {
            [Pink] = 0.32f,
            [Yellow] = 0.32f,
            [Bush] = 1.05f,
        };

        // The Planet radius of each PlanetRadiusStep (Small, Medium, Large), as Bubbling.Simulation.Levels.PlanetRadii.
        private static readonly float[] PlanetRadii = { 6f, 10f, 15f };

        // Each Level's own layout. No Trees: the camera looks straight down on the player, who walks anywhere, and a canopy
        // would hide them. No Mushrooms: from that camera their red caps read as the player's red cap (#51 moved the Bubble off
        // red for the same reason). No Relief ridges: Grass has no blocking Relief, and only blocking Relief may look blocking.
        // A flower is about 550 triangles and a bush 1,150, so flowers carry most of the look.
        private static readonly Layout[] Layouts =
        {
            // #183 halved every Planet, so each Level keeps its props per square metre: about a quarter of the props it had
            // (Grass 6, from the 20 m to the 15 m Planet, about 56 %). No prop within 2.5 m of the start or on a spawn point.

            // Grass 1, Introduce, large and flat: two drifts of flowers, a lone bush, one ring of yellow flowers.
            new Layout(1, 1101, 3f,
                new Drift(Spot.Anywhere, 1, 3, 4, 2.4f, 0.95f, 1.15f, Pink, Pink, Yellow),
                new Drift(Spot.Anywhere, 1, 2, 3, 2.2f, 0.95f, 1.1f, Yellow, Yellow, Pink),
                new Drift(Spot.Anywhere, 1, 1, 1, 0f, 0.7f, 0.75f, Bush),
                new Drift(Spot.Anywhere, 1, 6, 6, 1.4f, 0.95f, 1.05f, Yellow) { Ring = true }),

            // Grass 2, Practice, gently rolling: flowers ring the feet of the two tallest hills, where Bubbles A and B start, so
            // their tops stay bare; bushes crown the next two, H4 and H5. A yellow drift between.
            new Layout(2, 1202, 3f,
                new Drift(Spot.HillTop, 1, 1, 1, 0.9f, 0.7f, 0.75f, Bush) { Hills = 4 },
                new Drift(Spot.HillFoot, 1, 4, 4, 0f, 0.95f, 1.1f, Pink, Yellow) { Hills = 2 },
                new Drift(Spot.Anywhere, 1, 2, 3, 2f, 0.95f, 1.1f, Yellow)),

            // Grass 3, Twist, small Planet: sparse, so the far side stays readable as it comes round; a ring of pink flowers.
            new Layout(3, 1303, 2.5f,
                new Drift(Spot.Anywhere, 1, 4, 4, 1.1f, 0.85f, 0.95f, Pink) { Ring = true },
                new Drift(Spot.Anywhere, 1, 2, 2, 1.3f, 0.85f, 1f, Yellow, Pink),
                new Drift(Spot.Anywhere, 1, 1, 1, 0f, 0.65f, 0.7f, Bush)),

            // Grass 4, Remix: a bush on each of the two tall hills ahead, a few flowers round their feet, a pink drift. The
            // lower far-side hills (#167) stay bare.
            new Layout(4, 1404, 2.5f,
                new Drift(Spot.HillTop, 1, 1, 1, 0f, 0.7f, 0.75f, Bush) { Hills = 2 },
                new Drift(Spot.HillFoot, 1, 3, 3, 0f, 0.95f, 1.05f, Yellow) { Hills = 2 },
                new Drift(Spot.Anywhere, 1, 2, 3, 1.8f, 0.95f, 1.1f, Pink, Pink, Yellow)),

            // Grass 5, Pressure, many Bubbles: low, small flower tufts only, so the ground and every Bubble shadow stay clear.
            new Layout(5, 1505, 2.5f,
                new Drift(Spot.Anywhere, 3, 2, 3, 1.1f, 0.85f, 0.95f, Yellow, Pink)),

            // Grass 6, Finale: a showpiece garland of flowers in a ring round the player start, bushes just outside it.
            new Layout(6, 1606, 2.5f,
                new Drift(Spot.Garland, 1, 18, 18, 10.5f, 0.95f, 1.1f, Pink, Yellow),
                new Drift(Spot.Garland, 1, 3, 3, 12.3f, 0.7f, 0.75f, Bush),
                new Drift(Spot.Anywhere, 1, 3, 4, 1.6f, 0.9f, 1.05f, Yellow, Pink)),
        };

        private enum Spot
        {
            Anywhere,
            HillTop,
            HillFoot,
            Garland,
        }

        [MenuItem("Bubbling/Art/Dress Grass Levels")]
        public static void DressAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // 1. Each Level: bake its Planet, give it its ground, clear the placeholders and lay out its props.
            var levels = new List<(Layout layout, float radius, List<Placement> placements, (int triangles, Bounds bounds) expected, string report)>();
            foreach (Layout layout in Layouts)
            {
                levels.Add(Prepare(layout));
            }

            // 2. Blender joins each Level's props into one FBX (tools/blender/grass_levels.py), from the kit's own builders.
            WriteLayoutFile(levels.Select(l => (l.layout.Level, l.radius, l.placements)));
            RunBlender();
            AssetDatabase.Refresh();

            // 3. Each Level's Planet gets its dressing, checked against the mesh the layout should make.
            var report = new StringBuilder();
            foreach ((Layout layout, _, _, (int triangles, Bounds bounds) expected, string line) in levels)
            {
                Attach(layout, expected.triangles, expected.bounds);
                report.AppendLine(line);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[GrassLevelDresser]\n" + report);
        }

        [MenuItem("Bubbling/Art/Capture Grass Levels")]
        public static void CaptureAll()
        {
            Directory.CreateDirectory(OutputFolder);
            var stats = new StringBuilder();
            stats.AppendLine($"Grass Levels from the gameplay camera at the player start, {Width} x {Height} (iPhone 12, portrait)");

            // The first frame would otherwise draw before the grass patch variant has compiled.
            bool asyncCompilation = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                foreach (Layout layout in Layouts)
                {
                    stats.AppendLine(Capture(layout));
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncCompilation;
            }

            File.WriteAllText(Path.Combine(OutputFolder, "grass_levels_stats.txt"), stats.ToString());
            Debug.Log("[GrassLevelDresser]\n" + stats);
        }

        private static string ScenePath(int level) => $"{LevelFolder}/Grass{level}.unity";

        private static (Layout, float, List<Placement>, (int, Bounds), string) Prepare(Layout layout)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath(layout.Level), OpenSceneMode.Single);
            Component planet = Planet(scene, out SerializedObject definition);
            float planetRadius = PlanetRadii[definition.FindProperty("_planetRadiusStep").intValue];

            // Bake the Planet, Relief or not, so every Grass Planet draws the kit's Planet materials on the same mesh.
            if (!EditorApplication.ExecuteMenuItem(BakeMenu))
            {
                throw new System.InvalidOperationException($"The menu item {BakeMenu} is missing.");
            }

            var renderer = planet.GetComponent<MeshRenderer>();
            Mesh planetMesh = planet.GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterials = new[]
            {
                SaveGround(layout),
                Load<Material>($"{GrassFolder}/Materials/M_Grass_PlanetBlocking.mat"),
            };
            Quiet(renderer);

            Transform planetTransform = planet.transform;
            for (int i = planetTransform.childCount - 1; i >= 0; i--)
            {
                GameObject child = planetTransform.GetChild(i).gameObject;
                if (Placeholders.Contains(child.name) || child.name == DressingName)
                {
                    Object.DestroyImmediate(child);
                }
            }

            List<Placement> placements = Lay(layout, planetRadius, Hills(definition, planetRadius), Spawns(definition), planetMesh);
            Mesh expected = Combine(placements, planetRadius, $"Grass{layout.Level}_Dressing");
            // Kept as counts only: opening the next scene unloads a mesh that is not an asset.
            int triangles = expected.triangles.Length / 3;
            Bounds bounds = expected.bounds;
            Object.DestroyImmediate(expected);
            if (triangles > DressingTriangleCap)
            {
                throw new System.InvalidOperationException($"Grass {layout.Level}'s dressing has {triangles} triangles, over the cap of {DressingTriangleCap}: thin its layout.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string counts = string.Join(", ", placements.GroupBy(p => p.Prefab).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key}"));
            return (layout, planetRadius, placements, (triangles, bounds), $"Grass {layout.Level}: {placements.Count} props ({counts}), {triangles} triangles in one renderer.");
        }

        // Puts the Level's dressing FBX on its Planet, after checking it is the mesh the layout makes: a wrong axis
        // conversion or a kit mesh that changed shows up here, not on the screen.
        private static void Attach(Layout layout, int expectedTriangles, Bounds want)
        {
            string path = DressingModelPath(layout.Level);
            Mesh dressing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
            if (dressing == null)
            {
                throw new System.InvalidOperationException($"{path} is missing: tools/blender/grass_levels.py did not write it.");
            }

            int triangles = dressing.triangles.Length / 3;
            Bounds got = dressing.bounds;
            const float Tolerance = 1e-3f;
            if (triangles != expectedTriangles || (got.center - want.center).magnitude > Tolerance || (got.size - want.size).magnitude > Tolerance)
            {
                throw new System.InvalidOperationException(
                    $"{path} ({triangles} triangles, bounds {got.center:F4} {got.size:F4}) is not the layout's mesh ({expectedTriangles} triangles, bounds {want.center:F4} {want.size:F4}).");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath(layout.Level), OpenSceneMode.Single);
            Component planet = Planet(scene, out _);
            var dressed = new GameObject(DressingName);
            dressed.transform.SetParent(planet.transform, false);
            dressed.AddComponent<MeshFilter>().sharedMesh = dressing;
            var renderer = dressed.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Load<Material>($"{GrassFolder}/Materials/M_Grass_Props.mat");
            Quiet(renderer);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Component Planet(Scene scene, out SerializedObject definition)
        {
            Component entry = FindComponent(scene, "LevelEntry");
            if (entry == null)
            {
                throw new System.InvalidOperationException($"{scene.path} has no LevelEntry.");
            }

            var serializedEntry = new SerializedObject(entry);
            Object asset = serializedEntry.FindProperty("_definition").objectReferenceValue;
            var planet = serializedEntry.FindProperty("_planet").objectReferenceValue as Component;
            if (asset == null || planet == null)
            {
                throw new System.InvalidOperationException($"{scene.path}'s LevelEntry needs a LevelDefinition and a Planet.");
            }

            definition = new SerializedObject(asset);
            return planet;
        }

        private static string DressingModelPath(int level) => $"{DressingModelFolder}/Grass{level}_Dressing.fbx";

        // tools/blender/grass_levels.json: each Level's props, as the kit mesh and its matrix into the Planet's unit space.
        private static void WriteLayoutFile(IEnumerable<(int level, float radius, List<Placement> placements)> levels)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            var json = new StringBuilder();
            json.Append("{\n  \"note\": \"Written by GrassLevelDresser (Bubbling > Art > Dress Grass Levels, #52). Do not edit: change its Layouts.\",\n  \"levels\": [\n");
            bool firstLevel = true;
            foreach ((int level, float radius, List<Placement> placements) in levels)
            {
                json.Append(firstLevel ? string.Empty : ",\n");
                firstLevel = false;
                json.Append($"    {{\"level\": {level}, \"props\": [\n");
                for (int i = 0; i < placements.Count; i++)
                {
                    Matrix4x4 m = placements[i].ToPlanet(radius);
                    var values = new float[16];
                    for (int row = 0; row < 4; row++)
                    {
                        for (int column = 0; column < 4; column++)
                        {
                            values[(row * 4) + column] = m[row, column];
                        }
                    }

                    string matrix = string.Join(", ", values.Select(v => v.ToString("R", culture)));
                    json.Append($"      {{\"mesh\": \"{placements[i].Prefab}\", \"matrix\": [{matrix}]}}{(i < placements.Count - 1 ? "," : string.Empty)}\n");
                }

                json.Append("    ]}");
            }

            json.Append("\n  ]\n}\n");
            File.WriteAllText(LayoutFile, json.ToString().Replace("\r\n", "\n"));
        }

        // Blender: the BLENDER environment variable, or Blender 4.5's default Windows install.
        private static void RunBlender()
        {
            string blender = System.Environment.GetEnvironmentVariable("BLENDER");
            if (string.IsNullOrEmpty(blender))
            {
                blender = DefaultBlender;
            }

            if (!File.Exists(blender))
            {
                throw new System.InvalidOperationException($"Blender is not at {blender}: set BLENDER to blender.exe (4.5), or run tools/blender/grass_levels.py by hand and dress again.");
            }

            var start = new System.Diagnostics.ProcessStartInfo(blender, "-b --factory-startup -P tools/blender/grass_levels.py")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = Directory.GetCurrentDirectory(),
            };
            using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd();
                string errors = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0 || !output.Contains("[grass_kit] Grass6_Dressing.fbx"))
                {
                    throw new System.InvalidOperationException($"tools/blender/grass_levels.py failed (exit {process.ExitCode}):\n{output}\n{errors}");
                }

                Debug.Log("[GrassLevelDresser] Blender:\n" + string.Join("\n", output.Split('\n').Where(line => line.StartsWith("[grass_kit]"))));
            }
        }

        private static string Capture(Layout layout)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath(layout.Level), OpenSceneMode.Single);
            Component entry = FindComponent(scene, "LevelEntry");
            var serializedEntry = new SerializedObject(entry);
            var serializedDefinition = new SerializedObject(serializedEntry.FindProperty("_definition").objectReferenceValue);
            float planetRadius = PlanetRadii[serializedDefinition.FindProperty("_planetRadiusStep").intValue];
            var planet = (Component)serializedEntry.FindProperty("_planet").objectReferenceValue;
            planet.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            planet.transform.localScale = Vector3.one * (planetRadius * 2f);

            // The player as the Level places them at runtime: on the surface at the player start, facing +Z.
            var player = (Component)serializedEntry.FindProperty("_player").objectReferenceValue;
            player.transform.SetPositionAndRotation(Vector3.up * planetRadius, Quaternion.identity);

            // As LeashCamera places itself over the player start: on a sphere of 2.5 radii plus 10 m, looking at the centre.
            var leash = (Component)serializedEntry.FindProperty("_camera").objectReferenceValue;
            var serializedLeash = new SerializedObject(leash);
            float height = (planetRadius * serializedLeash.FindProperty("_heightInRadii").floatValue) + serializedLeash.FindProperty("_extraHeight").floatValue;
            Quaternion look = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            leash.transform.SetPositionAndRotation(Vector3.up * height, look);
            var sun = serializedLeash.FindProperty("_sun").objectReferenceValue as Light;
            if (sun != null)
            {
                sun.transform.rotation = look * Quaternion.Euler(serializedLeash.FindProperty("_sunOffsetEuler").vector3Value);
            }

            Camera camera = leash.GetComponent<Camera>();
            Save(camera, $"grass{layout.Level}_dressed.png");

            // A second, low view from behind the start, looking ahead (+Z), to show the props standing on the Relief.
            Vector3 position = new Vector3(0f, planetRadius + 9f, -16f);
            Vector3 target = new Vector3(0f, planetRadius - 2f, 10f);
            leash.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            Save(camera, $"grass{layout.Level}_dressed_oblique.png", Height, Width);

            // Capturing moved the camera, sun and Planet; leave the scene as it is saved.
            EditorSceneManager.OpenScene(ScenePath(layout.Level), OpenSceneMode.Single);
            return Stats(layout.Level);
        }

        // Triangles and draw passes of the world (MeshRenderers and SkinnedMeshRenderers, Bubbles not yet spawned).
        private static string Stats(int level)
        {
            long triangles = 0;
            long dressingTriangles = 0;
            int passes = 0;
            var materials = new HashSet<Material>();
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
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

                int count = mesh.triangles.Length / 3;
                triangles += count;
                if (renderer.gameObject.name == DressingName)
                {
                    dressingTriangles += count;
                }

                for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                {
                    Material material = renderer.sharedMaterials[i];
                    if (material == null || (i < mesh.subMeshCount && mesh.GetSubMesh(i).indexCount == 0))
                    {
                        continue; // An empty submesh, such as blocking Relief on a Planet with none, draws nothing.
                    }

                    materials.Add(material);
                    passes += material.GetShaderPassEnabled(OutlinePass) ? 2 : 1;
                }
            }

            return $"Grass {level}: {triangles} triangles one pass ({dressingTriangles} of them dressing), {passes} world draw passes before Bubbles, materials: {string.Join(", ", materials.Select(m => m.name).OrderBy(n => n))}";
        }

        private static void Save(Camera camera, string fileName, int width = Width, int height = Height)
        {
            bool wasEnabled = camera.enabled;
            camera.enabled = true;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;

            // A warm-up frame: in batchmode the first frame of a session drew the ground without its keywords (palette
            // swatch 0 everywhere), even with async shader compilation off.
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            camera.enabled = wasEnabled;
            File.WriteAllBytes(Path.Combine(OutputFolder, fileName), image.EncodeToPNG());
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }

        // The centres and radii (as angles) of a Level's Relief hills, placed as Relief.For places a feature: out from the
        // player start (up, facing +Z) along the bearing's great circle by the arc.
        private static List<(Vector3 centre, float angle)> Hills(SerializedObject definition, float planetRadius)
        {
            var hills = new List<(Vector3 centre, float angle, float height, int index)>();
            SerializedProperty features = definition.FindProperty("_reliefFeatures");
            for (int i = 0; i < features.arraySize; i++)
            {
                SerializedProperty feature = features.GetArrayElementAtIndex(i);
                if (feature.FindPropertyRelative("_shape").intValue != 0 || feature.FindPropertyRelative("_blocking").boolValue)
                {
                    continue; // Only decorative hills; Grass has no other Relief.
                }

                Vector3 centre = AlongGreatCircle(
                    feature.FindPropertyRelative("_bearingDegrees").floatValue,
                    feature.FindPropertyRelative("_arcDegrees").floatValue);
                hills.Add((centre, feature.FindPropertyRelative("_radius").floatValue / planetRadius, feature.FindPropertyRelative("_height").floatValue, i));
            }

            // Tallest first, so a drift that dresses only some hills dresses the ones that read from the camera (#167).
            return hills
                .OrderByDescending(hill => hill.height)
                .ThenByDescending(hill => hill.angle)
                .ThenBy(hill => hill.index)
                .Select(hill => (hill.centre, hill.angle))
                .ToList();
        }

        // Each Bubble spawn's point on the unit sphere and its Bubble's radius (BubbleKitBuilder.Radii), so no prop stands on it.
        private static List<(Vector3 point, float radius)> Spawns(SerializedObject definition)
        {
            var spawns = new List<(Vector3, float)>();
            SerializedProperty list = definition.FindProperty("_bubbleSpawns");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty spawn = list.GetArrayElementAtIndex(i);
                int size = Mathf.Clamp(spawn.FindPropertyRelative("_size").intValue, 1, BubbleKitBuilder.Radii.Length);
                spawns.Add((
                    AlongGreatCircle(spawn.FindPropertyRelative("_bearingDegrees").floatValue, spawn.FindPropertyRelative("_arcDegrees").floatValue),
                    BubbleKitBuilder.Radii[size - 1]));
            }

            return spawns;
        }

        // True when a prop would stand under a Bubble spawn: within the Bubble's radius plus the prop's footprint of its point.
        private static bool OnSpawn(List<(Vector3 point, float radius)> spawns, string prefab, float scale, Vector3 direction, float planetRadius)
        {
            float footprint = Footprints[prefab] * scale;
            foreach ((Vector3 point, float radius) in spawns)
            {
                if (Vector3.Angle(direction, point) * Mathf.Deg2Rad * planetRadius < radius + footprint)
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector3 AlongGreatCircle(float bearingDegrees, float arcDegrees)
        {
            Vector3 bearing = Quaternion.AngleAxis(bearingDegrees, Vector3.up) * Vector3.forward;
            float arc = arcDegrees * Mathf.Deg2Rad;
            return ((Vector3.up * Mathf.Cos(arc)) + (bearing * Mathf.Sin(arc))).normalized;
        }

        private static List<Placement> Lay(Layout layout, float planetRadius, List<(Vector3 centre, float angle)> hills, List<(Vector3 point, float radius)> spawns, Mesh planetMesh)
        {
            var random = new System.Random(layout.Seed);
            var placements = new List<Placement>();
            float clearAngle = layout.ClearRadius / planetRadius;

            // The Planet's surface, for standing props on the Relief: a collider on the baked mesh, scaled as PlanetView
            // scales it.
            var surface = new GameObject("GrassLevelDresserSurface") { hideFlags = HideFlags.HideAndDontSave };
            surface.transform.localScale = Vector3.one * (planetRadius * 2f);
            surface.AddComponent<MeshCollider>().sharedMesh = planetMesh;
            Physics.SyncTransforms();
            try
            {
                foreach (Drift drift in layout.Drifts)
                {
                    foreach ((Vector3 centre, float spread, int count) in Clusters(drift, random, planetRadius, hills, clearAngle))
                    {
                        for (int i = 0; i < count; i++)
                        {
                            string prefab = drift.Prefabs[random.Next(drift.Prefabs.Length)];
                            float scale = Mathf.Min(Mathf.Lerp(drift.MinScale, drift.MaxScale, (float)random.NextDouble()), MaxPropHeight / Heights[prefab]);
                            bool onRing = drift.Ring || drift.Spot == Spot.HillFoot || drift.Spot == Spot.Garland;
                            for (int attempt = 0; attempt < 16; attempt++)
                            {
                                Vector3 direction = onRing
                                    ? OnRing(centre, spread, (i + ((float)random.NextDouble() * 0.3f)) / count, attempt, random)
                                    : Offset(centre, spread * Mathf.Sqrt((float)random.NextDouble()), (float)random.NextDouble() * 360f);
                                if (Vector3.Angle(direction, Vector3.up) * Mathf.Deg2Rad < clearAngle || Crowded(placements, prefab, scale, direction, planetRadius) || OnSpawn(spawns, prefab, scale, direction, planetRadius))
                                {
                                    continue;
                                }

                                placements.Add(new Placement(prefab, direction, SurfaceRadius(direction, planetRadius), (float)random.NextDouble() * 360f, scale));
                                break;
                            }
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(surface);
            }

            return placements;
        }

        // Each cluster of a drift: its centre, its spread (an angle) and how many props it gets.
        private static IEnumerable<(Vector3 centre, float spread, int count)> Clusters(Drift drift, System.Random random, float planetRadius, List<(Vector3 centre, float angle)> hills, float clearAngle)
        {
            float spread = drift.Spread / planetRadius;
            switch (drift.Spot)
            {
                case Spot.HillTop:
                    foreach ((Vector3 centre, float angle) in hills.Take(drift.Hills))
                    {
                        yield return (centre, Mathf.Min(spread, angle * 0.5f), Count(drift, random));
                    }

                    break;
                case Spot.HillFoot:
                    foreach ((Vector3 centre, float angle) in hills.Take(drift.Hills))
                    {
                        yield return (centre, angle * 1.05f, Count(drift, random));
                    }

                    break;
                case Spot.Garland:
                    // A circle round the player start, at the spread (metres along the surface), so the opening view shows it.
                    yield return (Vector3.up, spread, Count(drift, random));
                    break;
                default:
                    for (int i = 0; i < drift.Clusters; i++)
                    {
                        Vector3 centre;
                        do
                        {
                            centre = RandomDirection(random);
                        }
                        while (Vector3.Angle(centre, Vector3.up) * Mathf.Deg2Rad < clearAngle + spread);

                        yield return (centre, spread, Count(drift, random));
                    }

                    break;
            }
        }

        private static int Count(Drift drift, System.Random random) => random.Next(drift.MinProps, drift.MaxProps + 1);

        // A point on the circle of an angle round a centre, at a share of the way round, nudged a little on retries.
        private static Vector3 OnRing(Vector3 centre, float angle, float share, int attempt, System.Random random)
        {
            float bearing = (share * 360f) + (attempt * 4f);
            float wobble = attempt == 0 ? 0f : ((float)random.NextDouble() - 0.5f) * angle * 0.08f;
            return Offset(centre, angle + wobble, bearing);
        }

        // The direction an angle away from a centre, along a bearing round it.
        private static Vector3 Offset(Vector3 centre, float angle, float bearingDegrees)
        {
            Vector3 reference = Mathf.Abs(Vector3.Dot(centre, Vector3.forward)) < 0.9f ? Vector3.forward : Vector3.right;
            Vector3 tangent = Vector3.ProjectOnPlane(reference, centre).normalized;
            tangent = Quaternion.AngleAxis(bearingDegrees, centre) * tangent;
            return ((centre * Mathf.Cos(angle)) + (tangent * Mathf.Sin(angle))).normalized;
        }

        private static Vector3 RandomDirection(System.Random random)
        {
            float z = ((float)random.NextDouble() * 2f) - 1f;
            float phi = (float)random.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Sqrt(1f - (z * z));
            return new Vector3(r * Mathf.Cos(phi), z, r * Mathf.Sin(phi));
        }

        private static bool Crowded(List<Placement> placements, string prefab, float scale, Vector3 direction, float planetRadius)
        {
            float footprint = Footprints[prefab] * scale;
            foreach (Placement other in placements)
            {
                float distance = Vector3.Angle(direction, other.Direction) * Mathf.Deg2Rad * planetRadius;
                if (distance < footprint + (Footprints[other.Prefab] * other.Scale))
                {
                    return true;
                }
            }

            return false;
        }

        private static float SurfaceRadius(Vector3 direction, float planetRadius)
        {
            float reach = planetRadius * 2f;
            return Physics.Raycast(direction * reach, -direction, out RaycastHit hit, reach) ? reach - hit.distance : planetRadius;
        }

        // Every prop in one mesh, in the Planet's unit-diameter space (PlanetView scales it by twice the radius), so the
        // dressing is one renderer: one toon and one outline draw for the whole Level.
        private static Mesh Combine(List<Placement> placements, float planetRadius, string name)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var meshes = new Dictionary<string, Mesh>();
            foreach (Placement placement in placements)
            {
                if (!meshes.TryGetValue(placement.Prefab, out Mesh mesh))
                {
                    mesh = Load<GameObject>($"{GrassFolder}/Prefabs/{placement.Prefab}.prefab").GetComponent<MeshFilter>().sharedMesh;
                    meshes.Add(placement.Prefab, mesh);
                }

                Quaternion rotation = placement.Rotation;
                Matrix4x4 toPlanet = placement.ToPlanet(planetRadius);

                int first = vertices.Count;
                Vector3[] meshVertices = mesh.vertices;
                Vector3[] meshNormals = mesh.normals;
                Vector2[] meshUvs = mesh.uv;
                for (int v = 0; v < meshVertices.Length; v++)
                {
                    vertices.Add(toPlanet.MultiplyPoint3x4(meshVertices[v]));
                    normals.Add(rotation * meshNormals[v]);
                    uvs.Add(meshUvs[v]);
                }

                foreach (int index in mesh.triangles)
                {
                    triangles.Add(first + index);
                }
            }

            var combined = new Mesh
            {
                name = name,
                indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            combined.SetVertices(vertices);
            combined.SetNormals(normals);
            combined.SetUVs(0, uvs);
            combined.SetTriangles(triangles, 0);
            combined.RecalculateBounds();
            return combined;
        }

        // The Level's own copy of M_Grass_Ground, with the grass patch field turned by a rotation from the Level's seed, so
        // no two Levels show the same patches round the player start. Copied again on every run, so a rebuilt kit carries over.
        private static Material SaveGround(Layout layout)
        {
            Material kit = Load<Material>($"{GrassFolder}/Materials/M_Grass_Ground.mat");
            EnsureFolder(DressingFolder);
            string path = $"{DressingFolder}/M_Grass_Ground_Grass{layout.Level}.mat";
            Material ground = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (ground == null)
            {
                ground = new Material(kit);
                AssetDatabase.CreateAsset(ground, path);
            }

            ground.shader = kit.shader;
            ground.CopyPropertiesFromMaterial(kit);
            ground.shaderKeywords = kit.shaderKeywords;
            ground.enableInstancing = kit.enableInstancing;
            ground.SetShaderPassEnabled(OutlinePass, kit.GetShaderPassEnabled(OutlinePass));

            var random = new System.Random(layout.Seed + 7);
            Quaternion rotation = Quaternion.Euler((float)random.NextDouble() * 360f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 360f);
            SetSavedVector(ground, "_PatchRotation", new Vector4(rotation.x, rotation.y, rotation.z, rotation.w));
            AssetDatabase.SaveAssetIfDirty(ground);
            return ground;
        }

        // Writes a vector into the material's saved properties. Material.SetVector alone did not reach the saved file in
        // batchmode, so the next import put the shader default back.
        private static void SetSavedVector(Material material, string property, Vector4 value)
        {
            var serialized = new SerializedObject(material);
            SerializedProperty colours = serialized.FindProperty("m_SavedProperties.m_Colors");
            SerializedProperty entry = null;
            for (int i = 0; i < colours.arraySize; i++)
            {
                SerializedProperty candidate = colours.GetArrayElementAtIndex(i);
                if (candidate.FindPropertyRelative("first").stringValue == property)
                {
                    entry = candidate;
                    break;
                }
            }

            if (entry == null)
            {
                colours.InsertArrayElementAtIndex(colours.arraySize);
                entry = colours.GetArrayElementAtIndex(colours.arraySize - 1);
                entry.FindPropertyRelative("first").stringValue = property;
            }

            entry.FindPropertyRelative("second").colorValue = new Color(value.x, value.y, value.z, value.w);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            material.SetVector(property, value);
            EditorUtility.SetDirty(material);
        }

        private static void Quiet(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static Component FindComponent(Scene scene, string typeName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour != null && behaviour.GetType().Name == typeName)
                    {
                        return behaviour;
                    }
                }
            }

            return null;
        }

        private static T Load<T>(string path)
            where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new System.InvalidOperationException($"{path} is missing: rebuild the Grass kit (Bubbling > Art > Rebuild Grass Kit).");
            }

            return asset;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private readonly struct Placement
        {
            public Placement(string prefab, Vector3 direction, float surfaceRadius, float yaw, float scale)
            {
                Prefab = prefab;
                Direction = direction;
                SurfaceRadius = surfaceRadius;
                Yaw = yaw;
                Scale = scale;
            }

            public string Prefab { get; }

            public Vector3 Direction { get; }

            public float SurfaceRadius { get; }

            public float Yaw { get; }

            public float Scale { get; }

            public Quaternion Rotation => Quaternion.FromToRotation(Vector3.up, Direction) * Quaternion.AngleAxis(Yaw, Vector3.up);

            // From the prop's own space into the Planet's unit-diameter space. Sunk a little, so a prop on a slope never
            // floats on its downhill side.
            public Matrix4x4 ToPlanet(float planetRadius)
            {
                Vector3 position = Direction * (SurfaceRadius - (0.06f * Scale));
                return Matrix4x4.Scale(Vector3.one * (0.5f / planetRadius)) * Matrix4x4.TRS(position, Rotation, Vector3.one * Scale);
            }
        }

        // One Level's layout: its seed, the clear radius round the player start (metres) and its drifts of props.
        private sealed class Layout
        {
            public Layout(int level, int seed, float clearRadius, params Drift[] drifts)
            {
                Level = level;
                Seed = seed;
                ClearRadius = clearRadius;
                Drifts = drifts;
            }

            public int Level { get; }

            public int Seed { get; }

            public float ClearRadius { get; }

            public Drift[] Drifts { get; }
        }

        // A kind of cluster: where its clusters go, how many, how many props each, how far they spread (metres) and
        // which props, picked evenly from the list (repeat a prop to weight it). A ring puts the props on its circle.
        private sealed class Drift
        {
            public Drift(Spot spot, int clusters, int minProps, int maxProps, float spread, float minScale, float maxScale, params string[] prefabs)
            {
                Spot = spot;
                Clusters = clusters;
                MinProps = minProps;
                MaxProps = maxProps;
                Spread = spread;
                MinScale = minScale;
                MaxScale = maxScale;
                Prefabs = prefabs;
            }

            public Spot Spot { get; }

            public int Clusters { get; }

            public int MinProps { get; }

            public int MaxProps { get; }

            public float Spread { get; }

            public float MinScale { get; }

            public float MaxScale { get; }

            public string[] Prefabs { get; }

            public bool Ring { get; set; }

            /// <summary>For HillTop and HillFoot: dress only this many Hill features, the tallest first (ties: the wider, then the first listed).</summary>
            public int Hills { get; set; } = int.MaxValue;
        }
    }
}
