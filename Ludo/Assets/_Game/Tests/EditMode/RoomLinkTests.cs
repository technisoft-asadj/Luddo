using Ludo.Core;
using NUnit.Framework;

namespace Ludo.Tests
{
    public class RoomLinkTests
    {
        [TestCase("https://technisoft-asadj.github.io/ludofight/join/?c=TPQ8T7")]
        [TestCase("https://technisoft-asadj.github.io/ludofight/join?c=tpq8t7")]
        [TestCase("ludofight://join?c=TPQ8T7")]
        [TestCase("ludofight://join/?utm=x&c=TPQ8T7")]
        public void ReadsTheCodeFromARoomLink(string url)
        {
            Assert.IsTrue(RoomLink.TryParse(url, out string code));
            Assert.AreEqual("TPQ8T7", code);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("ludofight://join")]
        [TestCase("ludofight://join?c=")]
        [TestCase("ludofight://join?c=AB%20CD")]
        [TestCase("ludofight://join?c=ABCDEFGHIJKLMNOP")]
        [TestCase("fb123456://authorize?c=TPQ8T7")]
        [TestCase("https://example.com/ludofight/join/?c=TPQ8T7")]
        public void IgnoresAnythingElse(string url)
        {
            Assert.IsFalse(RoomLink.TryParse(url, out _));
        }

        [Test]
        public void TheSharedLinkReadsBack()
        {
            Assert.IsTrue(RoomLink.TryParse(RoomLink.For("7W8MTN"), out string code));
            Assert.AreEqual("7W8MTN", code);
        }
    }
}
