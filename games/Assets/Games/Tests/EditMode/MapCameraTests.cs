using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class MapCameraTests
    {
        [Test]
        public void Camera_goes_110_below_the_map_in_landscape_and_140_plus_in_portrait()
        {
            Assert.AreEqual(110f, MapCamera.BelowMap(false, 1778));
            foreach ((float h, float b) in new[] { (500f, 140f), (889f, 140f), (1000f, 147f), (1778f, 200f) })
                Assert.AreEqual(b, MapCamera.BelowMap(true, h), "cao " + h);
        }
    }
}
