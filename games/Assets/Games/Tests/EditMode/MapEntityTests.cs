using System;
using System.Collections.Generic;
using System.IO;
using Games.Core.Art;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>NPC, cổng và quái trên bản đồ (docs/app/map-entities.md): tấm .fx, chỗ vẽ, quái đi lại.</summary>
    public class MapEntityTests
    {
        static string Assets(string path) => Path.Combine(UnityEngine.Application.dataPath, "GameAssets", path);

        static FxSheet ReadFx(string path) => FxSheet.Read(File.ReadAllBytes(Assets(path)));

        static MapData OfflineM1()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("OfflineMap");
            Assert.NotNull(asset, "Resources/OfflineMap.bytes (npm run export:maps)");
            return MapPacket.Read(asset.bytes);
        }

        [Test]
        public void Npc_fx_of_Huong_Lao_has_two_frames_and_a_breathing_action()
        {
            FxSheet fx = ReadFx("npcs/110029.fx.bytes");
            Assert.AreEqual(110020, fx.sheet, "mã tấm = tên ảnh");
            Assert.AreEqual(128, fx.width);
            Assert.AreEqual(275, fx.height);
            Assert.AreEqual(2, fx.frames.Length);
            Assert.AreEqual(new FxFrame(0, 139, 94, 136), fx.frames[1]);
            FxAction idle = fx.Action(0);
            Assert.AreEqual(94, idle.width);
            Assert.AreEqual(138, idle.height);
            Assert.AreEqual(0, idle.anchor, "NPC neo trên-trái");
            Assert.IsTrue(idle.loop);
            Assert.AreEqual(new FxPiece(0, 1, 2), idle.steps[0][0]);
            Assert.AreEqual(new FxPiece(1, 0, 4), idle.steps[1][0]);
            // Bước 0 giữ 10 nhịp, bước 1 giữ 8 nhịp (0,40 s + 0,32 s), như nhân vật đứng thở.
            Assert.AreEqual(18, idle.Length);
            Assert.AreEqual(0, idle.StepAt(9));
            Assert.AreEqual(1, idle.StepAt(10));
            Assert.AreEqual(1, idle.StepAt(17));
            Assert.AreEqual(0, idle.StepAt(18), "lặp");
        }

        [Test]
        public void Every_npc_mob_and_effect_fx_file_reads_to_the_last_byte()
        {
            int count = 0;
            foreach (string dir in new[] { "npcs", "mobs", "vfx/battle" })
            {
                string full = Assets(dir);
                if (!Directory.Exists(full)) continue;
                foreach (string f in Directory.GetFiles(full, "*.fx.bytes"))
                {
                    FxSheet fx = FxSheet.Read(File.ReadAllBytes(f));
                    Assert.Greater(fx.frames.Length, 0, f);
                    count++;
                }
            }
            Assert.GreaterOrEqual(count, 39 + 86 * 2, "39 tấm NPC, 2 × 86 tấm quái");
        }

        [Test]
        public void Fx_rejects_truncated_or_padded_files()
        {
            byte[] good = File.ReadAllBytes(Assets("npcs/110029.fx.bytes"));
            Assert.Throws<FormatException>(() => FxSheet.Read(good[..^1]));
            var padded = new byte[good.Length + 1];
            good.CopyTo(padded, 0);
            Assert.Throws<FormatException>(() => FxSheet.Read(padded));
        }

        [Test]
        public void Mob_fx_actions_anchor_at_the_bottom_and_the_death_blink_does_not_loop()
        {
            FxSheet chicken = ReadFx("mobs/100009.fx.bytes");
            Assert.AreEqual(100000, chicken.sheet, "Gà Điên: tấm 100000 + .fx 100009");
            FxAction idle = chicken.Action(0);
            Assert.AreEqual(FxAction.Bottom | FxAction.Left, idle.anchor);
            // Gà Điên lặp bước 0, 1, 2, 1, mỗi bước 7 nhịp (06-map-mobs.md).
            int[] expected = { 0, 1, 2, 1 };
            for (int i = 0; i < 4; i++) Assert.AreEqual(expected[i], idle.StepAt(i * 7 + 3));
            FxAction death = chicken.Action(4);
            Assert.IsFalse(death.loop);
            Assert.AreEqual(-1, death.StepAt(1), "nháy: nhịp −1 không vẽ");
            Assert.AreEqual(death.StepAt(death.Length - 1), death.StepAt(1000), "không lặp: dừng ở nhịp cuối");
            Assert.AreEqual((10, 30 - 71), idle.Origin(10, 30, 2), "đáy: trừ cả cao của hộp đã chia 2");
        }

        [Test]
        public void Anchor_flags_move_the_box_like_sqdx()
        {
            var a = new FxAction { width = 100, height = 60, anchor = FxAction.HCenter | FxAction.VCenter };
            Assert.AreEqual((50, 70), a.Origin(100, 100));
            a.anchor = FxAction.Right | FxAction.Bottom;
            Assert.AreEqual((0, 40), a.Origin(100, 100));
            a.anchor = 0;
            Assert.AreEqual((100, 100), a.Origin(100, 100));
        }

        [Test]
        public void Portal_swirl_9206_spins_four_steps_two_ticks_each()
        {
            FxSheet fx = ReadFx("vfx/battle/9206.fx.bytes");
            FxAction spin = fx.Action(0);
            Assert.AreEqual(82, spin.width);
            Assert.AreEqual(4, spin.steps.Length);
            int[] steps = { 0, 0, 1, 1, 2, 2, 3, 3, 0 };
            for (int t = 0; t < steps.Length; t++) Assert.AreEqual(steps[t], spin.StepAt(t));
        }

        [Test]
        public void Huong_Lao_stands_where_the_m1_screenshot_has_him()
        {
            // s2c/11: ô (336, 576) 32 × 32 → chân trong gói Map (352, 608). Ảnh s0s, camera (0, 604): hộp ở (480,5; 842), tên giữa 502.
            (int left, int top) = NpcPlacement.Sprite(352, 608, 94, 138);
            Assert.AreEqual(481, left);
            Assert.AreEqual(912 - 69 - 1, top, "đáy hộp ở đáy ô (cao hơn 1 như ảnh)");
            Assert.AreEqual(504, NpcPlacement.CenterX(left, 94));
            Assert.AreEqual(top - 20, NpcPlacement.NameTop(top));
            Assert.AreEqual(top - 15, NpcPlacement.BubbleBottom(top, false, 25));
            Assert.AreEqual(top - 35, NpcPlacement.BubbleBottom(top, true, 25), "có dấu hỏi: trên dấu hỏi");
            Assert.AreEqual(-3, NpcPlacement.Client(-2), "floor như sqjp.a");
        }

        [Test]
        public void Portal_box_is_centred_on_its_tile()
        {
            (int left, int top) = PortalPlacement.Box(4976, 368, 82, 82);   // Lạc Cốc, ô (4960, 336)
            Assert.AreEqual(7440 + (48 - 82) / 2, left);
            Assert.AreEqual(504 - 16 + 3, top);
            Assert.AreEqual(left + 20, PortalPlacement.NameX(left, 82));
        }

        [Test]
        public void M1_layer_3_has_one_spawn_mark_per_mob_of_a_zone()
        {
            MapData m1 = OfflineM1();
            var lanes = new MobLanes(m1.layout);
            List<(int row, int col)> cells = lanes.SpawnCells();
            Assert.AreEqual(33, cells.Count, "8 Gà Điên + 6 Heo Mọi + 6 Kẻ Gây Rối + 6 Sơn Tặc + 7 Chỉ Huy Sơn Tặc");
            foreach ((int row, int col) in cells)
                Assert.IsTrue((m1.layout.Type(row + 1, col) & 0x10) != 0 || (m1.layout.Type(row + 2, col) & 0x10) != 0,
                    $"dưới ô sinh ({row}, {col}) là đất");
            // Ảnh bộ nhớ khu 20 (06-map-mobs.md): Gà Điên mob1166 có hitbox (599, 652) đơn vị server → ô (20, 18), trên đường quái.
            Assert.IsTrue(lanes.Open(652 / 32, 599 / 32));
            Assert.IsFalse(lanes.Open(0, 0));
        }

        [Test]
        public void Server_spawn_tiles_of_m1_are_the_spawn_marks_of_layer_3()
        {
            MapData m1 = OfflineM1();
            var lanes = new MobLanes(m1.layout);
            var json = UnityEngine.Resources.Load<UnityEngine.TextAsset>("MapEntities");
            Assert.NotNull(json, "Resources/MapEntities.json (npm run export:entities)");
            int m1At = json.text.IndexOf("\"code\": \"M1\"", StringComparison.Ordinal);
            Assert.GreaterOrEqual(m1At, 0);
            int from = json.text.IndexOf("\"spawns\"", m1At, StringComparison.Ordinal);
            string m1Text = json.text.Substring(from, json.text.IndexOf("\"bosses\"", from, StringComparison.Ordinal) - from);
            var tiles = System.Text.RegularExpressions.Regex.Matches(m1Text, "\"col\": (\\d+),\\s*\"row\": (\\d+)");
            int spawns = 0;
            foreach (System.Text.RegularExpressions.Match t in tiles)
            {
                int col = int.Parse(t.Groups[1].Value), row = int.Parse(t.Groups[2].Value);
                Assert.AreEqual(MobLanes.Spawn, lanes.Cell(row, col), $"ô ({col}, {row}) của s2c/43");
                spawns++;
            }
            Assert.AreEqual(33, spawns, "33 quái của khu");
        }

        [Test]
        public void Spawned_box_sits_on_the_tile_like_sqir_spawn_plus_the_measured_sink()
        {
            // Gà Điên ở ô (5, 10) của M1, tấm đi bộ 100008 hộp 140 × 142 → 70 × 71.
            MobWalker w = MobWalker.AtTile(5, 10, 70, 71, 4, MobWalker.DirRight);
            Assert.AreEqual(5 * 48 + 48 - 70, w.A, "mép phải hộp ở mép phải ô (x + 48 − C)");
            Assert.AreEqual(10 * 48 + 48 - 71 + MobWalker.SpawnSink, w.B);
            Assert.AreEqual(10, w.Row, "hàng xét = (B + D − 7)/48");
            Assert.AreEqual(52, w.HitboxWidth, "C − d(12)");
            // Video mob1, camera (0, 230): hộp vẽ ở 466…537, nhãn đáy 464,7.
            Assert.AreEqual(466, w.B + MobLabel.SpriteDrop, 1);
            Assert.AreEqual(537, w.B + MobLabel.SpriteDrop + w.D, 1);
            (float left, float top, float width) = MobLabel.Box(w, 40, 4);
            Assert.AreEqual(w.B - 16, top, "nhãn: đáy ở B");
            Assert.AreEqual(40 + 17, width, "tên + ô hệ 15 + 2");
            Assert.AreEqual(w.CenterX - width / 2, left, 1e-4);
        }

        [Test]
        public void Mobs_walk_at_game_speeds_without_pause_and_stay_on_their_lane()
        {
            MapData m1 = OfflineM1();
            var lanes = new MobLanes(m1.layout);
            var rng = new Random(1);
            List<(int row, int col)> cells = MobWalker.ShuffledSpawnCells(lanes, 33, 1);
            Assert.AreEqual(33, cells.Count);
            bool turned = false;
            for (int i = 0; i < cells.Count; i++)
            {
                MobWalker w = MobWalker.AtTile(cells[i].col, cells[i].row, 70, 71, MobWalker.RollSpeed(rng), MobWalker.RollDir(rng), i);
                CollectionAssert.Contains(new[] { 3, 4, 6 }, w.Speed, "d(2…4)");
                int dir = w.Dir, row = w.Row;
                for (int t = 0; t < 3000; t++)
                {
                    int a = w.A, before = w.Dir;
                    w.Step(lanes);
                    Assert.AreEqual(row, w.Row, "chỉ đi ngang");
                    if (w.Dir == before) Assert.AreEqual(Math.Abs(w.A - a), w.Speed, $"quái {i} tick {t}: không nghỉ");
                    Assert.IsTrue(lanes.Open(row, (int)Math.Floor(w.CenterX / MapData.ClientTile)), $"quái {i} ra khỏi đường ở tick {t}");
                    turned |= w.Dir != dir;
                }
            }
            Assert.IsTrue(turned, "tới mép đường thì quay đầu");
        }

        [Test]
        public void Walker_moves_first_then_turns_at_a_closed_cell_like_sqkg()
        {
            var layout = new MapLayout { rows = 2, cols = 6, tiles = new byte[12], types = new byte[12] };
            layout.extra = new byte[] { 1, 0, 0, 2, 0, 1, 1, 1, 1, 1, 1, 1 };
            var lanes = new MobLanes(layout);
            // Hộp 30 × 40 ở hàng 0: mép hitbox phải = A + 12.
            var w = new MobWalker { A = 4 * 48 + 30, B = 48 - 40, C = 30, D = 40, Dir = MobWalker.DirRight, Speed = 6 };
            w.Step(lanes);
            Assert.AreEqual(4 * 48 + 36, w.A, "đi trước");
            Assert.AreEqual(MobWalker.DirLeft, w.Dir, "mép hitbox (A + C − 18) sang ô 5 đóng: quay đầu, không lùi");
            w.Step(lanes);
            Assert.AreEqual(4 * 48 + 30, w.A);
            w.A = 48 + 4;
            w.Step(lanes);
            Assert.AreEqual(MobWalker.DirRight, w.Dir, "mép trái A sang ô 0 đóng");
            var edge = new MobWalker { A = 2, B = 8, C = 30, D = 40, Dir = MobWalker.DirLeft, Speed = 6 };
            var open = new MapLayout { rows = 1, cols = 6, tiles = new byte[6], types = new byte[6], extra = new byte[6] };
            edge.Step(new MobLanes(open));
            Assert.AreEqual(0, edge.A, "sqt.a kẹp trong bản đồ");
            Assert.AreEqual(MobWalker.DirRight, edge.Dir);
        }

        [Test]
        public void Element_icon_and_blob_follow_the_s2c43_element_byte()
        {
            Assert.AreEqual(0, MobLabel.ElementIcon(0), "Hỏa → lửa");
            Assert.AreEqual(1, MobLabel.ElementIcon(2), "Lôi → sét");
            Assert.AreEqual(2, MobLabel.ElementIcon(4), "Thủy → giọt nước (Gà Điên trên video)");
            Assert.AreEqual(-1, MobLabel.ElementIcon(6));
            Assert.AreEqual(-1, MobLabel.ElementIcon(-1));
            Assert.AreEqual(9001, MobLabel.BlobSheet(2), "Chỉ Huy Sơn Tặc: không có 100868 → quả cầu sét");
            Assert.AreEqual(9002, MobLabel.BlobSheet(4));
        }

        [Test]
        public void Signposts_hug_the_map_edge_like_sqfu()
        {
            (int left, int top, bool pointsLeft) = PortalPlacement.Sign(50, 368, 96, 48, 156);   // Cổ Phong, ô (34, 336)
            Assert.AreEqual(0, left);
            Assert.AreEqual(488, top, "ảnh điện thoại camera (0, 230): đỉnh biển 488");
            Assert.IsTrue(pointsLeft);
            (left, _, pointsLeft) = PortalPlacement.Sign(4976, 368, 96, 48, 156);                  // Lạc Cốc
            Assert.AreEqual(156 * 48 - 96, left);
            Assert.IsFalse(pointsLeft);
        }

        [Test]
        public void Mob_name_colour_follows_kind_then_level_gap()
        {
            Assert.AreEqual(MobNameColor.Red, MobNameColor.Of(2, 11, 50), "boss");
            Assert.AreEqual(MobNameColor.Gold, MobNameColor.Of(1, 1, 50));
            Assert.AreEqual(MobNameColor.Cyan, MobNameColor.Of(0, 15, 10));
            Assert.AreEqual(MobNameColor.White, MobNameColor.Of(0, 14, 10));
            Assert.AreEqual(MobNameColor.White, MobNameColor.Of(0, 7, 32), "Heo Mọi với nhân vật cấp 32 (ảnh g1/c2)");
        }
    }
}
