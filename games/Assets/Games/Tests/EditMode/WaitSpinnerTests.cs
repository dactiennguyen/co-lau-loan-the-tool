using System.Linq;
using Games.Core.Art;
using Games.Core.Map;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class WaitSpinnerTests
    {
        [Test]
        public void Waiting_spinner_walks_nine_slots_every_0_04_s_with_a_four_star_trail()
        {
            var s = new WaitSpinner();
            for (int i = 0; i < 3; i++) s.Advance(0.01f);
            Assert.AreEqual(0, s.Index);
            s.Advance(0.01f);
            Assert.AreEqual(1, s.Index, "sqdf.a(delta, 0.04): đủ 0,04 thì bước (sqdf.py)");
            s.Advance(0.1f);
            Assert.AreEqual(2, s.Index, "một lần mỗi lượt; còn ≥ 0,04 sau khi trừ thì về 0");
            var fresh = new WaitSpinner();
            Assert.AreEqual((-13, 7, 0), fresh.Piece(0), "a13full.out: d 0 → (5, 25) trong ô 45");
            Assert.AreEqual((-15, -3, 0), fresh.Piece(1));
            Assert.AreEqual((-10, -12, 1), fresh.Piece(2));
            Assert.AreEqual((0, -15, 2), fresh.Piece(3));
            for (int i = 0; i < 8; i++) fresh.Advance(0.04f);
            Assert.AreEqual(8, fresh.Index);
            Assert.AreEqual((-6, 14, 0), fresh.Piece(0));
            Assert.AreEqual((-13, 7, 0), fresh.Piece(1), "vòng 9 ô");
            fresh.Advance(0.04f);
            Assert.AreEqual(0, fresh.Index);
        }

        [Test]
        public void Spinner_keeps_the_remainder_and_ignores_non_positive_frames()
        {
            var s = new WaitSpinner();
            s.Advance(0.05f);
            Assert.AreEqual(1, s.Index, "sqdf.a 0xa42300: acc −= p, dư 0,01");
            s.Advance(0.03f);
            Assert.AreEqual(2, s.Index, "0,01 + 0,03 = 0,04");
            s.Advance(0);
            s.Advance(-0.5f);
            s.Advance(0.039f);
            Assert.AreEqual(2, s.Index, "dt ≤ 0 bỏ qua");
            s.Advance(0.081f);
            Assert.AreEqual(3, s.Index, "còn ≥ p sau khi trừ thì về 0, chỉ một bước");
            s.Advance(0.039f);
            Assert.AreEqual(3, s.Index);
        }

        [Test]
        public void Spinner_pieces_land_on_the_native_sqbt_draw_rects()
        {
            Assume.That(BattleArt.Load() != null && BattleArt.Load().Fx(WaitSpinnerSpec.Sheet) != null);
            FxSheet sheet = BattleArt.Load().Fx(WaitSpinnerSpec.Sheet);
            FxAction act = sheet.Action(WaitSpinnerSpec.Action);
            string[] native =
            {
                "(5,25,10,10) (3,15,10,10) (5,3,16,15) (9,-6,28,27)",
                "(3,15,10,10) (8,6,10,10) (15,0,16,15) (18,-3,28,27)",
                "(8,6,10,10) (18,3,10,10) (24,3,16,15) (23,6,28,27)",
                "(18,3,10,10) (27,6,10,10) (29,12,16,15) (21,16,28,27)",
                "(27,6,10,10) (32,15,10,10) (27,22,16,15) (14,23,28,27)",
                "(32,15,10,10) (30,25,10,10) (20,29,16,15) (3,23,28,27)",
                "(30,25,10,10) (23,32,10,10) (9,29,16,15) (-4,16,28,27)",
                "(23,32,10,10) (12,32,10,10) (2,22,16,15) (-6,6,28,27)",
                "(12,32,10,10) (5,25,10,10) (0,12,16,15) (-1,-3,28,27)",
            };
            var sp = new WaitSpinner();
            for (int d = 0; d < WaitSpinnerSpec.Slots; d++)
            {
                string row = string.Join(" ", Enumerable.Range(0, sp.Count).Select(i =>
                {
                    (int dx, int dy, int step) = sp.Piece(i);
                    (int ox, int oy) = act.Origin(22 + dx, 22 + dy, MapEntitySpec.Npc.SheetDivisor);
                    FxPiece p = act.Steps[step][0];
                    FxFrame f = sheet.Frames[p.Frame];
                    return $"({ox + p.Dx / 2},{oy + p.Dy / 2},{f.Width / 2},{f.Height / 2})";
                }));
                Assert.AreEqual(native[d], row, "a13full.out (sqbt.draw 0x374f92c), d = " + d);
                sp.Advance(WaitSpinnerSpec.Period);
            }
        }

        [Test]
        public void Smith_busy_box_hammers_every_two_ticks_and_sparks_on_the_second_hit()
        {
            // Giả lập sqz + sqbj 07/12 (docs/app/hud-windows.md#hình-búa-đập-đe-sqz): búa đổi vị trí bảng nhịp mỗi 2 nhịp,
            // đốm lửa vẽ ở nhịp 10–15 của vòng 16 (vị trí 0, 1, 2), còn lại không vẽ.
            var s = new SmithSpinner();
            int[] hammer = new int[32], spark = new int[32];
            for (int t = 0; t < 32; t++)
            {
                hammer[t] = s.Hammer;
                spark[t] = s.Spark;
                s.Advance(SmithSpinnerSpec.Period);
            }
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7 }, hammer.Take(16).ToArray());
            CollectionAssert.AreEqual(hammer.Take(16).ToArray(), hammer.Skip(16).ToArray(), "vòng 16 nhịp");
            CollectionAssert.AreEqual(new[] { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 0, 0, 1, 1, 2, 2 }, spark.Take(16).ToArray());
            CollectionAssert.AreEqual(spark.Take(16).ToArray(), spark.Skip(16).ToArray());
            Assert.AreEqual((12, 21), SmithSpinner.SparkOrigin(60, 65, 32, 32), "sqbj.a(60, 32) = 12, sqbj.b(65, 32) = 21");
            var half = new SmithSpinner();
            half.Advance(0.03f);
            Assert.AreEqual(0, half.Tick, "sqdf.a(delta, 0.04)");
            half.Advance(0.01f);
            Assert.AreEqual(1, half.Tick);
        }
    }
}
