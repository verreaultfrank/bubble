using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bubbling.Art.Editor
{
    /// <summary>
    /// Rebuilds the player's Unity side (Ticket #50) from the files tools/blender/player.py writes: the default Skin's
    /// toon material, the Animator Controller (Idle, Run, Fire) and the Player_Default prefab, then the Grass reference
    /// scene, which shows the player.
    /// Menu: Bubbling > Art > Rebuild Player. Batchmode: -executeMethod Bubbling.Art.Editor.PlayerBuilder.Build
    /// </summary>
    public static class PlayerBuilder
    {
        public const string Folder = "Assets/Art/Characters/Player";
        public const string ModelPath = Folder + "/Player.fbx";
        public const string PrefabPath = Folder + "/Player_Default.prefab";
        public const string ControllerPath = Folder + "/Player.controller";
        public const string DefaultSkinMaterialPath = Folder + "/Skins/M_Player_Default.mat";

        /// <summary>Animator parameter: the player's ground speed in metres per second; above RunSpeed it runs.</summary>
        public const string SpeedParameter = "Speed";

        /// <summary>Animator trigger: the player fired the Rope.</summary>
        public const string FireParameter = "Fire";

        public const float RunSpeed = 0.1f;

        private const string ShaderName = "Bubbling/Toon";
        private const string OutlinePass = "SRPDefaultUnlit";

        [MenuItem("Bubbling/Art/Rebuild Player")]
        public static void Build()
        {
            BuildAssets();
            GrassKitBuilder.Build();
        }

        /// <summary>The material, controller and prefab, without the reference scene.</summary>
        public static GameObject BuildAssets()
        {
            AssetDatabase.Refresh();
            Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/Skins/Player_Default_Palette.png");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (palette == null || model == null)
            {
                throw new System.InvalidOperationException("The player model or palette is missing: run tools/blender/player.py first.");
            }

            Material skin = SaveSkinMaterial(palette);
            AnimatorController controller = SaveController();
            GameObject prefab = SavePrefab(model, skin, controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayerBuilder] Player_Default rebuilt.");
            return prefab;
        }

        /// <summary>One of the player's clips (Idle, Run, Fire), imported from Player.fbx.</summary>
        public static AnimationClip Clip(string name)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .FirstOrDefault(c => c.name == name);
            if (clip == null)
            {
                throw new System.InvalidOperationException($"{ModelPath} has no clip {name}: run tools/blender/player.py first.");
            }

            return clip;
        }

        // A Skin is a material on the shared mesh and skeleton: the default Skin uses the default palette. A colour Skin
        // is the same material with another palette that keeps the slots of SKIN_SLOTS in player.py.
        private static Material SaveSkinMaterial(Texture2D palette)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(DefaultSkinMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find(ShaderName));
                AssetDatabase.CreateAsset(material, DefaultSkinMaterialPath);
            }

            material.shader = Shader.Find(ShaderName);
            material.shaderKeywords = new string[0];
            material.SetTexture("_BaseMap", palette);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_ShadeColor", new Color(0.74f, 0.72f, 0.9f));
            material.SetFloat("_ShadeStep", 0.0f);
            material.SetFloat("_ShadeSoftness", 0.04f);
            material.SetFloat("_RimStrength", 0.2f);
            material.SetFloat("_BandStrength", 0f);
            material.SetFloat("_PlanetSurface", 0f);
            material.SetFloat("_GrassPatches", 0f);
            material.SetColor("_OutlineColor", new Color(0.16f, 0.1f, 0.16f));
            material.SetFloat("_OutlineWidth", 0.03f);
            material.SetShaderPassEnabled(OutlinePass, true);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        // Idle by default; Run while Speed is above RunSpeed; Fire from any state on the Fire trigger, then back to Idle.
        private static AnimatorController SaveController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(SpeedParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(FireParameter, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = machine.AddState("Idle", new Vector3(300f, 0f));
            idle.motion = Clip("Idle");
            AnimatorState run = machine.AddState("Run", new Vector3(300f, 120f));
            run.motion = Clip("Run");
            AnimatorState fire = machine.AddState("Fire", new Vector3(600f, 60f));
            fire.motion = Clip("Fire");
            machine.defaultState = idle;

            AnimatorStateTransition toRun = idle.AddTransition(run);
            toRun.hasExitTime = false;
            toRun.duration = 0.1f;
            toRun.AddCondition(AnimatorConditionMode.Greater, RunSpeed, SpeedParameter);

            AnimatorStateTransition toIdle = run.AddTransition(idle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.15f;
            toIdle.AddCondition(AnimatorConditionMode.Less, RunSpeed, SpeedParameter);

            AnimatorStateTransition toFire = machine.AddAnyStateTransition(fire);
            toFire.hasExitTime = false;
            toFire.duration = 0.05f;
            toFire.canTransitionToSelf = true;
            toFire.AddCondition(AnimatorConditionMode.If, 0f, FireParameter);

            AnimatorStateTransition fireDone = fire.AddTransition(idle);
            fireDone.hasExitTime = true;
            fireDone.exitTime = 0.9f;
            fireDone.duration = 0.1f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static GameObject SavePrefab(GameObject model, Material skin, RuntimeAnimatorController controller)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(model);
            root.name = "Player_Default";

            Animator animator = root.GetComponent<Animator>();
            if (animator == null)
            {
                animator = root.AddComponent<Animator>();
            }

            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().First();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            foreach (SkinnedMeshRenderer renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.sharedMaterial = skin;
                renderer.quality = SkinQuality.Bone1;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.skinnedMotionVectors = false;
                renderer.updateWhenOffscreen = false;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
