using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class DrawRegionTests
    {
        [Test]
        public void Draw_region_applies_the_anchor_with_the_unrotated_size()
        {
            Assert.AreEqual((-50f, 266f, -270f), DrawRegion.Place(100, 200, 150, 132, 6, 10));
            Assert.AreEqual((25f, 200f, 0f), DrawRegion.Place(100, 200, 150, 132, 0, 17));
            Assert.AreEqual((250f, 134f, -90f), DrawRegion.Place(100, 200, 150, 132, 5, 6));
            Assert.AreEqual((175f, 200f, -180f), DrawRegion.Place(100, 200, 150, 132, 3, 33));
        }
    }
}
