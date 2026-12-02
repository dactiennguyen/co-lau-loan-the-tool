using System.Collections.Generic;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class MapFix01Tests
    {
        static MapLayout Floor(int rows = 8, int cols = 20, int ground = 6)
        {
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[ground * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static MobWalker Walker(int a, int speed, int dir) => new MobWalker { A = a, PrevA = a, B = 400, PrevB = 400, C = 82, D = 61, Speed = speed, Dir = dir };

        static T WithView<T>(System.Func<MapView, T> body)
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                return body(new MapView(rt, map, null, null));
            }
            finally { Object.DestroyImmediate(go); }
        }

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
                Assert.AreEqual((right, left), ((int)MapAttack.MobBox(r).left - r.A, (int)MapAttack.MobBox(l).left - l.A), "tốc độ " + speed);
            }
            MobWalker still = Walker(500, 0, MobSpec.Walker.DirLeft);
            still.Record(); still.Tick(lanes);
            Assert.AreEqual(509f, MapAttack.MobBox(still).left, "đứng yên: +9");
        }

        [Test]
        public void Mob_is_drawn_old_plus_the_eased_gap_and_jumps_over_96()
        {
            var lanes = new MobLanes(Floor(30, 60, 20));
            MobWalker w = Walker(1000, 6, MobSpec.Walker.DirRight);
            w.Record();
            w.Tick(lanes);
            Assert.AreEqual((1000, 1006), (w.PrevA, w.A));
            Assert.AreEqual(1000, w.A + PetSmoothing.Offset(w.PrevA, w.A, 0, PetSpec.Smooth.Limit), "α 0: còn ở chỗ cũ");
            Assert.AreEqual(1003, w.A + PetSmoothing.Offset(w.PrevA, w.A, 0.5f, PetSpec.Smooth.Limit));
            Assert.AreEqual(1006, w.A + PetSmoothing.Offset(w.PrevA, w.A, 1, PetSpec.Smooth.Limit));
            Assert.AreEqual(0, PetSmoothing.Offset(0, 97, 0.5f, PetSpec.Smooth.Limit), "lệch quá 96 thì vẽ ngay");
            WithView(view =>
            {
                Assume.That(view.Entities != null && view.Entities.Mobs.Count > 0);
                MapEntityLayer.MobView m = view.Entities.Mobs[0];
                m.Walker.Speed = 6;
                m.Walker.SpeedScale = 1;
                view.Entities.Tick();
                int a = m.Walker.A, prev = m.Walker.PrevA;
                view.Entities.Update(1, 0.5f);
                Assert.AreEqual(a + PetSmoothing.Offset(prev, a, 0.5f, PetSpec.Smooth.Limit), m.DrawnA);
                return 0;
            });
        }

        [Test]
        public void Within_a_tick_mobs_move_after_saving_old_positions_then_the_hero_then_the_hit_test()
        {
            WithView(view =>
            {
                PlatformBody b = view.Body;
                Assume.That(b != null && view.Entities != null && view.Entities.Mobs.Count > 0);
                int guard = 0;
                float start = b.X;
                while (b.X == start && guard++ < 6) b.Step(1, false);
                Assume.That(b.X != start, "tick bắt đầu chạy / quay không đi (fix789c): bước tới khi đang đi");
                MobWalker w = view.Entities.Mobs[0].Walker;
                w.Speed = 6;
                w.SpeedScale = 1;
                var order = new List<string>();
                float heroAtMobs = float.NaN;
                System.Action before = b.BeforeStep, after = b.AfterStep;
                b.BeforeStep = () => { order.Add("save"); before(); order.Add("mobs"); heroAtMobs = b.X; };
                b.AfterStep = () => { order.Add("hit"); Assert.AreEqual(w.PrevA + w.HitShift, MapAttack.MobBox(w).left, "hộp quái của tick này = A cũ + 9"); after(); };
                float x0 = b.X;
                int a0 = w.A;
                b.Step(1, false);
                CollectionAssert.AreEqual(new[] { "save", "mobs", "hit" }, order);
                Assert.AreEqual(x0, heroAtMobs, "quái đi trước vật lý nhân vật");
                Assert.AreNotEqual(x0, b.X);
                Assert.AreEqual(a0, w.PrevA);
                return 0;
            });
        }

        [Test]
        public void A_mob_whose_box_reaches_the_attack_box_only_after_its_step_is_hit_one_tick_later()
        {
            WithView(view =>
            {
                PlatformBody b = view.Body;
                Assume.That(b != null && view.Entities != null && view.Entities.Mobs.Count > 0);
                int guard = 0;
                while (b.State != MoveState.Stand && guard++ < 50) b.Step(0, false);
                b.FacingRight = true;
                (float left, float top, float width, float height) box = MapAttack.Box(b.X, b.Y, true);
                MobWalker w = view.Entities.Mobs[0].Walker;
                for (int i = 1; i < view.Entities.Mobs.Count; i++) view.Entities.Mobs[i].Walker.Speed = 0;
                w.SpeedScale = 1;
                w.Speed = 6;
                w.Dir = MobSpec.Walker.DirLeft;
                w.B = (int)(box.top + box.height) - w.D;
                w.A = (int)(box.left + box.width) - w.HitShift + 3;
                int fought = -1;
                view.FightStarted += i => fought = i;
                Assert.IsTrue(view.Attack());
                b.Step(0, false);
                Assert.AreEqual(-1, fought, "tick này thử bằng A cũ: hộp quái còn ở ngoài");
                b.Step(0, false);
                Assert.AreEqual(0, fought, "tick sau: A cũ đã vào hộp");
                return 0;
            });
        }

        [Test]
        public void Mob_walk_frames_start_at_zero_and_restart_on_every_turn()
        {
            MapLayout l = Floor(8, 10, 6);
            for (int r = 0; r < l.rows; r++) l.extra[r * l.cols + 6] = MobLanes.Closed;
            var lanes = new MobLanes(l);
            MobWalker a = MobWalker.AtTile(2, 5, 30, 40, 6, MobSpec.Walker.DirRight, 0);
            MobWalker c = MobWalker.AtTile(3, 5, 30, 40, 6, MobSpec.Walker.DirRight, 5);
            Assert.AreEqual((0, 0), (a.Frame, c.Frame), "mọi con sinh ra ở bước 0, không lệch theo chỉ số");
            a.Tick(lanes);
            c.Tick(lanes);
            Assert.AreEqual((1, 1), (a.Frame, c.Frame), "cùng nhịp");
            int guard = 0;
            while (a.Dir == MobSpec.Walker.DirRight && guard++ < 100) a.Tick(lanes);
            Assert.AreEqual(0, a.Frame, "kf.c(0, h) → b(0): quay đầu về bước 0");
            a.Tick(lanes);
            Assert.AreEqual(1, a.Frame);
        }

        [Test]
        public void Name_colour_is_g_1_red_g_2_gold_else_cyan_from_five_levels_up()
        {
            Assert.AreEqual(MobSpec.NameColor.Red, MobNameColor.Of(1, 1, 99), "g 1 (bản ghi s2c/43 byte d)");
            Assert.AreEqual(MobSpec.NameColor.Gold, MobNameColor.Of(2, 1, 99), "g 2: Chỉ Huy Sơn Tặc");
            foreach (int g in new[] { 0, 3 })
            {
                Assert.AreEqual(MobSpec.NameColor.Cyan, MobNameColor.Of(g, 15, 10));
                Assert.AreEqual(MobSpec.NameColor.White, MobNameColor.Of(g, 14, 10));
                Assert.AreEqual(MobSpec.NameColor.White, MobNameColor.Of(g, 1, 40));
            }
        }

        [Test]
        public void Auto_target_clears_an_out_of_box_target_then_picks_the_nearest()
        {
            var mobs = new List<MobWalker> { new MobWalker { A = 2690 + 81, B = 432 }, new MobWalker { A = 2690 - 40, B = 432 + 30 }, new MobWalker { A = 2690 + 30, B = 432 } };
            Assert.AreEqual(2, MapAttack.AutoSelect(2690, 432, mobs, 0), "con 0 ngoài khung ±80: bỏ rồi chọn lại con gần nhất");
            Assert.AreEqual(1, MapAttack.AutoSelect(2690, 432, mobs, 1), "còn trong khung thì giữ dù có con gần hơn");
            Assert.IsTrue(MapAttack.InSelectBox(new MobWalker { A = 2690 - 80, B = 432 - 30 }, 2690, 432));
            Assert.IsFalse(MapAttack.InSelectBox(new MobWalker { A = 2690 - 80, B = 432 - 31 }, 2690, 432));
        }

        [Test]
        public void Packet_times_are_rewritten_like_sqmu_b()
        {
            const long p = 1000;
            Assert.AreEqual(p + 114, PlayerTrack.Retime(p + 60, 1, p));
            Assert.AreEqual(p + 114, PlayerTrack.Retime(p + 10, 1, p));
            Assert.AreEqual(p + 114, PlayerTrack.Retime(p - 50, 1, p), "đến sớm hơn mốc trước vẫn dàn ra");
            Assert.AreEqual(p + 118, PlayerTrack.Retime(p + 100, 1, p));
            foreach (long g in new long[] { 119, 120, 121 }) Assert.AreEqual(p + 120, PlayerTrack.Retime(p + g, 8, p));
            Assert.AreEqual(p + 123, PlayerTrack.Retime(p + 150, 1, p));
            Assert.AreEqual(p + 126, PlayerTrack.Retime(p + 180, 1, p));
            Assert.AreEqual(p + 181, PlayerTrack.Retime(p + 181, 1, p), "gap > 180: giữ nguyên");
            Assert.AreEqual(p + 40, PlayerTrack.Retime(p + 10, PlayerTrackSpec.Stand, p), "c = 0: max(e, p + 40)");
            Assert.AreEqual(p + 90, PlayerTrack.Retime(p + 90, PlayerTrackSpec.Stand, p));

            var t = new PlayerTrack();
            for (int i = 0; i < 6; i++)
            {
                t.Push(new PlayerMove { Id = 1, X = 300 + 12 * i, Y = 600, State = i == 5 ? PlayerTrackSpec.Stand : PlayerTrackSpec.Run, TimeMs = 1000 + 100 * i });
            }
            Assert.AreEqual(300 + 6, t.Sample(1059 + 200).X, 0.01f, "giữa 1000 và 1118");
            Assert.AreEqual(312, t.Sample(1118 + 200).X, 0.01f, "mốc thứ hai dời sang 1118");
            Assert.AreEqual(324, t.Sample(1235 + 200).X, 0.01f, "mốc thứ ba 1235");
        }

        [Test]
        public void Other_players_on_a_ladder_use_sqcq_action_1()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, PlayerTrack.Steps(PlayerTrackSpec.Ladder));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, PlayerTrack.Steps(PlayerTrackSpec.LadderMove));
            Assert.AreEqual(MotionSpec.LadderMotion, PlayerTrack.Motion(PlayerTrackSpec.Ladder));
        }

        [Test]
        public void Other_players_are_sampled_once_a_tick_and_eased_inside_it()
        {
            Assert.AreEqual(106f, PlayerView.Smoothed(100, 112, 0.5f));
            Assert.AreEqual(112f, PlayerView.Smoothed(100, 112, 1));
            Assert.AreEqual(300f, PlayerView.Smoothed(100, 300, 0.2f), "bước > 96: vẽ ngay");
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
        public void Negative_numbers_are_not_grouped()
        {
            Assert.AreEqual("-5", GameText.Grouped(-5, "."));
            Assert.AreEqual("-999", GameText.Grouped(-999, "."));
            Assert.AreEqual("-1000", GameText.Grouped(-1000, "."));
            Assert.AreEqual("-1234567", GameText.Grouped(-1234567, "."));
            Assert.AreEqual("1.000", GameText.Grouped(1000, "."));
            Assert.AreEqual("999", GameText.Grouped(999, "."));
        }

        [Test]
        public void Camera_goes_110_below_the_map_in_landscape_and_140_plus_in_portrait()
        {
            Assert.AreEqual(110f, MapCamera.BelowMap(false, 1778));
            foreach ((float h, float b) in new[] { (500f, 140f), (889f, 140f), (1000f, 147f), (1778f, 200f) })
                Assert.AreEqual(b, MapCamera.BelowMap(true, h), "cao " + h);
        }

        [Test]
        public void Focus_mark_bottom_is_B_plus_J_minus_15()
        {
            (float x, float bottom) = MapView.FocusBottom(1000, 400, 82);
            Assert.AreEqual(1041f, x);
            Assert.AreEqual(400 + MobSpec.Label.LabelOffset - 15f, bottom);
            Assert.AreEqual(-8, MobSpec.Label.LabelOffset, "J = K − (3 + O/2) = −8");
        }

        [Test]
        public void Rig_frames_follow_ticks_not_wall_time()
        {
            int[] run = MotionSpec.RunSteps;
            Assert.AreEqual(run[2], CharacterRig.StepAtTick(run, 2, true));
            Assert.AreEqual(run[0], CharacterRig.StepAtTick(run, run.Length, true));
            Assert.AreEqual(1, CharacterRig.StepAtTick(MotionSpec.JumpUp, 99, false), "không lặp: giữ bước cuối");
            var body = new PlatformBody(Floor(), 100, 6 * 48);
            for (int frame = 0; frame < 3; frame++) body.Update(1f, 1, 0, false, false);
            Assert.AreEqual(3 * PhysicsSpec.MaxTicksPerFrame, body.Steps, "khung giật chỉ bước tối đa 2 tick");
        }

        [Test]
        public void Quest_mark_blinks_20_on_20_off_and_lifts_the_select_icon()
        {
            WithView(view =>
            {
                MapEntityLayer e = view.Entities;
                Assume.That(e != null && e.Npcs.Count > 0);
                MapEntityLayer.NpcView n = e.Npcs[0];
                e.QuestTarget = n.Place.id;
                for (int i = 1; i <= 19; i++) e.Tick();
                Assert.IsFalse(n.QuestShown, "o = false lúc dựng: 20 tick đầu tắt");
                Assert.AreEqual(n.Top - 15, n.BubbleBottom);
                e.Tick();
                Assert.IsTrue(n.QuestShown);
                Assert.AreEqual(n.Top - 39, n.BubbleBottom, "B − (cao quest bậc 2 = 29 + 10)");
                for (int i = 0; i < 19; i++) e.Tick();
                Assert.IsTrue(n.QuestShown);
                e.Tick();
                Assert.IsFalse(n.QuestShown, "tắt 20 tick");
                for (int i = 0; i < 20; i++) e.Tick();
                Assert.IsTrue(n.QuestShown);
                e.QuestTarget = -1;
                Assert.IsFalse(n.QuestShown, "không phải đích nhiệm vụ: không vẽ dù o đúng");
                return 0;
            });
        }

        [Test]
        public void Type_1_places_draw_the_9206_swirl_with_a_gold_name()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            map.id = 15;
            map.places.Clear();
            map.places.Add(new MapPlace { type = MapPlace.Portal, id = 1000, name = "CongA", x = 241, y = 201 });
            map.places.Add(new MapPlace { type = MapPlace.Vortex, id = 77, name = "CongB", x = 433, y = 201 });
            map.places.Add(new MapPlace { type = MapPlace.Portal, id = 1010, name = "CongC", x = 50, y = 368 });
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                var layer = new MapEntityLayer((RectTransform)go.transform, null, map, 1);
                Assert.AreEqual(2, layer.Vortices.Count, "loại 1 trong gói hoặc trong danh sách vortices của MapEntities.json");
                MapEntityLayer.VortexView v = layer.Vortices[0];
                Assert.AreEqual(1000u, v.Place.id);
                (int left, int top) = PortalPlacement.Box(241, 201, v.Width * 2, v.Width * 2);
                Assert.AreEqual((left, top), (v.Left, v.Top));
                Assert.AreEqual(41, v.Width, "82 × 82 ÷ 2 (Frida 41 × 41)");
                Assert.AreEqual((NpcPlacement.RecordLeft(241) + (48 - 41) / 2, NpcPlacement.RecordTop(201) + (48 - 41) / 2), (v.Left, v.Top), "A = (jn.f − W)/2 + jn.d");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
