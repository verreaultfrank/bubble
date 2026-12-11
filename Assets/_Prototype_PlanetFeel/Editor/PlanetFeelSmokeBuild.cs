// PROTOTYPE - throwaway (issue #9). Windows build of the prototype scene for a smoke check.
using UnityEditor;

namespace PlanetFeelPrototype.EditorTools
{
    public static class PlanetFeelSmokeBuild
    {
        public static void Build()
        {
            var path = System.Environment.GetEnvironmentVariable("PF_BUILD_OUT");
            BuildPipeline.BuildPlayer(new[] { "Assets/_Prototype_PlanetFeel/PlanetFeel_PROTOTYPE.unity" }, path, BuildTarget.StandaloneWindows64, BuildOptions.None);
        }
    }
}
