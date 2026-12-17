using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bubbling.Art.Editor
{
    /// <summary>
    /// Rebuilds the rubber Bubble's Unity side (Ticket #51) from the files tools/blender/bubble_kit.py writes: the shared
    /// rubber material, the Bubble_Rubber body prefab, the effect material, and the pooled pop and split effects, then the
    /// Grass reference scene, which shows the four sizes. Menu: Bubbling > Art > Rebuild Rubber Bubble.
    /// Batchmode: -executeMethod Bubbling.Art.Editor.BubbleKitBuilder.Build
    /// <para>
    /// How a view plays the effects (the pop on BubblePopped, the split on BubbleSplit): each prefab is placed once per
    /// Level and never instantiated in play. Its particle systems are always playing with no emission of their own, so
    /// an effect is particles emitted into that pool. See <see cref="Emit"/>, which the reference-scene capture uses.
    /// </para>
    /// </summary>
    public static class BubbleKitBuilder
    {
        public const string Folder = "Assets/Art/Grass/Bubbles";
        public const string BubblePrefabPath = Folder + "/Bubble_Rubber.prefab";
        public const string PopPrefabPath = Folder + "/Vfx_BubblePop.prefab";
        public const string SplitPrefabPath = Folder + "/Vfx_BubbleSplit.prefab";
        public const string BubbleMaterialPath = Folder + "/M_Bubble_Rubber.mat";
        public const string VfxMaterialPath = Folder + "/M_Bubble_RubberVfx.mat";

        /// <summary>The children of the pop and split prefabs, one particle system each.</summary>
        public const string ShardsName = "Shards";
        public const string RingName = "Ring";
        public const string PuffsName = "Puffs";

        /// <summary>Bubble radii in metres for sizes 1 to 4, a copy of BubbleRadii in the Simulation (docs/design/bubbles.md, 1.1); BubbleTests keeps the two equal.</summary>
        public static readonly float[] Radii = { 0.9f, 1.5f, 2.3f, 3.2f };

        /// <summary>Rubber shards a pop throws, for sizes 1 to 4.</summary>
        public static readonly int[] ShardsPerSize = { 6, 8, 10, 12 };

        /// <summary>White puffs a split leaves, for sizes 1 to 4 (a size-1 Bubble never splits).</summary>
        public static readonly int[] PuffsPerSize = { 0, 5, 6, 8 };

        /// <summary>The burst ring's start diameter as a multiple of the Bubble's; it then grows to 1.55 times that.</summary>
        public const float RingScale = 1f;

        /// <summary>The player's invulnerability blink (the Toon shader's flash): the flash amount of a lit phase.</summary>
        public const float BlinkFlashAmount = 0.65f;

        private const string ShaderName = "Bubbling/Toon";
        private const string OutlinePass = "SRPDefaultUnlit";

        [MenuItem("Bubbling/Art/Rebuild Rubber Bubble")]
        public static void Build()
        {
            BuildAssets();
            GrassKitBuilder.Build();
        }

        /// <summary>The materials and prefabs, without the reference scene.</summary>
        public static void BuildAssets()
        {
            AssetDatabase.Refresh();
            Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/Bubble_Rubber_Palette.png");
            if (palette == null)
            {
                throw new System.InvalidOperationException("Bubble_Rubber_Palette.png is missing: run tools/blender/bubble_kit.py first.");
            }

            Material rubber = SaveMaterial(BubbleMaterialPath, palette, material =>
            {
                material.SetColor("_ShadeColor", new Color(0.66f, 0.6f, 0.9f));
                material.SetFloat("_ShadeStep", -0.1f);
                material.SetFloat("_ShadeSoftness", 0.03f);
                material.SetColor("_RimColor", new Color(1f, 0.86f, 0.95f));
                material.SetFloat("_RimStrength", 0.3f);
                material.SetColor("_GlossColor", new Color(1f, 0.98f, 0.95f));
                material.SetFloat("_GlossStrength", 0.95f);
                material.SetFloat("_GlossStep", 0.965f);
                material.SetFloat("_GlossSoftness", 0.006f);
                material.SetColor("_OutlineColor", new Color(0.28f, 0.04f, 0.18f));
                material.SetFloat("_OutlineWidth", 0.05f);
            });

            Material vfx = SaveMaterial(VfxMaterialPath, palette, material =>
            {
                material.SetColor("_ShadeColor", new Color(0.78f, 0.66f, 0.84f));
                material.SetFloat("_ShadeStep", -0.2f);
                material.SetFloat("_ShadeSoftness", 0.05f);
                material.SetFloat("_RimStrength", 0.15f);
                material.SetFloat("_GlossStrength", 0f);
                material.SetColor("_OutlineColor", new Color(0.28f, 0.04f, 0.18f));
                material.SetFloat("_OutlineWidth", 0.025f);
            });

            SaveBubblePrefab(rubber);
            SavePopPrefab(vfx);
            SaveSplitPrefab(vfx);
            AssetDatabase.SaveAssets();
            Debug.Log("[BubbleKitBuilder] Rubber Bubble and its effects rebuilt.");
        }

        /// <summary>
        /// Plays the effects of a popped Bubble of <paramref name="size"/> (1 to 4) at its centre, as a view does on BubblePopped
        /// and, for sizes 2 to 4, BubbleSplit: place the pool at the centre, upright on the Planet, scaled to the Bubble's
        /// diameter (only the emitter shapes scale), then emit. Pass null for <paramref name="split"/> to play the pop only.
        /// </summary>
        public static void Emit(GameObject pop, GameObject split, int size, Vector3 centre, Quaternion upright)
        {
            float diameter = Radii[size - 1] * 2f;
            Place(pop.transform, centre, upright, diameter);
            System(pop, ShardsName).Emit(ShardsPerSize[size - 1]);
            System(pop, RingName).Emit(new ParticleSystem.EmitParams { startSize = diameter * RingScale }, 1);
            if (split != null && PuffsPerSize[size - 1] > 0)
            {
                Place(split.transform, centre, upright, diameter);
                System(split, PuffsName).Emit(PuffsPerSize[size - 1]);
            }
        }

        public static ParticleSystem System(GameObject effect, string child)
        {
            return effect.transform.Find(child).GetComponent<ParticleSystem>();
        }

        private static void Place(Transform pool, Vector3 centre, Quaternion upright, float diameter)
        {
            pool.SetPositionAndRotation(centre, upright);
            pool.localScale = Vector3.one * diameter;
        }

        private static Material SaveMaterial(string path, Texture2D palette, System.Action<Material> setup)
        {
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
            material.SetFloat("_BandStrength", 0f);
            material.SetFloat("_PlanetSurface", 0f);
            material.SetFloat("_GrassPatches", 0f);
            material.SetFloat("_FlashAmount", 0f);
            material.SetShaderPassEnabled(OutlinePass, true);
            material.enableInstancing = true;
            setup(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh LoadMesh(string name)
        {
            string path = $"{Folder}/Models/{name}.fbx";
            Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
            if (mesh == null)
            {
                throw new System.InvalidOperationException($"{path} has no mesh: run tools/blender/bubble_kit.py first.");
            }

            return mesh;
        }

        // The body a BubbleView scales to the Bubble's diameter: one shared material for every size.
        private static void SaveBubblePrefab(Material rubber)
        {
            var root = new GameObject("Bubble_Rubber");
            root.AddComponent<MeshFilter>().sharedMesh = LoadMesh("Bubble_Rubber");
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = rubber;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            PrefabUtility.SaveAsPrefabAsset(root, BubblePrefabPath);
            Object.DestroyImmediate(root);
        }

        // The pop: rubber shards thrown out from the Bubble's skin, slowed by drag (no gravity, so it works anywhere on
        // the Planet), and a ring that bursts out from the Bubble's outline, face on to the camera.
        private static void SavePopPrefab(Material vfx)
        {
            var root = new GameObject("Vfx_BubblePop");

            ParticleSystem shards = AddSystem(root.transform, ShardsName, vfx, new[] { LoadMesh("Vfx_ShardRed"), LoadMesh("Vfx_ShardStripe") }, 64, ParticleSystemRenderSpace.Local);
            ParticleSystem.MainModule main = shards.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.32f);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            SphereShell(shards);
            Drag(shards, 3.5f);
            ParticleSystem.RotationOverLifetimeModule spin = shards.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-9f, 9f);
            spin.y = new ParticleSystem.MinMaxCurve(-9f, 9f);
            spin.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            SizeOverLife(shards, new Keyframe(0f, 1f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0f));

            ParticleSystem ring = AddSystem(root.transform, RingName, vfx, new[] { LoadMesh("Vfx_Ring") }, 8, ParticleSystemRenderSpace.View);
            main = ring.main;
            main.startLifetime = 0.2f;
            main.startSpeed = 0f;
            main.startSize = 1f;
            ParticleSystem.ShapeModule shape = ring.shape;
            shape.enabled = false;
            SizeOverLife(ring, new Keyframe(0f, 0.75f, 4f, 4f), new Keyframe(0.45f, 1.3f, 0.8f, 0.8f), new Keyframe(1f, 1.55f, 0.2f, 0.2f));

            PrefabUtility.SaveAsPrefabAsset(root, PopPrefabPath);
            Object.DestroyImmediate(root);
        }

        // The split: soft white puffs that bloom at the split point and shrink away, so a split reads apart from a last pop.
        private static void SaveSplitPrefab(Material vfx)
        {
            var root = new GameObject("Vfx_BubbleSplit");
            ParticleSystem puffs = AddSystem(root.transform, PuffsName, vfx, new[] { LoadMesh("Vfx_Puff") }, 48, ParticleSystemRenderSpace.View);
            ParticleSystem.MainModule main = puffs.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            SphereShell(puffs);
            Drag(puffs, 3f);
            SizeOverLife(puffs, new Keyframe(0f, 0.2f, 6f, 6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f));
            PrefabUtility.SaveAsPrefabAsset(root, SplitPrefabPath);
            Object.DestroyImmediate(root);
        }

        // A pool: world-space particles that stay where they were emitted, always playing, emitting only when asked.
        // Only the emitter shape follows the transform's scale (the Bubble's diameter), never the particles already out.
        private static ParticleSystem AddSystem(Transform parent, string name, Material material, Mesh[] meshes, int maxParticles, ParticleSystemRenderSpace alignment)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            var system = child.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = maxParticles;
            main.gravityModifier = 0f;
            main.startColor = Color.white;
            main.cullingMode = ParticleSystemCullingMode.Automatic;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;

            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.SetMeshes(meshes);
            renderer.alignment = alignment;
            renderer.sharedMaterial = material;
            renderer.enableGPUInstancing = false; // Bubbling/Toon has no procedural particle instancing; a few dozen meshes batch on the CPU
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            return system;
        }

        // Emits from the skin of a unit-diameter sphere: the Bubble's own surface once the pool is scaled to its diameter.
        private static void SphereShell(ParticleSystem system)
        {
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;
            shape.radiusThickness = 0f;
        }

        private static void Drag(ParticleSystem system, float drag)
        {
            ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 100f;
            limit.drag = drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
        }

        private static void SizeOverLife(ParticleSystem system, params Keyframe[] keys)
        {
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
        }
    }
}
