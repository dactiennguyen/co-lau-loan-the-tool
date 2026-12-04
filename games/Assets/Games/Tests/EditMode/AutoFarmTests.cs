using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;
using FarmPhase = Games.Core.Specs.AutoFarmSpec.Phase;

namespace Games.Tests.EditMode
{
    // docs/app/auto-fight-original.md#bắt-đầu--dừng
    public sealed class AutoFarmTests
    {
        readonly List<(int kind, List<int> mobs, int extra)> _sent = new List<(int kind, List<int> mobs, int extra)>();
        readonly List<string> _toasts = new List<string>();

        [SetUp]
        public void SetUp()
        {
            MapAutoFarm.Reset(0);
            MapAutoFarm.HoldingKey = false;
            MapAutoFarm.KeyUp = null;
            MapAutoFarm.PathWalking = null;
            MapAutoFarm.StopPathWalk = null;
            _sent.Clear();
            _toasts.Clear();
            MapAutoFarm.Send = p =>
            {
                _sent.Add(AutoMessages.Read(p));
                return true;
            };
            MapAutoFarm.Toast = t => _toasts.Add(t);
        }

        [TearDown]
        public void TearDown()
        {
            MapAutoFarm.Send = null;
            MapAutoFarm.Toast = null;
            MapAutoFarm.Reset(0);
        }

        static AutoSettings Mobs(params int[] ids) => new AutoSettings { Mobs = new List<int>(ids), Skill = 2003, Potion = true };

        static AutoStatus St(int kind, bool running, long left = 3_600_000, int code = 0, string text = "") =>
            new AutoStatus { Kind = kind, Code = code, Text = text, Running = running, LeftMs = left, Level = 10 };

        [Test]
        public void Clock_formats_hours_unpadded_and_floors_seconds()
        {
            Assert.AreEqual("1:02:03", AutoClock.Format(3_723_000));
            Assert.AreEqual("0:00:00", AutoClock.Format(999));
            Assert.AreEqual("10:00:00", AutoClock.Format(36_000_000));
            Assert.AreEqual("100:00:00", AutoClock.Format(360_000_000));
            Assert.AreEqual("0:00:00", AutoClock.Format(-5));
        }

        [Test]
        public void Clock_counts_down_from_the_last_status_and_lines_follow_the_binary()
        {
            var c = new AutoClock();
            Assert.AreEqual(("Giờ tự động còn: ...", ""), (c.Line1(0), c.Line2(0)), "chưa nhận s2c/1276");
            c.Set(true, 10_000, 1_000, 3_600_000, 10, 1000);
            Assert.AreEqual(7_000, c.Left(4000));
            Assert.AreEqual(0, c.Left(20_000), "kẹp ở 0, thanh đứng 0:00:00");
            Assert.AreEqual(4_000, c.Used(4000));
            Assert.AreEqual("Giờ tự động còn: 0:00:07", c.Line1(4000));
            Assert.AreEqual("Miễn phí hôm nay: 0:00:04 / 1:00:00 (đặt lại lúc 0:00)", c.Line2(4000));
            c.Set(false, 10_000, 0, 0, 10, 1000);
            Assert.AreEqual(10_000, c.Left(99_000), "không chạy thì không đếm");
            Assert.AreEqual("Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng.", c.Line2(0));
        }

