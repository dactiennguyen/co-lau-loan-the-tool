using System.Collections.Generic;
using System.Linq;
using Games.Core.Welfare;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Hiệu ứng xoay ô quà của tab Điểm danh (docs/app/hud-windows.md#điểm-danh-xoay-ô-quà). Số mong đợi lấy từ giả lập libgdx-flashds.so
    /// 1.1.2: <c>com.mh.f.sqa.j(II)[I</c> 0x1c12b48, <c>sql.a(Z,String,sqbf)</c> 0x2f2d3c8, <c>sql.act</c> 0x2f2f878, <c>sql.k()</c> 0x2f32aa8.
    /// </summary>
    public class CheckinSpinTests
    {
        [Test]
        public void Step_times_match_the_original()
        {
            CollectionAssert.AreEqual(new[] { 35, 36, 36, 38, 40, 42, 45, 48, 52, 57, 62, 68, 74, 80, 88, 95, 104, 112, 122, 132, 142, 153, 164, 176 },
                CheckinSpin.Steps(10, 3), "sqa.j(10, 3): 24 bước = 2·10 + 3 + 1");
            CollectionAssert.AreEqual(new[] { 76, 79, 88, 103, 124, 152, 185, 224, 270, 321, 379 }, CheckinSpin.Steps(0, 10));
            CollectionAssert.AreEqual(new[] { 50, 50, 53, 57, 62, 69, 77, 87, 99, 112, 127, 143, 161, 180, 201, 224, 248 }, CheckinSpin.Steps(3, 10));
            CollectionAssert.AreEqual(new[] { 135, 157, 222, 330, 481, 676 }, CheckinSpin.Steps(1, 3));
            CollectionAssert.AreEqual(new[] { 2000 }, CheckinSpin.Steps(0, 0), "một bước: trọng số 1");
            Assert.AreEqual(0, CheckinSpin.Steps(0, -1).Length);
            Assert.AreEqual(2001, CheckinSpin.Steps(10, 3).Sum(), "làm tròn từng bước nên tổng lệch 2000 một chút");
        }

        [Test]
        public void Lit_cell_walks_two_laps_then_blinks_on_the_target()
        {
            var spin = new CheckinSpin();
            Assert.IsNull(spin.Start(3, 10, "Điểm danh thành công"), "ô đích trong các ô: lời giữ tới khi xoay xong");
            Assert.AreEqual((true, 2001), (spin.Spinning, spin.Total));
            var changes = new List<(int h, int cell)>();
            int last = int.MinValue;
            for (int h = 0; h < 2721; h++)
            {
                spin.Seek(h);
                int cell = spin.Lit(10);
                if (cell != last) changes.Add((h, cell));
                last = cell;
            }
            var expected = new List<(int, int)>
            {
                (0, 0), (35, 1), (71, 2), (107, 3), (145, 4), (185, 5), (227, 6), (272, 7), (320, 8), (372, 9),
                (429, 0), (491, 1), (559, 2), (633, 3), (713, 4), (801, 5), (896, 6), (1000, 7), (1112, 8), (1234, 9),
                (1366, 0), (1508, 1), (1661, 2), (1825, 3),
                (2001, -1), (2121, 3), (2241, -1), (2361, 3), (2481, -1), (2601, 3),
            };
            CollectionAssert.AreEqual(expected, changes, "sql.k(): bước theo tổng dồn, dư số ô; hết bước thì tắt/sáng mỗi 120 ms");
        }

        [Test]
        public void Advance_ends_after_the_hold_and_hands_back_the_message()
        {
            var spin = new CheckinSpin();
            spin.Start(3, 10, "Điểm danh thành công");
            int frames = 0;
            string done = null;
            while (done == null && frames < 100)
            {
                done = spin.Advance(0.1f);
                frames++;
            }
            Assert.AreEqual((28, 2800), (frames, spin.Elapsed), "act(0,1) mỗi lần cộng 100 ms; xong khi h ≥ g + 720 = 2721");
            Assert.AreEqual("Điểm danh thành công", done);
            Assert.AreEqual((false, 3, 3), (spin.Spinning, spin.Received, spin.Lit(10)), "xong: sql.k = sql.i, bốn góc ở ô vừa nhận");
            Assert.IsNull(spin.Advance(0.1f));

            spin.Start(2, 10, "");
            for (int i = 0; i < 100 && spin.Spinning; i++) Assert.IsNull(spin.Advance(0.1f), "lời rỗng thì không báo");
        }

        [Test]
        public void Frame_time_rounds_like_java()
        {
            var spin = new CheckinSpin();
            spin.Start(0, 10, "x");
            spin.Advance(0.0166f);
            Assert.AreEqual(17, spin.Elapsed, "round(16,6) = 17");
            spin.Advance(0.0005f);
            Assert.AreEqual(18, spin.Elapsed, "round(0,5) = 1 (nửa lên)");
        }

        [Test]
        public void Pick_outside_the_cells_reports_at_once()
        {
            var spin = new CheckinSpin();
            Assert.AreEqual("a", spin.Start(12, 10, "a"));
            Assert.AreEqual((false, 12), (spin.Spinning, spin.Received), "sql.k = chỉ số dù ngoài các ô");
            Assert.IsTrue(CheckinSpin.NeedsTable(12, 10), "chỉ số ≥ số quà: hỏi lại bảng (sqa.c)");
            Assert.IsFalse(CheckinSpin.NeedsTable(11, 12), "quà thứ 11 có trong bảng (12 quà) nhưng ngoài 10 ô: không xoay, không hỏi lại");
            Assert.AreEqual("b", spin.Start(11, 12, "b"));
            Assert.AreEqual("c", spin.Start(-1, 10, "c"));
            Assert.AreEqual(-1, spin.Received);
            Assert.AreEqual(10, CheckinSpin.Cells(12));
            Assert.AreEqual(4, CheckinSpin.Cells(4));
            Assert.AreEqual(12, CheckinSpin.StepCount(4, 3), "4 ô, đích 3: 2·4 + 3 + 1 bước");
        }

        [Test]
        public void Reset_clears_spin_and_received()
        {
            var spin = new CheckinSpin();
            spin.Start(5, 10, "x");
            spin.Reset();
            Assert.AreEqual((false, -1, -1), (spin.Spinning, spin.Received, spin.Lit(10)));
        }
    }
}
