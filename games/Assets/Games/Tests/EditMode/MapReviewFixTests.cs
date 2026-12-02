using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class MapReviewFixTests
    {
        static MapLayout Floor(int rows = 8, int cols = 20, int ground = 6)
        {
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[ground * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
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
        public void Frame_ticks_cap_at_two_and_keep_the_remainder_like_sqes()
        {
            var t = new FrameTicks();
            Assert.AreEqual(2, t.Advance(1f), "khựng 1 s: chỉ 2 tick");
            Assert.AreEqual(0.01f, t.Pending, 1e-5f, "min(1, 0.25) − 0.08 = 0.17, fmodf 0.04 = 0.01");
            Assert.AreEqual(0, t.Advance(0.02f));
            Assert.AreEqual(1, t.Advance(0.02f));
            Assert.AreEqual(0, t.Advance(-1f));
            var u = new FrameTicks();
            int total = 0;
            for (int i = 0; i < 60; i++) total += u.Advance(1 / 60f);
            Assert.AreEqual(25, total, 1, "60 khung/s: 25 tick mỗi giây");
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
        public void Player_switch_point_and_label_follow_sqlp_i_and_j()
        {
            Assert.AreEqual((487.5f, 495f), MapAttack.PlayerSwitchPoint(500, 576), "A = m.a, B = m.b + m.d − 81");
            var p = new MapPlayer { Look = new CharacterRecord { name = "NguoiChoiC", level = 88 }, Hp = 12345, HpMax = 15020 };
            Assert.AreEqual("NguoiChoiC lv88: 12.345/15.020", MapAttack.PlayerLabel(p));
            Assert.AreEqual("", MapAttack.PlayerLabel(null));
            var c = new List<(float x, float y)> { MapAttack.PlayerSwitchPoint(300, 300), (400, 248), (500, 248) };
            Assert.AreEqual(0, MapAttack.NextTarget(c, -1, 0, 0, 1000, 500), "người chơi khác đứng đầu danh sách");
        }

        [Test]
        public void Grouped_numbers_match_sqte_a()
        {
            Assert.AreEqual("0", GameText.Grouped(0, "."));
            Assert.AreEqual("999", GameText.Grouped(999, "."));
            Assert.AreEqual("1.000", GameText.Grouped(1000, "."));
            Assert.AreEqual("12.345", GameText.Grouped(12345, "."));
            Assert.AreEqual("1.234.567", GameText.Grouped(1234567, "."));
        }

        [Test]
        public void Shorten_matches_com_f_sqa_a_in_the_emulator()
        {
            int W(char c) => c == 'A' ? 20 : c == 'B' ? 5 : c == '.' ? 4 : 10;
            int T(string s) { int w = 0; foreach (char c in s) w += W(c); return w; }
            int U(char c) => 10;
            int UT(string s) => s.Length * 10;
            Assert.AreEqual("CDEFGHIJKL", GameText.Shorten("CDEFGHIJKL", UT, U, 100), "vừa đúng 100: giữ nguyên");
            Assert.AreEqual("CDEFGH...", GameText.Shorten("CDEFGHIJKLMNOP", UT, U, 100));
            Assert.AreEqual("CDEFGHI...", GameText.Shorten("CDEFGHIJKLMNOP", UT, U, 101));
            Assert.AreEqual("CDEFG...", GameText.Shorten("CDEFGHIJKLMNOP", UT, U, 90));
            Assert.AreEqual("CD...", GameText.Shorten("CDEFGHIJKLMNOP", UT, U, 60));
            Assert.AreEqual(".", GameText.Shorten("ABCDEFGHIJKLMNOP", T, W, 25));
            Assert.AreEqual("..", GameText.Shorten("ABCDEFGHIJKLMNOP", T, W, 35));
            Assert.AreEqual("", GameText.Shorten("ABCDEFGHIJKLMNOP", T, W, 12));
            Assert.AreEqual("AAAA...", GameText.Shorten("AAAABBBBBBBBBBBB", T, W, 100));
            Assert.AreEqual("ABAB...", GameText.Shorten("ABABABABABABABABAB", T, W, 100));
        }

        [Test]
        public void Mob_iq_comes_from_the_captured_s2c_43()
        {
            MapEntityArt art = MapEntityArt.Load();
            Assume.That(art, Is.Not.Null);
            MapEntityArt.MapMobs m1 = art.FindMap(1);
            Assert.IsNotNull(m1);
            var iq = new Dictionary<string, int>();
            foreach (MapEntityArt.Mob m in m1.mobs) iq[m.name] = m.iq;
            Assert.AreEqual(1, iq["Gà Điên"]);
            Assert.AreEqual(11, iq["Sơn Tặc"]);
            Assert.AreEqual("Siêu gà", BattleIq.Name(iq["Gà Điên"]));
            Assert.AreEqual("Bờm", BattleIq.Name(iq["Kẻ Gây Rối"]));
            Assert.AreEqual("Tốc chiến", BattleIq.Name(iq["Sơn Tặc"]));
            foreach (MapEntityArt.Mob s in m1.spawns) Assert.AreEqual(iq[s.name], s.iq, s.name);
        }

        static (List<float> raw, List<float> drawnX, List<float> drawnY) RunSmoothed(PlatformBody b, int frames, Func<int, (int dir, bool jump)> input)
        {
            var smooth = new PetSmoothing();
            b.AfterStep = () => smooth.Record(Mathf.RoundToInt(b.PrevX), Mathf.RoundToInt(b.PrevY), b.Steps);
            var raw = new List<float>();
            var xs = new List<float>();
            var ys = new List<float>();
            for (int f = 0; f < frames; f++)
            {
                (int dir, bool jump) = input(f);
                b.Update(1 / 60f, dir, 0, jump);
                int x = Mathf.RoundToInt(b.X), y = Mathf.RoundToInt(b.Y);
                raw.Add(b.X);
                xs.Add(smooth.X(x, b.Alpha, b.Steps));
                ys.Add(smooth.Y(y, b.Alpha, b.Steps));
            }
            return (raw, xs, ys);
        }

        [Test]
        public void Hero_drawn_position_is_smooth_at_60_fps_while_running()
        {
            var b = new PlatformBody(Floor(8, 60), 100, 6 * 48);
            (List<float> raw, List<float> xs, _) = RunSmoothed(b, 120, f => (1, false));
            int rawStill = 0, drawnStill = 0;
            float maxStep = 0;
            for (int i = 31; i < xs.Count; i++)
            {
                if (raw[i] == raw[i - 1]) rawStill++;
                if (xs[i] == xs[i - 1]) drawnStill++;
                Assert.GreaterOrEqual(xs[i], xs[i - 1], "không lùi, khung " + i);
                maxStep = Mathf.Max(maxStep, xs[i] - xs[i - 1]);
            }
            Assert.Greater(rawStill, 30, "không làm mượt: hơn nửa số khung đứng yên rồi nhảy 13");
            Assert.Less(drawnStill, 5);
            Assert.LessOrEqual(maxStep, 8, "mỗi khung đi ≈ 13 × 25 / 60 ≈ 5,4");
        }

        [Test]
        public void Hero_drawn_height_is_smooth_while_jumping()
        {
            var b = new PlatformBody(Floor(8, 60), 100, 6 * 48);
            (_, _, List<float> ys) = RunSmoothed(b, 90, f => (0, f == 0));
            int top = ys.IndexOf(Mathf.Min(ys.ToArray()));
            Assert.Greater(top, 10);
            for (int i = 2; i < top; i++) Assert.LessOrEqual(ys[i], ys[i - 1], "đang lên không tụt, khung " + i);
            for (int i = 1; i < ys.Count; i++) Assert.LessOrEqual(Mathf.Abs(ys[i] - ys[i - 1]), 15, "khung " + i);
        }

        [Test]
        public void Smoothing_ignores_a_teleport_over_96()
        {
            Assert.AreEqual(0, PetSmoothing.Offset(0, 97, 0.5f, PetSpec.Smooth.Limit));
            Assert.AreEqual(-48, PetSmoothing.Offset(0, 96, 0.5f, PetSpec.Smooth.Limit));
        }

        [Test]
        public void Map_hit_test_runs_on_the_next_tick_not_on_the_press()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var view = new MapView(rt, map, null, null);
                Assume.That(view.Body != null && view.Entities != null && view.Entities.Mobs.Count > 0);
                PlatformBody b = view.Body;
                int guard = 0;
                while (b.State != MoveState.Stand && guard++ < 50) b.Step(0, false);
                b.FacingRight = true;
                (float left, float top, float width, float height) box = MapAttack.Box(b.X, b.Y, true);
                MobWalker w = view.Entities.Mobs[0].Walker;
                w.Speed = 0;
                w.Dir = MobSpec.Walker.DirRight;
                w.A = (int)box.left - w.HitShift + 2;
                w.B = (int)(box.top + box.height) - w.D;
                int fought = -1;
                view.FightStarted += i => fought = i;
                Assert.IsTrue(view.Attack());
                Assert.AreEqual((-1, -1), (fought, view.Fighting), "bấm chém: chưa thử trúng");
                b.Step(0, false);
                Assert.AreEqual(0, fought, "tick sau: sqir.e_ thử hộp đánh");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
