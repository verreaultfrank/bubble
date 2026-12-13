using UnityEditor;

namespace Bubbling.Art.Editor
{
    /// <summary>
    /// Import settings for files the Blender pipeline (tools/blender/) writes into Assets/Art/.
    /// Palette atlases: point-filtered, uncompressed, no mipmaps, so every swatch stays one flat colour.
    /// Static kit meshes (Assets/Art/&lt;Environment&gt;/Models/): no imported materials, cameras, lights or
    /// animation; Blender's smooth normals kept for the hull outline.
    /// Rigged models (Assets/Art/Characters/, #50): a Generic rig with its own Avatar, one bone per vertex, no imported
    /// materials; the axis conversion is baked on import because the FBX exporter must not bake it on an armature.
    /// Clips named in LoopingClips loop.
    /// </summary>
    public sealed class ArtImportRules : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/Art/";
        private const string CharactersRoot = "Assets/Art/Characters/";

        /// <summary>Clips that loop; every other clip (Fire) plays once.</summary>
        private static readonly string[] LoopingClips = { "Idle", "Run" };

        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot) || !assetPath.EndsWith("_Palette.png"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = false;
            importer.filterMode = UnityEngine.FilterMode.Point;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
        }

        private void OnPreprocessModel()
        {
            if (assetPath.StartsWith(CharactersRoot))
            {
                PreprocessCharacter((ModelImporter)assetImporter);
                return;
            }

            if (!assetPath.StartsWith(ArtRoot) || !assetPath.Contains("/Models/"))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.addCollider = false;
        }

        private static void PreprocessCharacter(ModelImporter importer)
        {
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.addCollider = false;
            importer.skinWeights = ModelImporterSkinWeights.Custom;
            importer.maxBonesPerVertex = 1;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
        }

        // Names each take by its action (Blender writes "Player_Rig|Idle") and sets which clips loop.
        private void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(CharactersRoot))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                string name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.name = name;
                clip.loopTime = System.Array.IndexOf(LoopingClips, name) >= 0;
                clip.loopPose = false;
            }

            importer.clipAnimations = clips;
        }
    }
}
