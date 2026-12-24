using System;
using System.Linq;
using Games.Core.Lucky;
using Games.Core.Spend;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Chữ và tiến độ của tab Mốc tiêu và Mốc nạp (<see cref="SpendBoard"/>).</summary>
    public class SpendBoardTests
    {
        static readonly DateTimeOffset End = new DateTimeOffset(2026, 12, 23, 20, 0, 0, TimeSpan.FromHours(7));

        static SpendInfo Event(ulong total, params (uint need, int status)[] rows) => new SpendInfo(SpendEventState.Running,
            (ulong)End.AddDays(-7).ToUnixTimeMilliseconds(), (ulong)End.ToUnixTimeMilliseconds(), total, "",
            rows.Select((r, i) => new SpendMilestone((uint)i + 1, r.need, r.status, new LuckyCard[0])).ToList());

        [Test]
        public void Bar_runs_to_the_next_milestone()
        {
            SpendInfo e = Event(1_130, (40, 2), (120, 1), (2_000, 0));
            Assert.AreEqual((true, true), (SpendBoard.Shown(e), SpendBoard.Ready(e)));
            Assert.AreEqual("Mốc tiêu:", SpendBoard.Header(SpendKind.Spend));
            Assert.AreEqual("Đã tiêu 1.130 Kim", SpendBoard.TotalLine(SpendKind.Spend, e));
            Assert.AreEqual("Còn 870 Kim tới mốc 2.000", SpendBoard.BarLine(SpendKind.Spend, e));
            Assert.AreEqual("2.000 Kim", SpendBoard.CardLabel(SpendKind.Spend, 2_000));
            Assert.AreEqual(0.565f, SpendBoard.Progress(e), 1e-4f);

            SpendInfo done = Event(2_000, (40, 2), (2_000, 2));
            Assert.AreEqual((false, 1f, "Đã đạt mọi mốc"), (SpendBoard.Ready(done), SpendBoard.Progress(done), SpendBoard.BarLine(SpendKind.Spend, done)));
            Assert.IsFalse(SpendBoard.Shown(SpendInfo.Off));
        }

        [Test]
        public void Topup_texts_count_money_in_dong()
        {
            SpendInfo e = Event(500_000, (200_000, 2), (500_000, 1), (1_000_000, 0));
            Assert.AreEqual((true, true), (SpendBoard.Shown(e), SpendBoard.Ready(e)));
            Assert.AreEqual("Mốc nạp:", SpendBoard.Header(SpendKind.Topup));
            Assert.AreEqual("Đã nạp 500.000 đ", SpendBoard.TotalLine(SpendKind.Topup, e));
            Assert.AreEqual("Còn 500.000 đ tới mốc 1.000.000 đ", SpendBoard.BarLine(SpendKind.Topup, e));
            Assert.AreEqual("500.000 đ", SpendBoard.CardLabel(SpendKind.Topup, 500_000));
            Assert.AreEqual(0.5f, SpendBoard.Progress(e), 1e-4f);
            Assert.AreEqual("Đã đạt mọi mốc", SpendBoard.BarLine(SpendKind.Topup, Event(1_000_000, (1_000_000, 2))));
            Assert.AreEqual("Kết thúc: 20:00 23/12 (còn 5 ngày)", SpendBoard.TimeLine(e, End.AddDays(-5.5)), "giờ đợt như Mốc tiêu");
        }

        [Test]
        public void Time_line_counts_days_hours_minutes()
        {
            SpendInfo e = Event(0, (40, 0));
            Assert.AreEqual("Kết thúc: 20:00 23/12 (còn 5 ngày)", SpendBoard.TimeLine(e, End.AddDays(-5.5)));
            Assert.AreEqual("Kết thúc: 20:00 23/12 (còn 3 giờ)", SpendBoard.TimeLine(e, End.AddHours(-3.5)));
            Assert.AreEqual("Kết thúc: 20:00 23/12 (còn 1 phút)", SpendBoard.TimeLine(e, End.AddSeconds(5)));
            var soon = new SpendInfo(SpendEventState.Upcoming, (ulong)End.ToUnixTimeMilliseconds(), 0, 0, "", e.Milestones);
            Assert.AreEqual("Bắt đầu: 20:00 23/12", SpendBoard.TimeLine(soon, End));
        }
    }
}
