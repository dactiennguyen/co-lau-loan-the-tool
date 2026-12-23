using Games.Core.Art;
using Games.Core.Map;
using Games.Core.Players;
using NUnit.Framework;

namespace Games.Tests
{
    public class PlayerTrackTests
    {
        [Test]
        public void Packet_times_are_rewritten_like_sqmu_b()
        {
            const long p = 1000;
            Assert.AreEqual(p + 114, PlayerTrack.Retime(p + 60, 1, p));
            Assert.AreEqual(p + 114, PlayerTrack.Retime(p + 10, 1, p));
            Assert.AreEqual(p + 114, PlayerTrack.Retime(p - 50, 1, p), "đến sớm hơn mốc trước vẫn dàn ra");
            Assert.AreEqual(p + 118, PlayerTrack.Retime(p + 100, 1, p));
            foreach (long g in new long[] { 119, 120, 121 }) Assert.AreEqual(p + 120, PlayerTrack.Retime(p + g, 8, p));
            Assert.AreEqual(p + 123, PlayerTrack.Retime(p + 150, 1, p));
            Assert.AreEqual(p + 126, PlayerTrack.Retime(p + 180, 1, p));
            Assert.AreEqual(p + 181, PlayerTrack.Retime(p + 181, 1, p), "gap > 180: giữ nguyên");
            Assert.AreEqual(p + 40, PlayerTrack.Retime(p + 10, PlayerTrackSpec.Stand, p), "c = 0: max(e, p + 40)");
            Assert.AreEqual(p + 90, PlayerTrack.Retime(p + 90, PlayerTrackSpec.Stand, p));

            var t = new PlayerTrack();
            for (int i = 0; i < 6; i++)
            {
                t.Push(new PlayerMove { Id = 1, X = 300 + 12 * i, Y = 600, State = i == 5 ? PlayerTrackSpec.Stand : PlayerTrackSpec.Run, TimeMs = 1000 + 100 * i });
            }
            Assert.AreEqual(300 + 6, t.Sample(1059 + 200).X, 0.01f, "giữa 1000 và 1118");
            Assert.AreEqual(312, t.Sample(1118 + 200).X, 0.01f, "mốc thứ hai dời sang 1118");
            Assert.AreEqual(324, t.Sample(1235 + 200).X, 0.01f, "mốc thứ ba 1235");
        }

        // Khác game gốc (sửa 12/12): server bản làm lại gửi Move mỗi 100 ms, công thức gốc giả định ~120 ms nên chạy lâu thì trễ dần.
        [Test]
        public void A_long_run_at_100_ms_keys_never_lags_more_than_max_lag()
        {
            const int keys = 101; // 10 s chạy liền
            long original = 1000;
            for (int i = 1; i < keys; i++) original = PlayerTrack.Retime(1000 + 100 * i, PlayerTrackSpec.Run, original);
            Assert.AreEqual(11000 + 1408, original, "công thức gốc giữ nguyên: 10 s thì trễ 1,4 s");

            var t = new PlayerTrack();
            long[] lag = new long[keys];
            for (int i = 0; i < keys; i++)
            {
                long raw = 1000 + 100 * i;
                t.Push(new PlayerMove { Id = 1, X = 10 * i, Y = 600, State = PlayerTrackSpec.Run, TimeMs = raw });
                lag[i] = t[t.Count - 1].TimeMs - raw;
            }
            CollectionAssert.AreEqual(new long[] { 0, 18, 35, 50, 64 }, new[] { lag[0], lag[1], lag[2], lag[3], lag[4] }, "đầu đường vẫn như sqmu.b");
            Assert.AreEqual(190, lag[13]);
            for (int i = 0; i < keys; i++) Assert.LessOrEqual(lag[i], PlayerTrackSpec.Retime.MaxLag, "gói " + i);
            for (int i = 14; i < keys; i++) Assert.AreEqual(PlayerTrackSpec.Retime.MaxLag, lag[i], "gói " + i + ": giữ ở mức trễ tối đa, không trễ thêm");
            for (int i = 1; i < t.Count; i++) Assert.Greater(t[i].TimeMs, t[i - 1].TimeMs, "thứ tự giữ nguyên");
            Assert.Less(t.Sample(11000 + PlayerTrackSpec.Retime.MaxLag + PlayerTrackSpec.DelayMs - 50).X, 10 * (keys - 1));
            Assert.AreEqual(10 * (keys - 1), t.Sample(11000 + PlayerTrackSpec.Retime.MaxLag + PlayerTrackSpec.DelayMs).X, "tới gói cuối sau 200 + 200 ms");
        }

