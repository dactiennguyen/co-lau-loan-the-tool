using Games.UI;
using NUnit.Framework;

namespace Games.Tests
{
    public class StageSizeTests
    {
        [Test]
        public void Stage_size_follows_extend_viewport_960_by_500()
        {
            Assert.AreEqual((960, 540), StageSize.Of(1920, 1080));
            Assert.AreEqual((960, 540), StageSize.Of(2560, 1440));
            Assert.AreEqual((1000, 500), StageSize.Of(1400, 700));
            Assert.AreEqual((983, 500), StageSize.Of(722, 367));
            Assert.AreEqual((1068, 500), StageSize.Of(2307, 1080));
            Assert.AreEqual((1111, 500), StageSize.Of(2400, 1080));
            Assert.AreEqual((1083, 500), StageSize.Of(2340, 1080));
            Assert.AreEqual((960, 720), StageSize.Of(1024, 768));
        }
    }
}
