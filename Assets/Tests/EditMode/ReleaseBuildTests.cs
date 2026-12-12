using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;

namespace Bubbling.Tests.EditMode
{
    /// <summary>Compiles the player scripts as a store build would and proves the dev overlay is not in them.</summary>
    public class ReleaseBuildTests
    {
        private const string OutputFolder = "Temp/ReleaseBuildTests";

        // Type and member names sit in an assembly's metadata as plain UTF-8, so finding none of them means the code was compiled out.
        private static readonly string[] OverlayNames = { "DevOverlay", "DevCommands", "DevSlowMotion", "DevLevelList", "DevPopAll" };

        // Types every build has: finding them proves the search reads the compiled assemblies.
        private static readonly string[] ShippedNames = { "LevelEntry", "TickAccumulator" };

        [Test]
        [Category("PrePush")]
        public void ReleaseBuild_ContainsNoOverlayCode()
        {
            string release = Compile(ScriptCompilationOptions.None, "Release");

            foreach (string name in ShippedNames)
            {
                Assert.That(AnyAssemblyContains(release, name), Is.True, $"{name} is missing from the release assemblies, so this check proves nothing");
            }

            foreach (string name in OverlayNames)
            {
                Assert.That(AnyAssemblyContains(release, name), Is.False, $"{name} is in a release build");
            }
        }

        private static string Compile(ScriptCompilationOptions options, string folder)
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            var settings = new ScriptCompilationSettings
            {
                target = target,
                group = BuildPipeline.GetBuildTargetGroup(target),
                options = options,
            };

            string output = Path.GetFullPath(Path.Combine(OutputFolder, folder));
            if (Directory.Exists(output))
            {
                Directory.Delete(output, true);
            }

            Directory.CreateDirectory(output);

            ScriptCompilationResult result = PlayerBuildInterface.CompilePlayerScripts(settings, output);
            Assert.That(result.assemblies, Does.Contain("Bubbling.Game.dll"), $"the {folder} player scripts did not compile");
            return output;
        }

        private static bool AnyAssemblyContains(string folder, string name)
        {
            byte[] needle = Encoding.UTF8.GetBytes(name);
            foreach (string path in Directory.GetFiles(folder, "Bubbling.*.dll"))
            {
                if (IndexOf(File.ReadAllBytes(path), needle) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static int IndexOf(byte[] haystack, byte[] needle)
        {
            for (int i = 0; i <= haystack.Length - needle.Length; i++)
            {
                int j = 0;
                while (j < needle.Length && haystack[i + j] == needle[j])
                {
                    j++;
                }

                if (j == needle.Length)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
