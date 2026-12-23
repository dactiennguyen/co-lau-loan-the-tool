using System;
using System.Linq;
using Games.Core.Art;
using NUnit.Framework;

namespace Games.Tests.Art
{
    public class WeaponBlazeTests
    {
        static readonly float[] Root = { 4, 192, 60, 65, 60, 44, 33, 27, 27, 22, 16 };

        [Test]
        public void Each_level_above_16_adds_one_stage_and_keeps_the_plus_16_star()
        {
            Assert.AreEqual(BlazeStage.None, WeaponFx.Blaze(WeaponFx.Code(16, 1)));
            Assert.AreEqual(BlazeStage.Flames, WeaponFx.Blaze(WeaponFx.Code(17, 1)));
            Assert.AreEqual(BlazeStage.Crescent, WeaponFx.Blaze(WeaponFx.Code(18, 1)));
            Assert.AreEqual(BlazeStage.Sparks, WeaponFx.Blaze(WeaponFx.Code(19, 1)));
            Assert.AreEqual(BlazeStage.Storm, WeaponFx.Blaze(WeaponFx.Code(20, 1)));
            Assert.AreEqual(BlazeStage.Storm, WeaponFx.Blaze(WeaponFx.Code(25, 1)), "quá bảng: giữ bậc cao nhất");
            for (int level = 17; level <= 20; level++)
            {
                int code = WeaponFx.Code(level, 2);
                Assert.AreEqual(4, WeaponFx.TierOf(code));
                Assert.AreEqual(1, WeaponFx.ElementOf(code));
                Assert.IsTrue(WeaponFx.Flash(code));
                Assert.AreEqual(-1, WeaponFx.ElementOf(WeaponFx.Code(level, 0)), "không hệ");
                Assert.AreEqual(0, WeaponFx.Code(level, 1, false), "tắt cài đặt hiệu ứng");
            }
        }

        [Test]
        public void Flames_stay_on_the_weapon_and_loop_without_a_jump()
        {
            int count = WeaponBlaze.TongueCount(Root);
            Assert.AreEqual(27, count);
            int lit = 0;
            for (int tick = 0; tick < WeaponBlazeSpec.LoopTicks; tick++)
                for (int i = 0; i < count; i++)
                {
                    if (!WeaponBlaze.Tongue(Root, i, count, 1, WeaponBlaze.LoopTime(tick), 0, out BlazeTongue t)) continue;
                    lit++;
                    Assert.GreaterOrEqual(t.X, Root[0]);
                    Assert.LessOrEqual(t.X, Root[1]);
                    Assert.LessOrEqual(t.Y, Root.Skip(2).Max() + 3, "chân lửa không thấp hơn vũ khí");
                    Assert.AreEqual(0, t.HalfWidth(1), 1e-4, "ngọn nhọn");
                    Assert.AreEqual(0, t.HalfWidth(-1), 1e-3, "chân bo tròn");
                    Assert.That(t.Heat(0.2f), Is.InRange(0f, 1f));
                }
            Assert.Greater(lit, count * WeaponBlazeSpec.LoopTicks / 2);
            Assert.AreEqual(WeaponBlaze.LoopTime(0), WeaponBlaze.LoopTime(WeaponBlazeSpec.LoopTicks));
            Assert.AreEqual(WeaponBlaze.LoopTime(59), WeaponBlaze.LoopTime(-1), 1e-6);
        }

        [Test]
        public void Short_weapons_burn_lower()
        {
            Assert.AreEqual(1, WeaponBlaze.SizeOf(197), 1e-5);
            Assert.AreEqual(0.751f, WeaponBlaze.SizeOf(117), 1e-3);
            Assert.AreEqual(WeaponBlazeSpec.MinSize, WeaponBlaze.SizeOf(20));
        }

        [Test]
        public void The_crescent_only_shows_inside_the_slash()
        {
            Assert.AreEqual(0, WeaponBlaze.CrescentAlpha(-1, 0.5f));
            Assert.AreEqual(0, WeaponBlaze.CrescentAlpha(0.05f, 0.5f));
            Assert.AreEqual(0, WeaponBlaze.CrescentAlpha(0.6f, 0.5f));
            Assert.Greater(WeaponBlaze.CrescentAlpha(0.18f, 0.5f), 0.9f);
            Assert.Greater(WeaponBlaze.CrescentAlpha(0.4f, 0.95f), WeaponBlaze.CrescentAlpha(0.4f, 0.2f), "tan từ đỉnh xuống");
            Assert.AreEqual(0.08f, WeaponBlaze.SlashAge(1), 1e-5);
            Assert.AreEqual(0.16f, WeaponBlaze.SlashAge(2), 1e-5);
        }

