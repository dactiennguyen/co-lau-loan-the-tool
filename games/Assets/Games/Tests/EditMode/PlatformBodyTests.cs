using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class PlatformBodyTests
    {
        static MapLayout Field()
        {
            const int rows = 8, cols = 10;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            for (int c = 5; c < cols; c++) types[3 * cols + c] = 27;
            types[5 * cols + 2] = 89;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        [Test]
        public void Falls_to_the_ground_and_stands_on_its_top_edge()
        {
            var b = new PlatformBody(Field(), 30, 0);
            Assert.AreEqual(MoveState.Fall, b.State);
            for (int i = 0; i < 200 && b.State != MoveState.Stand; i++) b.Step(0, false);
            Assert.AreEqual(MoveState.Stand, b.State);
            Assert.AreEqual(6 * 48, b.Y, 0.001, "chân ở mép trên ô đất của lớp 2");
        }

        [Test]
        public void Runs_and_jumps_204_units_high_like_the_game()
        {
            var b = new PlatformBody(Field(), 30, 6 * 48);
            Assert.AreEqual(MoveState.Stand, b.State);
            b.Step(1, false);
            Assert.AreEqual((MoveState.Run, 30f, true), (b.State, b.X, b.FacingRight), "tick bắt đầu chạy chỉ đổi trạng thái (fix789c run_start_stop)");
            b.Step(1, false);
            Assert.AreEqual(43f, b.X, "13 đơn vị client mỗi tick 40 ms");
            b.Step(0, false);
            Assert.AreEqual((MoveState.Stand, 43f), (b.State, b.X), "nhả hướng: đứng ngay, không đi");
            float ground = b.Y, top = b.Y;
            b.Step(0, true);
            Assert.AreEqual((MoveState.Jump, ground), (b.State, b.Y), "tick bắt đầu nhảy chưa lên");
            int ticks = 1;
            while (b.State != MoveState.Land && ticks < 500) { b.Step(0, false); top = Math.Min(top, b.Y); ticks++; }
            Assert.AreEqual(ground, b.Y, 0.001);
            Assert.AreEqual(204, ground - top, 0.001, "lực nhảy 16, trọng lực 1: 136 đơn vị server = 204 client (video 200–206)");
            Assert.AreEqual(1.15, ticks * PhysicsSpec.Tick, 0.08, "video: cả cú nhảy ≈1,18 s");
        }

        [Test]
        public void Jumps_up_through_a_platform_and_lands_on_it()
        {
            var b = new PlatformBody(Field(), 6 * 48 + 10, 6 * 48);
            b.Step(0, true);
            for (int i = 0; i < 500 && b.State != MoveState.Land; i++) b.Step(0, false);
            Assert.AreEqual(3 * 48, b.Y, 0.001);
        }

        [Test]
        public void Walks_up_a_slope_one_to_one()
        {
            var b = new PlatformBody(Field(), 90, 6 * 48);
            for (int i = 0; i < 4; i++) b.Step(1, false);
            Assert.AreEqual(MoveState.Run, b.State);
            Assert.AreEqual(6 * 48 - (b.X - 96), b.Y, 0.001);
        }

        [Test]
        public void Falls_like_the_game_l_starts_at_1_adds_2_and_caps_at_the_jump_strength()
        {
            var b = new PlatformBody(Field(), 30, 0);
            Assert.AreEqual(MoveState.Fall, b.State);
            var steps = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 10; i++)
            {
                float y = b.Y;
                b.Step(0, false);
                steps.Add(b.Y - y);
            }
            CollectionAssert.AreEqual(new float[] { 1, 4, 7, 10, 13, 16, 19, 22, 24, 24 }, steps);
        }

        [Test]
        public void Jump_strength_from_the_level_is_also_the_fall_cap()
        {
            var b = new PlatformBody(Field(), 30, 0);
            b.SetLevel(0);
            Assert.AreEqual((14, 10), (b.JumpStrength, b.RunSpeed));
            float last = 0;
            for (int i = 0; i < 9; i++) { float y = b.Y; b.Step(0, false); last = b.Y - y; }
            Assert.AreEqual(PlatformBody.Server(14), last, 0.001, "rơi tối đa d(14) = 21 mỗi tick");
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

        [Test]
        public void Grabs_a_ladder_climbs_it_and_steps_over_the_top_onto_the_platform()
        {
            var b = new PlatformBody(LadderField(), 5 * 48 + 20, 8 * 48);
            Assert.AreEqual(MoveState.Stand, b.State);
            b.Step(0, -1, true);
            Assert.AreEqual(MoveState.GrabLadder, b.State, "lên ở ô thang giữa thân: sqlp.d(8, 1)");
            Assert.AreEqual(5 * 48 + 11 + 12.5f, b.X, 0.001, "canh giữa ô: m.a = cột·48 + (48 − 25)/2");
            var steps = new List<int> { b.LadderStep };
            for (int i = 0; i < 5; i++)
            {
                b.Step(0, 0, false);
                Assert.AreEqual(MoveState.GrabLadder, b.State, "trạng thái 8 chờ hết hàng g[1] (6 bước)");
                steps.Add(b.LadderStep);
            }
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, steps, "bám thang hiện bảng sqcq.g[1] (sqlp.f(8) gọi b_(1))");
            Assert.AreEqual(8 * 48, b.Y, 0.001, "bám thang không dời chân");
            b.Step(0, -1, false);
            Assert.AreEqual(MoveState.Ladder, b.State, "tick thứ 7: sqlp.a_() thấy bước cuối, f(2), rồi vật lý leo ngay tick đó");
            Assert.AreEqual(8 * 48 - 13, b.Y, 0.001, "leo bằng tốc độ chạy sqlp.i");
            Assert.AreEqual(1, b.LadderStep, "f(2) giữ bước 5, rồi tăng bước: 0");
            Assert.IsTrue(b.Climbing);
            b.Step(0, 0, false);
            Assert.AreEqual((8 * 48 - 13f, false), (b.Y, b.Climbing), "không bấm thì đứng yên trên thang");
            int ticks = 0;
            while (b.State == MoveState.Ladder && ticks++ < 100) b.Step(0, -1, false);
            Assert.AreEqual(MoveState.LeaveLadder, b.State);
            Assert.AreEqual(0, b.LadderStep, "rời thang: b_(0), hàng g[0]");
            b.Step(0, -1, false);
            Assert.AreEqual(MoveState.LeaveLadder, b.State);
            b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Stand, 4 * 48f), (b.State, b.Y), "trèo qua đỉnh trong 2 tick (bước 1, 2 của g[0]) rồi đứng trên nền");
        }

        [Test]
        public void Climbs_down_from_the_top_and_stands_on_the_ground_below()
        {
            var b = new PlatformBody(LadderField(), 5 * 48 + 24, 4 * 48);
            Assert.AreEqual(MoveState.Stand, b.State);
            b.Step(0, 1, false);
            Assert.AreEqual((MoveState.GrabLadder, 5 * 48f), (b.State, b.Y), "xuống: thân vào ô thang, m.b = hàng·48 (sqlp.a_ rồi sqlp.d(8, 2))");
            int ticks = 0;
            while (b.State != MoveState.LeaveLadder && ticks++ < 100) b.Step(0, 1, false);
            Assert.AreEqual(8 * 48, b.Y, 0.001, "chân vào ô không phải thang: đặt lên mép trên ô");
            for (int i = 0; i < 2; i++) b.Step(0, 1, false);
            Assert.AreEqual(MoveState.Stand, b.State);
            b.Step(0, 1, false);
            Assert.AreEqual(MoveState.Stand, b.State, "dưới chân là đất, không phải thang: không bám");
        }

        [Test]
        public void Steps_off_a_ladder_sideways_by_16_and_falls()
        {
            var b = new PlatformBody(LadderField(), 5 * 48 + 24, 8 * 48);
            b.Step(0, -1, true);
            for (int i = 0; i < 8; i++) b.Step(0, -1, false);
            Assert.AreEqual(MoveState.Ladder, b.State);
            float x = b.X;
            b.Step(-1, 0, false);
            Assert.AreEqual((MoveState.Fall, x - 16, false), (b.State, b.X, b.FacingRight), "sqlp.c_(m.a − 16), sqlp.d(6, 4)");
            for (int i = 0; i < 100 && b.State != MoveState.Stand; i++) b.Step(0, 0, false);
            Assert.AreEqual(8 * 48, b.Y, 0.001);
        }

        [Test]
        public void With_wings_up_flies_and_nothing_falls()
        {
            var b = new PlatformBody(Field(), 30, 6 * 48) { Flying = true };
            b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Run, 1, 6 * 48f), (b.State, b.FlyDir, b.Y), "sqlp.d(1, 1); tick bắt đầu bay chưa đi (fix789c fly_stand)");
            b.Step(0, -1, false);
            Assert.AreEqual(6 * 48 - 13f, b.Y, "đi (b[1], c[1]) × i");
            b.Step(1, -1, false);
            Assert.AreEqual((9, 43f, 6 * 48 - 26f), (b.FlyDir, b.X, b.Y), "lên phải: hướng 9 (fix789c fly_u_ur)");
            b.Step(0, 0, false);
            b.Step(0, 0, false);
            Assert.AreEqual((MoveState.Stand, 6 * 48 - 26f), (b.State, b.Y), "đeo cánh: đứng giữa trời không rơi");
            b.Step(0, 1, false);
            Assert.AreEqual((MoveState.Run, 2, 6 * 48 - 26f), (b.State, b.FlyDir, b.Y), "đứng giữa trời bấm xuống: k = 2, chưa đi (fix789c fly_hover_down)");
            b.Step(0, 1, false);
            b.Step(0, 1, false);
            Assert.AreEqual(6 * 48, b.Y, 0.001);
            b.Step(0, 1, false);
            Assert.AreEqual((MoveState.Stand, 6 * 48f), (b.State, b.Y), "dưới chân là đất: không bay xuống");
        }

        [Test]
        public void Stays_on_a_ledge_while_an_inset_column_is_over_ground_then_falls()
        {
            var b = new PlatformBody(Field(), 7 * 48, 3 * 48);
            b.X = 240 - 5;
            b.Step(0, false);
            Assert.AreEqual((MoveState.Stand, 3 * 48f), (b.State, b.Y), "cột dò phải còn trên nền");
            b.X = 240 - 6;
            b.Step(0, false);
            Assert.AreEqual(MoveState.Fall, b.State, "cả hai cột dò ra ngoài nền: rơi");
        }

        [Test]
        public void Falling_past_the_lowest_row_stays_falling_at_the_map_bottom()
        {
            MapLayout l = Field();
            for (int r = 0; r < l.rows; r++) l.types[r * l.cols + 0] = 15;
            var b = new PlatformBody(l, 20, 48);
            for (int i = 0; i < 100; i++) b.Step(0, false);
            Assert.AreEqual((MoveState.Fall, l.rows * 48f), (b.State, b.Y));
            b.Step(0, true);
            Assert.AreEqual(MoveState.Fall, b.State, "đang rơi thì không nhảy được");
        }

        [Test]
        public void A_jump_tap_in_a_frame_without_a_tick_is_not_lost_and_runs_diagonally()
        {
            var b = new PlatformBody(Field(), 30, 6 * 48);
            b.Update(1 / 60f, 1, 0, true, true);
            Assert.AreEqual(MoveState.Stand, b.State, "chưa tới tick");
            b.Update(1 / 60f, 1, 0, false, false);
            b.Update(1 / 60f, 1, 0, false, false);
            Assert.AreEqual(MoveState.Jump, b.State, "nhả trước tick xoá e[0] (0x93e2ac) nhưng đệm sqcf.l còn tới tick đầu tiên");
            float x = b.X;
            for (int i = 0; i < 6; i++) b.Update(1 / 60f, 1, 0, false, false);
            Assert.Greater(b.X, x, "đi ngang trên không");
            Assert.Less(b.Y, 6 * 48);
            b.Update(0.04f, 0, -1, false, true);
            for (int i = 0; i < 80; i++) b.Update(0.04f, 0, -1, false, true);
            Assert.AreEqual(MoveState.Stand, b.State);
        }

        [Test]
        public void Walking_stops_at_a_wall_tile_at_body_height()
        {
            MapLayout f = Field();
            for (int r = 0; r < 6; r++) f.types[r * f.cols + 4] = 0;
            var b = new PlatformBody(f, 3 * 48 + 20, 6 * 48);
            for (int i = 0; i < 10; i++) b.Step(1, false);
            Assert.AreEqual((4 * 48 - PhysicsSpec.Width / 2, 6 * 48f), (b.X, b.Y), "sqcf.b lúc chạy: m.a = cột·48 − m.c");
        }

        [Test]
        public void A_ladder_up_to_row_0_stops_at_the_map_top_and_stays_on_the_ladder()
        {
            MapLayout l = LadderField();
            for (int r = 0; r < 5; r++) l.types[r * l.cols + 5] = 47;
            var b = new PlatformBody(l, 5 * 48 + 24, 8 * 48);
            b.Step(0, -1, true);
            for (int i = 0; i < 100; i++) b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Ladder, PhysicsSpec.Height), (b.State, b.Y), "đỉnh hitbox ở mép trên bản đồ, vẫn trên thang");
            b.Step(0, 1, false);
            Assert.AreEqual((MoveState.Ladder, PhysicsSpec.Height + 13), (b.State, b.Y), "leo xuống lại được");
        }

        [Test]
        public void Climbing_up_into_a_ladder_tile_with_ground_stands_on_that_platform()
        {
            MapLayout l = LadderField();
            for (int r = 1; r < 4; r++) l.types[r * l.cols + 5] = 47;
            var b = new PlatformBody(l, 5 * 48 + 24, 8 * 48) { RunSpeed = 11 };
            b.Step(0, -1, true);
            int ticks = 0;
            while (b.State != MoveState.LeaveLadder && ticks++ < 100) b.Step(0, -1, false);
            Assert.AreEqual(230, b.Y, 0.001, "384 − 11·14: chân vừa vào hàng 4");
            for (int i = 0; i < 2; i++) b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Stand, 4 * 48f), (b.State, b.Y), "lùi 2 × 3 rồi m.b về bội 48: đứng trên nền");
        }

        [Test]
        public void Ladder_animation_runs_forward_both_ways_and_shifts_one_step_on_direction_change()
        {
            MapLayout l = LadderField();
            for (int r = 0; r < 5; r++) l.types[r * l.cols + 5] = 47;
            var b = new PlatformBody(l, 5 * 48 + 24, 8 * 48);
            b.Step(0, -1, true);
            for (int i = 0; i < 5; i++) b.Step(0, 0, false);
            b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Ladder, 1), (b.State, b.LadderStep));
            var steps = new List<int>();
            foreach (int v in new[] { -1, -1, -1, 1, 1, -1 })
            {
                b.Step(0, v, false);
                steps.Add(b.LadderStep);
            }
            CollectionAssert.AreEqual(new[] { 2, 3, 1, 1, 2, 1 }, steps);
        }

        [Test]
        public void In_the_air_a_wall_at_feet_height_blocks_without_pushing()
        {
            MapLayout f = Field();
            f.types[5 * f.cols + 4] = 26;
            var b = new PlatformBody(f, 170, 250);
            Assert.AreEqual(MoveState.Fall, b.State);
            b.Step(1, false);
            Assert.AreEqual(170, b.X, 0.001, "tick đầu bấm phải trên không chỉ đổi sqlp.k (fix789c jump_late_r)");
            b.Step(1, false);
            Assert.AreEqual(170, b.X, 0.001, "ô 26 ở hàng chân (hàng 5), giữa thân ở hàng 4 (không khí): vẫn bị chặn, không dồn");
            var c = new PlatformBody(f, 170, 230);
            c.Step(1, false);
            c.Step(1, false);
            Assert.AreEqual(183, c.X, 0.001, "chân ở hàng 4: đi được");
        }

        [Test]
        public void Flying_stops_at_walls_but_not_at_slopes_on_their_open_side()
        {
            MapLayout f = Field();
            for (int r = 0; r < 6; r++) f.types[r * f.cols + 4] = 0;
            var b = new PlatformBody(f, 3 * 48 + 20, 6 * 48) { Flying = true };
            for (int i = 0; i < 10; i++) b.Step(1, 0, false);
            Assert.AreEqual(4 * 48 - PhysicsSpec.Width / 2, b.X, 0.001, "sqcf.b: m.a = cột·48 − m.c");
            var c = new PlatformBody(f, 6 * 48 + 20, 6 * 48) { Flying = true };
            for (int i = 0; i < 10; i++) c.Step(-1, 0, false);
            Assert.AreEqual(5 * 48 + PhysicsSpec.Width / 2, c.X, 0.001, "sqcf.a: m.a = (cột + 1)·48");
            for (int i = 0; i < 40; i++) c.Step(0, -1, false);
            Assert.AreEqual(PhysicsSpec.Height, c.Y, 0.001, "không có trần: bay lên tới mép trên bản đồ");
            Assert.IsTrue(PlatformBody.WallLeft(0) && PlatformBody.WallRight(0));
            Assert.IsFalse(PlatformBody.WallLeft(72) || PlatformBody.WallRight(72), "không khí hang 72 (0x48) có bit 0x40: không chặn");
            Assert.IsFalse(PlatformBody.WallLeft(15) || PlatformBody.WallRight(15) || PlatformBody.WallLeft(27) || PlatformBody.WallRight(27));
            Assert.IsTrue(PlatformBody.WallRight(26) && !PlatformBody.WallLeft(26), "ô mép trái 26 (0x1a) chặn khi đi phải");
            Assert.IsTrue(PlatformBody.WallLeft(25) && !PlatformBody.WallRight(25), "ô mép phải 25 (0x19) chặn khi đi trái");
            Assert.IsFalse(PlatformBody.WallRight(89) || PlatformBody.WallLeft(89) || PlatformBody.WallLeft(90) || PlatformBody.WallRight(90), "dốc không chặn");
        }
    }
}
