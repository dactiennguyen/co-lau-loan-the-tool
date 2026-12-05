using Games.Core.Arena;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Danh sách của cửa sổ "Trận đang diễn ra" (game-server/docs/rules/arena.md#xem-trận): thứ tự theo mã trận, thêm và đổi theo mã, bỏ,
    /// giây đã đánh tự đếm từ lúc nhận, chữ "mm:ss" như ảnh DT1 (<c>02:04</c>).
    /// </summary>
    public class ArenaMatchListTests
    {
        static ArenaMatch M(ulong id, uint secs = 0, int viewers = 0) => new ArenaMatch
        {
            Id = id, AName = "akaito", ALevel = 105, BName = "mania4", BLevel = 121, Seconds = secs, Viewers = viewers,
        };

        [Test]
        public void Rows_keep_match_order_and_update_in_place()
        {
            var list = new ArenaMatchList();
            list.Set(new[] { M(5), M(2) }, 0);
            Assert.AreEqual((2ul, 5ul), (list[0].Id, list[1].Id));
            list.Put(M(3), 0);
            Assert.AreEqual((2ul, 3ul, 5ul), (list[0].Id, list[1].Id, list[2].Id));
            list.Put(M(3, 10, 4), 0);
            Assert.AreEqual(3, list.Count, "cùng mã thì đổi, không thêm");
            Assert.AreEqual(4, list[1].Viewers);
            Assert.IsTrue(list.Remove(2));
            Assert.IsFalse(list.Remove(2));
            Assert.AreEqual(-1, list.IndexOf(2));
            list.Set(null, 0);
            Assert.AreEqual(0, list.Count);
        }

        [Test]
        public void Seconds_count_on_from_the_time_the_row_arrived()
        {
            var list = new ArenaMatchList();
            list.Set(new[] { M(1, 122) }, 10_000);
            Assert.AreEqual(122, list.Seconds(0, 10_000));
            Assert.AreEqual(124, list.Seconds(0, 12_999));
            Assert.AreEqual(122, list.Seconds(0, 5_000), "giờ lùi không trừ");
            list.Put(M(1, 130), 20_000);
            Assert.AreEqual(131, list.Seconds(0, 21_000), "gói mới đặt lại mốc");
        }

        [Test]
        public void The_clock_reads_minutes_and_seconds()
        {
            Assert.AreEqual("02:04", ArenaMatchList.Clock(124));
            Assert.AreEqual("00:00", ArenaMatchList.Clock(-3));
            Assert.AreEqual("100:00", ArenaMatchList.Clock(6000));
        }
    }
}
