using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleBannersTests
    {
        [Test]
        public void Con_n_luot_parts_match_the_emulated_o_sqe_a5_draws()
        {
            List<BattleBanners.CountPart> one = BattleBanners.CountParts("1", out float h);
            Assert.AreEqual(59.25f, h, 1e-3);
            Assert.AreEqual(3, one.Count);
            Assert.AreEqual(-65.41f, one[0].X + one[0].W / 2, 1e-3);
            Assert.AreEqual(-4.625f, one[0].Top + one[0].H / 2, 1e-3);
            Assert.AreEqual(-14.81f, one[1].X, 1e-3);
            Assert.AreEqual(-25.351f, one[1].Top, 1e-3);
            Assert.AreEqual(22.621f, one[1].W, 1e-3);
            Assert.AreEqual(45.864f, one[1].H, 1e-3);
            Assert.AreEqual(26.095f, one[1].SrcX, 1e-3);
            Assert.AreEqual(13.81f, one[1].SrcW, 1e-3);
            Assert.AreEqual(61.91f, one[2].X + one[2].W / 2, 1e-2);
            Assert.AreEqual(2.125f, one[2].Top + one[2].H / 2, 1e-3);

            List<BattleBanners.CountPart> twelve = BattleBanners.CountParts("12", out _);
            Assert.AreEqual(-80.767f, twelve[0].X + twelve[0].W / 2, 1e-3);
            Assert.AreEqual(-30.167f, twelve[1].X, 1e-3);
            Assert.AreEqual(-9.184f, twelve[2].X, 1e-3);
            Assert.AreEqual(45.125f, twelve[2].SrcX, 1e-3);
            Assert.AreEqual(77.267f, twelve[3].X + twelve[3].W / 2, 1e-3);
            Assert.AreEqual(67.125f, BattleBanners.CountParts("3", out _)[1].SrcX, 1e-3);
        }
    }
}