        [Test]
        public void Start_checks_in_order_paused_running_mobs_level_time()
        {
            Assert.AreEqual(AutoFarmSpec.Text.PickMob, MapAutoFarm.StartPressed(Mobs(), 50, 1, 0, 0));
            Assert.AreEqual("Đạt cấp 10 để dùng tự động.", MapAutoFarm.StartPressed(Mobs(7), 9, 1, 0, 0));
            Assert.IsNull(MapAutoFarm.StartPressed(Mobs(7), 10, 1, 0, 0), "đúng bằng cấp thì qua; chưa có giờ thì để server quyết");
            MapAutoFarm.Clock.Set(false, 0, 0, 0, 12, 0);
            Assert.AreEqual("Đạt cấp 12 để dùng tự động.", MapAutoFarm.StartPressed(Mobs(7), 11, 1, 0, 0), "cấp mở theo s2c/1276");
            Assert.AreEqual(AutoFarmSpec.Text.OutOfTime, MapAutoFarm.StartPressed(Mobs(7), 12, 1, 0, 0));
            MapAutoFarm.Clock.Set(false, 1, 0, 0, 12, 0);
            Assert.IsNull(MapAutoFarm.StartPressed(Mobs(7), 12, 1, 0, 0), "còn 1 ms là qua");
            Assert.IsEmpty(_sent);
        }

