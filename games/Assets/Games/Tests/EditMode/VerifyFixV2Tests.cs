using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Controls;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Core.Specs;
using Games.Core.World;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using Random = System.Random;

namespace Games.Tests
{
    public class VerifyFixV2Tests
    {
        AutoPlayConfig _auto;
        bool _buff;

        [SetUp]
        public void Begin()
        {
            _auto = AutoPlay.Settings;
            AutoPlay.Settings = new AutoPlayConfig();
            _buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
            MapAttack.ResetFrame();
            MapAutoFarm.Stop(0);
        }

        [TearDown]
        public void End()
        {
            AutoPlay.Settings = _auto;
            OfflineBattle.BuffPlayer = _buff;
            MapAttack.ResetFrame();
            MapAutoFarm.Stop(0);
        }

        static SkillTree _tree;
        static SkillTree Tree => _tree ??= SkillTree.Parse(System.IO.File.ReadAllText("Assets/Games/Resources/SkillTree.txt"));

        [Test]
        public void Prerequisite_line_shows_only_while_the_skill_is_unlearned()
        {
            List<SkillDef> t = Tree.Tree(1);
            Assert.IsTrue(SkillRules.Detail(Tree.Get(1004), 0, t).Contains("+ Phải học: Liệt Hỏa Chi Kiếm"), "cấp 0");
            foreach (int level in new[] { 1, 2, 4 })
                Assert.IsFalse(SkillRules.Detail(Tree.Get(1004), level, t).Exists(l => l.StartsWith("+ Phải học")), "sqm.a2: cấp " + level);
        }

