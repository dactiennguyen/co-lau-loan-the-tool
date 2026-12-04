using System;
using System.Collections.Generic;

namespace Games.Core.Welfare
{
    /// <summary>Một ngày trên lịch Điểm danh: ô trên lưới 7 cột (Thứ Hai là cột 0) và trạng thái của ngày.</summary>
    public readonly struct CheckinDay
    {
        public readonly int Day, Column, Row;

        /// <summary>Đã điểm danh (bit <c>Day − 1</c> của mặt nạ).</summary>
        public readonly bool Checked;

        /// <summary>Hôm nay.</summary>
        public readonly bool Today;

        /// <summary>Ngày đã qua mà chưa điểm danh.</summary>
        public readonly bool Missed;

        public CheckinDay(int day, int column, int row, bool isChecked, bool today, bool missed)
        {
            Day = day;
            Column = column;
            Row = row;
            Checked = isChecked;
            Today = today;
            Missed = missed;
        }

        /// <summary>Chữ số ngày tô đậm (lịch ngang): đã điểm danh hay hôm nay.</summary>
        public bool Bright => Checked || Today;
    }

    /// <summary>
    /// Lịch Điểm danh của một tháng (trang Điểm danh của Phúc lợi, dựng ngang lẫn dọc): ngày 1 ở cột của thứ trong tuần
    /// (Thứ Hai trước), mỗi hàng 7 ngày; mặt nạ bit <c>d − 1</c> = đã điểm danh ngày <c>d</c>.
    /// </summary>
    public sealed class CheckinCalendar
    {
        public const int Columns = 7;

        public CheckinCalendar(int year, int month, int daysInMonth, int mask, int today)
        {
            FirstColumn = ((int)new DateTime(year, month, 1).DayOfWeek + 6) % Columns;
            var days = new CheckinDay[Math.Max(0, daysInMonth)];
            int done = 0;
            for (int d = 1; d <= days.Length; d++)
            {
                int cell = FirstColumn + d - 1;
                bool isChecked = (mask & (1 << (d - 1))) != 0;
                if (isChecked) done++;
                days[d - 1] = new CheckinDay(d, cell % Columns, cell / Columns, isChecked, d == today, !isChecked && d < today);
            }
            Days = days;
            Done = done;
        }

        /// <summary>Cột của ngày 1 (0 = Thứ Hai … 6 = Chủ Nhật).</summary>
        public int FirstColumn { get; }

        /// <summary>Số ngày đã điểm danh trong tháng.</summary>
        public int Done { get; }

        /// <summary>Ngày 1 … số ngày của tháng, theo thứ tự.</summary>
        public IReadOnlyList<CheckinDay> Days { get; }
    }
}
