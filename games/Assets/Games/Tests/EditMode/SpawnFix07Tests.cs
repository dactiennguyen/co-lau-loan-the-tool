using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class SpawnFix07Tests
    {
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Map(string code)
        {
            string f = System.IO.Path.Combine(MapsDir(), code + ".bin");
            if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
            return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
        }

        static PlatformBody SpawnAt(MapLayout l, int x, int y, MoveState state = MoveState.Stand)
        {
            (float fx, float fy) = MapSpawn.Feet(x, y);
            return PlatformBody.Spawn(l, fx, fy, state);
        }

        [TearDown]
        public void Reset() => MapSpawn.Reset();

        [Test]
        public void Packet_xy_is_the_hitbox_top_left_at_ceil_one_and_a_half()
        {
            Assert.AreEqual(new[] { 0, 2, 3, 5, 8, 816, 1398 }, Array.ConvertAll(new[] { 0, 1, 2, 3, 5, 544, 932 }, MapSpawn.Client));
            Assert.AreEqual((671 + 12.5f, 8 + 48f), MapSpawn.Feet(447, 5), "M24 (447, 5) → hitbox (671, 8)");
            Assert.AreEqual((447, 5), MapSpawn.Packet(671 + 12.5f, 56), "nghịch đảo đúng khi ⌈1,5n⌉ trúng");
            for (int n = 0; n < 400; n++)
            {
                (float fx, float fy) = MapSpawn.Feet(n, n);
                Assert.AreEqual((n, n), MapSpawn.Packet(fx, fy), "đi vòng giữ nguyên số gói " + n);
            }
            (int x, int _) = MapSpawn.Packet(1 + 12.5f, 56);
            Assert.AreEqual(0, x, "1 không có n nào cho ⌈1,5n⌉ = 1: lấy n lớn nhất không vượt");
        }

        [Test]
        public void Server_map_feet_become_the_original_top_left()
        {
            for (int n = 40; n < 1400; n++)
            {
                (int px, int py) = MapSpawn.FromServerFeet(n, n);
                (float fx, float fy) = MapSpawn.Feet(px, py);
                Assert.AreEqual(MapSpawn.Client(n), fy, "chân đúng chỗ server gửi " + n);
                Assert.That(MapSpawn.Client(n) - fx, Is.InRange(-1.5f, 1.5f), "ngang lệch tối đa 1 đơn vị server " + n);
            }
            MapLayout l = Map("M1");
            (int x, int y) = MapSpawn.FromServerFeet(90, 672);
            (float sx, float sy) = MapSpawn.Feet(x, y);
            PlatformBody b = PlatformBody.Spawn(l, sx, sy, MoveState.Stand);
            for (int i = 0; i < 25; i++) b.Step(0, 0, false);
            Assert.AreEqual(672 * 1.5f, b.Y, "nhân vật mới ở M1 đứng trên sàn, không rơi xuống hốc");
        }

        static PlatformBody Settle(MapLayout l, (int x, int y) packet, int ticks = 80)
        {
            PlatformBody b = SpawnAt(l, packet.x, packet.y);
            for (int i = 0; i < ticks; i++) b.Step(0, 0, false);
            return b;
        }

        // Ảnh kẹt 03/12 (M1, khu 1, nhân vật cấp 2): đứng ở đáy bản đồ, cả người lún trong hàng đất dưới nền hàng 21.
        [Test]
        public void Old_client_read_server_feet_as_the_top_left_and_sank_under_the_floor()
        {
            MapLayout l = Map("M1");
            float floor = 672 * 1.5f, bottom = l.rows * MapSpec.ClientTile;
            PlatformBody old = Settle(l, (90, 672));
            Assert.AreEqual((MoveState.Fall, bottom), (old.State, old.Y), "trước 636911c7: chân 1056 = đỉnh hàng 22 (không có đất), rơi tới đáy 1104");
            Assert.AreEqual(2 * MapSpec.ClientTile, old.Y - floor, "chân thấp hơn mặt nền hai hàng ô, đỉnh đầu thấp hơn mặt cỏ một khung 48 như ảnh");
            for (int i = 0; i < 40; i++) old.Step(i < 20 ? 1 : -1, true);
            Assert.AreEqual((MoveState.Fall, bottom), (old.State, old.Y), "kẹt: ở đáy vẫn là rơi, không nhảy lên được, chỉ trôi ngang");
            Assert.AreEqual(floor, Settle(l, MapSpawn.FromServerFeet(90, 672)).Y, "sau 636911c7: đứng trên nền");
        }

        [Test]
        public void A_spot_saved_at_the_bottom_still_sinks_with_the_client_fix_alone()
        {
            MapLayout l = Map("M1");
            float bottom = l.rows * MapSpec.ClientTile;
            Assert.AreEqual(bottom, Settle(l, MapSpawn.FromServerFeet(190, 735)).Y, "server gửi lại chỗ lưu ở đáy: vẫn lún");
        }

        // docs/app/events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi: game gốc đăng nhập với y = 5, server bản làm lại gửi chân 37.
        [Test]
        public void Login_from_the_top_lands_on_the_first_surface_with_both_clients()
        {
            MapLayout l = Map("M1");
            (int x, int y) = MapSpawn.FromServerFeet(190, 37);
            Assert.AreEqual(5, y, "chân 37 = góc trên-trái y 5 của game gốc");
            Assert.AreEqual(8f, SpawnAt(l, x, y).Y - PhysicsSpec.Height, "đỉnh khung 8 như (x, 5) của game gốc");
            PlatformBody b = Settle(l, (x, y));
            Assert.AreEqual((MoveState.Stand, 288 * 1.5f), (b.State, b.Y), "cột 5: bục hàng 9");
            Assert.LessOrEqual(Settle(l, (190, 37)).Y, 672 * 1.5f, "bản client cũ (đọc chân là góc) cũng đứng trên nền hay bục, không lún");
            for (int sx = 16; sx < l.cols * 32 - 16; sx += 24)
            {
                float y0 = Settle(l, MapSpawn.FromServerFeet(sx, 37), 200).Y;
                Assert.Less(y0, l.rows * MapSpec.ClientTile, "M1 x " + sx + ": không rơi tới đáy");
            }
        }

        [Test]
        public void Spawn_stands_tick_one_turns_to_fall_without_moving_and_moves_from_tick_two()
        {
            MapLayout l = Map("M7");
            PlatformBody b = SpawnAt(l, 100, 5);
            Assert.AreEqual((MoveState.Stand, 56f), (b.State, b.Y), "trạng thái đầu 0, không đặt sẵn");
            var tops = new List<float> { b.Y - 48 };
            for (int i = 0; i < 9; i++)
            {
                b.Step(0, false);
                tops.Add(b.Y - 48);
            }
            CollectionAssert.AreEqual(new float[] { 8, 8, 9, 13, 20, 30, 43, 59, 78, 100 }, tops, "đỉnh hitbox theo tick (giả lập runfalls.py)");
            Assert.AreEqual(MoveState.Fall, b.State);
        }

        [TestCase("M7", 100, 5, 13, 5)]
        [TestCase("M24", 447, 5, 25, 11)]
        [TestCase("M1", 2024, 5, 11, 4)]
        [TestCase("M1", 593, 5, 31, 14)]
        [TestCase("M11", 2982, 5, 11, 4)]
        [TestCase("M12", 2784, 5, 17, 7)]
        [TestCase("M14", 64, 5, 15, 6)]
        public void Fall_from_the_packet_y_lands_on_the_emulator_tick(string code, int x, int y, int ticks, int row)
        {
            PlatformBody b = SpawnAt(Map(code), x, y);
            int n = 0;
            while (b.State != MoveState.Land && n < 200) { b.Step(0, false); n++; }
            Assert.AreEqual(ticks, n, "tick chạm đất (07 #4)");
            Assert.AreEqual(row, (int)(b.Y / MapSpec.ClientTile), "hàng chân");
        }

        [Test]
        public void Standing_spawn_on_ground_does_not_fall()
        {
            PlatformBody b = SpawnAt(Map("M1"), 932, 544);
            for (int i = 0; i < 16; i++) b.Step(0, false);
            Assert.AreEqual((MoveState.Stand, 864f), (b.State, b.Y), "M1 (932, 544): chân 864 = đỉnh hàng 18");
        }

        [Test]
        public void Winged_hero_hovers_at_the_packet_y()
        {
            PlatformBody b = SpawnAt(Map("M1"), 2024, 5);
            b.Apply(new CharacterRecord { level = 30, flies = true });
            for (int i = 0; i < 40; i++)
            {
                b.Step(0, false);
                Assert.AreEqual((MoveState.Stand, 8f), (b.State, b.Y - 48), "tick " + (i + 1));
            }
        }

        [Test]
        public void Flying_comes_from_any_worn_type_4_item()
        {
            Assert.IsTrue(PlatformBody.Flies(new CharacterRecord { flies = true }), "món loại 4 dù hình cánh = 0");
            Assert.IsFalse(PlatformBody.Flies(new CharacterRecord()));
        }

        [Test]
        public void Fall_sound_counts_one_per_tick_and_heavy_landing_follows_the_count()
        {
            PlatformBody b = SpawnAt(Map("M7"), 100, 5);
            var heard = new List<(int tick, string key)>();
            int tick = 0;
            b.Sound = k => heard.Add((tick, k));
            for (tick = 1; tick <= 20; tick++) b.Step(0, false);
            CollectionAssert.AreEqual(new[] { (13, SpawnSpec.Sound.Land) }, heard, "sndone.py M7: X 12 lúc chạm đất → move_land, không có move_fall");

            PlatformBody deep = SpawnAt(Map("M24"), 447, 5);
            heard.Clear();
            deep.Sound = k => heard.Add((tick, k));
            for (tick = 1; tick <= 40; tick++) deep.Step(0, false);
            CollectionAssert.AreEqual(new[] { (14, SpawnSpec.Sound.Fall), (25, SpawnSpec.Sound.LandHeavy) }, heard, "sndone.py M24: move_fall tick 14, X 24 → move_land_heavy tick 25");

            var low = new PlatformBody(Field(), 30, 6 * 48 - 21);
            var quiet = new List<string>();
            low.Sound = quiet.Add;
            for (int i = 0; i < 20 && low.State != MoveState.Land; i++) low.Step(0, false);
            CollectionAssert.AreEqual(new[] { SpawnSpec.Sound.Land }, quiet, "rơi ngắn: move_land");
        }

        [Test]
        public void Battle_carries_state_and_facing_jump_becomes_fall_attack_becomes_stand()
        {
            Assert.AreEqual((MoveState.Stand, true), (MapSpawn.StartState, MapSpawn.FacingRight), "clinit sqir: c 0, d 8 (phải)");
            MapSpawn.BeforeBattle(MoveState.Attack, false);
            Assert.AreEqual((MoveState.Stand, false), (MapSpawn.StartState, MapSpawn.FacingRight), "J đổi 4 → 0, giữ hướng");
            MapSpawn.BeforeBattle(MoveState.Jump, true);
            Assert.AreEqual(MoveState.Fall, MapSpawn.StartState, "w() đổi 5 → 6");
            PlatformBody b = PlatformBody.Spawn(Field(), 30, 48, MapSpawn.StartState);
            float y = b.Y;
            b.Step(0, false);
            Assert.AreEqual(y + 1, b.Y, "bắt đầu ở rơi thì đi ngay d(1)");
        }

        static MapLayout Field()
        {
            const int rows = 10, cols = 10;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }
    }
}
