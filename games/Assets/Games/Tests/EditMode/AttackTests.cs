using System.Collections.Generic;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Nút chém trên bản đồ: trạng thái 4, bảng tick sqci.b[0], hộp đánh, chọn và đổi mục tiêu (MapAttack, PlatformBody.Attack.cs).</summary>
    public class AttackTests
    {
        /// <summary>10 cột × 8 hàng không khí (15), hàng 6 là đất (27).</summary>
        static MapLayout Floor()
        {
            const int rows = 8, cols = 10;
            var types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        [Test]
        public void Tick_table_is_sqci_b_and_lasts_nine_ticks()
        {
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 2, 2, 3, 3, 3 }, MapAttack.Table);
            Assert.AreEqual(9, MapAttack.Ticks);
            Assert.AreEqual((4, 2), (MapAttack.State, MapAttack.Motion));
            Assert.AreEqual((int)MoveState.Attack, MapAttack.State, "số trạng thái như sqlp.j");
            Assert.AreEqual(3, MapAttack.StepAt(99), "giữ bước cuối");
            Assert.AreEqual(0, MapAttack.StepAt(-1));
        }

        [Test]
        public void Attack_plays_the_table_in_place_then_stands()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            b.FacingRight = false;
            Assert.IsTrue(b.StartAttack());
            Assert.AreEqual(MoveState.Attack, b.State);
            var steps = new List<int> { b.AttackStep };
            for (int i = 0; i < 8; i++)
            {
                // Bấm chạy và nhảy trong lúc chém: game không có nhánh cho trạng thái 4 trong sqcf.a, nên không đi, không nhảy.
                b.Step(1, 0, true);
                Assert.AreEqual(MoveState.Attack, b.State, "tick " + i);
                steps.Add(b.AttackStep);
            }
            CollectionAssert.AreEqual(MapAttack.Table, steps);
            Assert.AreEqual((100f, 6 * 48f, false), (b.X, b.Y, b.FacingRight), "đứng yên, giữ hướng");
            b.Step(0, false);
            Assert.AreEqual(MoveState.Stand, b.State, "hết 9 tick thì sqlp.f(0)");
            b.Step(1, false);
            Assert.AreEqual(MoveState.Run, b.State, "sau đó đi lại bình thường");
        }

        [Test]
        public void Attack_only_on_the_ground_and_not_twice()
        {
            var air = new PlatformBody(Floor(), 100, 2 * 48);
            Assert.AreEqual(MoveState.Fall, air.State);
            Assert.IsFalse(air.StartAttack());
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            Assert.IsTrue(b.StartAttack());
            b.Step(0, false);
            Assert.IsFalse(b.StartAttack(), "đang chém thì bỏ qua");
            Assert.AreEqual(1, b.AttackElapsed);
        }

        static MobWalker Mob(int a, int b) => new MobWalker { A = a, B = b, C = 50, D = 40, Speed = 4, Dir = MobWalker.DirRight };

        [Test]
        public void Attack_box_is_in_front_like_frida_measured()
        {
            // Frida 30/11: m = (462, 528, 25, 48) quay phải → n = (487, 528, 39, 48); m = (298, 349) quay trái → n = (259, 349).
            Assert.AreEqual((487f, 528f, 39f, 48f), MapAttack.Box(462 + 12.5f, 528 + 48, true));
            Assert.AreEqual((259f, 349f, 39f, 48f), MapAttack.Box(298 + 12.5f, 349 + 48, false));
            Assert.AreEqual((462f, 528f, 25f, 48f), MapAttack.Body(462 + 12.5f, 528 + 48));
        }

        [Test]
        public void Target_needs_the_attack_box_to_touch_a_mob_hitbox()
        {
            // Giữa hitbox x = 300, chân y = 288: quay phải hộp đánh [312,5; 351,5], quay trái [248,5; 287,5], cao [240; 288].
            var mobs = new List<MobWalker> { Mob(400, 248), Mob(330, 248), Mob(230, 248) };
            // Hitbox quái rộng C − 18 = 32: con 1 [330; 362] ở bên phải, con 2 [230; 262] ở bên trái, con 0 xa.
            Assert.AreEqual(1, MapAttack.Target(300, 288, true, mobs, -1), "quay phải: con trước mặt");
            Assert.AreEqual(2, MapAttack.Target(300, 288, false, mobs, -1), "quay trái: con sau lưng lúc trước");
            Assert.AreEqual(1, MapAttack.Target(300, 288, true, mobs, 0), "con đang chọn ở xa: lấy con chạm");
            mobs.Add(Mob(320, 248));
            Assert.AreEqual(3, MapAttack.Target(300, 288, true, mobs, 3), "con đang chọn được ưu tiên khi chạm");
            Assert.AreEqual(-1, MapAttack.Target(900, 288, true, mobs, -1), "không có quái: chỉ chém");
            Assert.AreEqual(-1, MapAttack.Target(300, 100, true, mobs, -1), "khác tầng: không chạm");
        }

        [Test]
        public void Switch_target_cycles_mobs_in_view_in_array_order()
        {
            var mobs = new List<MobWalker> { Mob(600, 248), Mob(320, 248), Mob(1500, 248), Mob(150, 248), Mob(300, 900) };
            // Khung camera (0, 0, 1000, 500): con 2 ngoài ngang, con 4 ngoài dọc; còn 0, 1, 3 theo thứ tự mảng, quay vòng.
            int t = MapAttack.NextTarget(mobs, -1, 0, 0, 1000, 500);
            Assert.AreEqual(0, t);
            t = MapAttack.NextTarget(mobs, t, 0, 0, 1000, 500);
            Assert.AreEqual(1, t);
            t = MapAttack.NextTarget(mobs, t, 0, 0, 1000, 500);
            Assert.AreEqual(3, t);
            t = MapAttack.NextTarget(mobs, t, 0, 0, 1000, 500);
            Assert.AreEqual(0, t, "quay vòng");
            Assert.AreEqual(0, MapAttack.NextTarget(mobs, 2, 0, 0, 1000, 500), "con đang chọn đã ra khỏi khung: về đầu");
            Assert.AreEqual(2, MapAttack.NextTarget(mobs, -1, 1000, 0, 1000, 500), "nới 10 đơn vị: A = 1500 trong 990…2010");
            Assert.AreEqual(-1, MapAttack.NextTarget(mobs, -1, 5000, 0, 1000, 500));
        }
    }
}
