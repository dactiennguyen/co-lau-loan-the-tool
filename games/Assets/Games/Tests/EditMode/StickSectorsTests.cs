using System;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class StickSectorsTests
    {
        [Test]
        public void Eight_sectors_with_wide_horizontals_dead_zone_and_8_degree_hysteresis()
        {
            Assert.AreEqual(-1, StickSectors.Sector(0, 0, -1));
            Assert.AreEqual(-1, StickSectors.Sector(0.2f, 0, -1), "dx² + dy² ≤ chết² là không đẩy");
            Assert.AreEqual(StickSpec.Right, StickSectors.Keys(StickSectors.Sector(1, 0, -1)));
            Assert.AreEqual(StickSpec.Right | StickSpec.Up, StickSectors.Keys(StickSectors.Sector(1, 1, -1)));
            Assert.AreEqual(StickSpec.Up, StickSectors.Keys(StickSectors.Sector(0, 1, -1)));
            Assert.AreEqual(StickSpec.Left | StickSpec.Down, StickSectors.Keys(StickSectors.Sector(-1, -1, -1)));
            Assert.AreEqual(0, StickSectors.Keys(-1));
            float Rad(float deg) => deg * (float)Math.PI / 180;
            (float x, float y) At(float deg) => ((float)Math.Cos(Rad(deg)), (float)Math.Sin(Rad(deg)));
            (float x, float y) a29 = At(29); (float x, float y) a31 = At(31); (float x, float y) a37 = At(37); (float x, float y) a39 = At(39); (float x, float y) a23 = At(23); (float x, float y) a21 = At(21);
            Assert.AreEqual(0, StickSectors.Sector(a29.x, a29.y, -1), "phải: 330°–30° (rộng 60)");
            Assert.AreEqual(1, StickSectors.Sector(a31.x, a31.y, -1), "phải-lên: 30°–70°");
            Assert.AreEqual(0, StickSectors.Sector(a37.x, a37.y, 0), "giữ cung cũ tới 30 + 8");
            Assert.AreEqual(1, StickSectors.Sector(a39.x, a39.y, 0));
            Assert.AreEqual(1, StickSectors.Sector(a23.x, a23.y, 1), "giữ cung cũ tới 30 − 8");
            Assert.AreEqual(0, StickSectors.Sector(a21.x, a21.y, 1));
            Assert.AreEqual(7, StickSectors.Of(329.9f));
            Assert.AreEqual(4, StickSectors.Of(150));
            Assert.AreEqual(5, StickSectors.Of(210));
        }
    }
}