        static BoltContour Disk(int radius, int x, int y)
        {
            int size = 2 * radius + 1;
            var map = new AlphaMap(size, size);
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                    if ((i - radius) * (i - radius) + (j - radius) * (j - radius) <= radius * radius) map.Set(i, j);
            var shape = new Silhouette();
            shape.Add(map, 0, 0, size, size, x - radius, y - radius);
            return shape.Trace(WeaponBlazeSpec.OutlineClose, WeaponBlazeSpec.OutlineSmooth);
        }

        [Test]
        public void Outline_of_a_disk_is_a_circle_from_the_top_with_the_outside_on_the_left_hand()
        {
            BoltContour c = Disk(40, 100, 80);
            Assert.That(c.Count, Is.InRange(240, 260), "bước 1 điểm ảnh quanh vòng 2π·40");
            Assert.AreEqual(c.Y.Min(), c.Y[0], 1e-4, "điểm 0 là điểm cao nhất");
            for (int i = 0; i < c.Count; i++)
            {
                float dx = c.X[i] - 100.5f, dy = c.Y[i] - 80.5f;
                Assert.AreEqual(40, Math.Sqrt(dx * dx + dy * dy), 1.5, "điểm " + i);
                int j = (i + 1) % c.Count;
                float ux = c.X[j] - c.X[i], uy = c.Y[j] - c.Y[i];
                Assert.Greater(uy * dx - ux * dy, 0, "pháp tuyến (dọc.y, −dọc.x) hướng ra, điểm " + i);
            }
        }

        [Test]
        public void Outline_closes_narrow_gaps_fills_holes_and_reads_pieces_bottom_up()
        {
            // hai khối cách nhau 8 điểm ảnh (hẹp hơn đĩa đóng hình), khối trái có lỗ; ảnh gốc dưới-trái nên hàng 0 vẽ ở đáy
            var map = new AlphaMap(30, 40);
            for (int y = 0; y < 40; y++)
                for (int x = 0; x < 30; x++)
                    if (!(x > 10 && x < 20 && y > 10 && y < 20)) map.Set(x, y);
            var low = new AlphaMap(30, 20);
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 30; x++) low.Set(x, y);
            var shape = new Silhouette();
            shape.Add(map, 0, 0, 30, 40, 0, 0);
            shape.Add(low, 0, 0, 30, 20, 38, 20);
            BoltContour c = shape.Trace(WeaponBlazeSpec.OutlineClose, WeaponBlazeSpec.OutlineSmooth);
            Assert.Greater(c.X.Max(), 60, "khối phải nối vào cùng một viền");
            Assert.Greater(c.Y.Where((y, i) => c.X[i] > 55).Min(), 31, "5 hàng dưới của ảnh vẽ ở đáy ô (y 35–40), không ở đỉnh");
            Assert.IsFalse(c.X.Where((x, i) => x > 13 && x < 17 && c.Y[i] > 13 && c.Y[i] < 17).Any(), "lỗ trong bị lấp");
            Assert.IsNull(new Silhouette().Trace(12, 5));
        }

        [Test]
        public void Bolts_start_at_19_grow_at_20_and_with_wings()
        {
            BoltContour c = Disk(60, 100, 90);
            var pieces = new System.Collections.Generic.List<BoltPiece>();
            int Total(BlazeStage stage, bool winged)
            {
                int n = 0;
                for (int tick = 0; tick < 240; tick++)
                {
                    BodyBolts.Place(c, BodyBolts.Slots(stage, winged), tick, pieces);
                    n += pieces.Count;
                }
                return n;
            }
            Assert.AreEqual(0, Total(BlazeStage.Flames, false));
            Assert.AreEqual(0, Total(BlazeStage.Crescent, true));
            Assert.Greater(Total(BlazeStage.Sparks, false), 0);
            Assert.Greater(Total(BlazeStage.Storm, false), Total(BlazeStage.Sparks, false) * 1.5f);
            Assert.Greater(Total(BlazeStage.Storm, true), Total(BlazeStage.Storm, false));
            BodyBolts.Place(null, BodyBolts.Slots(BlazeStage.Storm, false), 0, pieces);
            Assert.AreEqual(0, pieces.Count);
        }

