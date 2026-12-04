using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class PlayerViewTests
    {
        [Test]
        public void Other_players_are_sampled_once_a_tick_and_eased_inside_it()
        {
            Assert.AreEqual(106f, PlayerView.Smoothed(100, 112, 0.5f));
            Assert.AreEqual(112f, PlayerView.Smoothed(100, 112, 1));
            Assert.AreEqual(300f, PlayerView.Smoothed(100, 300, 0.2f), "bước > 96: vẽ ngay");
        }

        [Test]
        public void Other_player_x_smoothing_uses_the_rounded_box_left()
        {
            Assert.AreEqual(118.5f, PlayerView.SmoothedX(113.5f, 124.5f, 0.5f), 1e-4, "trái 101 → 112: rint(−5,5) = −6");
            Assert.AreEqual(124.5f, PlayerView.SmoothedX(113.5f, 124.5f, 1));
            Assert.AreEqual(400.5f, PlayerView.SmoothedX(100.5f, 400.5f, 0.2f), "bước > 96: vẽ ngay");
        }
    }
}