        [Test]
        public void Map_tick_counter_wraps_at_10001_and_gates_every_fourth_tick()
        {
            var passed = new List<int>();
            for (int i = 0; i < 10002; i++)
            {
                MapAttack.AdvanceFrame();
                if (i >= 9998 && MapAttack.SelectTick(MapAttack.Frame)) passed.Add(MapAttack.Frame);
            }
            Assert.AreEqual(1, MapAttack.Frame, "10000 → 0 → 1");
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

        [Test]
        public void Other_players_sample_truncates_like_fcvtzs()
        {
            var t = new PlayerTrack();
            t.Push(new PlayerMove { Id = 1, X = 110, Y = 600, State = 1, TimeMs = 1000 });
            t.Push(new PlayerMove { Id = 1, X = 100, Y = 589, State = 1, TimeMs = 1120 });
            PlayerPose p = t.Sample(1000 + PlayerTrackSpec.DelayMs + 40);
            Assert.AreEqual((int)(110 + (100 - 110) * (40 / 120f)), p.X);
            Assert.AreEqual(106, p.X, "106,67 → 106, không làm tròn lên");
            Assert.AreEqual(596, p.Y, "596,33 → 596");
        }

        [Test]
        public void Joystick_release_is_a_map_tap_only_when_short_and_not_dragged()
        {
            Assert.IsTrue(Stick.IsTap(false, 250, HudControlsSpec.Stick.TapMs));
            Assert.IsFalse(Stick.IsTap(false, 251, HudControlsSpec.Stick.TapMs));
            Assert.IsFalse(Stick.IsTap(true, 100, HudControlsSpec.Stick.TapMs));
            float slop = HudControlsSpec.Stick.DeadZone;
            Assert.AreEqual(10.5f, slop, 1e-4);
            Assert.IsFalse(Stick.Dragged(10.5f, 0, slop), "10,5 chưa ra khỏi vùng chết");
            Assert.IsTrue(Stick.Dragged(10.6f, 0, slop));
        }

        [Test]
        public void Zone_arrow_follows_sqfq_j()
        {
            Assert.IsTrue(HudLogic.ZoneArrow(false, null, 1));
            Assert.IsTrue(HudLogic.ZoneArrow(false, new[] { 5, 7, 9 }, 8));
            Assert.IsFalse(HudLogic.ZoneArrow(false, new[] { 5, 7, 9 }, 7), "sqm.a(id): bản đồ trong danh sách");
            Assert.IsFalse(HudLogic.ZoneArrow(true, null, 1), "sqae.a().o() != null");
            Assert.AreEqual(16f, HudClusterSpec.MapNameSize);
        }

        static void Near(float[] want, float[] got)
        {
            Assert.AreEqual(want.Length, got.Length);
            for (int i = 0; i < want.Length; i++) Assert.AreEqual(want[i], got[i], 1e-3, "toast " + i);
        }

        [Test]
        public void Toast_stack_matches_sqv_a5()
        {
            Near(new[] { 268f }, UiKit.ToastBottoms(500, new[] { 44f }));
            Near(new[] { 257f }, UiKit.ToastBottoms(500, new[] { 66f }));
            Near(new[] { 310f, 260f }, UiKit.ToastBottoms(500, new[] { 44f, 44f }));
            Near(new[] { 310f, 260f, 210f }, UiKit.ToastBottoms(500, new[] { 44f, 44f, 44f }));
            Near(new[] { 8f }, UiKit.ToastBottoms(500, new[] { 400f }));
            Near(new[] { 320f, 164f, 8f }, UiKit.ToastBottoms(500, new[] { 150f, 150f, 150f }));
            Near(new[] { 341.2f, 291.2f }, UiKit.ToastBottoms(540, new[] { 44f, 44f }));
            Near(new[] { 320f, 164f, 8f }, UiKit.ToastBottoms(540, new[] { 150f, 150f, 150f }));
            Assert.AreEqual(291.2f, UiKit.ToastBottoms(540, new[] { 44f })[0], 1e-3);
            float[] three = UiKit.ToastBottoms(540, new[] { 44f, 44f, 44f });
            Assert.AreEqual(350f, three[0], 1e-3);
            Assert.AreEqual(300f, three[1], 1e-3);
            Assert.AreEqual(250f, three[2], 1e-3);
            Assert.AreEqual(194f, UiKit.ToastBottoms(540, new[] { 200f })[0], 1e-3);
        }

        [Test]
        public void Stopping_auto_resets_the_map_auto_farm_like_sqb_j()
        {
            MapAutoFarm.TargetMob = 3;
            MapAutoFarm.Q = "x";
            MapAutoFarm.Phase = 2;
            MapAutoFarm.Stop(0);
            Assert.AreEqual(BattleFlowSpec.AutoStop.NoTarget, MapAutoFarm.TargetMob);
            Assert.IsNull(MapAutoFarm.Q);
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

        sealed class Stage : IBattleStage
        {
            public int Requests;
            public void FillBoard(Board board) { }
            public void ClearBoard(Board board) { }
            public void SwapPieces(Move move) { }
            public void SwapBack(Move move) { }
            public void ClearWave(Wave wave, int index, int side) { }
            public void DropWave(Wave wave) { }
            public void ShowTurn(int side, bool changed) { }
            public void ShowCount(int side, int count) { }
            public void ClockStarted(int startTick, int turnMs) { }
            public void ClockStopped() { }
            public void ShowHint(Move move) { }
            public void HideHint() { }
            public void ApplyUnits(MoveResult result) { }
            public bool FightersSettled => true;
            public void TakeEnd(bool won) { }
            public void ShowEnd(bool won) { }
            public void ShowNoMoves() { }
            public void Leave() { }
            public void MobGlide(Move move) { }
            public void MobCursor(Move move) { }
            public void Waiting(bool on) { }
            public void Sound(string key) { }
            public void SendSwap(Move move) { }
            public void SendSkill(int skill) { }
            public void SendItem(int slot) { }
            public int CastSkill(MoveResult result) => 0;
            public void RequestMobMove() => Requests++;
        }

        static (OfflineBattle battle, BattleFlow flow, Stage stage) Flow(bool playerFirst)
        {
            var battle = new OfflineBattle(new Random(9));
            BattleStart start = battle.Open("hero", 30, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = playerFirst });
            var stage = new Stage();
            var flow = new BattleFlow(stage, start, new Random(1));
            flow.Begin();
            return (battle, flow, stage);
        }

        [Test]
        public void Only_the_first_turn_delays_c2s_14_and_a_new_turn_clears_the_delay()
        {
            (_, BattleFlow flow, Stage stage) = Flow(false);
            flow.OnTurn(false);
            for (int i = 0; i < BattleFlowSpec.FillWait + 2; i++) flow.Tick();
            Assert.AreEqual(BattleFlowSpec.Mob.RequestDelay, flow.MobDelay, "lượt đầu: chờ 25");
            for (int i = 0; i < BattleFlowSpec.TurnWaitMob + 1; i++) flow.Tick();
            Assert.AreEqual(BattleFlow.Input, flow.State);
            Assert.AreEqual(0, stage.Requests);
            Assert.Greater(flow.MobDelay, 0);
            flow.OnTurn(false);
            Assert.AreEqual(1, stage.Requests, "lượt sau gửi ngay");
            Assert.AreEqual(0, flow.MobDelay, "gói lượt mới xoá đếm");
            for (int i = 0; i < 40; i++) flow.Tick();
            Assert.AreEqual(1, stage.Requests, "đếm cũ không bắn nữa");
        }

        static Outcome Runs(short piece, params int[] lengths)
        {
            var o = new Outcome();
            int k = Piece.KindIndex(piece);
            foreach (int n in lengths)
            {
                o.Runs.Add((piece, n));
                o.Cleared[k] += n;
                o.InRuns[k] += n;
            }
            return o;
        }

        [Test]
        public void Mana_uses_a_real_base_rounded_once_per_move()
        {
            double x = OfflineBattleSpec.Mana.Player;
            Assert.AreEqual(8, OfflineBattle.Gains(Runs(Piece.YinYang, 3), x).mana);
            Assert.AreEqual(13, OfflineBattle.Gains(Runs(Piece.YinYang, 4), x).mana);
            Assert.AreEqual(15, OfflineBattle.Gains(Runs(Piece.YinYang, 3, 3), x).mana, "một lần làm tròn: 15,4 → 15");
            Assert.AreEqual(23, OfflineBattle.Gains(Runs(Piece.YinYang, 5), x).mana);
            Assert.AreEqual(23, OfflineBattle.Gains(Runs(Piece.YinYang, 3, 3, 3), x).mana);
            Assert.AreEqual(21, OfflineBattle.Gains(Runs(Piece.YinYang, 3, 4), x).mana);
            int k = Piece.KindIndex(Piece.YinYang);
            int[] want = { 3, 5, 8, 10 };
            for (int n = 1; n <= 4; n++)
            {
                var o = new Outcome();
                o.Cleared[k] = n;
                Assert.AreEqual(want[n - 1], OfflineBattle.Gains(o, x).mana, "viên rời " + n);
            }
            double m = OfflineBattleSpec.Mana.Mob;
            Assert.AreEqual(6, OfflineBattle.Gains(Runs(Piece.YinYang, 3), m).mana);
            Assert.AreEqual(11, OfflineBattle.Gains(Runs(Piece.YinYang, 4), m).mana);
            Assert.AreEqual(13, OfflineBattle.Gains(Runs(Piece.YinYang, 3, 3), m).mana);
        }

        [Test]
        public void Hearts_and_peaches_scale_by_run_like_mana()
        {
            int heart = 3 * OfflineBattleSpec.HeartHeal, peach = 3 * OfflineBattleSpec.PeachPower;
            Assert.AreEqual(heart, OfflineBattle.Gains(Runs(Piece.Heart, 3), 8).heal);
            Assert.AreEqual((int)Math.Round(heart * 5 / 3.0, MidpointRounding.AwayFromZero), OfflineBattle.Gains(Runs(Piece.Heart, 4), 8).heal);
            Assert.AreEqual(heart * 3, OfflineBattle.Gains(Runs(Piece.Heart, 5), 8).heal);
            Assert.AreEqual(25, OfflineBattle.Gains(Runs(Piece.Peach, 4), 8).power, "đào chuỗi 4 = 25 khi cơ số 15");
            Assert.AreEqual(peach * 3, OfflineBattle.Gains(Runs(Piece.Peach, 5), 8).power);
        }

        [Test]
        public void Skill_hit_is_sword_damage_times_three_plus_destroyed_swords_doubled_when_full_plus_flat()
        {
            Assert.AreEqual(207, OfflineBattle.SkillHit(39, 1, false, 51), "trận 78: 207 = 117 + 39 + 51");
            Assert.AreEqual(285, OfflineBattle.SkillHit(39, 0, true, 51), "trận 78 đầy: 2·117 + 51");
            Assert.AreEqual(11, OfflineSkillEffects.FlatDamage("Tấn công và gây 11 sát thương cho đối phương, đồng thời phá hủy từ 1 đến 2 vùng 2x2 các quân cờ."));
            Assert.AreEqual(0, OfflineSkillEffects.FlatDamage("Phục hồi 10% sinh lực"));
        }
    }
}
