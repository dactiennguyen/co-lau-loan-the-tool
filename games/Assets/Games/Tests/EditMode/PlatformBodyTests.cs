using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Common;
using Games.Core.Controls;
using Games.Core.Map;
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
        public void Turning_in_the_air_turns_the_face_at_once()
        {
            var b = new PlatformBody(Field(), 170, 100);
            Assert.AreEqual(MoveState.Fall, b.State);
            b.Step(1, false);
            b.Step(1, false);
            float x = b.X;
            Assert.IsTrue(b.FacingRight);
            b.Step(-1, false);
            Assert.AreEqual((x, false), (b.X, b.FacingRight), "đổi sqlp.k trên không là quay mặt ngay, tick đó không bước");
            b.Step(-1, false);
            Assert.Less(b.X, x, "tick sau mới bước");
            b.Step(1, false);
            Assert.IsTrue(b.FacingRight, "quay lại phải");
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
            // Tường là mép một chiều; trụ đặc (ô 0) thì cánh bay xuyên, khác game gốc: Winged_hero_flies_sideways_through_solid_pillars.
            void Wall(byte type)
            {
                for (int r = 0; r < 6; r++) f.types[r * f.cols + 4] = type;
            }
            Wall(26);
            var b = new PlatformBody(f, 3 * 48 + 20, 6 * 48) { Flying = true };
            for (int i = 0; i < 10; i++) b.Step(1, 0, false);
            Assert.AreEqual(4 * 48 - PhysicsSpec.Width / 2, b.X, 0.001, "sqcf.b: m.a = cột·48 − m.c");
            Wall(25);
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

        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Map(string code)
        {
            string f = System.IO.Path.Combine(MapsDir(), code + ".bin");
            if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
            return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
        }

        // docs/app/events/06-map-mobs.md#cánh-xuyên-nền
        [Test]
        public void Winged_hero_holding_down_on_a_platform_flies_through_it()
        {
            MapLayout l = Map("M1");
            bool Ground(int r, int c) => r >= 0 && r < l.rows && (l.Type(r, c) & TileSpec.Ground) != 0 && (l.Type(r, c) & TileSpec.Ladder) == 0;
            // Bục mỏng một hàng, trên và dưới trống, dưới nữa có nền khác.
            int row = -1, col = -1, lower = -1;
            for (int c = 1; c < l.cols - 1 && row < 0; c++)
                for (int r = 1; r < l.rows - 2 && row < 0; r++)
                {
                    if (!Ground(r, c) || !Ground(r, c - 1) || !Ground(r, c + 1) || Ground(r - 1, c) || Ground(r + 1, c)) continue;
                    for (int r2 = r + 2; r2 < l.rows; r2++)
                        if (Ground(r2, c))
                        {
                            (row, col, lower) = (r, c, r2);
                            break;
                        }
                }
            Assert.GreaterOrEqual(row, 0, "M1 có bục mỏng");
            float tile = MapSpec.ClientTile;
            PlatformBody Wing()
            {
                var b = PlatformBody.Spawn(l, col * tile + tile / 2, row * tile, MoveState.Stand);
                b.SetLevel(33);
                b.Flying = true;
                return b;
            }
            int FeetRow(PlatformBody b) => (int)((b.Y + PlatformBody.Server(PhysicsSpec.BelowProbe)) / tile);

            // Chạm xuống ngắn: đứng yên như game gốc.
            PlatformBody tap = Wing();
            for (int t = 0; t < PhysicsSpec.FlyPassHoldTicks - 1; t++) tap.Step(0, 1, false);
            for (int t = 0; t < 10; t++) tap.Step(0, 0, false);
            Assert.AreEqual((MoveState.Stand, row * tile), (tap.State, tap.Y));

            // Giữ đủ lâu: xuyên bục, bay tiếp; còn giữ xuống thì xuyên luôn mọi nền dưới (06/12), chỉ đáp ở khối nền đáy của cột.
            int last = l.rows - 1;
            while (last > lower && !Ground(last, col)) last--;
            while (last > lower && Ground(last - 1, col)) last--;
            PlatformBody hold = Wing();
            for (int t = 0; t < PhysicsSpec.FlyPassHoldTicks - 1; t++)
            {
                hold.Step(0, 1, false);
                Assert.AreEqual((MoveState.Stand, row * tile), (hold.State, hold.Y), "chưa đủ tick giữ (" + t + ")");
            }
            hold.Step(0, 1, false);
            Assert.AreEqual(MoveState.Run, hold.State, "tick bắt đầu chỉ đổi trạng thái");
            for (int t = 0; t < 400 && hold.State == MoveState.Run; t++) hold.Step(0, 1, false);
            Assert.AreEqual(MoveState.Stand, hold.State);
            Assert.AreEqual(last, FeetRow(hold), "đáp ở khối nền đáy của cột");

            // Nhả cần giữa lúc xuyên: vẫn ra khỏi bục rồi lơ lửng ngay dưới.
            PlatformBody let = Wing();
            for (int t = 0; t < PhysicsSpec.FlyPassHoldTicks + 1; t++) let.Step(0, 1, false);
            for (int t = 0; t < 20; t++) let.Step(0, 0, false);
            Assert.AreEqual(MoveState.Stand, let.State);
            Assert.AreEqual(row + 1, FeetRow(let), "không kẹt giữa bục");

            // Nền thấp nhất của cột (dưới không còn nền để đáp): không xuyên xuống tận đáy bản đồ.
            PlatformBody bottom = PlatformBody.Spawn(l, col * tile + tile / 2, lower * tile, MoveState.Stand);
            bottom.SetLevel(33);
            bottom.Flying = true;
            bool more = false;
            for (int r = lower + 1; r < l.rows; r++) more |= Ground(r, col);
            if (!more)
            {
                for (int t = 0; t < 40; t++) bottom.Step(0, 1, false);
                Assert.AreEqual((MoveState.Stand, lower * tile), (bottom.State, bottom.Y), "nền thấp nhất: không xuyên");
            }

            // Không cánh: giữ xuống trên bục không làm gì.
            var plain = PlatformBody.Spawn(l, col * tile + tile / 2, row * tile, MoveState.Stand);
            for (int t = 0; t < 30; t++) plain.Step(0, 1, false);
            Assert.AreEqual((MoveState.Stand, row * tile), (plain.State, plain.Y));
        }

        // docs/app/events/06-map-mobs.md#cánh-xuyên-nền
        [Test]
        public void Winged_hero_flying_down_passes_every_platform_until_the_bottom_one()
        {
            // Ba bục một hàng (hàng 4, 8, 12), dưới hàng 12 không còn nền: bục đáy.
            const int rows = 15, cols = 10;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            foreach (int r in new[] { 4, 8, 12 })
                for (int c = 0; c < cols; c++) types[r * cols + c] = 27;
            var l = new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
            float tile = MapSpec.ClientTile, x = 4 * tile + tile / 2;
            int FeetRow(PlatformBody b) => (int)((b.Y + PlatformBody.Server(PhysicsSpec.BelowProbe)) / tile);
            PlatformBody Wing(float y)
            {
                var b = PlatformBody.Spawn(l, x, y, MoveState.Stand);
                b.SetLevel(33);
                b.Flying = true;
                return b;
            }

            // Giữ chỉ xuống từ giữa trời trên bục đầu: không tick nào đứng, mỗi tick xuống đúng một bước chạy, tới bục đáy mới đáp.
            PlatformBody down = Wing(2 * tile);
            down.Step(0, 1, false);
            Assert.AreEqual((MoveState.Run, 2 * tile), (down.State, down.Y), "tick bắt đầu bay chỉ đổi trạng thái");
            int ticks = 0;
            for (; ticks < 400; ticks++)
            {
                float y = down.Y;
                down.Step(0, 1, false);
                if (down.State == MoveState.Stand) break;
                Assert.AreEqual((MoveState.Run, y + down.RunSpeed), (down.State, down.Y), "không đứng, không chậm lại khi xuyên (tick " + ticks + ")");
            }
            Assert.AreEqual(MoveState.Stand, down.State);
            Assert.AreEqual(12, FeetRow(down), "chỉ đáp ở bục đáy");

            // Nhả cần giữa trời: lơ lửng (không rơi); nhả đúng lúc nền ngay dưới chân thì đứng trên bục đó (bộ tìm đường ĐÁP làm vậy).
            PlatformBody let = Wing(2 * tile);
            for (int t = 0; t < 400 && !(FeetRow(let) > 4 && let.GroundJustBelow); t++) let.Step(0, 1, false);
            Assert.AreEqual(8, FeetRow(let), "đã xuyên bục đầu, tới sát bục giữa");
            float at = let.Y;
            for (int t = 0; t < 20; t++) let.Step(0, 0, false);
            Assert.AreEqual((MoveState.Stand, at), (let.State, let.Y), "nhả cần: đứng trên bục giữa, không xuyên");
            PlatformBody hover = Wing(2 * tile);
            for (int t = 0; t < 4; t++) hover.Step(0, 1, false);
            at = hover.Y;
            for (int t = 0; t < 20; t++) hover.Step(0, 0, false);
            Assert.AreEqual((MoveState.Stand, at), (hover.State, hover.Y), "nhả cần giữa trời: lơ lửng tại chỗ như game gốc");

        }

        // docs/app/events/06-map-mobs.md#cánh-chéo-xuyên-nền
        [Test]
        public void Winged_hero_flying_diagonally_down_passes_every_platform_like_straight_down()
        {
            // Ba bục một hàng (hàng 4, 8, 12), dưới hàng 12 không còn nền: bục đáy. Từ cột 30, bục hàng 8 và 12 hết: ở đó bục hàng 4 là
            // nền đáy của cột.
            const int rows = 15, cols = 40;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            foreach (int r in new[] { 4, 8, 12 })
                for (int c = 0; c < (r == 4 ? cols : 30); c++) types[r * cols + c] = 27;
            var l = new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
            float tile = MapSpec.ClientTile;
            int FeetRow(PlatformBody b) => (int)((b.Y + PlatformBody.Server(PhysicsSpec.BelowProbe)) / tile);
            PlatformBody Wing(float x, float y)
            {
                var b = PlatformBody.Spawn(l, x, y, MoveState.Stand);
                b.SetLevel(33);
                b.Flying = true;
                return b;
            }

            foreach (int dir in new[] { 1, -1 })
            {
                // Giữ chéo xuống từ trên bục đầu: không tick nào đứng, mỗi tick đi đúng một bước chạy cả ngang lẫn dọc, tới bục đáy mới đáp.
                PlatformBody b = Wing(dir > 0 ? 4 * tile : 20 * tile, 2 * tile);
                b.Step(dir, 1, false);
                Assert.AreEqual(MoveState.Run, b.State, "tick bắt đầu bay chỉ đổi trạng thái");
                for (int t = 0; t < 400; t++)
                {
                    float x = b.X, y = b.Y;
                    b.Step(dir, 1, false);
                    if (b.State == MoveState.Stand) break;
                    Assert.AreEqual((MoveState.Run, x + dir * b.RunSpeed, y + b.RunSpeed), (b.State, b.X, b.Y), "chéo xuống không đứng, không lệch khi xuyên (tick " + t + ")");
                }
                Assert.AreEqual((MoveState.Stand, 12), (b.State, FeetRow(b)), "chỉ đáp ở bục đáy");
                // Đáp ở bục đáy rồi còn giữ chéo xuống: đi ngang trên nền (#cánh-chéo-xuống-trên-nền), không nhấp nháy đứng ↔ bay.
                b.Step(dir, 1, false);
                for (int t = 0; t < 6; t++)
                {
                    float x = b.X;
                    b.Step(dir, 1, false);
                    Assert.AreEqual((MoveState.Run, x + dir * b.RunSpeed), (b.State, b.X), "đi tiếp trên nền đáy (tick " + t + ")");
                }
            }

            // Nhả cần giữa lúc xuyên chéo: xuống thẳng hết bục rồi lơ lửng ngay dưới, không kẹt giữa bục.
            PlatformBody let = Wing(4 * tile, 2 * tile);
            for (int t = 0; t < 400 && FeetRow(let) < 4; t++) let.Step(1, 1, false);
            let.Step(1, 1, false);
            float at = let.X;
            for (int t = 0; t < 20; t++) let.Step(0, 0, false);
            Assert.AreEqual((MoveState.Stand, 5, at), (let.State, FeetRow(let), let.X), "nhả cần: ra khỏi bục đầu, hết đi ngang");

            // Chạm bục hàng 4 ở cột mà nó là nền đáy (cột 30 trở đi): đáp như game gốc.
            PlatformBody bottom = Wing(32 * tile, 2 * tile);
            for (int t = 0; t < 400 && !(t > 1 && bottom.State == MoveState.Stand); t++) bottom.Step(1, 1, false);
            Assert.AreEqual((MoveState.Stand, 4), (bottom.State, FeetRow(bottom)), "nền đáy của cột: đáp");

            // Đang xuyên chéo bục hàng 4 thì giữa thân tới cột 30 (ở đó bục này là nền đáy): không lách ngang qua nền đáy, xuống thẳng
            // hết bục trong cột 29 rồi mới bay chéo tiếp. Thử mọi chỗ bắt đầu quanh mép để có lượt đổi cột đúng lúc đang ở trong bục.
            int held = 0;
            for (float x = 27 * tile; x < 30 * tile; x += 5)
            {
                PlatformBody edge = Wing(x, 2 * tile);
                edge.Step(1, 1, false);
                for (int t = 0; t < 60; t++)
                {
                    float px = edge.X, py = edge.Y;
                    int rowBefore = FeetRow(edge);
                    edge.Step(1, 1, false);
                    if (edge.State == MoveState.Stand || py + edge.RunSpeed > rows * tile) break;
                    Assert.AreEqual(py + edge.RunSpeed, edge.Y, "luôn xuống một bước chạy (x đầu " + x + ", tick " + t + ")");
                    Assert.GreaterOrEqual(edge.X, px, "không lùi (x đầu " + x + ", tick " + t + ")");
                    if (rowBefore == 4 && edge.X == px)
                    {
                        held++;
                        Assert.AreEqual(29, (int)(edge.X / tile), "bỏ phần ngang ở cột 29, sát cột nền đáy");
                    }
                }
                if (edge.State == MoveState.Stand) Assert.AreEqual(4, FeetRow(edge), "đáp thì chỉ đáp trên bục hàng 4 ở cột nền đáy (x đầu " + x + ")");
                else Assert.Greater(edge.Y, 5 * tile, "đã qua bục hàng 4 (x đầu " + x + ")");
            }
            Assert.Greater(held, 0, "có lượt đổi cột đúng lúc đang trong bục");
        }

        // docs/app/events/06-map-mobs.md#cánh-xuyên-nền
        [Test]
        public void Winged_hero_does_not_stop_inside_a_solid_tile_under_a_ledge()
        {
            // Mép trái bục (cột 4) có trụ đặc (ô 0, chặn hai bên) xuống tới nền đáy; mép phải (cột 8) có trụ một ô, dưới trụ trống rồi
            // tới nền đáy. Ô đặc thuộc khối nền: cột 4 là khối đáy (đáp trên bục, không dừng giữa trụ); cột 8 xuyên hết bục lẫn trụ.
            const int rows = 12, cols = 12;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 4; c < 9; c++) types[4 * cols + c] = 27;
            for (int r = 5; r < 8; r++) types[r * cols + 4] = 0;
            types[5 * cols + 8] = 0;
            for (int c = 0; c < cols; c++) types[8 * cols + c] = 27;
            var l = new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
            float tile = MapSpec.ClientTile;
            int FeetRow(PlatformBody b) => (int)((b.Y + PlatformBody.Server(PhysicsSpec.BelowProbe)) / tile);
            foreach ((int dir, float x, int land) in new[] { (0, 4.5f, 4), (0, 6.5f, 8), (0, 8.5f, 8), (1, 2f, 4) })
            {
                var b = PlatformBody.Spawn(l, x * tile, 2 * tile, MoveState.Stand);
                b.SetLevel(33);
                b.Flying = true;
                for (int t = 0; t < 200 && !(t > 1 && b.State == MoveState.Stand); t++) b.Step(dir, 1, false);
                Assert.AreEqual((MoveState.Stand, land), (b.State, FeetRow(b)), "giữ (" + dir + ", 1) từ cột " + x);
                Assert.AreNotEqual(0, l.Type((int)((b.Y - 1) / tile), (int)(b.X / tile)), "không dừng trong ô đặc (giữ (" + dir + ", 1) từ cột " + x + ")");
            }
        }

        // docs/app/events/06-map-mobs.md#cánh-xuyên-trụ
        [Test]
        public void Winged_hero_flies_sideways_through_solid_pillars()
        {
            float tile = MapSpec.ClientTile, half = PhysicsSpec.Width / 2;
            // Luyện Ngục 1–4 chung một lưới; 5 và 6 mỗi map một lưới.
            foreach (string map in new[] { "M18", "M22", "M23" })
            {
                MapLayout l = Map(map);
                bool Solid(int row, int col) => col >= 0 && col < l.cols && l.Type(row, col) == 0;
                PlatformBody Wing(float x, float y)
                {
                    var b = PlatformBody.Spawn(l, x, y, MoveState.Stand);
                    b.SetLevel(104);
                    b.Flying = true;
                    return b;
                }
                bool InRock(PlatformBody b)
                {
                    for (int c = (int)((b.X - half) / tile); c <= (int)((b.X + half - 0.01f) / tile); c++)
                        if (Solid((int)((b.Y - PhysicsSpec.Height / 2) / tile), c) || Solid((int)((b.Y - 1) / tile), c)) return true;
                    return false;
                }
                // Hàng giữa thân gặp mép bục một chiều (hay đất chặn bên) ngay trên đỉnh trụ: vẫn chặn theo luật mép bục.
                bool Ledge(int row, int left, int right, int dir)
                {
                    for (int c = left; c <= right; c++)
                        if (!Solid(row, c) && (dir < 0 ? PlatformBody.WallLeft(l.Type(row, c)) : PlatformBody.WallRight(l.Type(row, c)))) return true;
                    return false;
                }
                int crossed = 0, ledges = 0;
                for (int row = 1; row < l.rows; row++)
                    for (int left = 0; left < l.cols; left++)
                    {
                        if (!Solid(row, left) || Solid(row, left - 1)) continue;
                        int right = left;
                        while (Solid(row, right + 1)) right++;
                        foreach (int dir in new[] { 1, -1 })
                            foreach (float feet in new[] { 1f, 16f, 30f, tile })
                            {
                                string at = map + " hàng " + row + " cột " + left + "–" + right + " hướng " + dir + " chân " + feet;
                                float start = dir > 0 ? left * tile - half - 20 : (right + 1) * tile + half + 20, y = row * tile + feet;
                                if (Ledge((int)((y - PhysicsSpec.Height / 2) / tile), left, right, dir))
                                {
                                    ledges++;
                                    continue;
                                }
                                PlatformBody b = Wing(start, y);
                                for (int t = 0; t < 22; t++)
                                {
                                    float x = b.X;
                                    b.Step(dir, 0, false);
                                    Assert.GreaterOrEqual((b.X - x) * dir, 0, "không lùi: " + at);
                                    Assert.LessOrEqual((b.X - x) * dir, b.RunSpeed, "không nhảy cóc: " + at);
                                }
                                Assert.IsTrue(dir > 0 ? b.X - half >= (right + 1) * tile : b.X + half <= left * tile, "sang bên kia trụ: " + at);
                                crossed++;

                                // Nhả cần ở mọi tick, kèm giữ lên / xuống trước đó: không lượt nào dừng trong đá.
                                foreach (int vertical in new[] { 0, -1, 1 })
                                    for (int hold = 1; hold < 16; hold++)
                                    {
                                        PlatformBody let = Wing(start, y);
                                        for (int t = 0; t < hold; t++) let.Step(dir, vertical, false);
                                        for (int t = 0; t < 30; t++) let.Step(0, 0, false);
                                        Assert.IsFalse(InRock(let), "nhả cần sau " + hold + " tick, dọc " + vertical + ": " + at);
                                        Assert.AreEqual(MoveState.Stand, let.State, "ra khỏi trụ rồi lơ lửng: " + at);
                                    }
                            }
                    }
                Assert.Greater(crossed, 100, map + " có trụ");
                Assert.Less(ledges, crossed / 20, map + ": chỉ vài chỗ ở đỉnh trụ còn chặn");
            }
        }

        [Test]
        public void Pillars_stop_walkers_and_only_open_ones_let_wings_through()
        {
            // Hàng 6 là nền. Trụ cột 8–9 hai bên trống; khối đặc cột 17–19 chạm mép bản đồ; mép bục một chiều ở cột 3 (ô 25: chặn khi đi trái).
            const int rows = 8, cols = 20;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = (byte)(i / cols >= 6 ? 27 : 15);
            for (int r = 0; r < 6; r++)
            {
                types[r * cols + 8] = types[r * cols + 9] = 0;
                for (int c = 17; c < cols; c++) types[r * cols + c] = 0;
                types[r * cols + 3] = 25;
            }
            var l = new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
            float tile = MapSpec.ClientTile, half = PhysicsSpec.Width / 2;
            float Go(float x, float y, int dir, bool wings)
            {
                var b = PlatformBody.Spawn(l, x, y, MoveState.Stand);
                b.SetLevel(104);
                b.Flying = wings;
                for (int t = 0; t < 60; t++) b.Step(dir, 0, false);
                return b.X;
            }
            float floor = 6 * tile;
            Assert.LessOrEqual(Go(6 * tile, floor, 1, false), 8 * tile - half, "không cánh: trụ chặn");
            Assert.AreEqual(17 * tile - half, Go(6 * tile, floor, 1, true), "đi sát đất có cánh: qua trụ, dừng ở khối chạm mép bản đồ");
            Assert.AreEqual(17 * tile - half, Go(6 * tile, 3 * tile, 1, true), "bay giữa trời: qua trụ, dừng ở khối chạm mép bản đồ");
            Assert.AreEqual(4 * tile + half, Go(12 * tile, 3 * tile, -1, true), "mép bục một chiều vẫn chặn");

            // Đang trong trụ mà đổi hướng: quay ra bên vừa vào.
            var turn = PlatformBody.Spawn(l, 8 * tile - half - 5, 3 * tile, MoveState.Stand);
            turn.SetLevel(104);
            turn.Flying = true;
            for (int t = 0; t < 5; t++) turn.Step(1, 0, false);
            Assert.Greater(turn.X + half, 8 * tile, "đã vào trụ");
            for (int t = 0; t < 8; t++) turn.Step(-1, 0, false);
            Assert.Less(turn.X + half, 8 * tile, "quay ra");
        }

        [Test]
        public void Winged_hero_keeps_falling_and_jumping()
        {
            MapLayout l = Map("M7");
            (float fx, float fy) = MapSpawn.Feet(100, 5);
            var wing = PlatformBody.Spawn(l, fx, fy, MoveState.Fall);
            var plain = PlatformBody.Spawn(l, fx, fy, MoveState.Fall);
            wing.Flying = true;
            for (int t = 0; t < 14; t++)
            {
                wing.Step(0, false);
                plain.Step(0, false);
                Assert.AreEqual((plain.State, plain.Y), (wing.State, wing.Y), "wingfall-native.out: cờ cánh không đổi trạng thái 5, 6 (tick " + t + ")");
            }
        }

        [Test]
        public void Winged_hero_on_the_ground_walks_slopes_like_a_plain_one()
        {
            foreach ((string map, int left, int top, int dir, int ticks, int nativeTop) in new[] { ("M1", 731, 384, -1, 16, 336), ("M1", 251, 384, 1, 12, 336), ("M1", 2651, 240, 1, 14, 144) })
            {
                MapLayout l = Map(map);
                var wing = PlatformBody.Spawn(l, left + PhysicsSpec.Width / 2, top + PhysicsSpec.Height, MoveState.Stand);
                var plain = PlatformBody.Spawn(l, left + PhysicsSpec.Width / 2, top + PhysicsSpec.Height, MoveState.Stand);
                wing.SetLevel(33);
                plain.SetLevel(33);
                wing.Flying = true;
                for (int t = 0; t < ticks; t++)
                {
                    wing.Step(dir, 0, false);
                    plain.Step(dir, 0, false);
                    Assert.AreEqual((plain.State, plain.X, plain.Y), (wing.State, wing.X, wing.Y), map + " " + left + ": đeo cánh chỉ giữ ngang trên đất đi như không cánh (tick " + t + ")");
                }
                Assert.AreEqual(nativeTop, wing.Y - PhysicsSpec.Height, 0.001, "captures/evidence-wing-ground-0512 native.txt: leo hết dốc tới cùng độ cao");
            }
        }

        // docs/app/events/06-map-mobs.md#cánh-chéo-xuống-trên-nền
        [Test]
        public void Winged_hero_on_the_floor_holding_diagonal_down_walks_like_holding_sideways()
        {
            // Video error-fly 07/12: M1 chân dốc cột 21–22 (phải của Lái Buôn), giữ chéo xuống phải: đổi đứng ↔ bay mỗi tick, đứng tại chỗ.
            foreach ((MapLayout l, float x, float y, int dir) in new[] { (Floor(), 300f, 6 * 48f, 1), (Floor(), 300f, 6 * 48f, -1), (Map("M1"), 1013f, 672f, 1) })
            {
                var diagonal = new PlatformBody(l, x, y) { Flying = true };
                var sideways = new PlatformBody(l, x, y) { Flying = true };
                for (int t = 0; t < 24; t++)
                {
                    diagonal.Step(dir, 1, false);
                    sideways.Step(dir, 0, false);
                    Assert.AreEqual((sideways.State, sideways.X, sideways.Y), (diagonal.State, diagonal.X, diagonal.Y), "trên nền giữ chéo xuống = giữ ngang (tick " + t + ")");
                }
                Assert.AreNotEqual(x, diagonal.X, "đã đi");
            }
        }

        // docs/app/events/06-map-mobs.md#cánh-chéo-xuống-trên-nền
        [Test]
        public void Winged_hero_flying_diagonally_down_lands_on_the_bottom_floor_then_walks_on()
        {
            // Floor(): một nền, dưới không còn nền để đáp (khối đáy) nên chéo xuống vẫn đáp như game gốc; nền còn nền bên dưới thì xuyên
            // (Winged_hero_flying_diagonally_down_passes_every_platform_like_straight_down).
            var b = new PlatformBody(Floor(), 300, 6 * 48) { Flying = true };
            b.Place(300, 6 * 48 - 60);
            b.Step(1, 1, false);
            Assert.AreEqual(MoveState.Run, b.State, "bắt đầu bay");
            int landed = -1;
            for (int t = 0; t < 12 && landed < 0; t++)
            {
                b.Step(1, 1, false);
                if (b.State == MoveState.Stand) landed = t;
            }
            Assert.GreaterOrEqual(landed, 0, "chạm nền thì đáp như game gốc");
            float x = b.X;
            b.Step(1, 1, false);
            Assert.AreEqual((MoveState.Run, x), (b.State, b.X), "tick sau bắt đầu bay ngang (game gốc)");
            for (int t = 0; t < 6; t++)
            {
                b.Step(1, 1, false);
                Assert.AreEqual(MoveState.Run, b.State, "không đáp lại mỗi tick (tick " + t + ")");
                Assert.AreEqual(x + (t + 1) * b.RunSpeed, b.X, 0.001, "đi ngang trên nền");
            }
        }

        // docs/app/events/06-map-mobs.md#cánh-trượt-mép
        [Test]
        public void Winged_hero_flying_into_a_ledge_corner_never_jerks_back()
        {
            (int dx, int dy)[] diagonals = { (-1, -1), (1, -1), (-1, 1), (1, 1) };
            foreach (string map in new[] { "M1", "M8" })
            {
                MapLayout l = Map(map);
                for (int feetY = 60; feetY < l.rows * MapSpec.ClientTile; feetY += 23)
                    for (int feetX = 20; feetX < l.cols * MapSpec.ClientTile - 20; feetX += 23)
                        foreach ((int dx, int dy) in diagonals)
                        {
                            var b = PlatformBody.Spawn(l, feetX, feetY, MoveState.Stand);
                            b.SetLevel(104);
                            b.Flying = true;
                            float x = b.X, y = b.Y;
                            for (int t = 0; t < 30; t++)
                            {
                                b.Step(dx, dy, false);
                                // Trên nền giữ chéo xuống thì đi như giữ ngang theo luật đi bộ (#cánh-chéo-xuống-trên-nền): thân lún vào cạnh
                                // khối được đặt lên mặt đất (≤ Snap), đáp sát tường thì dồn ra mép (≤ một bước chạy), như giữ ngang ở đó.
                                float inset = PhysicsSpec.Width / 2 - PhysicsSpec.GroundInset;
                                bool walksOnFloor = dy > 0 && b.State == MoveState.Run
                                    && new[] { b.X, b.X - inset, b.X + inset }.Any(px => b.Surface(px, b.Y - PhysicsSpec.SurfaceEps, b.Y + PhysicsSpec.SurfaceEps).HasValue)
                                    && y - b.Y <= PhysicsSpec.Snap && Math.Abs(b.X - x) <= b.RunSpeed + PhysicsSpec.SurfaceEps;
                                if (t >= 3)
                                    Assert.IsFalse(!walksOnFloor && (Math.Sign(b.X - x) == -dx || Math.Sign(b.Y - y) == -dy),
                                        $"{map} ({feetX},{feetY}) giữ ({dx},{dy}) tick {t}: ({x},{y}) → ({b.X},{b.Y}) lùi ngược hướng giữ");
                                x = b.X;
                                y = b.Y;
                            }
                        }
            }
        }

        // docs/app/events/06-map-mobs.md#cánh-trượt-mép
        [Test]
        public void Winged_hero_switching_straight_and_diagonal_at_a_one_way_edge_keeps_going()
        {
            // M8 ô (24, 43) = 0x19: bước chéo lọt hàng chân, trước 06/12 bước ngang sau đó kéo ngược 13 mỗi hai tick (2051,5 ↔ 2064,5).
            var b = PlatformBody.Spawn(Map("M8"), 2027, 1185, MoveState.Stand);
            b.SetLevel(104);
            b.Flying = true;
            float x = b.X;
            for (int t = 0; t < 8; t++)
            {
                b.Step(1, t % 2 == 0 ? 0 : -1, false);
                Assert.GreaterOrEqual(b.X, x, "tick " + t + ": giữ phải/phải-lên xen kẽ không lùi");
                x = b.X;
            }
            Assert.Greater(x, 2064.5f, "qua được mép rồi bay tiếp");
        }

        readonly struct Case
        {
            public readonly string Name, MapCode, Keys, Native;
            public readonly int Left, Top, WingsAt;
            public readonly bool Wings;
            /// <summary>
            /// Bỏ nền dưới khối nền ngay dưới chân lúc đầu (cột giữa), để khối đó là nền đáy của cột. Dùng cho ca đeo cánh bay xuống chạm
            /// lại nền chỗ đứng đầu: game gốc đáp, remake đang bay giữ chỉ xuống thì xuyên khi dưới còn nền (#cánh-xuyên-nền, project đặt
            /// 06/12). Thân native không xuống dưới khối đó nên bản đo không đổi.
            /// </summary>
            public readonly bool BottomFloor;
            /// <summary>Remake cố ý khác game gốc ở ca này: dãy tick của remake (bản đo native giữ nguyên trong <see cref="Native"/>).</summary>
            public readonly string Remake;

            /// <summary>Mép trái thân ở chỗ đáp khi khác chỗ đứng đầu (bay chéo xuống): <see cref="BottomFloor"/> bỏ nền ở cột này. −1: chỗ đứng đầu.</summary>
            public readonly int LandLeft;

            public Case(string name, string map, int left, int top, bool wings, int wingsAt, string keys, string native, bool bottomFloor = false,
                string remake = null, int landLeft = -1)
            {
                Name = name; MapCode = map; Left = left; Top = top; Wings = wings; WingsAt = wingsAt; Keys = keys; Native = native;
                BottomFloor = bottomFloor; Remake = remake; LandLeft = landLeft;
            }
        }

        static MapLayout WithoutFloorBelow(MapLayout l, Case c)
        {
            float tile = MapSpec.ClientTile;
            int col = (int)Math.Floor(((c.LandLeft >= 0 ? c.LandLeft : c.Left) + PhysicsSpec.Width / 2) / tile);
            int r = (int)((c.Top + PhysicsSpec.Height + PlatformBody.Server(PhysicsSpec.BelowProbe)) / tile);
            while (r < l.rows && (l.Type(r, col) & TileSpec.Ground) != 0) r++;
            byte air = (byte)l.AirType();
            for (; r < l.rows; r++) l.types[r * l.cols + col] = air;
            return l;
        }

        static readonly Case[] Native =
        {
            new Case("run_start_stop", "M7", 677, 288, false, -1, "- - R R R R R R - - - - - -",
                "0/677,288 0/677,288 1/677,288 1/690,288 1/703,288 1/716,288 1/729,288 1/742,288 0/742,288 0/742,288 0/742,288 0/742,288 0/742,288 0/742,288"),
            new Case("run_turn", "M7", 677, 288, false, -1, "L R R R R L L L L L - -",
                "1/677,288 1/677,288 1/690,288 1/703,288 1/716,288 1/716,288 1/703,288 1/690,288 1/677,288 1/664,288 0/664,288 0/664,288"),
            new Case("run_jump", "M7", 600, 288, false, -1, "R R R R RU R R R R R R R R R R R R R R R R R R R",
                "1/600,288 1/613,288 1/626,288 1/639,288 5/639,288 5/652,264 5/665,242 5/678,221 5/691,201 5/704,183 5/717,167 5/730,152 5/743,138 5/756,126 5/769,116 5/782,107 5/795,99 5/808,93 5/821,89 5/834,86 6/834,84 6/847,85 6/860,89 7/860,96"),
            new Case("jump_ur", "M7", 600, 288, false, -1, "UR R R R R R R R R R R R R R R R R R R R R R R R R R R R R R R R",
                "5/600,288 5/600,264 5/613,242 5/626,221 5/639,201 5/652,183 5/665,167 5/678,152 5/691,138 5/704,126 5/717,116 5/730,107 5/743,99 5/756,93 5/769,89 5/782,86 6/782,84 6/795,85 6/808,89 7/808,96 1/808,96 1/821,96 1/834,96 1/847,96 1/860,96 1/873,96 1/886,96 1/899,96 1/912,96 1/925,96 1/938,96 1/951,96"),
            new Case("ledge_hold", "M7", 1193, 96, false, -1, "R R R R R R R R R R R R R R R R R R R R R R R R R R",
                "1/1193,96 1/1206,96 1/1219,96 1/1232,96 1/1245,96 6/1245,96 6/1258,97 6/1271,101 6/1284,108 6/1297,118 6/1310,131 6/1323,147 6/1336,166 6/1349,188 6/1362,212 6/1375,236 7/1375,240 1/1375,240 1/1388,240 1/1401,240 1/1414,240 1/1427,240 1/1440,240 1/1453,240 1/1466,240 1/1479,240"),
            new Case("ledge_release", "M7", 1193, 96, false, -1, "R R R R R - - - - - - - - - - - - - - - - - - - - -",
                "1/1193,96 1/1206,96 1/1219,96 1/1232,96 1/1245,96 0/1245,96 6/1245,96 6/1245,97 6/1245,101 6/1245,108 6/1245,118 6/1245,131 6/1245,147 6/1245,166 6/1245,188 6/1245,212 6/1245,236 7/1245,240 0/1245,240 0/1245,240 0/1245,240 0/1245,240 0/1245,240 0/1245,240 0/1245,240 0/1245,240"),
            new Case("plat_off", "M7", 760, 288, false, -1, "R R R R R R R R R R R R R R R R R R R R R R R R R R R R R R",
                "1/760,288 1/773,288 1/786,288 1/799,288 1/812,288 6/812,288 6/825,289 6/838,293 6/851,300 6/864,310 6/877,323 6/890,339 6/903,358 6/903,380 6/916,404 6/929,428 6/942,452 6/955,476 6/968,500 6/981,524 7/981,528 1/981,528 1/994,528 1/1007,528 1/1020,528 1/1033,528 1/1046,528 1/1059,528 1/1072,528 1/1085,528"),
            new Case("stand_air_r", "M7", 1253, 96, false, -1, "R R R R R R R R R R",
                "1/1253,96 6/1253,96 6/1266,97 6/1279,101 6/1292,108 6/1305,118 6/1318,131 6/1331,147 6/1344,166 6/1357,188"),
            new Case("run_up_release", "M7", 600, 288, false, -1, "R R R U - - - - - - - - - - - - - - - -",
                "1/600,288 1/613,288 1/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288"),
            new Case("buffer_fallstart", "M7", 1193, 96, false, -1, "R R R R R RU R R R R R R R R R R R R R R R R R R",
                "1/1193,96 1/1206,96 1/1219,96 1/1232,96 1/1245,96 6/1245,96 6/1258,97 6/1271,101 6/1284,108 6/1297,118 6/1310,131 6/1323,147 6/1336,166 6/1349,188 6/1362,212 6/1375,236 7/1375,240 1/1375,240 1/1388,240 1/1401,240 1/1414,240 1/1427,240 1/1440,240 1/1453,240"),
            new Case("land_turn", "M7", 1193, 96, false, -1, "R R R R R R R R R R R R R R R R R L L L L L",
                "1/1193,96 1/1206,96 1/1219,96 1/1232,96 1/1245,96 6/1245,96 6/1258,97 6/1271,101 6/1284,108 6/1297,118 6/1310,131 6/1323,147 6/1336,166 6/1349,188 6/1362,212 6/1375,236 7/1375,240 1/1375,240 1/1362,240 1/1349,240 1/1336,240 1/1323,240"),
            new Case("fly_stand", "M7", 677, 288, true, -1, "R R U U U U R R R - - -",
                "1/677,288 1/690,288 1/690,275 1/690,262 1/690,249 1/690,236 1/690,236 1/703,236 1/716,236 0/716,236 0/716,236 0/716,236"),
            new Case("fly_hover_dl", "M7", 677, 288, true, -1, "U U U U - - DL DL DL DL",
                "1/677,288 1/677,275 1/677,262 1/677,249 0/677,249 0/677,249 1/677,249 1/664,262 1/651,275 1/638,288"),
            new Case("fly_stand_dr", "M7", 677, 288, true, -1, "- DR DR DR DR DR",
                "0/677,288 1/677,288 0/677,288 1/677,288 0/677,288 1/677,288",
                // Game gốc đổi đứng ↔ bay mỗi tick tại chỗ; remake trên nền giữ chéo xuống = giữ ngang (#cánh-chéo-xuống-trên-nền, 07/12).
                remake: "0/677,288 1/677,288 1/690,288 1/703,288 1/716,288 1/729,288"),
            new Case("land_fly_hold", "M7", 677, 288, false, 3, "U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U",
                "5/677,288 5/677,264 5/677,242 5/677,221 5/677,201 5/677,183 5/677,167 5/677,152 5/677,138 5/677,126 5/677,116 5/677,107 5/677,99 5/677,93 5/677,89 5/677,86 6/677,84 6/677,85 6/677,89 6/677,96 6/677,106 6/677,119 6/677,135 6/677,154 6/677,176 6/677,200 6/677,224 6/677,248 6/677,272 7/677,288 0/677,288 0/677,288 0/677,288 0/677,288 0/677,288 0/677,288 0/677,288 0/677,288 0/677,288 0/677,288"),
            new Case("land_fly_repress", "M7", 677, 288, false, 3, "U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U - - U U U U U U U U",
                "5/677,288 5/677,264 5/677,242 5/677,221 5/677,201 5/677,183 5/677,167 5/677,152 5/677,138 5/677,126 5/677,116 5/677,107 5/677,99 5/677,93 5/677,89 5/677,86 6/677,84 6/677,85 6/677,89 6/677,96 6/677,106 6/677,119 6/677,135 6/677,154 6/677,176 6/677,200 6/677,224 6/677,248 6/677,272 7/677,288 0/677,288 0/677,288 1/677,288 1/677,275 1/677,262 1/677,249 1/677,236 1/677,223 1/677,210 1/677,197"),
            new Case("c_fall_l3_up", "M7", 1220, 96, false, -1, "R R R R - - - - U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U",
                "1/1220,96 1/1233,96 1/1246,96 6/1246,96 6/1246,97 6/1246,101 6/1246,108 6/1246,118 6/1246,131 6/1246,147 6/1246,166 6/1246,188 6/1246,212 6/1246,236 7/1246,240 0/1246,240 5/1246,240 5/1246,216 5/1246,194 5/1246,173 5/1246,153 5/1246,135 5/1246,119 5/1246,104 5/1246,90 5/1246,78 5/1246,68 5/1246,59 5/1246,51 5/1246,45 5/1246,41 5/1246,38 6/1246,36 6/1246,37 6/1246,41 6/1246,48 6/1246,58 6/1246,71 6/1246,87 6/1246,106"),
            new Case("c_up_hold_long", "M7", 2600, 576, false, -1, "- U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U",
                "0/2600,576 5/2600,576 5/2600,552 5/2600,530 5/2600,509 5/2600,489 5/2600,471 5/2600,455 5/2600,440 5/2600,426 5/2600,414 5/2600,404 5/2600,395 5/2600,387 5/2600,381 5/2600,377 5/2600,374 6/2600,372 6/2600,373 6/2600,377 6/2600,384 6/2600,394 6/2600,407 6/2600,423 6/2600,442 6/2600,464 6/2600,488 6/2600,512 6/2600,536 6/2600,560 7/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576"),
            new Case("w_hover_l", "M7", 2600, 576, true, -1, "U U - L L L L L L",
                "1/2600,576 1/2600,563 0/2600,563 1/2600,563 1/2587,563 1/2574,563 1/2561,563 1/2548,563 1/2535,563"),
            new Case("w_hover_in_floor_r", "M1", 950, 960, true, -1, "U U - R R R R R R R R R R R R R R",
                "1/950,960 1/950,947 0/950,947 1/950,947 1/963,947 1/976,947 1/989,947 1/1002,947 1/1015,947 1/1028,947 1/1041,947 1/1054,947 1/1067,947 1/1080,947 1/1093,947 1/1106,947 1/1119,947"),
            new Case("w_hover_over_slope_l", "M1", 731, 384, true, -1, "U U U U - L L L L L L L L L L L L L L L L",
                "1/731,384 1/731,371 1/731,358 1/731,345 0/731,345 1/731,345 1/718,345 1/705,345 1/692,345 1/679,345 1/666,345 1/653,345 1/640,345 1/627,345 1/614,345 1/601,345 1/588,345 1/575,345 1/562,345 1/549,345 1/536,345"),
            new Case("c_fly_up_stop", "M7", 2600, 576, true, -1, "- U U U U U - - - - - - - -",
                "0/2600,576 1/2600,576 1/2600,563 1/2600,550 1/2600,537 1/2600,524 0/2600,524 0/2600,524 0/2600,524 0/2600,524 0/2600,524 0/2600,524 0/2600,524 0/2600,524"),
            new Case("c_fly_lr", "M7", 2600, 576, true, -1, "U U U L L L L R R R R - - -",
                "1/2600,576 1/2600,563 1/2600,550 1/2600,550 1/2587,550 1/2574,550 1/2561,550 1/2561,550 1/2574,550 1/2587,550 1/2600,550 0/2600,550 0/2600,550 0/2600,550"),
            // Bản đo giữ xuống 11 tick sau khi đáp (game gốc đứng yên), cắt còn 7. Dưới 576 cột này M7 còn nền: remake đang bay giữ chỉ
            // xuống chạm nền thì xuyên (#cánh-xuyên-nền, project đặt 06/12), nên ca chạy với khối 576 là nền đáy (BottomFloor); khi đó
            // đứng trên nền giữ xuống cũng không xuyên.
            new Case("c_fly_down_land", "M7", 2600, 576, true, -1, "U U U U D D D D D D D D D D",
                "1/2600,576 1/2600,563 1/2600,550 1/2600,537 1/2600,550 1/2600,563 1/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576", true),
            // Chéo xuống chạm nền: game gốc đáp, remake xuyên khi dưới còn nền (#cánh-chéo-xuyên-nền, người dùng 09/12), nên ca chạy với
            // khối 576 ở cột đáp (2470) là nền đáy.
            new Case("c_fly_ul_dl", "M7", 2600, 576, true, -1, "UL UL UL UL UL UL DL DL DL DL DL DL - - - -",
                "1/2600,576 1/2587,563 1/2574,550 1/2561,537 1/2548,524 1/2535,511 1/2522,524 1/2509,537 1/2496,550 1/2483,563 1/2470,576 0/2470,576 0/2470,576 0/2470,576 0/2470,576 0/2470,576",
                true, landLeft: 2470),
            new Case("c_fly_land_tap", "M7", 2600, 576, false, 6, "U - - - - - - - - - - - - - - - - - - - - - - - - - - - - - U - - - - - - - - -",
                "5/2600,576 5/2600,552 5/2600,530 5/2600,509 5/2600,489 5/2600,471 5/2600,455 5/2600,440 5/2600,426 5/2600,414 5/2600,404 5/2600,395 5/2600,387 5/2600,381 5/2600,377 5/2600,374 6/2600,372 6/2600,373 6/2600,377 6/2600,384 6/2600,394 6/2600,407 6/2600,423 6/2600,442 6/2600,464 6/2600,488 6/2600,512 6/2600,536 6/2600,560 7/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576"),
            new Case("d_jump_repress_hold", "M7", 3000, 576, false, -1, "U - - - - - - - U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U",
                "5/3000,576 5/3000,552 5/3000,530 5/3000,509 5/3000,489 5/3000,471 5/3000,455 5/3000,440 5/3000,426 5/3000,414 5/3000,404 5/3000,395 5/3000,387 5/3000,381 5/3000,377 5/3000,374 6/3000,372 6/3000,373 6/3000,377 6/3000,384 6/3000,394 6/3000,407 6/3000,423 7/3000,432 0/3000,432 5/3000,432 5/3000,408 5/3000,386 5/3000,365 5/3000,345 5/3000,327 5/3000,311 5/3000,296 5/3000,282 5/3000,270 5/3000,260 5/3000,251 5/3000,243 5/3000,237 5/3000,233 5/3000,230 6/3000,228 6/3000,229 6/3000,233 6/3000,240 6/3000,250 6/3000,263 6/3000,279 6/3000,298 6/3000,320"),
            new Case("d_jump_repress_late", "M7", 3000, 576, false, -1, "U - - - - - - - - - - - - - U U U U U U U U U U U U U U U U U U U U U U U U U U - - - - - - - - - -",
                "5/3000,576 5/3000,552 5/3000,530 5/3000,509 5/3000,489 5/3000,471 5/3000,455 5/3000,440 5/3000,426 5/3000,414 5/3000,404 5/3000,395 5/3000,387 5/3000,381 5/3000,377 5/3000,374 6/3000,372 6/3000,373 6/3000,377 6/3000,384 6/3000,394 6/3000,407 6/3000,423 7/3000,432 0/3000,432 5/3000,432 5/3000,408 5/3000,386 5/3000,365 5/3000,345 5/3000,327 5/3000,311 5/3000,296 5/3000,282 5/3000,270 5/3000,260 5/3000,251 5/3000,243 5/3000,237 5/3000,233 5/3000,230 6/3000,228 6/3000,229 6/3000,233 6/3000,240 6/3000,250 6/3000,263 6/3000,279 6/3000,298 6/3000,320"),
            new Case("d_fall_up_rel_land", "M7", 1220, 96, false, -1, "R R R R - - - - U U U U U U U - - - - - - - - - - - - - - - - - - - - - - - - -",
                "1/1220,96 1/1233,96 1/1246,96 6/1246,96 6/1246,97 6/1246,101 6/1246,108 6/1246,118 6/1246,131 6/1246,147 6/1246,166 6/1246,188 6/1246,212 6/1246,236 7/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240 0/1246,240"),
            new Case("d_fall_up_hold_r", "M7", 1220, 96, false, -1, "R R R R - - - - U U U U U U U U U U U U UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR",
                "1/1220,96 1/1233,96 1/1246,96 6/1246,96 6/1246,97 6/1246,101 6/1246,108 6/1246,118 6/1246,131 6/1246,147 6/1246,166 6/1246,188 6/1246,212 6/1246,236 7/1246,240 0/1246,240 5/1246,240 5/1246,216 5/1246,194 5/1246,173 5/1259,153 5/1272,135 5/1285,119 5/1298,104 5/1311,90 5/1324,78 5/1337,68 5/1350,59 5/1363,51 5/1376,45 5/1389,41 5/1402,38 6/1402,36 6/1415,37 6/1428,41 6/1441,48 6/1454,58 6/1467,71 6/1480,87 6/1493,106"),
            new Case("d_fly_tap_u", "M7", 2600, 576, true, -1, "- U - - - - - -",
                "0/2600,576 1/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576"),
            new Case("d_fly_u2_rel", "M7", 2600, 576, true, -1, "- U U - - - - -",
                "0/2600,576 1/2600,576 1/2600,563 0/2600,563 0/2600,563 0/2600,563 0/2600,563 0/2600,563"),
            new Case("d_fly_ur_rel_all", "M7", 2600, 576, true, -1, "- UR UR UR UR - - - - -",
                "0/2600,576 1/2600,576 1/2613,563 1/2626,550 1/2639,537 0/2639,537 0/2639,537 0/2639,537 0/2639,537 0/2639,537"),
            new Case("d_fly_u_then_r", "M7", 2600, 576, true, -1, "R U U U R R R R R - - -",
                "1/2600,576 1/2600,563 1/2600,550 1/2600,537 1/2600,537 1/2613,537 1/2626,537 1/2639,537 1/2652,537 0/2652,537 0/2652,537 0/2652,537"),
            new Case("d_nofly_u_hold_flip", "M7", 2600, 576, false, 35, "- U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U U",
                "0/2600,576 5/2600,576 5/2600,552 5/2600,530 5/2600,509 5/2600,489 5/2600,471 5/2600,455 5/2600,440 5/2600,426 5/2600,414 5/2600,404 5/2600,395 5/2600,387 5/2600,381 5/2600,377 5/2600,374 6/2600,372 6/2600,373 6/2600,377 6/2600,384 6/2600,394 6/2600,407 6/2600,423 6/2600,442 6/2600,464 6/2600,488 6/2600,512 6/2600,536 6/2600,560 7/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576"),
            new Case("e_fall_up_hold_run", "M7", 1220, 96, false, -1, "R R R R R R R R UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR",
                "1/1220,96 1/1233,96 1/1246,96 6/1246,96 6/1259,97 6/1272,101 6/1285,108 6/1298,118 6/1311,131 6/1324,147 6/1337,166 6/1350,188 6/1363,212 6/1376,236 7/1376,240 1/1376,240 5/1376,240 5/1389,216 5/1402,194 5/1415,173 5/1428,153 5/1441,135 5/1454,119 5/1467,104 5/1480,90 5/1493,78 5/1506,68 5/1519,59 5/1532,51 5/1545,45"),
            new Case("e_jump_repress_run", "M7", 2600, 576, false, -1, "UR R R R R R R R R R UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR UR",
                "5/2600,576 5/2600,552 5/2613,530 5/2626,509 5/2639,489 5/2652,471 5/2665,455 5/2678,440 5/2691,426 5/2704,414 5/2717,404 5/2730,395 5/2743,387 5/2756,381 5/2769,377 5/2782,374 6/2782,372 6/2795,373 6/2808,377 6/2821,384 6/2834,394 6/2847,407 6/2860,423 6/2873,442 6/2873,464 6/2886,488 6/2899,512 6/2912,536 6/2925,560 7/2925,576 1/2925,576 5/2925,576 5/2938,552 5/2951,530"),
            // r_fly_j_then_d, p_jd_then_u: bay xuống chạm lại nền 576, như c_fly_down_land (BottomFloor).
            new Case("r_fly_j_then_d", "M7", 2600, 576, true, -1, "- J J J J JD JD JD JD JD J J J J",
                "0/2600,576 1/2600,576 1/2600,563 1/2600,550 1/2600,537 1/2600,550 1/2600,563 1/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576", true),
            new Case("r_fly_d_then_j", "M7", 2600, 576, true, -1, "- D D DJ DJ DJ DJ DJ DJ D D D D D",
                "0/2600,576 0/2600,576 0/2600,576 1/2600,576 1/2600,563 1/2600,550 1/2600,537 1/2600,524 1/2600,511 0/2600,511 0/2600,511 0/2600,511 0/2600,511 0/2600,511"),
            new Case("r_fly_jd_hover", "M7", 2600, 576, true, -1, "- J J J J J JD JD JD J J J - - - -",
                "0/2600,576 1/2600,576 1/2600,563 1/2600,550 1/2600,537 1/2600,524 1/2600,537 1/2600,550 1/2600,563 0/2600,563 0/2600,563 0/2600,563 0/2600,563 0/2600,563 0/2600,563 0/2600,563"),
            // Chéo xuống chạm nền 576 ở cột 2665, như c_fly_ul_dl (BottomFloor ở cột đáp).
            new Case("r_fly_j_d_r", "M7", 2600, 576, true, -1, "- J J JR JR JDR JDR JDR JDR JR JR JR JR JR JR JR",
                "0/2600,576 1/2600,576 1/2600,563 1/2613,550 1/2626,537 1/2639,550 1/2652,563 1/2665,576 0/2665,576 1/2665,576 1/2678,576 1/2691,576 1/2704,576 1/2717,576 1/2730,576 1/2743,576",
                true, landLeft: 2665),
            new Case("r_walk_j_air_d", "M7", 3000, 576, false, -1, "J - - - - - - - - - - - - - J J JD JD JD JD JD JD JD JD JD JD JD JD JD JD JD JD JD JD - - - - - -",
                "5/3000,576 5/3000,552 5/3000,530 5/3000,509 5/3000,489 5/3000,471 5/3000,455 5/3000,440 5/3000,426 5/3000,414 5/3000,404 5/3000,395 5/3000,387 5/3000,381 5/3000,377 5/3000,374 6/3000,372 6/3000,373 6/3000,377 6/3000,384 6/3000,394 6/3000,407 6/3000,423 7/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432"),
            new Case("r_two99_fly", "M7", 2600, 576, true, -1, "- J J JU JU J J J J J J J",
                "0/2600,576 1/2600,576 1/2600,563 1/2600,550 1/2600,537 0/2600,537 0/2600,537 0/2600,537 0/2600,537 0/2600,537 0/2600,537 0/2600,537"),
            new Case("r_two99_land", "M7", 3000, 576, false, -1, "J - - - - - - - - - - - - - J J JU JU J J J J J J J J J J J J J J J J J J J J J J",
                "5/3000,576 5/3000,552 5/3000,530 5/3000,509 5/3000,489 5/3000,471 5/3000,455 5/3000,440 5/3000,426 5/3000,414 5/3000,404 5/3000,395 5/3000,387 5/3000,381 5/3000,377 5/3000,374 6/3000,372 6/3000,373 6/3000,377 6/3000,384 6/3000,394 6/3000,407 6/3000,423 7/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432 0/3000,432"),
            new Case("r_lad_walk_in_up", "M7", 2350, 576, false, -1, "R R RU RU RU RU RU RU U U U U U U U U U U U U U U U U",
                "1/2350,576 1/2363,576 5/2363,576 5/2376,552 5/2389,530 6/2402,509 6/2415,510 6/2428,514 6/2428,521 6/2428,531 6/2428,544 6/2428,560 7/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576"),
            new Case("r_bump_tap_r", "M7", 2350, 576, false, -1, "R R RU R R R R R - - - - - - - - - - - - - - - -",
                "1/2350,576 1/2363,576 5/2363,576 5/2376,552 5/2389,530 6/2402,509 6/2415,510 6/2428,514 6/2428,521 6/2428,531 6/2428,544 6/2428,560 7/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576"),
            new Case("r_bump_hold_r", "M7", 2350, 576, false, -1, "R R RU RU RU R R R - - - - - - - - - - - - - - - -",
                "1/2350,576 1/2363,576 5/2363,576 5/2376,552 5/2389,530 6/2402,509 6/2415,510 6/2428,514 6/2428,521 6/2428,531 6/2428,544 6/2428,560 7/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576 0/2428,576"),
            new Case("p_turn_up_hold", "M7", 2600, 576, false, -1, "R R R R R UL UL UL UL UL UL UL UL UL",
                "1/2600,576 1/2613,576 1/2626,576 1/2639,576 1/2652,576 1/2652,576 1/2639,576 1/2626,576 1/2613,576 1/2600,576 1/2587,576 1/2574,576 1/2561,576 1/2548,576"),
            new Case("p_release_up_hold", "M7", 600, 288, false, -1, "R R R U U U U U U U",
                "1/600,288 1/613,288 1/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288 0/626,288"),
            new Case("p_edge_up_hold", "M7", 1193, 96, false, -1, "R R R R R RU RU RU RU RU RU RU RU RU",
                "1/1193,96 1/1206,96 1/1219,96 1/1232,96 1/1245,96 6/1245,96 6/1258,97 6/1271,101 6/1284,108 6/1297,118 6/1310,131 6/1323,147 6/1336,166 6/1349,188"),
            new Case("p_run_grab", "M7", 2380, 576, false, -1, "R R R RU",
                "1/2380,576 1/2393,576 1/2406,576 0/2411,576"),
            new Case("p_run_rel_grab", "M7", 2380, 576, false, -1, "R R R U",
                "1/2380,576 1/2393,576 1/2406,576 0/2411,576"),
            new Case("p_run_turn_grab", "M7", 2380, 576, false, -1, "R R R LU",
                "1/2380,576 1/2393,576 1/2406,576 0/2411,576"),
            new Case("p_jd_then_u", "M7", 2600, 576, true, -1, "- J J JD JD JD JDU JDU JDU JDU JU JU JU JU",
                "0/2600,576 1/2600,576 1/2600,563 1/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576 0/2600,576", true),
            new Case("p_u_then_j_rel_u", "M7", 2600, 576, true, -1, "- U U UJ UJ UJ J J J J J J",
                "0/2600,576 1/2600,576 1/2600,563 1/2600,550 1/2600,537 1/2600,524 0/2600,524 0/2600,524 0/2600,524 0/2600,524 0/2600,524 0/2600,524"),
            new Case("p_jump_j_hold_run", "M7", 2600, 576, false, -1, "R R RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ RJ",
                "1/2600,576 1/2613,576 5/2613,576 5/2626,552 5/2639,530 5/2652,509 5/2665,489 5/2678,471 5/2691,455 5/2704,440 5/2717,426 5/2730,414 5/2743,404 5/2756,395 5/2769,387 5/2782,381 5/2795,377 5/2808,374 6/2808,372 6/2821,373 6/2834,377 6/2847,384 6/2860,394 6/2873,407 6/2886,423 7/2886,432 1/2886,432 1/2899,432 1/2912,432 1/2925,432 1/2938,432 1/2951,432 1/2964,432 1/2977,432 1/2990,432 1/3003,432 1/3016,432 1/3029,432 1/3042,432 1/3055,432"),
        };

        static string Run(Case c, MapLayout layout)
        {
            var b = PlatformBody.Spawn(layout, c.Left + PhysicsSpec.Width / 2, c.Top + PhysicsSpec.Height, MoveState.Stand);
            b.SetLevel(33);
            b.Flying = c.Wings;
            var feed = new KeyFeed { Down = code => { b.KeyDown(code); return false; }, Up = b.KeyUp };
            var seq = new List<string>();
            foreach (string k in c.Keys.Split(' '))
            {
                if (seq.Count == c.WingsAt) b.Flying = true;
                feed.Stick((k.Contains("U") ? StickSpec.Up : 0) | (k.Contains("D") ? StickSpec.Down : 0) | (k.Contains("L") ? StickSpec.Left : 0) | (k.Contains("R") ? StickSpec.Right : 0));
                feed.Jump(k.Contains("J"));
                b.Step();
                seq.Add($"{(int)b.State}/{b.X - PhysicsSpec.Width / 2}/{b.Y - PhysicsSpec.Height}");
            }
            return string.Join(" ", seq);
        }

        [Test]
        public void Hero_ticks_match_the_native_key_path_tick_by_tick()
        {
            foreach (Case c in Native)
            {
                string want = string.Join(" ", (c.Remake ?? c.Native).Split(' ').Select(t => t.Replace(',', '/')));
                MapLayout layout = Map(c.MapCode);
                Assert.AreEqual(want, Run(c, c.BottomFloor ? WithoutFloorBelow(layout, c) : layout), "native " + c.Name + " (sqcf.a 0x8da148 qua phím 0x938f14 / 0x93d550; remake qua KeyFeed + KeyDown/KeyUp + Step như WorldScreen)");
            }
        }

        [Test]
        public void Up_released_before_the_tick_clears_the_flag_but_keeps_the_buffer()
        {
            MapLayout layout = Map("M7");
            var fly = PlatformBody.Spawn(layout, 2600 + PhysicsSpec.Width / 2, 576 + PhysicsSpec.Height, MoveState.Stand);
            fly.SetLevel(33);
            fly.Flying = true;
            fly.KeyDown(AttackSpec.Key.Up);
            fly.KeyUp(AttackSpec.Key.Up);
            fly.Step();
            Assert.AreEqual((MoveState.Stand, 576f), (fly.State, fly.Y - PhysicsSpec.Height), "nhả 0x93e2ac xoá e[0] trước tick: không bay");
            var walk = PlatformBody.Spawn(layout, 2600 + PhysicsSpec.Width / 2, 576 + PhysicsSpec.Height, MoveState.Stand);
            walk.SetLevel(33);
            walk.KeyDown(AttackSpec.Key.Up);
            walk.KeyUp(AttackSpec.Key.Up);
            walk.Step();
            Assert.AreEqual(MoveState.Jump, walk.State, "đệm sqcf.l (sqmi.a 0x93cdbc) vẫn còn: đứng thì nhảy (sqmi.b 0x9430f0)");
        }

        static MapLayout Floor(int rows = 8, int cols = 20, int ground = 6)
        {
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[ground * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static int LandingTick(MapLayout l)
        {
            var probe = new PlatformBody(l, 100, 48);
            for (int i = 1; i < 200; i++)
            {
                probe.Step(0, false);
                if (probe.State == MoveState.Land || probe.State == MoveState.Stand) return i;
            }
            return -1;
        }

        static PlatformBody FallPressingAfter(MapLayout l, int ticksBeforePress, int total)
        {
            var b = new PlatformBody(l, 100, 48);
            for (int i = 0; i < ticksBeforePress; i++) b.Step(0, false);
            for (int i = ticksBeforePress; i < total; i++)
            {
                b.Step(0, i == ticksBeforePress);
                if (b.State == MoveState.Jump) break;
            }
            return b;
        }

        [Test]
        public void Jump_buffer_lasts_six_ticks_from_the_press_released_or_not()
        {
            MapLayout l = Floor();
            int land = LandingTick(l);
            Assume.That(land > 8);
            Assert.AreEqual(MoveState.Jump, FallPressingAfter(l, land - 3, land + 4).State, "fix789c buffer_land27: bấm 2 tick trước tick chạm đất, nhảy ở tick thứ 2 sau chạm đất (7 → 0 → 5)");
            Assert.AreNotEqual(MoveState.Jump, FallPressingAfter(l, land - 4, land + 4).State, "fix789c buffer_land: bấm 3 tick trước, đệm hết đúng tick đứng (trạng thái 7 không nhảy)");

            var held = new PlatformBody(l, 100, 48);
            int jumpedAt = -1;
            for (int step = 1; step <= land + 6 && jumpedAt < 0; step++)
            {
                held.Update(PhysicsSpec.Tick + 0.0001f, 0, -1, step == 1, true);
                if (step == land + 1) Assert.AreEqual((MoveState.Stand, 0), (held.State, held.JumpBuffer), "đệm đã hết khi chạm đất");
                if (held.State == MoveState.Jump) jumpedAt = step;
            }
            Assert.AreEqual(land + 2, jumpedAt, "c_fall_l3_up: lên nhấn lúc rơi, giữ tới chạm đất: 7 → 0 → 5, nhảy nhờ e[0] (0x8dcf98), không nhờ đệm");

            var tap = new PlatformBody(l, 100, 6 * 48);
            tap.Update(1 / 60f, 0, 0, true, false);
            tap.Update(1 / 60f, 0, 0, false, false);
            Assert.AreEqual(6, tap.JumpBuffer, "chưa tới tick");
            tap.Update(1 / 60f, 0, 0, false, false);
            Assert.AreEqual((MoveState.Jump, 0), (tap.State, tap.JumpBuffer), "nhảy xong xoá đệm");

            var slash = new PlatformBody(l, 100, 6 * 48);
            slash.PressJump();
            Assert.IsTrue(slash.StartAttack());
            Assert.AreEqual(0, slash.JumpBuffer, "sqcf.b() xoá cả hai đệm");
        }

        [Test]
        public void Run_speed_and_jump_come_from_the_level_like_sqlp_b_and_e()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            var expect = new Dictionary<int, (int run, int jump)>
            {
                { -5, (10, 14) }, { 0, (10, 14) }, { 9, (10, 14) }, { 10, (12, 15) }, { 19, (12, 15) }, { 20, (13, 16) }, { 155, (13, 16) },
            };
            foreach (KeyValuePair<int, (int run, int jump)> e in expect)
            {
                b.SetLevel(e.Key);
                Assert.AreEqual(e.Value, (b.RunSpeed, b.JumpStrength), "cấp " + e.Key);
            }
        }

        [Test]
        public void Wings_turn_on_flying_and_the_level_sets_the_speed()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            b.Apply(new CharacterRecord { level = 5, wing = 130000 });
            Assert.IsTrue(b.Flying, "sqcc.ak: đang mặc món loại 4");
            Assert.AreEqual(10, b.RunSpeed);
            b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Run, 6 * 48f), (b.State, b.Y), "bay: trạng thái 1, tick đầu chỉ đổi trạng thái (fix789c fly_stand)");
            b.Step(0, -1, false);
            Assert.AreEqual(6 * 48 - 10f, b.Y, "lên bằng tốc độ chạy");
            b.Apply(new CharacterRecord { level = 30 });
            Assert.IsFalse(b.Flying);
            Assert.IsFalse(PlatformBody.Flies(null));
        }

        [Test]
        public void Jump_button_flies_up_like_the_up_key()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48) { Flying = true };
            var feed = new KeyFeed { Down = code => { b.KeyDown(code); return false; }, Up = b.KeyUp };
            feed.Jump(true);
            b.Step();
            Assert.AreEqual((MoveState.Run, 6 * 48f), (b.State, b.Y), "tick bắt đầu bay không đi (fix789c fly_stand)");
            b.Step();
            b.Step();
            Assert.AreEqual(6 * 48 - 2 * b.RunSpeed, b.Y, "nút nhảy = phím 99 (sqla.a(IZ)I 0x10c5d20): e[0] như phím lên");
            feed.Stick(StickSpec.Down);
            b.Step();
            Assert.AreEqual(6 * 48 - b.RunSpeed, b.Y, "r_fly_j_then_d: nhấn 98 xoá e[0] (0x93c3b0), bay xuống dù nút nhảy còn giữ");
            feed.Stick(0);
            b.Step();
            b.Step();
            Assert.AreEqual((MoveState.Stand, 6 * 48f - b.RunSpeed), (b.State, b.Y), "nhả 98: e[] = 0, đứng giữa trời, không bay lên lại");
            feed.Jump(false);
            feed.Stick(StickSpec.Down);
            b.Step();
            feed.Jump(true);
            b.Step();
            Assert.AreEqual(6 * 48f - 2 * b.RunSpeed, b.Y, "r_fly_d_then_j: nhấn 99 xoá e[1] (0x93c470), bay lên dù cần còn giữ xuống");
        }

        [Test]
        public void A_stall_does_not_skip_the_slash()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            Assert.IsTrue(b.StartAttack());
            long before = b.Steps;
            b.Update(1f, 0, false);
            Assert.AreEqual(2, b.Steps - before);
            Assert.AreEqual((MoveState.Attack, 2), (b.State, b.AttackElapsed), "vẫn còn 7 tick chém");
        }

        [Test]
        public void Slash_in_the_air_or_while_landing_is_buffered_for_six_ticks()
        {
            var probe = new PlatformBody(Floor(), 100, 6 * 48 - 40);
            int land = 0;
            while (probe.State != MoveState.Land && land++ < 20) probe.Step(0, false);

            var b = new PlatformBody(Floor(), 100, 6 * 48 - 40);
            for (int t = 0; t < land - 3; t++) b.Step(0, false);
            Assert.AreEqual(MoveState.Fall, b.State);
            Assert.IsFalse(b.StartAttack(), "trên không: sqcf.m.a(), không chém ngay");
            Assert.AreEqual(PhysicsSpec.Buffer.AttackTicks, b.AttackBuffer);
            for (int t = 0; t < 3; t++) b.Step(0, false);
            Assert.AreEqual(MoveState.Land, b.State);
            b.Step(0, false);
            Assert.AreEqual(MoveState.Stand, b.State, "tick bắt đầu ở 7 không chém: m.b() 0x8daf14 chỉ chém khi tick bắt đầu ở 0/1, 7 → 0 ở 0x8ddcc0");
            b.Step(0, false);
            Assert.AreEqual((MoveState.Attack, 0), (b.State, b.AttackElapsed), "tick sau mới chém đệm (a14 0x9424b0), như native batk 21: chạm đất t23, chém t25");

            var early = new PlatformBody(Floor(), 100, 6 * 48 - 40);
            for (int t = 0; t < land - 4; t++) early.Step(0, false);
            early.StartAttack();
            for (int t = 0; t < 6; t++) early.Step(0, false);
            Assert.AreEqual(MoveState.Stand, early.State, "native batk 20: bấm sớm thêm một tick thì đệm hết đúng tick về đứng, không chém");

            var onLand = new PlatformBody(Floor(), 100, 6 * 48 - 40);
            for (int t = 0; t < land; t++) onLand.Step(0, false);
            Assert.AreEqual(MoveState.Land, onLand.State);
            Assert.IsFalse(onLand.StartAttack(), "tick chạm đất (7): không chém ngay");
            onLand.Step(0, false);
            Assert.AreEqual(MoveState.Stand, onLand.State);
            onLand.Step(0, false);
            Assert.AreEqual(MoveState.Attack, onLand.State);
        }

        [Test]
        public void Buffered_slash_expires_after_five_ticks()
        {
            var b = new PlatformBody(Floor(8, 20, 7), 100, 48);
            b.StartAttack();
            for (int i = 0; i < 5; i++) b.Step(0, false);
            Assert.AreEqual(1, b.AttackBuffer, "c() rồi b(): tick 1…5 còn hiệu lực");
            b.Step(0, false);
            Assert.AreEqual(0, b.AttackBuffer);
            Assert.AreNotEqual(MoveState.Attack, b.State);
        }

        [Test]
        public void Slash_pressed_during_a_slash_follows_right_after_it()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            Assert.IsTrue(b.StartAttack());
            for (int i = 0; i < 5; i++) b.Step(0, false);
            Assert.IsFalse(b.StartAttack());
            for (int i = 0; i < 3; i++) b.Step(0, false);
            Assert.AreEqual((MoveState.Attack, 8), (b.State, b.AttackElapsed));
            b.Step(0, false);
            Assert.AreEqual((MoveState.Attack, 0), (b.State, b.AttackElapsed), "tick hết chém: sqlp.a_ f(0) rồi sqcf.m.b() chém tiếp");
        }

        [Test]
        public void After_the_slash_ends_the_same_tick_turns_to_run_and_moves_next_tick()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48);
            b.StartAttack();
            for (int i = 0; i < 8; i++) b.Step(1, false);
            Assert.AreEqual(100f, b.X);
            b.Step(1, false);
            Assert.AreEqual((MoveState.Run, 100f), (b.State, b.X), "sqlp.a_ trước (4 → 0), vật lý sau: đứng + hướng → chạy, tick đó chưa đi (fix789c run_start_stop)");
            b.Step(1, false);
            Assert.AreEqual(100f + b.RunSpeed, b.X);
        }

        [Test]
        public void Flying_hero_can_slash()
        {
            var b = new PlatformBody(Floor(), 100, 6 * 48) { Flying = true };
            b.Step(0, -1, false);
            b.Step(0, -1, false);
            Assert.AreEqual(MoveState.Run, b.State);
            Assert.IsTrue(b.StartAttack(), "nhánh FIRE chỉ xét trạng thái 0/1");
        }

        [Test]
        public void Release_keys_clears_the_hero_flags_and_the_key_table()
        {
            var layout = new MapLayout { rows = 4, cols = 4, tiles = new byte[16], types = new byte[16], extra = new byte[16] };
            var body = new PlatformBody(layout, 100, 100);
            int cleared = 0;
            body.KeyTableCleared = () => cleared++;
            body.KeyDown(AttackSpec.Key.Up);
            body.KeyDown(AttackSpec.Key.Right);
            Assert.AreEqual((true, true), (body.KeyFlag(AttackSpec.Key.Up), body.KeyFlag(AttackSpec.Key.Right)));
            body.ReleaseKeys();
            Assert.AreEqual((false, false, 0, 1), (body.KeyFlag(AttackSpec.Key.Up), body.KeyFlag(AttackSpec.Key.Right), body.JumpBuffer, cleared),
                "sqlf.v 0x1150828: sqcf.b() rồi sqfr.d()");
        }

        [Test]
        public void Flying_comes_from_any_worn_type_4_item()
        {
            Assert.IsTrue(PlatformBody.Flies(new CharacterRecord { flies = true }), "món loại 4 dù hình cánh = 0");
            Assert.IsFalse(PlatformBody.Flies(new CharacterRecord()));
        }

        public class LadderExitsAndHeldKeys
        {
            static string MapsDir() =>
                Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

            static MapLayout Map(string code)
            {
                string f = System.IO.Path.Combine(MapsDir(), code + ".bin");
                if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
                return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
            }

            sealed class Rig
            {
                public PlatformBody Body;
                public KeyFeed Feed;
                public readonly List<string> Sent = new List<string>();
                public int Cleared;
                public readonly List<(int state, float x, float y)> Ticks = new List<(int, float, float)>();
                public readonly List<string> Flags = new List<string>();
            }

            static Rig Make(string map, int left, int top, MoveState state = MoveState.Stand)
            {
                var r = new Rig();
                var b = PlatformBody.Spawn(Map(map), left + PhysicsSpec.Width / 2, top + PhysicsSpec.Height, state);
                b.SetLevel(33);
                r.Body = b;
                r.Feed = new KeyFeed
                {
                    Down = code => { r.Sent.Add("+" + code); b.KeyDown(code); return false; },
                    Up = code => { r.Sent.Add("-" + code); b.KeyUp(code); },
                };
                b.KeyTableCleared = () => { r.Cleared++; r.Feed.Clear(); };
                return r;
            }

            static int Bits(string k) =>
                (k.Contains("U") ? StickSpec.Up : 0) | (k.Contains("D") ? StickSpec.Down : 0) | (k.Contains("L") ? StickSpec.Left : 0) | (k.Contains("R") ? StickSpec.Right : 0);

            static Rig Run(Rig r, IEnumerable<string> keys)
            {
                foreach (string k in keys)
                {
                    r.Feed.Stick(Bits(k));
                    r.Feed.Jump(k.Contains("J"));
                    if (k.Contains("A")) r.Body.StartAttack();
                    r.Body.Step();
                    r.Ticks.Add(((int)r.Body.State, r.Body.X - PhysicsSpec.Width / 2, r.Body.Y - PhysicsSpec.Height));
                    r.Flags.Add(string.Concat(new[] { 99, 98, 97, 96 }.Select(c => r.Body.KeyFlag(c) ? "1" : "0")));
                }
                return r;
            }

            static IEnumerable<string> Keys(int n, Func<int, string> f) => Enumerable.Range(0, n).Select(f);

            static int[] Shape(Rig r) => r.Ticks.Select(t => t.state).Where((s, i) => i == 0 || r.Ticks[i - 1].state != s).ToArray();

            static (int, float, float) At(Rig r, int t) => r.Ticks[t];

            static IEnumerable<string> AirAttack(int at, int rightFrom) =>
                Keys(26, t => (t == 0 ? "U" : "") + (t >= rightFrom ? "R" : "") + (t == at ? "A" : ""));

            static string Trace(Rig r, int from = 0) => string.Join(" ", r.Ticks.Skip(from).Select(t => $"{t.state}/{t.x},{t.y}"));

            [Test]
            public void Ladder_top_exit_clears_the_flags_both_buffers_and_the_key_table()
            {
                Rig r = Run(Make("M7", 2411, 576), Keys(45, t => t >= 1 ? "U" : ""));
                CollectionAssert.AreEqual(new[] { 0, 8, 2, 3, 0 }, Shape(r), "native d_lad_top_u_hold 0-8-2-3-0: giữ lên vẫn đứng ở đỉnh (sqcf.b() 0x8ed47c, sqfr.d() 0x8eecc8)");
                int exit = Enumerable.Range(1, r.Ticks.Count - 1).First(t => r.Ticks[t - 1].state == (int)MoveState.LeaveLadder && r.Ticks[t].state == 0);
                for (int t = exit; t < r.Ticks.Count; t++) Assert.AreEqual((0, 2411f, 240f), At(r, t), "t" + t);
                Assert.AreEqual(("0000", 0, 0, 1), (r.Flags[exit], r.Body.JumpBuffer, r.Body.AttackBuffer, r.Cleared), "e[] = 0, sqmi.clear 0x9403f0 / 0x9406e4, sqfr.d() một lần");
                int sent = r.Sent.Count;
                r.Feed.Stick(0);
                Assert.AreEqual(sent, r.Sent.Count, "nhả sau lần xoá bảng bị bỏ: sqla.f đọc d[99] = 0 < 2");
            }

            [Test]
            public void Jump_button_after_the_top_exit_is_taken_as_a_new_press()
            {
                Rig r = Run(Make("M7", 2411, 576), Keys(50, t => (t >= 1 ? "U" : "") + (t >= 36 && t < 38 ? "J" : "")));
                float[] rise = { 240, 216, 194, 173, 153, 135, 119, 104, 90, 78, 68, 59, 51, 45 };
                for (int t = 32; t < 36; t++) Assert.AreEqual((0, 2411f, 240f), At(r, t), "native d_lad_top_u_then_j t" + t);
                for (int i = 0; i < rise.Length; i++) Assert.AreEqual((5, 2411f, rise[i]), At(r, 36 + i), "native d_lad_top_u_then_j t" + (36 + i) + ": sqla.e thấy d[99] = 0 nên nút nhảy được nhận");
            }

            [Test]
            public void Ladder_foot_exit_clears_too()
            {
                Rig r = Run(Make("M7", 2411, 240), Keys(40, t => t >= 1 ? "D" : ""));
                CollectionAssert.AreEqual(new[] { 0, 8, 2, 3, 0 }, Shape(r), "native lad_exit_down: 3 → 0 ở chân thang");
                Assert.AreEqual(((0, 2411f, 576f), "0000", 1), (At(r, 39), r.Flags[39], r.Cleared), "native t29: e = 0, sqfr.d[98] = 0 (0x8ed47c, 0x8eecc8)");
                int sent = r.Sent.Count;
                r.Feed.Stick(0);
                Assert.AreEqual(sent, r.Sent.Count);
            }

            [Test]
            public void Step_off_right_clears_up_and_down_and_moves_on_the_first_fall_tick()
            {
                Rig r = Run(Make("M7", 2411, 576), Keys(45, t => t < 1 ? "" : t < 20 ? "U" : "UR"));
                Assert.AreEqual("0001", r.Flags[20], "native t20: e[1] = 0 0x901acc, e[0] = 0 0x9025fc, k = 8");
                for (int t = 20; t < 32; t++) Assert.AreEqual((6, 2427f + 13 * (t - 20)), (At(r, t).Item1, At(r, t).Item2), "native d_lad_top_ur_hold t" + t + " (x +16 rồi +13 mỗi tick)");
                Assert.IsFalse(r.Ticks.Skip(20).Any(t => t.state == (int)MoveState.Jump), "chạm đất còn giữ lên mà không nhảy");
                Assert.AreEqual((1, 2713f, 576f), At(r, 44), "native t44");
            }

            [Test]
            public void Step_off_left_sets_the_left_bit()
            {
                Rig r = Run(Make("M7", 2411, 576), Keys(24, t => t < 1 ? "" : t < 20 ? "U" : "UL"));
                Assert.AreEqual("0010", r.Flags[20], "native t20: e[1] = 0 0x8fedb0, e[0] = 0 0x8ffc18, k = 4");
                float[] x = { 2395, 2382, 2369, 2356 };
                for (int i = 0; i < x.Length; i++) Assert.AreEqual((6, x[i]), (At(r, 20 + i).Item1, At(r, 20 + i).Item2), "native side_ul t" + (20 + i));
            }

            [Test]
            public void Step_off_while_climbing_down_clears_down()
            {
                Rig r = Run(Make("M7", 2411, 240), Keys(18, t => t < 1 ? "" : t < 14 ? "D" : "DR"));
                Assert.AreEqual("0001", r.Flags[14], "native side_dr t14: e[1] = 0 0x901acc");
                float[] x = { 2427, 2440, 2453, 2466 };
                for (int i = 0; i < x.Length; i++) Assert.AreEqual((6, x[i]), (At(r, 14 + i).Item1, At(r, 14 + i).Item2), "native side_dr t" + (14 + i));
            }

            [Test]
            public void Buffered_attack_starts_on_the_tick_after_land_ends()
            {
                Rig r = Run(Make("M7", 3000, 576), AirAttack(21, 99));
                Assert.AreEqual((7, 0, 4), (At(r, 23).Item1, At(r, 24).Item1, At(r, 25).Item1), "native batk 21: chạm đất t23, đứng t24 (0x8ddcc0), chém t25 (m.b() 0x8daf14 → a14 0x9424b0)");

                r = Run(Make("M7", 3000, 576), AirAttack(20, 99));
                Assert.AreEqual((7, 0, 0), (At(r, 23).Item1, At(r, 24).Item1, At(r, 25).Item1), "native batk 20: đệm hết ở t25, không chém");

                r = Run(Make("M7", 3000, 576), AirAttack(22, 21));
                Assert.AreEqual((7, 1, 4), (At(r, 23).Item1, At(r, 24).Item1, At(r, 25).Item1), "native batk 22 21: chạy t24, chém t25");
            }

            [Test]
            public void Side_key_on_the_exit_tick_steps_off_instead_of_leaving()
            {
                Rig r = Run(Make("M7", 2411, 300, MoveState.Ladder), Keys(10, t => t < 2 ? "U" : "UR"));
                Assert.AreEqual("2/2411,287 2/2411,274 6/2427,261 7/2427,240 1/2427,240 1/2440,240 1/2453,240 1/2466,240 1/2479,240 1/2492,240", Trace(r),
                    "native b_top_ur_t2 (đi phím thật 0x9407cc): sqlp.f(3) 0x8f5978 rồi sqlp.d(6, 8) 0x9049a4, y 261 giữ nguyên");
                Assert.AreEqual("0001", r.Flags[2]);

                r = Run(Make("M7", 2411, 300, MoveState.Ladder), Keys(8, t => t < 2 ? "U" : "UL"));
                Assert.AreEqual("2/2411,287 2/2411,274 6/2395,261 7/2395,240 1/2395,240 1/2382,240 1/2369,240 1/2356,240", Trace(r), "native b_top_ul_t2: sqlp.d(6, 4) 0x902784");

                r = Run(Make("M7", 3323, 900, MoveState.Ladder), Keys(9, t => t < 4 ? "D" : "DR"));
                Assert.AreEqual("2/3323,913 2/3323,926 2/3323,939 2/3323,952 6/3339,960 7/3339,960 1/3339,960 1/3352,960 1/3365,960", Trace(r),
                    "native b_foot_dr_t4: sqlp.f(3) 0x8f5324 rồi bước ngang, y gióng 960");
            }

            [Test]
            public void Attack_with_a_side_key_held_reasserts_it_and_runs_on()
            {
                Rig r = Run(Make("M7", 2600, 576), Keys(16, t => (t >= 1 ? "R" : "") + (t == 4 ? "A" : "")));
                Assert.AreEqual("0/2600,576 1/2600,576 1/2613,576 1/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 1/2626,576 1/2639,576 1/2652,576 1/2665,576",
                    Trace(r), "native r_hold: a14 0x9424b0 = f(4), sqcf.b(), sqcf.e() đặt lại e[3] (ô sqfw 96, sqfr.d[96] = 4)");
                Assert.AreEqual("0001", r.Flags[4]);

                r = Run(Make("M7", 2600, 576), Keys(16, t => (t >= 1 && t < 3 ? "R" : "") + (t == 4 ? "A" : "")));
                Assert.AreEqual("0/2613,576", Trace(r, 12).Split(' ')[0], "native r_released: nhả rồi thì ô trống, không đặt lại");

                r = Run(Make("M7", 2600, 576), Keys(16, t => (t == 1 ? "R" : t >= 2 ? "L" : "") + (t == 4 ? "A" : "")));
                Assert.AreEqual("1/2587,576 1/2574,576 1/2561,576 1/2548,576", Trace(r, 12), "native r_then_l: đặt lại trái");

                r = Run(Make("M7", 2600, 576), Keys(16, t => (t >= 1 && t < 7 ? "R" : "") + (t == 4 ? "A" : "")));
                Assert.AreEqual("0/2626,576 0/2626,576 0/2626,576 0/2626,576", Trace(r, 12), "native r_hold_rel_in_atk: nhả trong lúc chém thì chém xong đứng");
            }

            [Test]
            public void Buffered_attack_with_a_side_key_held_reasserts_it()
            {
                Rig r = Run(Make("M7", 3000, 576), Keys(36, t => (t == 0 ? "U" : "") + (t >= 21 ? "R" : "") + (t == 22 ? "A" : "")));
                Assert.AreEqual("4/3013,432", Trace(r, 25).Split(' ')[0]);
                Assert.AreEqual("0001", r.Flags[25], "native atk_reassert_b_R_outer t25: e[3] vẫn 1");
                Assert.AreEqual("4/3013,432 1/3013,432 1/3026,432", Trace(r, 33), "native t33–t35: chém xong chạy tiếp");
            }

            [Test]
            public void Releasing_one_side_key_reasserts_the_other_held_side()
            {
                Rig r = Make("M7", 2600, 576);
                var seq = new List<string>();
                for (int t = 0; t < 10; t++)
                {
                    if (t == 1) r.Body.KeyDown(AttackSpec.Key.Left);
                    if (t == 2) r.Body.KeyDown(AttackSpec.Key.Right);
                    if (t == 5) r.Body.KeyUp(AttackSpec.Key.Right);
                    r.Body.Step();
                    seq.Add($"{(int)r.Body.State}/{r.Body.X - PhysicsSpec.Width / 2}");
                }
                Assert.AreEqual("0/2600 1/2600 1/2600 1/2613 1/2626 1/2626 1/2613 1/2600 1/2587 1/2574", string.Join(" ", seq),
                    "native keyup_l_r_rel_r: sqcf.c(I) 0x9415bc nhả phải rồi sqcf.e() đặt lại trái");
            }

            [Test]
            public void Ladder_exit_forgets_the_held_side_so_an_attack_does_not_reassert_it()
            {
                Rig r = Make("M7", 2411, 576);
                Run(r, Keys(32, t => t >= 1 ? "U" : ""));
                int leave = r.Ticks.FindIndex(t => t.state == (int)MoveState.LeaveLadder);
                r = Run(Make("M7", 2411, 576), Keys(leave + 16, t => (t >= 1 ? "U" : "") + (t == leave + 1 ? "R" : "") + (t == leave + 4 ? "A" : "")));
                Assert.AreEqual(MoveState.LeaveLadder, (MoveState)r.Ticks[leave + 1].state, "3 không xét phím ngang");
                Assert.AreEqual("0000", r.Flags[leave + 4], "native exit_then_attack: sqfr.d() xoá bảng, sqcf.e() thấy d[96] = 0 nên xoá ô, không đặt lại");
                Assert.AreEqual(0, r.Ticks.Last().state);
            }
        }
    }
}
