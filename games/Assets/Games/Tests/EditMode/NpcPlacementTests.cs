using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class NpcPlacementTests
    {
        [Test]
        public void Npc_select_hit_covers_cx_minus_17_to_cx_plus_18_inclusive()
        {
            Assert.AreEqual((1013, 447, 36, 39), NpcPlacement.SelectHit(1030, 485), "kv_c.out: x 1013..1048, y 447..485");
            for (int x = 1000; x < 1060; x++)
                Assert.AreEqual(x >= 1013 && x <= 1048, NpcPlacement.SelectHits(1030, 485, x, 470), "x " + x);
            for (int y = 430; y < 500; y++)
                Assert.AreEqual(y >= 447 && y <= 485, NpcPlacement.SelectHits(1030, 485, 1030, y), "y " + y);
        }
    }
}
