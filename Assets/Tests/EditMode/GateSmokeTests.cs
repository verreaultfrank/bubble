using NUnit.Framework;

namespace Bubbling.Tests.EditMode
{
    /// <summary>Proves the PrePush suite compiles and runs in batchmode, before any Simulation test exists.</summary>
    public class GateSmokeTests
    {
        [Test]
        [Category("PrePush")]
        public void PrePushSuite_RunsAndPasses_WhenGateStarts()
        {
            // A trivial assertion: if this runs, the assembly compiled and the Test Framework found it.
            Assert.That(1 + 1, Is.EqualTo(2));
        }
    }
}
