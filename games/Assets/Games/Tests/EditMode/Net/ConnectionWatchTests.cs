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
    }
}
