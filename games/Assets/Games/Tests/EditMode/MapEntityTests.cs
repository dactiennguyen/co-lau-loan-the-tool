using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Games.Core.Art;
using Games.Core.Map;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Games.Tests
{
    public class MapEntityTests
    {
        static string Assets(string path) => Path.Combine(UnityEngine.Application.dataPath, "GameAssets", path);

        static FxSheet ReadFx(string path) => FxSheet.Read(File.ReadAllBytes(Assets(path)));

        static MapData OfflineM1()
        {
            UnityEngine.TextAsset asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("OfflineMap");
            Assert.NotNull(asset, "Resources/OfflineMap.bytes (npm run export:maps)");
            return MapPacket.Read(asset.bytes);
        }

        [Test]
        public void Npc_fx_of_Huong_Lao_has_two_frames_and_a_breathing_action()
        {
            FxSheet fx = ReadFx("npcs/110029.fx.bytes");
            Assert.AreEqual(110020, fx.Sheet, "mã tấm = tên ảnh");
            Assert.AreEqual(128, fx.Width);
            Assert.AreEqual(275, fx.Height);
            Assert.AreEqual(2, fx.Frames.Length);
            Assert.AreEqual(new FxFrame(0, 139, 94, 136), fx.Frames[1]);
            FxAction idle = fx.Action(0);
            Assert.AreEqual(94, idle.Width);
            Assert.AreEqual(138, idle.Height);
            Assert.AreEqual(0, idle.Anchor, "NPC neo trên-trái");
            Assert.IsTrue(idle.Loop);
            Assert.AreEqual(new FxPiece(0, 1, 2), idle.Steps[0][0]);
            Assert.AreEqual(new FxPiece(1, 0, 4), idle.Steps[1][0]);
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
                    var fx = FxSheet.Read(File.ReadAllBytes(f));
                    Assert.Greater(fx.Frames.Length, 0, f);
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
            byte[] padded = new byte[good.Length + 1];
            good.CopyTo(padded, 0);
            Assert.Throws<FormatException>(() => FxSheet.Read(padded));
        }

        [Test]
        public void Mob_fx_actions_anchor_at_the_bottom_and_the_death_blink_does_not_loop()
        {
            FxSheet chicken = ReadFx("mobs/100009.fx.bytes");
            Assert.AreEqual(100000, chicken.Sheet, "Gà Điên: tấm 100000 + .fx 100009");
            FxAction idle = chicken.Action(0);
            Assert.AreEqual(FxAction.Bottom | FxAction.Left, idle.Anchor);
            int[] expected = { 0, 1, 2, 1 };
            for (int i = 0; i < 4; i++) Assert.AreEqual(expected[i], idle.StepAt(i * 7 + 3));
            FxAction death = chicken.Action(4);
            Assert.IsFalse(death.Loop);
            Assert.AreEqual(-1, death.StepAt(1), "nháy: nhịp −1 không vẽ");
            Assert.AreEqual(death.StepAt(death.Length - 1), death.StepAt(1000), "không lặp: dừng ở nhịp cuối");
            Assert.AreEqual((10, 30 - 71), idle.Origin(10, 30, 2), "đáy: trừ cả cao của hộp đã chia 2");
        }

        [Test]
        public void Anchor_flags_move_the_box_like_sqdx()
        {
            var a = new FxAction { Width = 100, Height = 60, Anchor = FxAction.HCenter | FxAction.VCenter };
            Assert.AreEqual((50, 70), a.Origin(100, 100));
            a.Anchor = FxAction.Right | FxAction.Bottom;
            Assert.AreEqual((0, 40), a.Origin(100, 100));
            a.Anchor = 0;
            Assert.AreEqual((100, 100), a.Origin(100, 100));
        }

        [Test]
        public void Portal_swirl_9206_spins_four_steps_two_ticks_each()
        {
            FxSheet fx = ReadFx("vfx/battle/9206.fx.bytes");
            FxAction spin = fx.Action(0);
            Assert.AreEqual(82, spin.Width);
            Assert.AreEqual(4, spin.Steps.Length);
            int[] steps = { 0, 0, 1, 1, 2, 2, 3, 3, 0 };
            for (int t = 0; t < steps.Length; t++) Assert.AreEqual(steps[t], spin.StepAt(t));
        }

        [Test]
        public void Npc_boxes_match_the_live_sqkv_fields()
        {
            var live = new (string name, int feetX, int feetY, int w, int h, int A, int B, int C)[]
            {
                ("Hương Lão Trần Bá", 352, 608, 94, 138, 480, 835, 47),
                ("Vệ Binh Lê Dũng", 1183, 704, 94, 202, 1727, 947, 47),
                ("Thành Chủ Nguyễn Khang", 1488, 448, 156, 198, 2169, 565, 78),
                ("Bà Tư Hạnh", 716, 640, 84, 132, 1029, 886, 42),
                ("Lái Buôn", 592, 448, 130, 192, 832, 568, 65),
                ("Pháp sư", 728, 544, 102, 172, 1043, 722, 51),
                ("Ngọc Nga", 931, 576, 96, 154, 1349, 779, 48),
            };
            foreach ((string name, int feetX, int feetY, int w, int h, int A, int B, int C) n in live)
            {
                (int left, int top) = NpcPlacement.Sprite(n.feetX, n.feetY, n.w, n.h);
                Assert.AreEqual(n.A, left, n.name + " A");
                Assert.AreEqual(n.B, top, n.name + " B");
                Assert.AreEqual(n.A + n.C / 2, NpcPlacement.CenterX(left, n.w), n.name + " A + C/2");
            }
            Assert.AreEqual(1727 - (48 - 47) / 2, NpcPlacement.RecordLeft(1183), "jn.d làm tròn lên: 1167 → 1727");
            Assert.AreEqual(840, NpcPlacement.RecordTop(608), "jn.e của Hương Lão");
            (int l, int t) = NpcPlacement.Sprite(352, 608, 94, 138);
            Assert.AreEqual(t - 20, NpcPlacement.NameTop(t));
            Assert.AreEqual(t - 15, NpcPlacement.BubbleBottom(t, false, 25));
            Assert.AreEqual(t - 35, NpcPlacement.BubbleBottom(t, true, 25), "có dấu hỏi: trên dấu hỏi");
            Assert.AreEqual(-3, NpcPlacement.Client(-2), "floor như sqjp.a");
            Assert.AreEqual(842, t + MapEntitySpec.Drop);
        }

        [Test]
        public void Portal_box_is_centred_on_its_tile()
        {
            (int left, int top) = PortalPlacement.Box(4976, 368, 82, 82);
            Assert.AreEqual(7416 + (48 - 41) / 2, left);
            Assert.AreEqual(480 + (48 - 41) / 2, top);
            Assert.AreEqual(left + 20, PortalPlacement.NameX(left, 82), "A + sqij.C/2");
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
            Assert.IsTrue(lanes.Open(652 / 32, 599 / 32));
            Assert.IsFalse(lanes.Open(0, 0));
        }

        [Test]
        public void Server_spawn_tiles_of_m1_are_the_spawn_marks_of_layer_3()
        {
            MapData m1 = OfflineM1();
            var lanes = new MobLanes(m1.layout);
            UnityEngine.TextAsset json = UnityEngine.Resources.Load<UnityEngine.TextAsset>("MapEntities");
            Assert.NotNull(json, "Resources/MapEntities.json (npm run export:entities)");
            int m1At = json.text.IndexOf("\"code\": \"M1\"", StringComparison.Ordinal);
            Assert.GreaterOrEqual(m1At, 0);
            int from = json.text.IndexOf("\"spawns\"", m1At, StringComparison.Ordinal);
            string m1Text = json.text.Substring(from, json.text.IndexOf("\"bosses\"", from, StringComparison.Ordinal) - from);
            MatchCollection tiles = System.Text.RegularExpressions.Regex.Matches(m1Text, "\"col\": (\\d+),\\s*\"row\": (\\d+)");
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
        public void Spawned_box_sits_on_the_tile_like_sqir_spawn()
        {
            var w = MobWalker.AtTile(5, 10, 70, 71, 4, MobSpec.Walker.DirRight);
            Assert.AreEqual(5 * 48 + 48 - 70, w.X, "mép phải hộp ở mép phải ô (x + 48 − C)");
            Assert.AreEqual(10 * 48 + 48 - 71, w.Y, "B = hàng·48 + 48 − D (Frida: mọi quái M1)");
            Assert.AreEqual(10, w.Row, "hàng xét = (B + D − 7)/48");
            Assert.AreEqual(52, w.HitboxWidth, "C − d(12) (Frida: hitbox.c = C − 18)");
            Assert.AreEqual(649, MobWalker.AtTile(35, 14, 70, 71, 4, 2).Y);
            Assert.AreEqual(995, MobWalker.AtTile(53, 21, 82, 61, 4, 2).Y);
            Assert.AreEqual(916, MobWalker.AtTile(121, 20, 80, 92, 4, 2).Y);
            Assert.AreEqual(466, w.Y + MobSpec.Label.SpriteDrop + MapEntitySpec.Drop, 1);
            Assert.AreEqual(537, w.Y + MobSpec.Label.SpriteDrop + MapEntitySpec.Drop + w.Height, 1);
            Assert.AreEqual(17, MobSpec.Label.Height, "O = 17 (Frida)");
            Assert.AreEqual(-8, MobSpec.Label.LabelOffset, "J = −8 (Frida)");
            (float left, float top, float width) = MobLabel.Box(w, 40, 4);
            Assert.AreEqual(w.Y - 16, top, "nhãn: đỉnh B + J − O/2");
            Assert.AreEqual(40 + 17, width, "tên + ô hệ 15 + 2");
            Assert.AreEqual(w.CenterX - width / 2, left, 1e-4);
        }

        [Test]
        public void Entity_layer_drop_matches_the_live_draw_translate()
        {
            int cameraY = -10, translate = 17;
            Assert.AreEqual(translate, -cameraY + MapEntitySpec.Drop);
            foreach (int b in new[] { 131, 302, 419 })
                Assert.AreEqual(b + 3 + translate, b + MobSpec.Label.SpriteDrop + MapEntitySpec.Drop - cameraY);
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
                var w = MobWalker.AtTile(cells[i].col, cells[i].row, 70, 71, MobWalker.RollSpeed(rng), MobWalker.RollDir(rng), i);
                CollectionAssert.Contains(new[] { 3, 4, 6 }, w.Speed, "d(2…4)");
                int dir = w.Dir, row = w.Row;
                for (int t = 0; t < 3000; t++)
                {
                    int a = w.X, before = w.Dir;
                    w.Step(lanes);
                    Assert.AreEqual(row, w.Row, "chỉ đi ngang");
                    if (w.Dir == before) Assert.AreEqual(Math.Abs(w.X - a), w.Speed, $"quái {i} tick {t}: không nghỉ");
                    Assert.IsTrue(lanes.Open(row, (int)Math.Floor(w.CenterX / MapSpec.ClientTile)), $"quái {i} ra khỏi đường ở tick {t}");
                    turned |= w.Dir != dir;
                }
            }
            Assert.IsTrue(turned, "tới mép đường thì quay đầu");
        }

        [Test]
        public void Mobs_on_the_boss_lane_never_keep_its_speed()
        {
            // Hàng 0: đường cột 1–3 và đường cột 5–7; hàng 1 mở cả.
            var layout = new MapLayout { rows = 2, cols = 9, tiles = new byte[18], types = new byte[18] };
            layout.extra = new byte[] { 1, 0, 2, 0, 1, 0, 0, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            var lanes = new MobLanes(layout);
            Assert.AreEqual((1, 1, 5, -1, 0), (lanes.LaneStart(0, 1), lanes.LaneStart(0, 3), lanes.LaneStart(0, 7), lanes.LaneStart(0, 4), lanes.LaneStart(1, 8)));
            MobWalker W(int col, int row, int speed, int index) => MobWalker.AtTile(col, row, 30, 40, speed, MobSpec.Walker.DirRight, index);
            var speeds = new[] { 3, 4, 6 };
            foreach (int s in speeds)
            {
                MobWalker boss = W(2, 0, s, 9);
                var mobs = new List<MobWalker> { W(1, 0, s, 0), W(3, 0, s, 1), W(1, 0, s, 2), W(6, 0, s, 3), W(2, 1, s, 4), W(2, 0, 0, 5) };
                MobWalker.SplitFromBosses(lanes, new[] { boss }, mobs);
                Assert.AreEqual(s, boss.Speed, "boss giữ tốc độ");
                for (int i = 0; i < 3; i++)
                {
                    Assert.AreNotEqual(s, mobs[i].Speed, "cùng đường: đổi mức");
                    CollectionAssert.Contains(speeds, mobs[i].Speed);
                }
                Assert.AreEqual((s, s, 0), (mobs[3].Speed, mobs[4].Speed, mobs[5].Speed), "khác đường, khác hàng giữ nguyên; con đang đánh đứng yên");
            }
            MobWalker a = W(1, 0, 4, 0), b = W(2, 0, 4, 1), m = W(3, 0, 4, 2);
            MobWalker.SplitFromBosses(lanes, new[] { a, b }, new[] { m });
            Assert.AreEqual(3, new HashSet<int> { a.Speed, b.Speed, m.Speed }.Count, "hai boss một đường: cả ba con khác nhau");
        }

        [Test]
        public void Walker_moves_first_then_turns_at_a_closed_cell_like_sqkg()
        {
            var layout = new MapLayout { rows = 2, cols = 6, tiles = new byte[12], types = new byte[12] };
            layout.extra = new byte[] { 1, 0, 0, 2, 0, 1, 1, 1, 1, 1, 1, 1 };
            var lanes = new MobLanes(layout);
            var w = new MobWalker { X = 4 * 48 + 30, Y = 48 - 40, Width = 30, Height = 40, Dir = MobSpec.Walker.DirRight, Speed = 6 };
            w.Step(lanes);
            Assert.AreEqual(4 * 48 + 36, w.X, "đi trước");
            Assert.AreEqual(MobSpec.Walker.DirLeft, w.Dir, "mép hitbox (A + C − 18) sang ô 5 đóng: quay đầu, không lùi");
            w.Step(lanes);
            Assert.AreEqual(4 * 48 + 30, w.X);
            w.X = 48 + 4;
            w.Step(lanes);
            Assert.AreEqual(MobSpec.Walker.DirRight, w.Dir, "mép trái A sang ô 0 đóng");
            var edge = new MobWalker { X = 2, Y = 8, Width = 30, Height = 40, Dir = MobSpec.Walker.DirLeft, Speed = 6 };
            var open = new MapLayout { rows = 1, cols = 6, tiles = new byte[6], types = new byte[6], extra = new byte[6] };
            edge.Step(new MobLanes(open));
            Assert.AreEqual(0, edge.X, "sqt.a kẹp trong bản đồ");
            Assert.AreEqual(MobSpec.Walker.DirRight, edge.Dir);
        }

        [Test]
        public void Element_icon_and_blob_follow_the_s2c43_element_byte()
        {
            Assert.AreEqual(0, MobLabel.ElementIcon(0), "Hỏa → lửa");
            Assert.AreEqual(1, MobLabel.ElementIcon(2), "Lôi → sét");
            Assert.AreEqual(2, MobLabel.ElementIcon(4), "Thủy → giọt nước (Gà Điên trên video)");
            Assert.AreEqual(-1, MobLabel.ElementIcon(6));
            Assert.AreEqual(-1, MobLabel.ElementIcon(-1));
            Assert.AreEqual(9001, MobLabel.BlobSheet(2), "hệ Lôi, thiếu tấm đi bộ → quả cầu sét");
            Assert.AreEqual(9002, MobLabel.BlobSheet(4));
        }

        [Test]
        public void Signposts_hug_the_map_edge_like_sqfu()
        {
            (int left, int top, bool pointsLeft) = PortalPlacement.Sign(50, 368, 96, 48, 156);
            Assert.AreEqual(0, left);
            Assert.AreEqual(480, top, "Frida: B = 480 (ảnh điện thoại: đỉnh vẽ 488 ≈ 480 + Drop)");
            Assert.AreEqual(6, PortalPlacement.SignTextTop(48), "sqfu.c: round(48·11/32) − 11");
            Assert.IsTrue(pointsLeft);
            (left, _, pointsLeft) = PortalPlacement.Sign(4976, 368, 96, 48, 156);
            Assert.AreEqual(156 * 48 - 96, left);
            Assert.IsFalse(pointsLeft);
        }

        [Test]
        public void Mob_name_colour_follows_kind_then_level_gap()
        {
            Assert.AreEqual(MobSpec.NameColor.Red, MobNameColor.Of(1, 11, 50), "boss: g 1");
            Assert.AreEqual(MobSpec.NameColor.Gold, MobNameColor.Of(2, 1, 50));
            Assert.AreEqual(MobSpec.NameColor.Cyan, MobNameColor.Of(0, 15, 10));
            Assert.AreEqual(MobSpec.NameColor.White, MobNameColor.Of(0, 14, 10));
            Assert.AreEqual(MobSpec.NameColor.White, MobNameColor.Of(0, 7, 32), "Heo Mọi với nhân vật cấp 32 (ảnh g1/c2)");
        }

        [Test]
        public void Npc_dialogue_fits_six_tiles_on_one_landscape_row()
        {
            Assert.AreEqual(638, NpcDialogLayout.PanelW(1068, false));
            Assert.AreEqual(215, NpcDialogLayout.PanelX(1068, false));
            NpcDialogGrid six = NpcDialogLayout.Tiles(638, 6, false, false);
            Assert.AreEqual((6, 1), (six.Columns, six.Rows));
            Assert.AreEqual(98, six.ViewH, 1e-4);
            Assert.AreEqual((0f, 0f), six.Cell(0));
            Assert.AreEqual(606, six.Cell(5).x + six.CellW, 1e-4, "sáu ô vừa khít bề rộng trong");
            NpcDialogGrid three = NpcDialogLayout.Tiles(638, 3, false, false);
            Assert.AreEqual(303, three.Cell(1).x + three.CellW / 2, 1e-4, "ít ô thì nằm giữa");
            NpcDialogGrid seven = NpcDialogLayout.Tiles(638, 7, false, false);
            Assert.AreEqual((4, 2), (seven.Columns, seven.Rows));
            Assert.AreEqual(303, seven.Cell(5).x + seven.CellW / 2, 1e-4, "hàng cuối ba ô nằm giữa");
            Assert.AreEqual(seven.FullH, seven.ViewH, 1e-4);
            Assert.Less(NpcDialogLayout.Tiles(638, 13, false, false).ViewH, NpcDialogLayout.Tiles(638, 13, false, false).FullH, "ba hàng thì cuộn");
        }

        [Test]
        public void Npc_tiles_fold_the_two_upgrades_and_drop_the_close_row()
        {
            List<NpcTile> smith = NpcTiles.Of(new[] { new NpcRow(0, "Nâng cấp [Thường]"), new NpcRow(1, "Nâng cấp [Cẩn thận]"), new NpcRow(2, "Luyện đá") });
            CollectionAssert.AreEqual(new[] { "Nâng cấp", "Luyện đá" }, smith.ConvertAll(t => t.Caption));
            Assert.AreEqual(0, smith[0].Row.Id);
            Assert.AreEqual("unclassified/i-forge", smith[0].Icon);
            List<NpcTile> careful = NpcTiles.Of(new[] { new NpcRow(1, "Nâng cấp [Cẩn thận]") });
            Assert.AreEqual(1, careful[0].Row.Id, "chỉ còn Cẩn thận thì mở thẳng Cẩn thận");
            CollectionAssert.AreEqual(new[] { "Nón Nam", "Cửa hàng Kim" },
                NpcTiles.Of(new[] { new NpcRow(0, "Nón Nam\n[Xu]"), new NpcRow(1, "Cửa hàng [Kim]") }).ConvertAll(t => t.Caption));
            List<NpcTile> captain = NpcTiles.Of(new[] { new NpcRow(0, "Rời doanh trại"), new NpcRow(1, "Đóng") });
            Assert.AreEqual(1, captain.Count);
            Assert.AreEqual("unclassified/i-logout", captain[0].Icon);
            Assert.AreEqual("Đóng", NpcTiles.Of(new[] { new NpcRow(3, "Đóng") })[0].Caption, "chỉ có Đóng thì vẫn hiện");
            Assert.IsNull(NpcTiles.Of(new[] { new NpcRow(0, "OK") })[0].Icon);
            Assert.AreEqual(0, NpcTiles.Of(null).Count);
        }

        [Test]
        public void Spawn_marks_are_walkable_like_sqir_J_clearing_them()
        {
            var layout = new MapLayout { rows = 1, cols = 4, tiles = new byte[4], types = new byte[4], extra = new byte[] { 0, 2, 1, 3 } };
            var lanes = new MobLanes(layout);
            Assert.IsTrue(lanes.Open(0, 0));
            Assert.IsTrue(lanes.Open(0, 1), "ô 2 thành 0 sau khi gom chỗ sinh");
            Assert.IsFalse(lanes.Open(0, 2));
            Assert.IsFalse(lanes.Open(0, 3), "ô khác 0 thì quay đầu");
        }

        [Test]
        public void Chest_and_marks_use_the_tier_2_drawn_sizes()
        {
            Assert.AreEqual((38, 27), (DropSpec.Width, DropSpec.Height), "itemchest 76 × 55 / 2 (sqj.e2 0x1e060dc)");
            Assert.AreEqual(new Vector2(32, 23), AttackViewSpec.FocusSize, "iconfocus 65 × 47 / 2");
            Assert.AreEqual((21, 29), (MapEntitySpec.Npc.QuestWidth, MapEntitySpec.Npc.QuestHeight), "quest 43 × 59 / 2");
            Assert.AreEqual((35, 38), (MapEntitySpec.Npc.SelectHitWidth, MapEntitySpec.Npc.SelectHitHeight), "i-npc-action-normal 70 × 76 / 2");
            Assert.AreEqual(100 - 39, NpcPlacement.BubbleBottom(100, true, MapEntitySpec.Npc.QuestHeight), "B − 10 − sqj.d(quest)");
        }
    }
}
