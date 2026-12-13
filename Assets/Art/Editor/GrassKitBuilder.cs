using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bubbling.Art.Editor
{
    /// <summary>
    /// Rebuilds the Grass kit's Unity side (Tickets #49, #128) from the files tools/blender/grass_kit.py writes:
    /// the kit materials, one prefab per mesh, and the reference scene that shows every kit piece, on the Reference
    /// Planet and on a Planet baked from Relief by #44, with the player (#50, PlayerBuilder) and a line-up of its clips, and
    /// the rubber Bubble (#51, BubbleKitBuilder) in its four sizes, in flight and in a line-up, with a spot for its effects.
    /// Menu: Bubbling > Art > Rebuild Grass Kit. Batchmode: -executeMethod Bubbling.Art.Editor.GrassKitBuilder.Build
    /// </summary>
    public static class GrassKitBuilder
    {
        public const string ScenePath = "Assets/Art/Reference/GrassReference.unity";
        public const float PlanetRadius = 10f;

        private const string ShaderName = "Bubbling/Toon";
        private const string OutlinePass = "SRPDefaultUnlit";
        private const string GrassFolder = "Assets/Art/Grass";
        private const string ReferenceFolder = "Assets/Art/Reference";

        /// <summary>A Planet baked by Bubbling > Bake Planet Mesh (#44), shown in the reference scene with the kit's materials.</summary>
        public const string BakedPlanetPath = "Assets/Levels/Test/ReliefTest_Planet.asset";

        /// <summary>The baked Planet's radius (ReliefTest is a Large Planet) and where it sits in the reference scene.</summary>
        public const float BakedPlanetRadius = 30f;
        public static readonly Vector3 BakedPlanetOrigin = new Vector3(200f, 0f, 0f);

        /// <summary>Where the second Reference Planet that holds the player's clip line-up (#50) sits.</summary>
        public static readonly Vector3 LineUpOrigin = new Vector3(-200f, 0f, 0f);

        /// <summary>Where the third Reference Planet that holds the Bubble line-up and the effect spot (#51) sits.</summary>
        public static readonly Vector3 BubbleLineUpOrigin = new Vector3(0f, 0f, 200f);

        /// <summary>The empty object in the air above the Bubble line-up where the capture plays the pop and split effects.</summary>
        public const string VfxSpotName = "VfxSpot";

        /// <summary>The parent of the Bubbles in flight over the main Reference Planet, seen from the GameplayCamera.</summary>
        public const string BubblesInFlightName = "BubblesInFlight";

        // Palette swatch indices (row * 8 + column), as in PALETTE of tools/blender/grass_kit.py.
        private const int GrassLight = 0;
        private const int GrassMid = 1;
        private const int GrassDark = 2;
        private const int RockLight = 8;
        private const int Soil = 26;

        private static readonly Color SkyColour = new Color(0.62f, 0.84f, 0.98f);

        [MenuItem("Bubbling/Art/Rebuild Grass Kit")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>($"{GrassFolder}/Grass_Palette.png");
            if (palette == null)
            {
                throw new System.InvalidOperationException("Grass_Palette.png is missing: run tools/blender/grass_kit.py first.");
            }

            // The Planet ground: bare soil with grass patches that follow the Planet's directions, so they drape over
            // any Planet mesh and its Relief (#128). Works on meshes without UVs, such as a baked Planet.
            Material ground = SaveMaterial($"{GrassFolder}/Materials/M_Grass_Ground.mat", palette, material =>
            {
                material.SetColor("_ShadeColor", new Color(0.72f, 0.8f, 0.86f));
                material.SetFloat("_ShadeStep", -0.05f);
                material.SetFloat("_ShadeSoftness", 0.08f);
                material.SetFloat("_RimStrength", 0f);
                material.SetFloat("_BandStrength", 0f);
                SetPlanetSurface(material, Soil);
                SetKeyword(material, "_GRASS_PATCHES", "_GrassPatches", true);
                material.SetVector("_PatchUV", Pack(Swatch(GrassMid), Swatch(GrassLight)));
                material.SetVector("_PatchEdgeUV", Pack(Swatch(GrassDark), Vector2.zero));
                material.SetFloat("_PatchThreshold", 0.5f);
                material.SetFloat("_PatchEdgeWidth", 0.1f);
                material.SetFloat("_PatchCoreLevel", 1.6f);
                material.SetShaderPassEnabled(OutlinePass, false);
            });

            Material props = SaveMaterial($"{GrassFolder}/Materials/M_Grass_Props.mat", palette, material =>
            {
                material.SetColor("_ShadeColor", new Color(0.66f, 0.7f, 0.9f));
                material.SetFloat("_ShadeStep", 0.05f);
                material.SetFloat("_ShadeSoftness", 0.04f);
                material.SetFloat("_RimStrength", 0.15f);
                material.SetFloat("_BandStrength", 0f);
                material.SetColor("_OutlineColor", new Color(0.13f, 0.25f, 0.12f));
                material.SetFloat("_OutlineWidth", 0.045f);
                material.SetShaderPassEnabled(OutlinePass, true);
            });

            Material blocking = SaveMaterial($"{GrassFolder}/Materials/M_Grass_Blocking.mat", palette, SetBlockingLook);

            // Blocking Relief on a baked Planet (material slot 1 of #44's bake): the same rock look, coloured from one
            // swatch and banded by height above the Planet centre, because the baked mesh has no UVs.
            Material planetBlocking = SaveMaterial($"{GrassFolder}/Materials/M_Grass_PlanetBlocking.mat", palette, material =>
            {
                SetBlockingLook(material);
                SetPlanetSurface(material, RockLight);
            });

            var prefabs = new Dictionary<string, GameObject>
            {
                ["Grass_ReferencePlanet"] = SavePrefab("Grass_ReferencePlanet", GrassFolder, ground),
                ["Grass_ReliefRidge"] = SavePrefab("Grass_ReliefRidge", GrassFolder, blocking),
                ["Grass_FlowerPink"] = SavePrefab("Grass_FlowerPink", GrassFolder, props),
                ["Grass_FlowerYellow"] = SavePrefab("Grass_FlowerYellow", GrassFolder, props),
                ["Grass_Bush"] = SavePrefab("Grass_Bush", GrassFolder, props),
                ["Grass_Tree"] = SavePrefab("Grass_Tree", GrassFolder, props),
                ["Grass_Mushroom"] = SavePrefab("Grass_Mushroom", GrassFolder, props),
                ["Ref_Player"] = SavePrefab("Ref_Player", ReferenceFolder, props),
            };

            // The player (#50) stands in for Ref_Player once PlayerBuilder has made it.
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerBuilder.PrefabPath);
            prefabs["Player"] = player != null ? player : prefabs["Ref_Player"];

            // The rubber Bubble (#51), once BubbleKitBuilder has made it.
            GameObject bubble = AssetDatabase.LoadAssetAtPath<GameObject>(BubbleKitBuilder.BubblePrefabPath);
            if (bubble != null)
            {
                prefabs["Bubble"] = bubble;
            }

            BuildReferenceScene(prefabs, ground, planetBlocking);
            AssetDatabase.SaveAssets();
            Debug.Log("[GrassKitBuilder] Grass kit and reference scene rebuilt.");
        }

        private static void SetBlockingLook(Material material)
        {
            material.SetColor("_ShadeColor", new Color(0.6f, 0.5f, 0.62f));
            material.SetFloat("_ShadeStep", 0.1f);
            material.SetFloat("_ShadeSoftness", 0.015f);
            material.SetFloat("_RimStrength", 0.05f);
            material.SetColor("_BandColor", new Color(0.74f, 0.62f, 0.64f));
            material.SetFloat("_BandStrength", 0.55f);
            material.SetFloat("_BandsPerUnit", 2.2f);
            material.SetColor("_OutlineColor", new Color(0.2f, 0.1f, 0.08f));
            material.SetFloat("_OutlineWidth", 0.1f);
            material.SetShaderPassEnabled(OutlinePass, true);
        }

        private static void SetPlanetSurface(Material material, int swatch)
        {
            SetKeyword(material, "_PLANET_SURFACE", "_PlanetSurface", true);
            material.SetVector("_SurfaceUV", Pack(Swatch(swatch), Vector2.zero));
        }

        private static void SetKeyword(Material material, string keyword, string toggle, bool on)
        {
            material.SetFloat(toggle, on ? 1f : 0f);
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        // The UV of a palette swatch's centre (8 x 8 grid, row 0 at the bottom), as swatch_uv in grass_kit.py.
        private static Vector2 Swatch(int index)
        {
            return new Vector2(((index % 8) + 0.5f) / 8f, ((index / 8) + 0.5f) / 8f);
        }

        private static Vector4 Pack(Vector2 a, Vector2 b)
        {
            return new Vector4(a.x, a.y, b.x, b.y);
        }

        private static Material SaveMaterial(string path, Texture2D palette, System.Action<Material> setup)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path));
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(ShaderName));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(ShaderName);
            material.shaderKeywords = new string[0];
            material.SetTexture("_BaseMap", palette);
            material.SetColor("_BaseColor", Color.white);
            material.enableInstancing = true;
            setup(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject SavePrefab(string meshName, string folder, Material material)
        {
            string modelPath = $"{folder}/Models/{meshName}.fbx";
            Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Mesh>().FirstOrDefault();
            if (mesh == null)
            {
                throw new System.InvalidOperationException($"{modelPath} has no mesh: run tools/blender/grass_kit.py first.");
            }

            var root = new GameObject(meshName);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;

            string prefabFolder = $"{folder}/Prefabs";
            EnsureFolder(prefabFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{prefabFolder}/{meshName}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildReferenceScene(IReadOnlyDictionary<string, GameObject> prefabs, Material ground, Material planetBlocking)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.55f, 0.6f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.9f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.Euler(62f, -35f, 0f);

            // Same placement as the gameplay camera of #36: above the player, looking at the Planet centre.
            var gameplay = new GameObject("GameplayCamera").AddComponent<Camera>();
            gameplay.tag = "MainCamera";
            gameplay.clearFlags = CameraClearFlags.SolidColor;
            gameplay.backgroundColor = SkyColour;
            gameplay.fieldOfView = 60f;
            gameplay.nearClipPlane = 1f;
            gameplay.farClipPlane = 100f;
            gameplay.transform.SetPositionAndRotation(Vector3.up * (PlanetRadius * 2.5f + 10f), Quaternion.LookRotation(Vector3.down, Vector3.forward));

            // A low, side-on view for checking outlines and the Relief silhouettes. Off by default.
            var showcase = new GameObject("ShowcaseCamera").AddComponent<Camera>();
            showcase.clearFlags = CameraClearFlags.SolidColor;
            showcase.backgroundColor = SkyColour;
            showcase.fieldOfView = 40f;
            showcase.nearClipPlane = 0.3f;
            showcase.farClipPlane = 100f;
            Vector3 showcasePosition = new Vector3(0f, PlanetRadius + 5.5f, -17f);
            showcase.transform.SetPositionAndRotation(showcasePosition, Quaternion.LookRotation(new Vector3(0f, PlanetRadius + 0.6f, 0f) - showcasePosition));
            showcase.enabled = false;

            GameObject planet = Instantiate(prefabs["Grass_ReferencePlanet"], null, Vector3.zero, Quaternion.identity);

            // The Reference Planet has rolling Relief: props stand on its surface, found by a ray down the Planet normal.
            var surface = planet.AddComponent<MeshCollider>();
            Physics.SyncTransforms();
            var kit = new GameObject("Kit").transform;
            // (prefab, x, z on the tangent plane at the top of the Planet, yaw, scale)
            Pose(Place(prefabs, kit, "Player", 0f, 0f, 180f, 1f), "Idle", 0f);
            Place(prefabs, kit, "Grass_ReliefRidge", -3.0f, 3.6f, 15f, 1f);
            Place(prefabs, kit, "Grass_ReliefRidge", 3.3f, -5.6f, -30f, 0.9f);
            Place(prefabs, kit, "Grass_Tree", -4.4f, 0.3f, 0f, 1f);
            Place(prefabs, kit, "Grass_Tree", 4.6f, -1.6f, 70f, 0.85f);
            Place(prefabs, kit, "Grass_Bush", 2.1f, 0.9f, 30f, 1f);
            Place(prefabs, kit, "Grass_Bush", -1.4f, -7.6f, 0f, 1f);
            Place(prefabs, kit, "Grass_FlowerPink", 1.2f, -1.8f, 0f, 1f);
            Place(prefabs, kit, "Grass_FlowerPink", -1.0f, 1.7f, 40f, 1f);
            Place(prefabs, kit, "Grass_FlowerPink", 0.4f, -3.3f, 80f, 1f);
            Place(prefabs, kit, "Grass_FlowerYellow", -2.0f, -1.5f, 10f, 1f);
            Place(prefabs, kit, "Grass_FlowerYellow", 1.8f, 6.0f, 50f, 1f);
            Place(prefabs, kit, "Grass_FlowerYellow", -0.6f, 5.0f, 0f, 1f);
            Place(prefabs, kit, "Grass_Mushroom", -1.9f, -3.7f, 0f, 1f);
            Place(prefabs, kit, "Grass_Mushroom", 2.7f, -3.3f, 60f, 1.2f);
            BuildBubblesInFlight(prefabs);
            Object.DestroyImmediate(surface);
            BuildPlayerLineUp(prefabs);
            BuildBubbleLineUp(prefabs);

            BuildBakedPlanet(prefabs, ground, planetBlocking);

            EnsureFolder(ReferenceFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // A Level's Planet baked from Relief by #44 (blocking Relief in slot 1), drawn with the kit's Planet materials, so the
        // grass patches can be checked over real Relief. Its own camera looks at it low and oblique, to show the patches
        // over the hills and up to the blocking ridge. Skipped with a warning if the bake is missing.
        private static void BuildBakedPlanet(IReadOnlyDictionary<string, GameObject> prefabs, Material ground, Material planetBlocking)
        {
            Mesh baked = AssetDatabase.LoadAssetAtPath<Mesh>(BakedPlanetPath);
            if (baked == null)
            {
                Debug.LogWarning($"[GrassKitBuilder] {BakedPlanetPath} is missing: the reference scene has no baked Planet. Run Bubbling > Bake Planet Mesh in ReliefTest.unity.");
                return;
            }

            var planet = new GameObject("BakedPlanet (ReliefTest, #44)");
            planet.transform.SetPositionAndRotation(BakedPlanetOrigin, Quaternion.identity);
            planet.transform.localScale = Vector3.one * (BakedPlanetRadius * 2f); // as PlanetView scales the unit-diameter bake
            planet.AddComponent<MeshFilter>().sharedMesh = baked;
            var renderer = planet.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { ground, planetBlocking };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            var surface = planet.AddComponent<MeshCollider>();
            Physics.SyncTransforms();
            if (Physics.Raycast(BakedPlanetOrigin + (Vector3.up * BakedPlanetRadius * 2f), Vector3.down, out RaycastHit hit, BakedPlanetRadius * 2f))
            {
                GameObject onBaked = Instantiate(prefabs["Player"], planet.transform.parent, hit.point, Quaternion.AngleAxis(180f, Vector3.up));
                onBaked.name = "Player (baked Planet)";
                Pose(onBaked, "Idle", 0f);
            }

            Object.DestroyImmediate(surface);

            var camera = new GameObject("BakedPlanetCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = SkyColour;
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 300f;
            // Above and behind the player start, looking ahead (+Z) over the hill to the blocking ridge (ReliefTest's bearing 0).
            Vector3 top = BakedPlanetOrigin + (Vector3.up * BakedPlanetRadius);
            Vector3 position = top + (Vector3.up * 42f) + (Vector3.back * 38f);
            Vector3 target = top + (Vector3.forward * 8f);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
            camera.enabled = false;
        }

        // The player's three clips side by side on the top of a second Reference Planet, away from the other cameras, each
        // posed at a telling frame: Idle, Run mid-stride and Fire with the fist up. PlayerCamera looks at them (off by default).
        private static void BuildPlayerLineUp(IReadOnlyDictionary<string, GameObject> prefabs)
        {
            if (AssetDatabase.GetAssetPath(prefabs["Player"]) != PlayerBuilder.PrefabPath)
            {
                return;
            }

            GameObject planet = Instantiate(prefabs["Grass_ReferencePlanet"], null, LineUpOrigin, Quaternion.identity);
            planet.name = "Grass_ReferencePlanet (player line-up)";
            var surface = planet.AddComponent<MeshCollider>();
            Physics.SyncTransforms();

            var lineUp = new GameObject("PlayerLineUp").transform;
            (string clip, float time, float offset)[] poses = { ("Idle", 0f, -1.9f), ("Run", 0.13f, 0f), ("Fire", 0.2f, 1.9f) };
            foreach ((string clip, float time, float offset) in poses)
            {
                Vector3 up = new Vector3(offset, PlanetRadius, 0f).normalized;
                Vector3 facing = Vector3.ProjectOnPlane(Vector3.back, up).normalized;
                GameObject instance = Instantiate(prefabs["Player"], lineUp, LineUpOrigin + (up * (SurfaceHeight(up) - 0.04f)), Quaternion.LookRotation(facing, up));
                instance.name = $"Player ({clip})";
                Pose(instance, clip, time);
            }

            float ground = SurfaceHeight(Vector3.up);
            Object.DestroyImmediate(surface);

            var camera = new GameObject("PlayerCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = SkyColour;
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 60f;
            Vector3 target = LineUpOrigin + (Vector3.up * (ground + 1.0f));
            Vector3 position = LineUpOrigin + (Vector3.up * (ground + 2.4f)) + (Vector3.back * 9.5f);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
            camera.enabled = false;
        }

        // The four Bubble sizes in the air over the main Reference Planet, round the player but never over them, at heights
        // a bounce passes through (lowest point in metres above the ground), as the GameplayCamera sees them in a Level.
        private static void BuildBubblesInFlight(IReadOnlyDictionary<string, GameObject> prefabs)
        {
            if (!prefabs.ContainsKey("Bubble"))
            {
                return;
            }

            var parent = new GameObject(BubblesInFlightName).transform;
            // (size, x, z on the tangent plane at the top of the Planet, lowest point above the ground)
            (int size, float x, float z, float lowest)[] bubbles = { (4, 1.4f, 5.6f, 4.0f), (3, -2.2f, -4.6f, 3.0f), (2, 2.6f, -1.8f, 2.5f), (1, -1.9f, 2.3f, 2.0f) };
            foreach ((int size, float x, float z, float lowest) in bubbles)
            {
                Vector3 up = new Vector3(x, PlanetRadius, z).normalized;
                float ground = Physics.Raycast(up * (PlanetRadius * 2f), -up, out RaycastHit hit, PlanetRadius * 2f) ? (PlanetRadius * 2f) - hit.distance : PlanetRadius;
                PlaceBubble(prefabs["Bubble"], parent, Vector3.zero, up, ground + lowest, size);
            }
        }

        // The four sizes side by side just above the ground of a third Reference Planet, for a close look at the rubber, its
        // gloss and outline from the side (BubbleCamera), and the spot in the air above where the capture plays the effects
        // (VfxCamera). Both cameras are off by default.
        private static void BuildBubbleLineUp(IReadOnlyDictionary<string, GameObject> prefabs)
        {
            if (!prefabs.ContainsKey("Bubble"))
            {
                return;
            }

            GameObject planet = Instantiate(prefabs["Grass_ReferencePlanet"], null, BubbleLineUpOrigin, Quaternion.identity);
            planet.name = "Grass_ReferencePlanet (Bubble line-up)";
            var lineUp = new GameObject("BubbleLineUp").transform;
            (int size, float offset)[] bubbles = { (1, -4.6f), (2, -2.7f), (3, 0.1f), (4, 4.0f) };
            foreach ((int size, float offset) in bubbles)
            {
                Vector3 up = new Vector3(offset, PlanetRadius, 0f).normalized;
                PlaceBubble(prefabs["Bubble"], lineUp, BubbleLineUpOrigin, up, PlanetRadius + 0.5f, size);
            }

            Vector3 top = BubbleLineUpOrigin + (Vector3.up * PlanetRadius);
            var camera = new GameObject("BubbleCamera").AddComponent<Camera>();
            SetUpSideCamera(camera, 34f);
            Vector3 target = top + (Vector3.up * 1.3f);
            Vector3 position = top + (Vector3.up * 2.6f) + (Vector3.back * 14f);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));

            var spot = new GameObject(VfxSpotName).transform;
            spot.position = top + (Vector3.up * 10f);
            var vfxCamera = new GameObject("VfxCamera").AddComponent<Camera>();
            SetUpSideCamera(vfxCamera, 34f);
            vfxCamera.transform.SetPositionAndRotation(spot.position + (Vector3.back * 16f), Quaternion.LookRotation(Vector3.forward, Vector3.up));
        }

        private static void SetUpSideCamera(Camera camera, float fieldOfView)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = SkyColour;
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 60f;
            camera.enabled = false;
        }

        // A Bubble of a size (1 to 4) whose lowest point is lowest metres from the centre of the Planet at origin, along up,
        // scaled to its diameter and upright, as a BubbleView places its body.
        private static void PlaceBubble(GameObject prefab, Transform parent, Vector3 origin, Vector3 up, float lowest, int size)
        {
            float radius = BubbleKitBuilder.Radii[size - 1];
            GameObject bubble = Instantiate(prefab, parent, origin + (up * (lowest + radius)), Quaternion.FromToRotation(Vector3.up, up));
            bubble.name = $"Bubble_Rubber (size {size})";
            bubble.transform.localScale = Vector3.one * (radius * 2f);
        }

        // Sets a player instance to one frame of a clip, so the still reference scene shows the pose.
        private static void Pose(GameObject player, string clip, float time)
        {
            if (player != null && AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(player)) == PlayerBuilder.PrefabPath)
            {
                PlayerBuilder.Clip(clip).SampleAnimation(player, time);
            }
        }

        // The line-up Planet's surface radius along a direction (its MeshCollider must exist).
        private static float SurfaceHeight(Vector3 up)
        {
            return Physics.Raycast(LineUpOrigin + (up * (PlanetRadius * 2f)), -up, out RaycastHit hit, PlanetRadius * 2f)
                ? (PlanetRadius * 2f) - hit.distance
                : PlanetRadius;
        }

        private static GameObject Place(IReadOnlyDictionary<string, GameObject> prefabs, Transform parent, string name, float x, float z, float yaw, float scale)
        {
            Vector3 up = new Vector3(x, PlanetRadius, z).normalized;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.AngleAxis(yaw, Vector3.up);
            float height = PlanetRadius;
            if (Physics.Raycast(up * (PlanetRadius * 2f), -up, out RaycastHit hit, PlanetRadius * 2f))
            {
                height = hit.distance > 0f ? (PlanetRadius * 2f) - hit.distance : PlanetRadius;
            }

            GameObject instance = Instantiate(prefabs[name], parent, up * (height - 0.04f), rotation);
            instance.transform.localScale = Vector3.one * scale;
            return instance;
        }

        private static GameObject Instantiate(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, rotation);
            return instance;
        }

        private static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}
