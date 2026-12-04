using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BannerBandTests
    {
        [Test]
        public void The_banner_band_fades_in_columns_of_2()
        {
            List<(int x, int w, float alpha)> c = BannerBand.Columns(100, 336, 1);
            Assert.AreEqual((130, 276), (c[0].x, c[0].w));
            Assert.AreEqual(0.45f, c[0].alpha, 1e-5);
            Assert.AreEqual((100, 2), (c[1].x, c[1].w));
            Assert.AreEqual(0.015f, c[1].alpha, 1e-5);
            Assert.AreEqual((434, 2), (c[2].x, c[2].w));
            Assert.AreEqual(0.045f, c[3].alpha, 1e-5);
            Assert.AreEqual(31, c.Count);
            List<(int x, int w, float alpha)> odd = BannerBand.Columns(100, 345, 1);
            (int x, int w, float alpha) last = odd[odd.Count - 2];
            Assert.AreEqual((130, 1), (last.x, last.w));
            Assert.AreEqual(0.45f * 30.5f / 31, last.alpha, 1e-5);
        }
    }
}