        [Test]
        public void Begin_sends_mobs_and_flags_then_the_reply_starts_or_turns_off()
        {
            MapAutoFarm.Begin(Mobs(101, 102), 5, 2);
            Assert.AreEqual(FarmPhase.Waiting, MapAutoFarm.Phase);
            Assert.AreEqual((AutoMessages.Start, 3), (_sent[0].kind, _sent[0].extra));
            CollectionAssert.AreEqual(new[] { 101, 102 }, _sent[0].mobs);
            Assert.AreEqual((5, 2), (MapAutoFarm.Map, MapAutoFarm.Zone));
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.AreEqual(FarmPhase.Seeking, MapAutoFarm.Phase);
            Assert.AreEqual("", MapAutoFarm.StartPressed(Mobs(7), 50, 5, 2, 0), "đang chạy: không làm gì");

            MapAutoFarm.Stop(0);
            MapAutoFarm.Begin(Mobs(7), 5, 2);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, false, 0, 3, AutoFarmSpec.Text.OutOfTime), 0);
            Assert.AreEqual(FarmPhase.Off, MapAutoFarm.Phase, "server từ chối: tắt, thanh biến mất");
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.OutOfTime }, _toasts, "lời của server hiện bằng toast");
        }

        [Test]
        public void Stop_sends_2_0_unless_already_paused_and_pause_resume_resends_start()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.IsTrue(MapAutoFarm.Pause());
            Assert.AreEqual((FarmPhase.Paused, AutoFarmSpec.Text.Paused), (MapAutoFarm.Phase, MapAutoFarm.StatusText));
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopPlain), (_sent[1].kind, _sent[1].extra));
            Assert.IsFalse(MapAutoFarm.Pause(), "đang tạm dừng");
            Assert.AreEqual("", MapAutoFarm.StartPressed(Mobs(), 1, 5, 0, 0), "Tiếp tục bỏ qua mọi kiểm");
            Assert.AreEqual((FarmPhase.Waiting, AutoMessages.Start), (MapAutoFarm.Phase, _sent[2].kind), "chạy tiếp gửi lại gói bắt đầu với cài đặt cũ");
            CollectionAssert.AreEqual(new[] { 7 }, _sent[2].mobs);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            MapAutoFarm.Pause();
            _sent.Clear();
            MapAutoFarm.UserStop(0);
            Assert.AreEqual(FarmPhase.Off, MapAutoFarm.Phase);
            Assert.IsEmpty(_sent, "đã gửi [2][0] lúc tạm dừng");
        }

        [Test]
        public void Resume_on_another_map_stops_with_the_left_map_toast()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            MapAutoFarm.Pause();
            MapAutoFarm.Resume(6, 0, 0);
            Assert.AreEqual(FarmPhase.Off, MapAutoFarm.Phase);
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.LeftMap }, _toasts);
        }

        [Test]
        public void Changing_map_or_zone_while_seeking_stops_with_2_1()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            MapAutoFarm.CheckPlace(5, 0, 0);
            Assert.AreEqual(FarmPhase.Seeking, MapAutoFarm.Phase);
            MapAutoFarm.CheckPlace(5, 1, 0);
            Assert.AreEqual(FarmPhase.Off, MapAutoFarm.Phase);
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopNotice), (_sent[1].kind, _sent[1].extra));
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.LeftMap }, _toasts);
        }

        [Test]
        public void In_battle_there_is_no_pause_and_the_bar_shrinks_with_auto_play()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true, 3_723_000), 0);
            Assert.AreEqual(("Đang tự động - còn 1:02:03", "Dừng"), MapAutoFarm.BarText(false, 0));
            Assert.IsTrue(MapAutoFarm.EnteredBattle());
            Assert.IsTrue(MapAutoFarm.Busy);
            Assert.IsFalse(MapAutoFarm.Pause());
            Assert.AreEqual(("Tự động", ""), MapAutoFarm.BarText(true, 0));
            Assert.AreEqual(MapAutoFarm.BarTap.Ignored, MapAutoFarm.TapBar(true, true, 5, 0, 0));
            MapAutoFarm.LeftBattle();
            Assert.AreEqual(FarmPhase.AfterBattle, MapAutoFarm.Phase);
            MapAutoFarm.Phase = FarmPhase.Seeking;
            MapAutoFarm.Pause();
            Assert.AreEqual(("Tạm dừng - còn 1:02:03", "Tiếp tục"), MapAutoFarm.BarText(false, 0));
        }

        [Test]
        public void Bar_taps_stop_resume_or_open_the_window()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.AreEqual(MapAutoFarm.BarTap.Window, MapAutoFarm.TapBar(false, true, 5, 0, 0));
            Assert.AreEqual(MapAutoFarm.BarTap.Stopped, MapAutoFarm.TapBar(true, true, 5, 0, 0));
            Assert.AreEqual(FarmPhase.Off, MapAutoFarm.Phase);
            Assert.AreEqual(MapAutoFarm.BarTap.Ignored, MapAutoFarm.TapBar(false, true, 5, 0, 0));
        }

        [Test]
        public void Server_push_that_is_not_running_stops_and_the_battle_button_sends_2_2()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Push, true, 99), 10);
            Assert.AreEqual(FarmPhase.Seeking, MapAutoFarm.Phase, "qua 0:00: vẫn chạy, giờ mới");
            MapAutoFarm.OnStatus(St(AutoMessages.Push, false, 0, 0, AutoFarmSpec.Text.OutOfTime), 20);
            Assert.AreEqual(FarmPhase.Off, MapAutoFarm.Phase);
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.OutOfTime }, _toasts);

            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            MapAutoFarm.EnteredBattle();
            _sent.Clear();
            MapAutoFarm.BattleStop(0);
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopBattle), (_sent[0].kind, _sent[0].extra));
            Assert.AreEqual(FarmPhase.Off, MapAutoFarm.Phase);
        }

        [Test]
        public void Failed_challenges_skip_the_mob_go_back_to_seeking_then_stop()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int i = 1; i < AutoFarmSpec.Loop.ChallengeTries; i++)
            {
                MapAutoFarm.Phase = FarmPhase.Challenging;
                MapAutoFarm.ChallengeFailed(40 + i, 1000);
                Assert.AreEqual(FarmPhase.Seeking, MapAutoFarm.Phase);
                Assert.IsTrue(MapAutoFarm.Skipped(40 + i, 1000), "không đánh lại ngay con vừa từ chối");
            }
            Assert.IsFalse(MapAutoFarm.Skipped(41, 1000 + AutoFarmSpec.Loop.UnreachableMs), "hết hạn thì thử lại");
            Assert.IsFalse(MapAutoFarm.Skipped(99, 1000));
            MapAutoFarm.Phase = FarmPhase.Challenging;
            MapAutoFarm.ChallengeFailed(-1, 1000);
            Assert.AreEqual(FarmPhase.Off, MapAutoFarm.Phase);
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.CantEnter }, _toasts);
        }

        [Test]
        public void A_missed_swing_goes_back_to_seeking_without_stopping_and_skips_only_a_mob_never_hit()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int round = 0; round < 3 * AutoFarmSpec.Loop.ChallengeTries; round++)
            {
                MapAutoFarm.Phase = FarmPhase.Challenging;
                MapAutoFarm.SwingMissed(100 + round, 1000);
                Assert.AreEqual(FarmPhase.Seeking, MapAutoFarm.Phase, "trượt nhiều con khác nhau: vẫn chạy");
            }
            Assert.AreEqual(0, MapAutoFarm.ChallengeFails, "trượt không tính là thách đấu hỏng");
            Assert.IsEmpty(_toasts);
            for (int i = 0; i < AutoFarmSpec.Loop.ChallengeTries; i++)
            {
                Assert.IsFalse(MapAutoFarm.Skipped(7, 1000));
                MapAutoFarm.Phase = FarmPhase.Challenging;
                MapAutoFarm.SwingMissed(7, 1000);
            }
            Assert.IsTrue(MapAutoFarm.Skipped(7, 1000), "trượt mãi cùng một con: bỏ con đó một lúc");
            Assert.AreEqual(FarmPhase.Seeking, MapAutoFarm.Phase);
            MapAutoFarm.SwingMissed(8, 1000);
            Assert.AreEqual(FarmPhase.Seeking, MapAutoFarm.Phase, "không đang chém thì bỏ qua");
        }

        [Test]
        public void A_battle_wins_back_the_challenge_count()
        {
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int round = 0; round < 3; round++)
            {
                for (int i = 1; i < AutoFarmSpec.Loop.ChallengeTries; i++)
                {
                    MapAutoFarm.Phase = FarmPhase.Challenging;
                    MapAutoFarm.ChallengeFailed(i, 0);
                }
                Assert.IsTrue(MapAutoFarm.EnteredBattle());
                MapAutoFarm.LeftBattle();
                MapAutoFarm.Phase = FarmPhase.Seeking;
            }
            Assert.AreEqual(FarmPhase.Seeking, MapAutoFarm.Phase);
        }

        [Test]
        public void Only_a_seeking_or_challenging_run_makes_an_auto_battle()
        {
            Assert.IsFalse(MapAutoFarm.EnteredBattle(), "tắt");
            MapAutoFarm.Begin(Mobs(7), 5, 0);
            Assert.IsFalse(MapAutoFarm.EnteredBattle(), "đang chờ server");
            Assert.AreEqual(FarmPhase.Waiting, MapAutoFarm.Phase);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.IsTrue(MapAutoFarm.Pause());
            Assert.IsFalse(MapAutoFarm.EnteredBattle(), "tạm dừng: người chơi tự đánh tay");
            Assert.AreEqual(FarmPhase.Paused, MapAutoFarm.Phase);
            MapAutoFarm.Resume(5, 0, 0);
            MapAutoFarm.OnStatus(St(AutoMessages.Start, true), 0);
            MapAutoFarm.Phase = FarmPhase.Challenging;
            Assert.IsTrue(MapAutoFarm.EnteredBattle());
            Assert.AreEqual(FarmPhase.Battle, MapAutoFarm.Phase);
        }

        [Test]
        public void Settings_round_trip_and_flags_follow_sqc_a()
        {
            var s = new AutoSettings { Mobs = new List<int> { 3, 9 }, Skill = 2003, Potion = false, PotionPct = 45, Level = 0, PieceOrder = new[] { 6, 5, 4, 3, 2, 1, 0 } };
            Assert.AreEqual(AutoFarmSpec.FlagSkill, s.Flags);
            AutoSettings back = AutoSettings.Parse(s.Write());
            CollectionAssert.AreEqual(s.Mobs, back.Mobs);
            Assert.AreEqual((2003, false, 45, 0), (back.Skill, back.Potion, back.PotionPct, back.Level));
            CollectionAssert.AreEqual(s.PieceOrder, back.PieceOrder);
            Assert.IsNull(AutoSettings.Parse("1;2"));
            Assert.IsNull(AutoSettings.Parse("1;2;1;30;1;0,0,1,2,3,4,5"), "thứ tự lặp");
            Assert.AreEqual(AutoFarmSpec.FlagSkill | AutoFarmSpec.FlagPotion, Mobs(1).Flags);
        }

        static MapLayout Floor()
        {
            const int rows = 8, cols = 30;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static PlatformBody Stand(MapLayout layout, float x)
        {
            var body = new PlatformBody(layout, x, 6 * MapSpec.ClientTile);
            for (int i = 0; i < 60; i++) body.Step();
            return body;
        }

        [Test]
        public void Seek_is_in_range_only_when_the_swing_box_faces_the_mob()
        {
            PlatformBody body = Stand(Floor(), 200);
            var mob = MobWalker.AtTile(0, 0, 40, 40, 0, 0);
            mob.X = (int)(body.X + PhysicsSpec.Width / 2);
            mob.Y = (int)(body.Y - mob.Height);
            body.FacingRight = true;
            Assert.IsTrue(AutoSeek.InRange(body, mob));
            body.FacingRight = false;
            Assert.IsFalse(AutoSeek.InRange(body, mob), "quay lưng lại thì chém không trúng");
        }

        [Test]
        public void Seek_walks_to_a_mob_on_the_floor_through_the_key_feed()
        {
            PlatformBody body = Stand(Floor(), 200);
            var keys = new KeyFeed();
            keys.Down = code =>
            {
                body.KeyDown(code);
                return false;
            };
            keys.Up = code => body.KeyUp(code);
            body.KeyTableCleared = keys.Clear;
            var mob = MobWalker.AtTile(0, 0, 40, 40, 0, 0);
            mob.X = 900;
            mob.Y = (int)(body.Y - mob.Height);
            var seek = new AutoSeek();
            AutoSeek.Outcome last = AutoSeek.Outcome.Walking;
            for (int t = 0; t < 400 && last != AutoSeek.Outcome.InRange; t++)
            {
                last = seek.Tick(body, keys, mob, 1, out int mask);
                if (last == AutoSeek.Outcome.Lost) break;
                keys.Stick(last == AutoSeek.Outcome.Walking ? mask : 0);
                body.Step();
            }
            Assert.AreEqual(AutoSeek.Outcome.InRange, last);
            Assert.IsTrue(body.X > 600, "đã đi về phía quái");
        }

        [Test]
        public void Session_reset_stops_map_auto_and_clears_the_potion_flag()
        {
            int released = -1;
            MapAutoFarm.TargetMob = 7;
            MapAutoFarm.StatusText = "x";
            MapAutoFarm.Phase = BattleFlowSpec.AutoStop.Idle + 1;
            MapAutoFarm.HoldingKey = true;
            MapAutoFarm.KeyUp = k => released = k;
            AutoPlay.Settings.PotionTaken = true;
            try
            {
                MapAutoFarm.Reset(1234);
                Assert.AreEqual((BattleFlowSpec.AutoStop.NoTarget, (string)null, BattleFlowSpec.AutoStop.Idle, 1234L), (MapAutoFarm.TargetMob, MapAutoFarm.StatusText, MapAutoFarm.Phase, MapAutoFarm.StoppedAtMs), "sqb.reset 0x19bd0a8 → sqb.j()");
                Assert.IsFalse(AutoPlay.Settings.PotionTaken, "→ sqa.a(): j = 0 (sb_reset.out)");
                Assert.AreEqual(BattleFlowSpec.AutoStop.HeldKey, released);
                Assert.IsFalse(MapAutoFarm.HoldingKey);
            }
            finally
            {
                MapAutoFarm.KeyUp = null;
                MapAutoFarm.HoldingKey = false;
                MapAutoFarm.Stop(0);
            }
        }

        public class StopResets
        {
            AutoPlayConfig _auto;

            [SetUp]
            public void Begin()
            {
                _auto = AutoPlay.Settings;
                AutoPlay.Settings = new AutoPlayConfig();
                MapAttack.ResetFrame();
                MapAutoFarm.Stop(0);
            }

            [TearDown]
            public void End()
            {
                AutoPlay.Settings = _auto;
                MapAttack.ResetFrame();
                MapAutoFarm.Stop(0);
            }

            [Test]
            public void Stopping_auto_resets_the_map_auto_farm_like_sqb_j()
            {
                MapAutoFarm.TargetMob = 3;
                MapAutoFarm.StatusText = "x";
                MapAutoFarm.Phase = 2;
                MapAutoFarm.Stop(0);
                Assert.AreEqual(BattleFlowSpec.AutoStop.NoTarget, MapAutoFarm.TargetMob);
                Assert.IsNull(MapAutoFarm.StatusText);
                Assert.AreEqual(0, MapAutoFarm.Phase);
            }

            [Test]
            public void Potion_flag_clears_on_leave_and_on_auto_farm_reset()
            {
                AutoPlay.Settings.PotionTaken = true;
                MapAutoFarm.Stop(0);
                Assert.IsTrue(AutoPlay.Settings.PotionTaken, "sqb.j() không xoá cờ j");
                MapAutoFarm.Reset(0);
                Assert.IsFalse(AutoPlay.Settings.PotionTaken, "sqb.reset → sqa.a()");
                AutoPlay.Settings.PotionTaken = true;
                AutoPlay.Clear();
                Assert.IsFalse(AutoPlay.Settings.PotionTaken, "sqmb.v21 → sqa.a()");
            }
        }

        public class StopReleasesKey
        {
            static void ClearFarm()
            {
                MapAutoFarm.HoldingKey = false;
                MapAutoFarm.KeyUp = null;
                MapAutoFarm.PathWalking = null;
                MapAutoFarm.StopPathWalk = null;
                MapAutoFarm.Stop(0);
            }

            [SetUp]
            public void Begin()
            {
                MapAttack.ResetFrame();
                ClearFarm();
            }

            [TearDown]
            public void End()
            {
                MapAttack.ResetFrame();
                ClearFarm();
            }

            [Test]
            public void Map_auto_farm_stop_releases_key_95_stops_path_walk_and_stamps_time()
            {
                var keys = new List<int>();
                int stops = 0;
                bool walking = true;
                MapAutoFarm.KeyUp = k => keys.Add(k);
                MapAutoFarm.PathWalking = () => walking;
                MapAutoFarm.StopPathWalk = () => { stops++; walking = false; };
                MapAutoFarm.HoldingKey = true;
                MapAutoFarm.TargetMob = 2;
                MapAutoFarm.StatusText = "q";
                MapAutoFarm.Phase = 3;
                MapAutoFarm.Stop(777000);
                CollectionAssert.AreEqual(new[] { BattleFlowSpec.AutoStop.HeldKey }, keys, "sqb.m: e_(95) khi L");
                Assert.AreEqual(95, BattleFlowSpec.AutoStop.HeldKey);
                Assert.IsFalse(MapAutoFarm.HoldingKey, "L = false");
                Assert.AreEqual(1, stops, "com.mh.b.sqa.e() khi b()");
                Assert.AreEqual((BattleFlowSpec.AutoStop.NoTarget, (string)null, BattleFlowSpec.AutoStop.Idle, 777000L),
                    (MapAutoFarm.TargetMob, MapAutoFarm.StatusText, MapAutoFarm.Phase, MapAutoFarm.StoppedAtMs), "G, Q = null; sqb.b(0): C = 0, I = now");
                MapAutoFarm.Stop(778000);
                Assert.AreEqual(1, keys.Count, "không giữ phím: không nhả");
                Assert.AreEqual(1, stops, "không đi đường: không tắt");
                Assert.AreEqual(778000L, MapAutoFarm.StoppedAtMs);
            }
        }
    }
}
