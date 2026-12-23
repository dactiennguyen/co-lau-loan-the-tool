using Games.Core.Welfare;
using NUnit.Framework;

namespace Games.Tests
{
    public class CheckinCalendarTests
    {
        [Test]
        public void The_first_day_sits_in_the_column_of_its_weekday_monday_first()
        {
            Assert.AreEqual(6, new CheckinCalendar(2026, 11, 30, 0, 1).FirstColumn, "1/11/2026 là Chủ Nhật");
            Assert.AreEqual(1, new CheckinCalendar(2026, 12, 31, 0, 1).FirstColumn, "1/12/2026 là Thứ Ba");
            Assert.AreEqual(0, new CheckinCalendar(2026, 6, 30, 0, 1).FirstColumn, "1/6/2026 là Thứ Hai");
        }

        [Test]
        public void Days_fill_seven_columns_row_by_row()
        {
            var c = new CheckinCalendar(2026, 12, 31, 0, 1);
            Assert.AreEqual(31, c.Days.Count);
            CheckinDay first = c.Days[0], sixth = c.Days[5], last = c.Days[30];
            Assert.AreEqual((1, 1, 0), (first.Day, first.Column, first.Row));
            Assert.AreEqual((6, 6, 0), (sixth.Day, sixth.Column, sixth.Row), "Chủ Nhật 6/12 cuối hàng đầu");
            Assert.AreEqual((7, 0, 1), (c.Days[6].Day, c.Days[6].Column, c.Days[6].Row), "Thứ Hai 7/12 đầu hàng hai");
            Assert.AreEqual((31, 3, 4), (last.Day, last.Column, last.Row));
        }

        [Test]
        public void Mask_bits_mark_checked_days_and_count_them()
        {
            int mask = (1 << 0) | (1 << 2) | (1 << 29);
            var c = new CheckinCalendar(2026, 11, 30, mask, 5);
            Assert.AreEqual(3, c.Done);
            Assert.IsTrue(c.Days[0].Checked);
            Assert.IsFalse(c.Days[1].Checked);
            Assert.IsTrue(c.Days[2].Checked);
            Assert.IsTrue(c.Days[29].Checked, "bit 29 = ngày 30");
        }

        [Test]
        public void Past_unchecked_days_are_missed_today_and_later_are_not()
        {
            var c = new CheckinCalendar(2026, 11, 30, 1 << 0, 3);
            CheckinDay d1 = c.Days[0], d2 = c.Days[1], d3 = c.Days[2], d4 = c.Days[3];
            Assert.IsFalse(d1.Missed, "đã điểm danh");
            Assert.IsTrue(d2.Missed);
            Assert.IsFalse(d3.Missed, "hôm nay");
            Assert.IsTrue(d3.Today);
            Assert.IsFalse(d4.Missed, "chưa tới");
            Assert.IsFalse(d4.Today);
        }

        [Test]
        public void Bright_days_are_checked_days_and_today()
        {
            var c = new CheckinCalendar(2026, 11, 30, 1 << 0, 3);
            Assert.IsTrue(c.Days[0].Bright);
            Assert.IsFalse(c.Days[1].Bright);
            Assert.IsTrue(c.Days[2].Bright);
            Assert.IsFalse(c.Days[3].Bright);
        }

        [Test]
        public void No_days_when_the_month_length_is_not_positive()
        {
            var c = new CheckinCalendar(2026, 11, 0, -1, 1);
            Assert.AreEqual(0, c.Days.Count);
            Assert.AreEqual(0, c.Done);
        }
    }
}
