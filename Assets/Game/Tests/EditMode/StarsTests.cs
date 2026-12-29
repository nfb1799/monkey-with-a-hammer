using MonkeyHammer.Core;
using NUnit.Framework;

namespace MonkeyHammer.Tests
{
    public class StarsTests
    {
        [TestCase(false, 100f, 0)]
        [TestCase(true, 50f, 1)]
        [TestCase(true, 59.9f, 1)]
        [TestCase(true, 60f, 2)]
        [TestCase(true, 84.9f, 2)]
        [TestCase(true, 85f, 3)]
        [TestCase(true, 100f, 3)]
        public void StarsFollowTheForest(bool won, float percent, int stars) =>
            Assert.AreEqual(stars, Stars.For(won, percent, 60f, 85f));
    }
}
