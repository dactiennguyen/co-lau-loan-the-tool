using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Giữ kết nối như <c>com.mh.x.sqe</c> (3 gói không trả lời) và gói thử khi app quay lại (games/README.md#kết-nối-lại).</summary>
    public class ConnectionWatchTests
    {
        [Test]
        public void Keep_alive_expires_after_three_unanswered_sends()
        {
            var w = new ConnectionWatch();
            for (int i = 0; i < ConnectionWatch.MaxUnanswered; i++)
            {
                Assert.IsFalse(w.KeepAliveExpired, "lần " + i);
                w.KeepAliveSent();
            }
            Assert.IsTrue(w.KeepAliveExpired, "lần thứ tư tới giờ: đóng thay vì gửi");
        }

        [Test]
        public void Any_received_packet_resets_the_count()
        {
            var w = new ConnectionWatch();
            w.KeepAliveSent();
            w.KeepAliveSent();
            w.Received();
            Assert.AreEqual(0, w.Unanswered);
            w.KeepAliveSent();
            w.KeepAliveSent();
            Assert.IsFalse(w.KeepAliveExpired);
        }

        [Test]
        public void A_probe_expires_only_without_a_reply()
        {
            var w = new ConnectionWatch();
            Assert.IsFalse(w.ProbeExpired(0));
            w.Probe(1000, 8000);
            Assert.IsTrue(w.Probing);
            Assert.IsFalse(w.ProbeExpired(8999));
            Assert.IsTrue(w.ProbeExpired(9000));
            w.Probe(5000, 8000);
            Assert.IsTrue(w.ProbeExpired(9000), "gói thử thứ hai giữ hạn của gói đầu");
            w.Received();
            Assert.IsFalse(w.Probing);
            Assert.IsFalse(w.ProbeExpired(100_000), "có gói về: kết nối còn sống");
        }

        [Test]
        public void Silence_is_counted_from_the_first_unanswered_ping_until_any_packet()
        {
            var w = new ConnectionWatch();
            Assert.IsFalse(w.Silent(100_000), "không chờ gì");
            w.Expect(1000, 30_000);
            w.Expect(5000, 30_000);
            Assert.IsFalse(w.Silent(30_999));
            Assert.IsTrue(w.Silent(31_000), "lần chờ sau giữ hạn cũ");
            w.Received();
            Assert.IsFalse(w.Silent(100_000));
        }

        [Test]
        public void A_stalled_app_gets_the_whole_wait_again()
        {
            var w = new ConnectionWatch();
            w.Resumed(1000, 30_000);
            Assert.IsFalse(w.Silent(100_000), "không chờ gì thì ngừng một lúc cũng không sao");
            w.Expect(1000, 30_000);
            w.Resumed(60_000, 30_000);
            Assert.IsFalse(w.Silent(60_000), "app vừa chạy lại: gói về lúc ngừng có thể chưa đọc");
            Assert.IsTrue(w.Silent(90_000));
        }
    }
}
