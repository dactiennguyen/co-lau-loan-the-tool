using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    public class AttackTests
    {
        static MapLayout Floor()
        {
            const int rows = 8, cols = 10;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        [Test]
        public void Tick_table_is_sqci_b_and_lasts_nine_ticks()
        {
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 2, 2, 3, 3, 3 }, MotionSpec.AttackSteps);
            Assert.AreEqual(9, MapAttack.Ticks);
            Assert.AreEqual((4, 2), (AttackSpec.State, AttackSpec.Motion));
            Assert.AreEqual((int)MoveState.Attack, AttackSpec.State, "số trạng thái như sqlp.j");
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
                b.Step(1, 0, false);
                Assert.AreEqual(MoveState.Attack, b.State, "tick " + i);
                steps.Add(b.AttackStep);
            }
            CollectionAssert.AreEqual(MotionSpec.AttackSteps, steps);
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

        static MobWalker Mob(int a, int b) => new MobWalker { X = a, Y = b, Width = 50, Height = 40, Speed = 4, Dir = MobSpec.Walker.DirRight };

        [Test]
        public void Attack_box_is_in_front_like_frida_measured()
        {
            Assert.AreEqual((487f, 528f, 39f, 48f), MapAttack.Box(462 + 12.5f, 528 + 48, true));
            Assert.AreEqual((259f, 349f, 39f, 48f), MapAttack.Box(298 + 12.5f, 349 + 48, false));
            Assert.AreEqual((462f, 528f, 25f, 48f), MapAttack.Body(462 + 12.5f, 528 + 48));
        }

        [Test]
        public void Target_needs_the_attack_box_to_touch_a_mob_hitbox()
        {
            var mobs = new List<MobWalker> { Mob(400, 248), Mob(330, 248), Mob(230, 248) };
            Assert.AreEqual(1, MapAttack.Target(300, 288, true, mobs), "quay phải: con trước mặt");
            Assert.AreEqual(2, MapAttack.Target(300, 288, false, mobs), "quay trái");
            mobs.Insert(0, Mob(320, 248));
            Assert.AreEqual(0, MapAttack.Target(300, 288, true, mobs), "nhiều con chạm: con đầu mảng");
            Assert.AreEqual(-1, MapAttack.Target(900, 288, true, mobs), "không có quái: chỉ chém");
            Assert.AreEqual(-1, MapAttack.Target(300, 100, true, mobs), "khác tầng: không chạm");
        }

        [Test]
        public void Auto_swing_hits_the_chosen_mob_not_the_first_one_in_the_box()
        {
            // Dê (0) và Độc Hoa (1) đi sát nhau, cả hai chạm hộp chém; tự động chọn Độc Hoa (người dùng 07/12).
            var mobs = new List<MobWalker> { Mob(320, 248), Mob(330, 248) };
            var box = MapAttack.Box(300, 288, true);
            Assert.AreEqual(0, MapAttack.Target(box, mobs), "nút chém: con đầu mảng như game gốc");
            Assert.AreEqual(1, MapAttack.Target(box, mobs, 1, i => i == 1), "tự động: con đang nhắm");
            Assert.AreEqual(1, MapAttack.Target(box, mobs, -1, i => i == 1), "không nhắm: bỏ Dê, lấy con loại đã chọn");
            mobs[1].X = 900;
            Assert.AreEqual(-1, MapAttack.Target(box, mobs, 1, i => i == 1), "con đang nhắm đi khỏi tầm: trượt, không chém Dê");
            mobs.Add(Mob(325, 248));
            Assert.AreEqual(2, MapAttack.Target(box, mobs, 1, i => i != 0), "con khác cùng loại đã chọn chạm hộp: lấy nó");
        }

        [Test]
        public void Auto_select_picks_and_keeps_inside_the_same_box()
        {
            MobWalker pig = Mob(2771, 432);
            var mobs = new List<MobWalker> { pig };
            Assert.AreEqual(-1, MapAttack.AutoSelect(2690, 432, mobs, -1), "A − m.a = 81: chưa chọn");
            pig.X = 2770;
            Assert.AreEqual(0, MapAttack.AutoSelect(2690, 432, mobs, -1), "80: chọn (sqlp.o, tính cả mép)");
            pig.X = 2610;
            Assert.AreEqual(0, MapAttack.AutoSelect(2690, 432, mobs, 0), "−80: còn giữ");
            pig.X = 2609;
            Assert.AreEqual(-1, MapAttack.AutoSelect(2690, 432, mobs, 0), "−81: bỏ, không có ngưỡng bỏ riêng");
            pig.X = 2700; pig.Y = 432 + 30;
            Assert.AreEqual(0, MapAttack.AutoSelect(2690, 432, mobs, -1), "lệch dọc 30: chọn");
            pig.Y = 432 - 31;
            Assert.AreEqual(-1, MapAttack.AutoSelect(2690, 432, mobs, -1), "lệch dọc quá 30 (m.b ± 0x1e)");
            var two = new List<MobWalker> { Mob(2740, 432), Mob(2700, 440) };
            Assert.AreEqual(1, MapAttack.AutoSelect(2690, 432, two, -1), "gần nhất theo max(|dx|, |dy|)");
        }

        [Test]
        public void Npc_switch_point_matches_sqjn_read_by_frida()
        {
            Assert.AreEqual((480f, 840f), NpcPoint(352, 608), "Hương Lão Trần Bá");
            Assert.AreEqual((1727f, 984f), NpcPoint(1183, 704), "Vệ Binh Lê Dũng (1726,5 làm tròn lên)");
            Assert.AreEqual((1349f, 792f), NpcPoint(931, 576), "Ngọc Nga");
            Assert.AreEqual((2184f, 600f), NpcPoint(1488, 448), "Thành Chủ Nguyễn Khang");
        }

        static (float x, float y) NpcPoint(int x, int y) => MapAttack.NpcSwitchPoint(new MapPlace { type = MapPlace.Npc, x = x, y = y });

        [Test]
        public void Switch_target_cycles_candidates_inside_the_camera_inset_by_10()
        {
            var c = new List<(float x, float y)> { (600, 248), (320, 248), (995, 248), (150, 248), (300, 495), (5, 248), (990, 490) };
            int t = MapAttack.NextTarget(c, -1, 0, 0, 1000, 500);
            Assert.AreEqual(0, t, "chưa chọn: món đầu");
            Assert.AreEqual(1, t = MapAttack.NextTarget(c, t, 0, 0, 1000, 500));
            Assert.AreEqual(3, t = MapAttack.NextTarget(c, t, 0, 0, 1000, 500));
            Assert.AreEqual(6, t = MapAttack.NextTarget(c, t, 0, 0, 1000, 500), "đúng mép 990, 490 vẫn trong");
            Assert.AreEqual(0, MapAttack.NextTarget(c, t, 0, 0, 1000, 500), "quá cuối thì về 0");
            Assert.AreEqual(0, MapAttack.NextTarget(c, 2, 0, 0, 1000, 500), "món đang chọn ngoài khung: về đầu");
            Assert.AreEqual(2, MapAttack.NextTarget(c, 0, -500, 0, 1000, 500), "camera âm: dùng |x| (khung 510…1490: sau 0 là 2)");
            Assert.AreEqual(-1, MapAttack.NextTarget(c, -1, 5000, 0, 1000, 500), "không có gì trong khung");
        }
    }
}
