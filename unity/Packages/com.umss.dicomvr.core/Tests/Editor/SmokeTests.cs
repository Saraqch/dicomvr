using NUnit.Framework;

namespace DicomVR.Core.Tests
{
    public class SmokeTests
    {
        [Test]
        public void TestRunnerIsWired()
        {
            Assert.That(1 + 1, Is.EqualTo(2));
        }
    }
}