        [Test]
        public void Other_players_on_a_ladder_use_sqcq_action_1()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, PlayerTrack.Steps(PlayerTrackSpec.Ladder));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, PlayerTrack.Steps(PlayerTrackSpec.LadderMove));
            Assert.AreEqual(MotionSpec.LadderMotion, PlayerTrack.Motion(PlayerTrackSpec.Ladder));
        }

        static PlayerMove Move(long t, int state) => new PlayerMove { Id = 1, X = 10, Y = 10, State = state, TimeMs = t };

        static PlayerTrack OneQueued(int queuedState)
        {
            var track = new PlayerTrack();
            track.Push(Move(0, 1));
            track.Push(Move(1000, queuedState));
            track.Sample(999 + PlayerTrackSpec.DelayMs);
            Assert.AreEqual(1, track.Queued, "phần tử đầu đã tới, còn đúng một phần tử chờ");
            return track;
        }

        [Test]
        public void A_far_update_pulls_the_single_queued_one_closer()
        {
            foreach (int state in new[] { 0, 2, 4, 7 })
            {
                PlayerTrack t = OneQueued(state);
                t.Push(Move(1300, 1));
                Assert.AreEqual(1260, t[t.Count - 2].TimeMs, "trạng thái chờ " + state + ": max(e, t − 40)");
                Assert.AreEqual(1300, t[t.Count - 1].TimeMs);
            }
            foreach (int state in new[] { 1, 3, 5, 6, 8 })
            {
                PlayerTrack t = OneQueued(state);
                t.Push(Move(1181, 0));
                Assert.AreEqual(1061, t[t.Count - 2].TimeMs, "trạng thái chờ " + state + ": max(e, t − 120)");
            }
            PlayerTrack near = OneQueued(1);
            near.Push(Move(1180, 1));
            Assert.AreEqual(1000, near[near.Count - 2].TimeMs, "gap 180 không chỉnh phần tử chờ");
            Assert.AreEqual(1126, near[near.Count - 1].TimeMs);
            var two = new PlayerTrack();
            two.Push(Move(0, 1));
            two.Push(Move(1000, 1));
            Assert.AreEqual(2, two.Queued);
            two.Push(Move(1300, 1));
            Assert.AreEqual(1000, two[1].TimeMs, "hai phần tử chờ thì không chỉnh");
            Assert.AreEqual(40, PlayerTrack.QueueLead(0));
            Assert.AreEqual(120, PlayerTrack.QueueLead(8));
        }

        [Test]
        public void Other_players_sample_truncates_like_fcvtzs()
        {
            var t = new PlayerTrack();
            t.Push(new PlayerMove { Id = 1, X = 110, Y = 600, State = 1, TimeMs = 1000 });
            t.Push(new PlayerMove { Id = 1, X = 100, Y = 589, State = 1, TimeMs = 1120 });
            PlayerPose p = t.Sample(1000 + PlayerTrackSpec.DelayMs + 40);
            Assert.AreEqual((int)(110 + (100 - 110) * (40 / 120f)), p.X);
            Assert.AreEqual(106, p.X, "106,67 → 106, không làm tròn lên");
            Assert.AreEqual(596, p.Y, "596,33 → 596");
        }

        [Test]
        public void Other_players_interpolate_and_truncate_in_client_units()
        {
            var t = new PlayerTrack();
            t.Push(PlayerTrack.ToClient(new PlayerMove { Id = 1, X = 100, Y = 400, State = 1, TimeMs = 1000 }));
            t.Push(PlayerTrack.ToClient(new PlayerMove { Id = 1, X = 101, Y = 400, State = 1, TimeMs = 1100 }));
            Assert.AreEqual(150, t[0].X, "khoá lưu toạ độ client");
            Assert.AreEqual(152, t[1].X);
            Assert.AreEqual(1118, t[1].TimeMs);
            PlayerPose p = t.Sample(1000 + PlayerTrackSpec.DelayMs + 59);
            Assert.AreEqual(151, p.X, "fcvtzs(150 + 0,5·2) = 151; cắt trên toạ độ server rồi ×1,5 cho 150");
            Assert.AreEqual(600, p.Y);
            Assert.AreEqual(151 + PhysicsSpec.Width / 2, MapPlayer.FeetX(p.X), 1e-4, "không nhân 1,5 lần nữa");
            Assert.AreEqual(600 + PhysicsSpec.Height, MapPlayer.FeetY(p.Y), 1e-4);
        }
    }
}
