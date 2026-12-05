using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Đổi cảnh bản đồ (docs/app/map-swap.md): gói bản đồ chỉ ghi yêu cầu (<c>sqiq.d(1)</c>), tick sau bỏ cảnh cũ và màn đen
    /// (<c>sqiq.e_</c> → <c>sqiq.e(1)</c>), cảnh mới hiện ở khung hình sau; đổi khu có hộp chờ tới khi server trả lời.
    /// </summary>
    public class MapSwapTests
    {
        [Test]
        public void Old_scene_stays_until_the_next_tick_then_blank_then_the_new_scene_one_frame_later()
        {
            var swap = new MapSwap();
            swap.Request();
            Assert.IsTrue(swap.Busy);
            Assert.IsFalse(swap.Blanking, "sqiq.d(1) chỉ ghi t; cảnh cũ còn chạy tới tick sau");
            Assert.AreEqual(MapSwapStep.None, swap.Frame(10), "chưa tick thì chưa đen");

            Assert.AreEqual(MapSwapStep.Blank, swap.Tick(10));
            Assert.IsTrue(swap.Blanking);
            Assert.AreEqual(MapSwapStep.None, swap.Tick(10), "một lần đen cho một yêu cầu");
            Assert.AreEqual(MapSwapStep.None, swap.Frame(10), "khung màn đen phải được vẽ trước");

            Assert.AreEqual(MapSwapStep.Show, swap.Frame(11));
            Assert.IsFalse(swap.Busy);
            Assert.IsFalse(swap.Blanking);
            Assert.AreEqual(MapSwapStep.None, swap.Frame(12));
            Assert.AreEqual(MapSwapStep.None, swap.Tick(12));
        }

        [Test]
        public void Nothing_happens_without_a_request()
        {
            var swap = new MapSwap();
            Assert.AreEqual(MapSwapStep.None, swap.Tick(1));
            Assert.AreEqual(MapSwapStep.None, swap.Frame(2));
            Assert.IsFalse(swap.Busy);
        }

        [Test]
        public void A_second_map_during_the_blank_blanks_again_on_the_next_tick()
        {
            var swap = new MapSwap();
            swap.Request();
            Assert.AreEqual(MapSwapStep.Blank, swap.Tick(5));
            swap.Request();
            Assert.AreEqual(MapSwapStep.None, swap.Frame(6), "yêu cầu mới chờ tick như yêu cầu đầu");
            Assert.AreEqual(MapSwapStep.Blank, swap.Tick(7));
            Assert.AreEqual(MapSwapStep.Show, swap.Frame(8));
        }

        [Test]
        public void Zone_reply_closes_the_wait_and_swaps_only_for_our_own_request()
        {
            var swap = new MapSwap();
            Assert.IsFalse(swap.ZoneArrived(), "gói khu lúc vào bản đồ không phải trả lời đổi khu");
            Assert.IsFalse(swap.Busy);

            swap.ZoneSent();
            Assert.IsTrue(swap.ZoneWaiting);
            Assert.IsTrue(swap.ZoneArrived());
            Assert.IsFalse(swap.ZoneWaiting);
            Assert.IsTrue(swap.Busy);
            Assert.AreEqual(MapSwapStep.Blank, swap.Tick(3));
            Assert.AreEqual(MapSwapStep.Show, swap.Frame(4));
        }

        [Test]
        public void Refused_zone_switch_closes_the_wait_without_a_swap()
        {
            var swap = new MapSwap();
            Assert.IsFalse(swap.Noticed(), "không chờ đổi khu thì Notice không đụng hộp");
            swap.ZoneSent();
            Assert.IsTrue(swap.Noticed());
            Assert.IsFalse(swap.ZoneWaiting);
            Assert.IsFalse(swap.Busy);
            Assert.IsFalse(swap.ZoneArrived(), "đã bị từ chối thì gói khu sau đó không phải của lần này");
        }

        [Test]
        public void Reset_drops_a_pending_swap_and_the_zone_wait()
        {
            var swap = new MapSwap();
            swap.ZoneSent();
            swap.Request();
            swap.Tick(1);
            swap.Reset();
            Assert.IsFalse(swap.Busy);
            Assert.IsFalse(swap.ZoneWaiting);
            Assert.AreEqual(MapSwapStep.None, swap.Frame(2));
        }
    }
}
