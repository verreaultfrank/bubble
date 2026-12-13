using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace Bubbling.Tests.EditMode
{
    public class AssemblyLayoutTests
    {
        [TestCase("Bubbling.Simulation")]
        [TestCase("Bubbling.Platform", "Bubbling.Simulation")]
        [TestCase("Bubbling.Game", "Bubbling.Simulation", "Bubbling.Platform")]
        [TestCase("Bubbling.Editor", "Bubbling.Simulation", "Bubbling.Platform", "Bubbling.Game")]
        [TestCase("Bubbling.Art.Editor")]
        [Category("PrePush")]
        public void Assembly_ReferencesOnlyTheAssembliesBelowIt(string assemblyName, params string[] allowed)
        {
            Assembly assembly = Find(assemblyName);
            string[] ours = assembly.assemblyReferences
                .Select(reference => reference.name)
                .Where(name => name.StartsWith("Bubbling."))
                .ToArray();

            Assert.That(ours, Is.SubsetOf(allowed), $"{assemblyName} references point the wrong way (Game -> Platform -> Simulation).");
        }

        [TestCase("Bubbling.Simulation", false)]
        [TestCase("Bubbling.Platform", false)]
        [TestCase("Bubbling.Game", false)]
        [TestCase("Bubbling.Editor", true)]
        [TestCase("Bubbling.Art.Editor", true)]
        [TestCase("Bubbling.Tests.EditMode", true)]
        [Category("PrePush")]
        public void Assembly_IsEditorOnly_OnlyForEditorAndTests(string assemblyName, bool editorOnly)
        {
            Assembly assembly = Find(assemblyName);
            bool isEditorOnly = (assembly.flags & AssemblyFlags.EditorAssembly) != 0;
            Assert.That(isEditorOnly, Is.EqualTo(editorOnly));
        }

        [Test]
        [Category("PrePush")]
        public void ArtEditor_IsReferencedByNoneOfOurAssemblies()
        {
            Find("Bubbling.Art.Editor");
            string[] referencing = CompilationPipeline.GetAssemblies()
                .Where(a => a.name.StartsWith("Bubbling.") && a.name != "Bubbling.Art.Editor")
                .Where(a => a.assemblyReferences.Any(reference => reference.name == "Bubbling.Art.Editor"))
                .Select(a => a.name)
                .ToArray();

            Assert.That(referencing, Is.Empty, "Bubbling.Art.Editor is art tooling only (ADR 0008); move shared code to Bubbling.Editor.");
        }

        private static Assembly Find(string assemblyName)
        {
            Assembly assembly = CompilationPipeline.GetAssemblies().FirstOrDefault(a => a.name == assemblyName);
            Assert.That(assembly, Is.Not.Null, $"Assembly {assemblyName} is missing.");
            return assembly;
        }
    }
}
