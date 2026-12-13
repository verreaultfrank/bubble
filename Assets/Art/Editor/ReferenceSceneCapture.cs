using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Bubbling.Art.Editor
{
    /// <summary>
    /// Renders the Grass reference scene (with the player's clip line-up, #50) at the iPhone 12 resolution (1170 x 2532, portrait), times it,
    /// counts what it draws and writes screenshots plus a stats file to Assets/Art/Reference/Captures~/
    /// (the ~ keeps Unity from importing them). A desktop timing is a sanity check, not a device profile.
    /// Batchmode (with graphics, no -nographics): -executeMethod Bubbling.Art.Editor.ReferenceSceneCapture.Run
    /// </summary>
    public static class ReferenceSceneCapture
    {
        private const int Width = 1170;
        private const int Height = 2532;
        private const int WarmUpFrames = 30;
        private const int TimedFrames = 300;
        private const string OutputFolder = "Assets/Art/Reference/Captures~";

        [MenuItem("Bubbling/Art/Capture Grass Reference Scene")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(GrassKitBuilder.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(OutputFolder);

            Camera gameplay = GameObject.Find("GameplayCamera").GetComponent<Camera>();
            Camera showcase = GameObject.Find("ShowcaseCamera").GetComponent<Camera>();

            double milliseconds = TimeFrames(gameplay, Width, Height);
            Save(gameplay, Width, Height, "grass_reference_gameplay.png");
            Save(showcase, Height, Width, "grass_reference_showcase.png");
            GameObject baked = GameObject.Find("BakedPlanetCamera");
            if (baked != null)
            {
                Save(baked.GetComponent<Camera>(), Width, Height, "grass_reference_baked.png");
            }

            GameObject player = GameObject.Find("PlayerCamera");
            if (player != null)
            {
                Save(player.GetComponent<Camera>(), Height, Width, "grass_reference_player.png");
            }

            string stats = Stats(milliseconds);
            File.WriteAllText(Path.Combine(OutputFolder, "grass_reference_stats.txt"), stats);
            Debug.Log("[ReferenceSceneCapture]\n" + stats);
        }

        private static double TimeFrames(Camera camera, int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var readback = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            camera.targetTexture = target;
            for (int i = 0; i < WarmUpFrames; i++)
            {
                camera.Render();
            }

            Sync(target, readback);
            var stopwatch = Stopwatch.StartNew();
            for (int i = 0; i < TimedFrames; i++)
            {
                camera.Render();
            }

            Sync(target, readback); // waits for the GPU, so the time covers GPU work too
            stopwatch.Stop();
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(readback);
            return stopwatch.Elapsed.TotalMilliseconds / TimedFrames;
        }

        private static void Sync(RenderTexture target, Texture2D readback)
        {
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            readback.Apply();
            RenderTexture.active = null;
        }

        private static void Save(Camera camera, int width, int height, string fileName)
        {
            bool wasEnabled = camera.enabled;
            camera.enabled = true;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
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

        private static string Stats(double milliseconds)
        {
            MeshRenderer[] meshRenderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            SkinnedMeshRenderer[] skinned = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None);
            var renderers = meshRenderers.Select(r => (renderer: (Renderer)r, mesh: r.GetComponent<MeshFilter>().sharedMesh))
                .Concat(skinned.Select(r => (renderer: (Renderer)r, mesh: r.sharedMesh)))
                .ToArray();
            var materials = new HashSet<Material>();
            var meshes = new HashSet<Mesh>();
            long triangles = 0;
            int passes = 0;
            foreach ((Renderer renderer, Mesh mesh) in renderers)
            {
                meshes.Add(mesh);
                triangles += mesh.triangles.Length / 3;
                foreach (Material material in renderer.sharedMaterials)
                {
                    materials.Add(material);
                    passes += material.GetShaderPassEnabled("SRPDefaultUnlit") ? 2 : 1;
                }
            }

            var text = new StringBuilder();
            text.AppendLine($"Resolution: {Width} x {Height} (iPhone 12, portrait)");
            text.AppendLine($"GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            text.AppendLine($"Frame time (camera render, {TimedFrames} frames): {milliseconds:F2} ms = {1000.0 / milliseconds:F0} fps");
            text.AppendLine($"Renderers: {renderers.Length} ({skinned.Length} skinned); unique meshes: {meshes.Count}; materials: {materials.Count}; shaders: {materials.Select(m => m.shader).Distinct().Count()}");
            text.AppendLine($"Triangles in the scene (one pass): {triangles}; draw passes (toon + outline): {passes}");
            foreach (SkinnedMeshRenderer renderer in skinned.Where(r => r.sharedMesh != null).GroupBy(r => r.sharedMesh).Select(g => g.First()))
            {
                text.AppendLine($"  Skinned mesh {renderer.sharedMesh.name}: {renderer.sharedMesh.triangles.Length / 3} triangles, {renderer.bones.Length} bones, {renderer.sharedMesh.vertexCount} vertices");
            }

            foreach (Material material in materials.OrderBy(m => m.name))
            {
                text.AppendLine($"  {material.name}: outline {(material.GetShaderPassEnabled("SRPDefaultUnlit") ? $"on, width {material.GetFloat("_OutlineWidth"):F3}" : "off")}");
            }

            return text.ToString();
        }
    }
}
