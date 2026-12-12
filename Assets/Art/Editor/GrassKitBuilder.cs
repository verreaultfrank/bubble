using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bubbling.Art.Editor
{
    /// <summary>
    /// Rebuilds the Grass kit's Unity side (Ticket #49) from the files tools/blender/grass_kit.py writes:
    /// the three kit materials, one prefab per mesh, and the reference scene that shows every kit piece.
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

            Material ground = SaveMaterial($"{GrassFolder}/Materials/M_Grass_Ground.mat", palette, material =>
            {
                material.SetColor("_ShadeColor", new Color(0.72f, 0.8f, 0.86f));
                material.SetFloat("_ShadeStep", -0.05f);
                material.SetFloat("_ShadeSoftness", 0.08f);
                material.SetFloat("_RimStrength", 0f);
                material.SetFloat("_BandStrength", 0f);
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

            Material blocking = SaveMaterial($"{GrassFolder}/Materials/M_Grass_Blocking.mat", palette, material =>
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
            });

            var prefabs = new Dictionary<string, GameObject>
            {
                ["Grass_ReferencePlanet"] = SavePrefab("Grass_ReferencePlanet", GrassFolder, ground),
                ["Grass_ReliefHill"] = SavePrefab("Grass_ReliefHill", GrassFolder, props),
                ["Grass_ReliefRidge"] = SavePrefab("Grass_ReliefRidge", GrassFolder, blocking),
                ["Grass_FlowerPink"] = SavePrefab("Grass_FlowerPink", GrassFolder, props),
                ["Grass_FlowerYellow"] = SavePrefab("Grass_FlowerYellow", GrassFolder, props),
                ["Grass_Bush"] = SavePrefab("Grass_Bush", GrassFolder, props),
                ["Grass_Tree"] = SavePrefab("Grass_Tree", GrassFolder, props),
                ["Grass_Mushroom"] = SavePrefab("Grass_Mushroom", GrassFolder, props),
                ["Ref_Player"] = SavePrefab("Ref_Player", ReferenceFolder, props),
            };

            BuildReferenceScene(prefabs);
            AssetDatabase.SaveAssets();
            Debug.Log("[GrassKitBuilder] Grass kit and reference scene rebuilt.");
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

        private static void BuildReferenceScene(IReadOnlyDictionary<string, GameObject> prefabs)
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

            Instantiate(prefabs["Grass_ReferencePlanet"], null, Vector3.zero, Quaternion.identity);

            var kit = new GameObject("Kit").transform;
            // (prefab, x, z on the tangent plane at the top of the Planet, yaw, scale)
            Place(prefabs, kit, "Ref_Player", 0f, 0f, 180f, 1f);
            Place(prefabs, kit, "Grass_ReliefRidge", -3.0f, 3.6f, 15f, 1f);
            Place(prefabs, kit, "Grass_ReliefRidge", 3.3f, -5.6f, -30f, 0.9f);
            Place(prefabs, kit, "Grass_ReliefHill", 3.0f, 3.4f, 0f, 1f);
            Place(prefabs, kit, "Grass_ReliefHill", -3.4f, -5.2f, 40f, 0.9f);
            Place(prefabs, kit, "Grass_ReliefHill", 0.2f, 7.6f, 0f, 1.1f);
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

            EnsureFolder(ReferenceFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void Place(IReadOnlyDictionary<string, GameObject> prefabs, Transform parent, string name, float x, float z, float yaw, float scale)
        {
            Vector3 up = new Vector3(x, PlanetRadius, z).normalized;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.AngleAxis(yaw, Vector3.up);
            GameObject instance = Instantiate(prefabs[name], parent, up * (PlanetRadius - 0.04f), rotation);
            instance.transform.localScale = Vector3.one * scale;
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
