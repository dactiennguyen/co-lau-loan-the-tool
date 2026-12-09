using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Controls;
using Games.Core.Map;
using Games.Core.Players;
using NUnit.Framework;

namespace Games.Tests
{
    public class MapAttackTests
    {
        static MapLayout Floor(int rows = 8, int cols = 20, int ground = 6)
        {
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[ground * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static MobWalker Walker(int a, int speed, int dir) => new MobWalker { X = a, PrevX = a, Y = 400, PrevY = 400, Width = 82, Height = 61, Speed = speed, Dir = dir };

        [Test]
        public void Mob_hitbox_is_the_pre_step_A_plus_9_whatever_the_direction()
        {
            var lanes = new MobLanes(Floor(30, 60, 20));
            foreach ((int speed, int right, int left) in new[] { (6, 3, 15), (4, 5, 13), (3, 6, 12) })
            {
                MobWalker r = Walker(1000, speed, MobSpec.Walker.DirRight), l = Walker(1000, speed, MobSpec.Walker.DirLeft);
                r.Record(); r.Tick(lanes);
                l.Record(); l.Tick(lanes);
                Assert.AreEqual(9, r.HitShift, "sqkf.b(IIII): G = (C − (C − 18)) >> 1");
                Assert.AreEqual((1009f, 400f + 61 - 30, 64f, 30f), MapAttack.MobBox(r), "kf.a_() ghi j trước kf.d");
                Assert.AreEqual((right, left), ((int)MapAttack.MobBox(r).left - r.X, (int)MapAttack.MobBox(l).left - l.X), "tốc độ " + speed);
            }
            MobWalker still = Walker(500, 0, MobSpec.Walker.DirLeft);
            still.Record(); still.Tick(lanes);
            Assert.AreEqual(509f, MapAttack.MobBox(still).left, "đứng yên: +9");
        }

        [Test]
        public void Auto_target_clears_an_out_of_box_target_then_picks_the_nearest()
        {
            var mobs = new List<MobWalker> { new MobWalker { X = 2690 + 81, Y = 432 }, new MobWalker { X = 2690 - 40, Y = 432 + 30 }, new MobWalker { X = 2690 + 30, Y = 432 } };
            Assert.AreEqual(2, MapAttack.AutoSelect(2690, 432, mobs, 0), "con 0 ngoài khung ±80: bỏ rồi chọn lại con gần nhất");
            Assert.AreEqual(1, MapAttack.AutoSelect(2690, 432, mobs, 1), "còn trong khung thì giữ dù có con gần hơn");
            Assert.IsTrue(MapAttack.InSelectBox(new MobWalker { X = 2690 - 80, Y = 432 - 30 }, 2690, 432));
            Assert.IsFalse(MapAttack.InSelectBox(new MobWalker { X = 2690 - 80, Y = 432 - 31 }, 2690, 432));
        }

        [Test]
        public void Player_switch_point_and_label_follow_sqlp_i_and_j()
        {
            Assert.AreEqual((487.5f, 495f), MapAttack.PlayerSwitchPoint(500, 576), "A = m.a, B = m.b + m.d − 81");
            var p = new MapPlayer { Look = new CharacterRecord { name = "NguoiChoiC", level = 88 }, Hp = 12345, HpMax = 15020 };
            Assert.AreEqual("NguoiChoiC lv88: 12.345/15.020", MapPlayer.PlayerLabel(p));
            Assert.AreEqual("", MapPlayer.PlayerLabel(null));
            Assert.AreEqual("1.234.567/1.500.000", MapPlayer.HpText(1234567, 1500000), "thanh máu ô chọn ngăn nghìn như dòng mục tiêu");
            var c = new List<(float x, float y)> { MapAttack.PlayerSwitchPoint(300, 300), (400, 248), (500, 248) };
            Assert.AreEqual(0, MapAttack.NextTarget(c, -1, 0, 0, 1000, 500), "người chơi khác đứng đầu danh sách");
        }

        [Test]
        public void Auto_select_runs_every_fourth_tick_and_the_screen_test_keeps_a_10_margin()
        {
            Assert.IsTrue(MapAttack.SelectTick(0));
            Assert.IsFalse(MapAttack.SelectTick(1));
            Assert.IsFalse(MapAttack.SelectTick(2));
            Assert.IsFalse(MapAttack.SelectTick(3));
            Assert.IsTrue(MapAttack.SelectTick(8), "sqla.f % 4 == 0");
            Assert.IsTrue(MapAttack.OnScreen((1290, 500), -800, -300, 500, 400), "|cam| + view − 10 = 1290");
            Assert.IsFalse(MapAttack.OnScreen((1300, 500), -800, -300, 500, 400), "giả lập sqlp.o: 1300 ra khỏi màn");
            Assert.IsTrue(MapAttack.OnScreen((810, 310), -800, -300, 500, 400));
            Assert.IsFalse(MapAttack.OnScreen((809, 500), -800, -300, 500, 400));
            Assert.IsFalse(MapAttack.OnScreen((1000, 691), -800, -300, 500, 400));
        }

        public class TickCounter
        {
            MapTicks _ticks;

            [SetUp]
            public void Begin() => _ticks = new MapTicks();

            [Test]
            public void Map_tick_counter_wraps_at_10001_and_gates_every_fourth_tick()
            {
                var passed = new List<int>();
                for (int i = 0; i < 10002; i++)
                {
                    _ticks.Advance();
                    if (i >= 9998 && MapAttack.SelectTick(_ticks.Frame)) passed.Add(_ticks.Frame);
                }
                Assert.AreEqual(1, _ticks.Frame, "10000 → 0 → 1");
                CollectionAssert.AreEqual(new[] { 10000, 0 }, passed, "sqla.f: 10000 và 0 cùng chạy, liền nhau");
            }

            [Test]
            public void Direction_keys_drop_the_manual_target_only_outside_walk_to()
            {
                foreach (int k in new[] { 96, 97, 98, 99, 149, 150, 151, 152, 154, 156 })
                {
                    Assert.IsTrue(MapAttack.DropsManual(k, false), "phím " + k);
                    Assert.IsFalse(MapAttack.DropsManual(k, true), "sqcf.h bật: giữ mục tiêu, phím " + k);
                }
                foreach (int k in new[] { 95, 153, 155, 157 }) Assert.IsFalse(MapAttack.DropsManual(k, false), "phím " + k);
                Assert.AreEqual(96, MapAttack.KeyCode(StickSpec.Right));
                Assert.AreEqual(97, MapAttack.KeyCode(StickSpec.Left));
                Assert.AreEqual(98, MapAttack.KeyCode(StickSpec.Down));
                Assert.AreEqual(99, MapAttack.KeyCode(StickSpec.Up));
            }
        }

        public class LogicTickCounter
        {
            MapTicks _ticks;

            [SetUp]
            public void Begin() => _ticks = new MapTicks();

            [Test]
            public void Select_counter_advances_once_per_logic_tick_before_the_phases()
            {
                var t = new GameTicker(_ticks.Advance);
                var step = new List<int>();
                var hero = new List<int>();
                t.Add(TickPhase.Step, () => step.Add(_ticks.Frame));
                t.Add(TickPhase.Hero, () => hero.Add(_ticks.Frame));
                t.Advance(0.016f, 0.016f);
                t.Advance(0.016f, 0.032f);
                Assert.AreEqual(0, _ticks.Frame, "chưa đủ 0,04 s");
                t.Advance(0.016f, 0.048f);
                Assert.AreEqual(1, _ticks.Frame);
                t.Advance(0.2f, 0.248f);
                Assert.AreEqual(3, _ticks.Frame, "sqes: tối đa 2 bước mỗi khung");
                CollectionAssert.AreEqual(new[] { 1, 2, 3 }, step, "sqla.l: f++ rồi z.j_() trong từng bước");
                CollectionAssert.AreEqual(new[] { 0, 0, 1, 3 }, hero);
                t.Advance(-1f, 0.1f);
                Assert.AreEqual(3, _ticks.Frame, "dt ≤ 0: không bước");
            }

            [Test]
            public void Frame_counter_wraps_at_10001()
            {
                for (int i = 0; i < AttackSpec.TickWrap - 1; i++) _ticks.Advance();
                Assert.AreEqual(10000, _ticks.Frame);
                _ticks.Advance();
                Assert.AreEqual(0, _ticks.Frame);
                for (int i = 0; i < AttackSpec.TickWrap + 7; i++) _ticks.Advance();
                Assert.AreEqual(7, _ticks.Frame);
            }
        }
    }
}