        [Test]
        public void Bolt_slots_spread_round_the_outline_like_the_approved_film()
        {
            var slots = BodyBolts.Slots(BlazeStage.Storm, false);
            Assert.AreEqual(WeaponBlazeSpec.BoltSlotsStorm, slots.Count);
            Assert.AreEqual(0.98f, slots[0].Spot, 1e-5);
            Assert.AreEqual(1.05f, slots[0].Scale, 1e-5);
            Assert.AreEqual((0, 0, false, 8, 6), (slots[0].Window, slots[0].Phase, slots[0].Flip, slots[0].Period, slots[0].Lit));
            Assert.AreEqual(1 / 9f, slots[1].Spot, 1e-5);
            Assert.AreEqual(0.85f, slots[1].Scale, 1e-5);
            Assert.AreEqual((3, 5, true, 7, 5), (slots[1].Window, slots[1].Phase, slots[1].Flip, slots[1].Period, slots[1].Lit));
            Assert.AreEqual(WeaponBlazeSpec.BoltSlotsStormWinged, BodyBolts.Slots(BlazeStage.Storm, true).Count);
        }

        [Test]
        public void Bolt_pieces_sit_just_outside_the_outline_and_repeat_the_same_way()
        {
            BoltContour c = Disk(60, 100, 90);
            var a = new System.Collections.Generic.List<BoltPiece>();
            var b = new System.Collections.Generic.List<BoltPiece>();
            for (long tick = 1000; tick < 1120; tick++)
            {
                BodyBolts.Place(c, BodyBolts.Slots(BlazeStage.Storm, true), tick, a);
                BodyBolts.Place(c, BodyBolts.Slots(BlazeStage.Storm, true), tick, b);
                Assert.AreEqual(a.Count, b.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    BoltPiece p = a[i];
                    Assert.AreEqual(p.X, b[i].X);
                    Assert.AreEqual(p.Flip, b[i].Flip);
                    Assert.That(p.Window, Is.InRange(0, WeaponBlazeSpec.BoltWindows - 1));
                    Assert.That(p.Frame, Is.InRange(0, WeaponBlazeSpec.BoltFrames - 1));
                    Assert.AreEqual(1, p.AlongX * p.AlongX + p.AlongY * p.AlongY, 1e-3);
                    // mép trong của mảnh (giữa dây cung) nằm sát viền: cách tâm gần bằng bán kính, hướng ra xa tâm
                    float ox = p.AlongY, oy = -p.AlongX, inner = p.Lift + WeaponBlazeSpec.BoltInside * p.Scale;
                    float ix = p.X + ox * inner - 100.5f, iy = p.Y + oy * inner - 90.5f;
                    Assert.AreEqual(60, Math.Sqrt(ix * ix + iy * iy), 12, "tick " + tick);
                    Assert.Greater(ox * (p.X - 100.5f) + oy * (p.Y - 90.5f), 0, "tick " + tick);
                }
            }
        }

        [Test]
        public void Flame_roots_are_read_per_weapon_frame()
        {
            var all = BlazeWeapon.Parse("{\"weapons\":[{\"id\":89899,\"reach\":0.9,\"subs\":[[4,192,60,65,60,44,33,27,27,22,16],[]]}]}");
            BlazeWeapon w = all[89899];
            Assert.AreEqual(0.9f, w.Reach, 1e-5);
            CollectionAssert.AreEqual(Root, w.Subs[0]);
            Assert.IsNull(w.Subs[1], "khung trống");
            Assert.AreEqual(60, WeaponBlaze.RootY(w.Subs[0], 0), 1e-4);
            Assert.AreEqual(16, WeaponBlaze.RootY(w.Subs[0], 1), 1e-4);
            Assert.AreEqual(62.5f, WeaponBlaze.RootY(w.Subs[0], 1 / 16f), 1e-3);
            Assert.Throws<FormatException>(() => BlazeWeapon.Parse("{}"));
        }
    }
}
