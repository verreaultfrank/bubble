// PROTOTYPE - throwaway (issue #9). Creates the prototype scene: default camera + light + the PlanetFeel bootstrap.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PlanetFeelPrototype.EditorTools
{
    public static class PlanetFeelSceneBuilder
    {
        const string ScenePath = "Assets/_Prototype_PlanetFeel/PlanetFeel_PROTOTYPE.unity";

        [MenuItem("Prototype/Build PlanetFeel scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            const string matPath = "Assets/_Prototype_PlanetFeel/PF_Base_PROTOTYPE.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, matPath); }
            new GameObject("PlanetFeel_PROTOTYPE").AddComponent<PlanetFeel>().baseMaterial = mat;
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("PlanetFeel prototype scene saved to " + ScenePath);
        }
    }
}
