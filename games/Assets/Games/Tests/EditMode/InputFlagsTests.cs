using System.Collections.Generic;
using Games.Core.Controls;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    public class InputFlagsTests
    {
        static MapLayout Floor(int rows = 8, int cols = 20, int ground = 6)
        {
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[ground * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static MapLayout LadderField()
        {
            const int rows = 10, cols = 10;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[8 * cols + c] = 27;
            for (int c = 3; c < cols; c++) types[4 * cols + c] = 27;
            types[4 * cols + 5] = 51;
            for (int r = 5; r < 8; r++) types[r * cols + 5] = 47;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static (KeyFeed feed, List<string> sent) Feed()
        {
            var sent = new List<string>();
            var feed = new KeyFeed { Down = code => { sent.Add("+" + code); return false; }, Up = code => sent.Add("-" + code) };
            return (feed, sent);
        }

        [Test]
        public void Key_down_sets_its_flag_and_clears_the_opposite_one()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            b.KeyDown(AttackSpec.Key.Up);
            Assert.AreEqual((true, PhysicsSpec.Buffer.JumpTicks), (b.KeyFlag(AttackSpec.Key.Up), b.JumpBuffer), "99: e[0] = 1 (0x93b4bc), sqmi.a (0x93cdbc)");
            b.KeyDown(AttackSpec.Key.Down);
            Assert.AreEqual((false, true), (b.KeyFlag(AttackSpec.Key.Up), b.KeyFlag(AttackSpec.Key.Down)), "98: e[1] = 1 (0x93b3f8), e[0] = 0 (0x93c3b0)");
            b.KeyDown(AttackSpec.Key.Up);
            Assert.AreEqual((true, false), (b.KeyFlag(AttackSpec.Key.Up), b.KeyFlag(AttackSpec.Key.Down)), "99: e[1] = 0 (0x93c470)");
            b.KeyDown(AttackSpec.Key.Left);
            b.KeyDown(AttackSpec.Key.Right);
            Assert.AreEqual((false, true), (b.KeyFlag(AttackSpec.Key.Left), b.KeyFlag(AttackSpec.Key.Right)), "96: e[3] = 1 (0x93b398), e[2] = 0 (0x93c354)");
            b.KeyDown(AttackSpec.Key.Left);
            Assert.AreEqual((true, false), (b.KeyFlag(AttackSpec.Key.Left), b.KeyFlag(AttackSpec.Key.Right)), "97: e[2] = 1 (0x93b45c), e[3] = 0 (0x93c410)");
            b.KeyUp(AttackSpec.Key.Down);
            Assert.IsTrue(b.KeyFlag(AttackSpec.Key.Up), "nhả chỉ xoá cờ của chính nó (0x93e254)");
            b.KeyUp(AttackSpec.Key.Up);
            Assert.AreEqual((false, PhysicsSpec.Buffer.JumpTicks), (b.KeyFlag(AttackSpec.Key.Up), b.JumpBuffer), "nhả 99: e[0] = 0 (0x93e2ac), đệm giữ nguyên");
        }

        [Test]
        public void Stick_sends_only_the_changed_bits_in_up_down_left_right_order()
        {
            (KeyFeed feed, List<string> sent) = Feed();
            feed.Stick(StickSpec.Up | StickSpec.Right);
            feed.Stick(StickSpec.Down | StickSpec.Left);
            feed.Stick(StickSpec.Left);
            feed.Stick(0);
            CollectionAssert.AreEqual(new[] { "+99", "+96", "-99", "+98", "+97", "-96", "-98", "-97" }, sent,
                "sqct.f 0x37b981c: mỗi bit đổi một phím, theo bit 1, 2, 4, 8 (lên-phải → xuống-trái: d(−1) c(−2) c(−3) d(−4))");
        }

        [Test]
        public void A_second_control_on_the_same_code_is_dropped_while_the_code_is_down()
        {
            (KeyFeed feed, List<string> sent) = Feed();
            feed.Jump(true);
            feed.Stick(StickSpec.Up);
            CollectionAssert.AreEqual(new[] { "+99" }, sent, "sqla.e 0x10c985c: nhấn chỉ đi tiếp khi sqfr.d[99] = 0 (cbnz 0x10cb9d4)");
            feed.Stick(0);
            feed.Jump(false);
            CollectionAssert.AreEqual(new[] { "+99", "-99" }, sent, "sqla.f 0x10cbf98: nhả đi tiếp khi phím đang xuống, rồi sqfr.d[99] = 1");
            feed.Stick(StickSpec.Up);
            CollectionAssert.AreEqual(new[] { "+99", "-99", "+99" }, sent);
        }

        [Test]
        public void Jump_clears_the_up_flag_and_ladder_grab_clears_only_left_right()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            b.KeyDown(AttackSpec.Key.Up);
            b.Step();
            Assert.AreEqual((MoveState.Jump, false, 0), (b.State, b.KeyFlag(AttackSpec.Key.Up), b.JumpBuffer), "nhảy xoá e[0] (0x8f5500) và đệm (0x8f7344)");

            var l = new PlatformBody(LadderField(), 5 * 48 + 20, 8 * 48);
            (KeyFeed feed, _) = Feed();
            feed.Down = code => { l.KeyDown(code); return false; };
            feed.Up = l.KeyUp;
            feed.Stick(StickSpec.Up | StickSpec.Right);
            l.Step();
            Assert.AreEqual(MoveState.GrabLadder, l.State);
            Assert.AreEqual((true, false, 0), (l.KeyFlag(AttackSpec.Key.Up), l.KeyFlag(AttackSpec.Key.Right), l.JumpBuffer),
                "bám thang xoá e[3] (0x8f1f5c), e[2] (0x8f2a30), đệm (0x8f4a9c), giữ e[0]");
            float y = l.Y;
            for (int i = 0; i < 8; i++) l.Step();
            Assert.AreEqual(MoveState.Ladder, l.State, "giữ lên-phải: không bước ra khỏi thang (l_up_r_hold)");
            Assert.Less(l.Y, y, "vẫn leo");

            var j = new PlatformBody(LadderField(), 5 * 48 + 20, 8 * 48);
            feed.Down = code => { j.KeyDown(code); return false; };
            feed.Up = j.KeyUp;
            feed.Stick(0);
            feed.Jump(true);
            for (int i = 0; i < 8; i++) j.Step();
            Assert.AreEqual((MoveState.Ladder, 8 * 48f - 2 * j.RunSpeed), (j.State, j.Y), "giữ nút nhảy leo như giữ lên (l_j_hold: e[0] còn sau khi bám)");
        }

        [Test]
        public void Running_into_a_ladder_with_up_stops_first_and_grabs_on_the_next_tick()
        {
            var b = new PlatformBody(LadderField(), 4 * 48 + 20, 8 * 48);
            b.KeyDown(AttackSpec.Key.Right);
            for (int i = 0; i < 4; i++) b.Step();
            Assert.AreEqual((MoveState.Run, 4 * 48 + 20 + 3 * 13f), (b.State, b.X), "chạy tới cột thang 5");
            b.KeyDown(AttackSpec.Key.Up);
            b.Step();
            Assert.AreEqual((MoveState.Stand, 5 * 48 + 11 + 12.5f), (b.State, b.X), "p_run_grab: chạy + lên ở ô thang: canh giữa, về đứng (0x909e5c, 0x90a04c, 0x90a798)");
            Assert.AreEqual((true, false), (b.KeyFlag(AttackSpec.Key.Up), b.KeyFlag(AttackSpec.Key.Right)));
            b.Step();
            Assert.AreEqual(MoveState.GrabLadder, b.State, "tick sau mới bám (0 → 8)");
        }

        [Test]
        public void Attack_clears_every_flag_then_reasserts_a_held_side()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            b.KeyDown(AttackSpec.Key.Right);
            b.Step();
            Assert.AreEqual(MoveState.Run, b.State);
            b.KeyDown(AttackSpec.Key.Down);
            Assert.IsTrue(b.StartAttack());
            Assert.AreEqual((false, true, 0), (b.KeyFlag(AttackSpec.Key.Down), b.KeyFlag(AttackSpec.Key.Right), b.JumpBuffer),
                "sqcf.b() 0x93f534 xoá cả 5 phím và hai đệm, rồi sqcf.e() 0x9431b0 đặt lại phải còn giữ (ô sqfw)");
            for (int i = 0; i < 12; i++) b.Step();
            Assert.AreEqual(MoveState.Run, b.State, "hết chém thì chạy tiếp");

            var rel = new PlatformBody(Floor(), 100, 6 * 48);
            rel.KeyDown(AttackSpec.Key.Right);
            rel.Step();
            rel.KeyUp(AttackSpec.Key.Right);
            Assert.IsTrue(rel.StartAttack());
            Assert.IsFalse(rel.KeyFlag(AttackSpec.Key.Right), "đã nhả: ô sqfw trống, không đặt lại");
            for (int i = 0; i < 12; i++) rel.Step();
            Assert.AreEqual(MoveState.Stand, rel.State);
        }
    }
}
