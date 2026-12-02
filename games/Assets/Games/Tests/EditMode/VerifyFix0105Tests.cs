using System;
using System.Collections.Generic;
using System.IO;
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
using UnityEngine;
using Random = System.Random;

namespace Games.Tests
{
    public class VerifyFix0105Tests
    {
        static SkillTree _tree;
        static SkillTree Tree => _tree ??= SkillTree.Parse(File.ReadAllText("Assets/Games/Resources/SkillTree.txt"));

        bool _buff;
        GameObject _host;

        [SetUp]
        public void Begin()
        {
            _buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
        }

        [TearDown]
        public void End()
        {
            OfflineBattle.BuffPlayer = _buff;
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
        }

        [Test]
        public void Auto_select_runs_every_fourth_tick_and_the_screen_test_keeps_a_10_margin()
        {
            Assert.IsTrue(MapAttack.SelectTick(0));
            Assert.IsFalse(MapAttack.SelectTick(1));
            Assert.IsFalse(MapAttack.SelectTick(2));
            Assert.IsFalse(MapAttack.SelectTick(3));
            Assert.IsTrue(MapAttack.SelectTick(8), "sqla.f % 4 == 0");
            Assert.IsTrue(MapAttack.OnScreen((1290, 500), -800, -300, 500, 400), "|cam| + view − 10 = 1290");
            Assert.IsFalse(MapAttack.OnScreen((1300, 500), -800, -300, 500, 400), "giả lập sqlp.o: 1300 ra khỏi màn");
            Assert.IsTrue(MapAttack.OnScreen((810, 310), -800, -300, 500, 400));
            Assert.IsFalse(MapAttack.OnScreen((809, 500), -800, -300, 500, 400));
            Assert.IsFalse(MapAttack.OnScreen((1000, 691), -800, -300, 500, 400));
        }

        static PlayerMove Move(long t, int state) => new PlayerMove { Id = 1, X = 10, Y = 10, State = state, TimeMs = t };

        static PlayerTrack OneQueued(int queuedState)
        {
            var track = new PlayerTrack();
            track.Push(Move(0, 1));
            track.Push(Move(1000, queuedState));
            track.Sample(999 + PlayerTrackSpec.DelayMs);
            Assert.AreEqual(1, track.Queued, "phần tử đầu đã tới, còn đúng một phần tử chờ");
            return track;
        }

        [Test]
        public void A_far_update_pulls_the_single_queued_one_closer()
        {
            foreach (int state in new[] { 0, 2, 4, 7 })
            {
                PlayerTrack t = OneQueued(state);
                t.Push(Move(1300, 1));
                Assert.AreEqual(1260, t[t.Count - 2].TimeMs, "trạng thái chờ " + state + ": max(e, t − 40)");
                Assert.AreEqual(1300, t[t.Count - 1].TimeMs);
            }
            foreach (int state in new[] { 1, 3, 5, 6, 8 })
            {
                PlayerTrack t = OneQueued(state);
                t.Push(Move(1181, 0));
                Assert.AreEqual(1061, t[t.Count - 2].TimeMs, "trạng thái chờ " + state + ": max(e, t − 120)");
            }
            PlayerTrack near = OneQueued(1);
            near.Push(Move(1180, 1));
            Assert.AreEqual(1000, near[near.Count - 2].TimeMs, "gap 180 không chỉnh phần tử chờ");
            Assert.AreEqual(1126, near[near.Count - 1].TimeMs);
            var two = new PlayerTrack();
            two.Push(Move(0, 1));
            two.Push(Move(1000, 1));
            Assert.AreEqual(2, two.Queued);
            two.Push(Move(1300, 1));
            Assert.AreEqual(1000, two[1].TimeMs, "hai phần tử chờ thì không chỉnh");
            Assert.AreEqual(40, PlayerTrack.QueueLead(0));
            Assert.AreEqual(120, PlayerTrack.QueueLead(8));
        }

        [Test]
        public void Other_player_x_smoothing_uses_the_rounded_box_left()
        {
            Assert.AreEqual(118.5f, PlayerView.SmoothedX(113.5f, 124.5f, 0.5f), 1e-4, "trái 101 → 112: rint(−5,5) = −6");
            Assert.AreEqual(124.5f, PlayerView.SmoothedX(113.5f, 124.5f, 1));
            Assert.AreEqual(400.5f, PlayerView.SmoothedX(100.5f, 400.5f, 0.2f), "bước > 96: vẽ ngay");
        }

        [Test]
        public void Joystick_ring_floats_past_94_5_and_clamps_87_5()
        {
            Assert.AreEqual(94.5f, HudControlsSpec.Stick.FloatBeyond, 1e-4);
            Assert.AreEqual(87.5f, HudControlsSpec.Stick.FloatHalf, 1e-4);
            Assert.AreEqual(122, HudControlsSpec.Stick.RestUp);
            Assert.AreEqual((299f, 122f), Stick.Float(199, 122, 299, 122, 94.5f, 87.5f, 1068, 500));
            Assert.AreEqual((87.5f, 87.5f), Stick.Float(199, 122, 50, 30, 94.5f, 87.5f, 1068, 500));
            Assert.AreEqual((980.5f, 412.5f), Stick.Float(199, 122, 1060, 495, 94.5f, 87.5f, 1068, 500));
            Assert.AreEqual((199f, 122f), Stick.Float(199, 122, 287, 122, 94.5f, 87.5f, 1068, 500), "dx 88: giữ tâm");
            Assert.AreEqual((199f, 122f), Stick.Float(199, 122, 293.5f, 122, 94.5f, 87.5f, 1068, 500), "≤ 94,5 là trong");
            Assert.AreEqual(270, HudControlsSpec.Stick.AreaHeight(540), "vùng chạm cao H/2");
        }

        [Test]
        public void Stage_size_follows_extend_viewport_960_by_500()
        {
            Assert.AreEqual((960, 540), StageSize.Of(1920, 1080));
            Assert.AreEqual((960, 540), StageSize.Of(2560, 1440));
            Assert.AreEqual((1000, 500), StageSize.Of(1400, 700));
            Assert.AreEqual((983, 500), StageSize.Of(722, 367));
            Assert.AreEqual((1068, 500), StageSize.Of(2307, 1080));
            Assert.AreEqual((1111, 500), StageSize.Of(2400, 1080));
            Assert.AreEqual((1083, 500), StageSize.Of(2340, 1080));
            Assert.AreEqual((960, 720), StageSize.Of(1024, 768));
        }

        [Test]
        public void Chat_button_x_follows_the_stage_width_past_1178()
        {
            Assert.AreEqual(305, HudLogic.ChatButtonX(1068), 1e-4);
            Assert.AreEqual(305, HudLogic.ChatButtonX(889), 1e-4);
            Assert.AreEqual(305, HudLogic.ChatButtonX(1178), 1e-4);
            Assert.AreEqual(316, HudLogic.ChatButtonX(1200), 1e-4);
            Assert.AreEqual(366, HudLogic.ChatButtonX(1300), 1e-4);
        }

        [Test]
        public void Quick_row_has_four_icons_by_default_and_sizes_itself_by_count()
        {
            Assert.IsFalse(new HudState().QuickRowFull, "sqh.d khởi −1 → P = 0");
            Assert.AreEqual(226, HudClusterSpec.Row.Width(4));
            Assert.AreEqual(new Rect(842, 82, 226, 64), HudClusterSpec.Row.Backing(4));
            Assert.AreEqual(new Rect(816, 82, 26, 40), HudClusterSpec.Row.Toggle(4));
            Assert.AreEqual(new Rect(762, 82, 26, 40), HudClusterSpec.Row.Toggle(5));
            Assert.AreEqual(852, HudClusterSpec.Row.IconX(4, 0));
            Assert.AreEqual(1014, HudClusterSpec.Row.IconX(4, 3));
            Assert.AreEqual(798, HudClusterSpec.Row.IconX(5, 0));
        }

        [Test]
        public void Zone_arrow_sits_at_124_10_and_the_text_centres_without_it()
        {
            Assert.AreEqual(new Rect(124, 10, 14, 10), HudClusterSpec.Zone.ArrowRect);
            Assert.AreEqual(986, HudClusterSpec.Zone.Box.x + HudClusterSpec.Zone.Text.center.x, 1e-4);
            Assert.AreEqual(993, HudClusterSpec.Zone.Box.x + HudClusterSpec.Zone.TextNoArrow.center.x, 1e-4);
            Assert.IsTrue(new HudState().ZoneArrow);
        }

        [Test]
        public void A_diagonal_tie_drags_horizontally()
        {
            Assert.AreEqual(new Move(3, 3, 3, 4), BoardView.DragMove(3 * 8 + 3, 4 * 8 + 4));
            Assert.AreEqual(new Move(3, 3, 3, 4), BoardView.DragMove(3 * 8 + 3, 2 * 8 + 4));
            Assert.AreEqual(new Move(3, 3, 3, 2), BoardView.DragMove(3 * 8 + 3, 4 * 8 + 2));
            Assert.AreEqual(new Move(3, 3, 3, 2), BoardView.DragMove(3 * 8 + 3, 2 * 8 + 2));
            Assert.AreEqual(new Move(3, 3, 4, 3), BoardView.DragMove(3 * 8 + 3, 5 * 8 + 4), "(1, 2) → xuống");
        }

        [Test]
        public void Turn_banners_use_0_6_and_other_banners_0_8_for_size_and_shift()
        {
            Assert.AreEqual(0.6f, BattleGeometry.BannerFactor(BattleBannerSpec.Mine, 24), 1e-6);
            Assert.AreEqual(0.6f, BattleGeometry.BannerFactor(BattleBannerSpec.Theirs, 30), 1e-6);
            Assert.AreEqual(0.8f, BattleGeometry.BannerFactor(BattleBannerSpec.NoMove, 24), 1e-6);
            Assert.AreEqual(0.8f, BattleGeometry.BannerFactor(BattleBannerSpec.Waiting, 30), 1e-6);
            Assert.AreEqual(48 / 52f, BattleGeometry.BannerFactor(BattleBannerSpec.Mine, 48), 1e-6);
            Assert.AreEqual(1.3f, BattleGeometry.BannerFactor(BattleBannerSpec.Count, 80), 1e-6);
        }

        [Test]
        public void Hint_phase_only_advances_while_shown_and_the_cursor_glides_one_cell_at_two_and_three()
        {
            _host = new GameObject("Host", typeof(RectTransform));
            var b = new BoardView(_host.transform, 0, 0, BattleBoardSpec.Cell, 0) { CanTouch = () => true };
            for (int i = 0; i < 3; i++) b.Step();
            Assert.AreEqual(0, b.HintPhase, "ẩn thì không tăng");
            b.ShowHint(new Move(1, 1, 1, 2));
            b.Step();
            b.Step();
            Assert.AreEqual(2, b.HintPhase);
            b.HideHint();
            b.Step();
            Assert.AreEqual(2, b.HintPhase);
            b.ShowHint(new Move(1, 1, 1, 2));
            Assert.AreEqual(2, b.HintPhase, "hiện lại không đặt về 0");
            Assert.AreEqual(1, BoardView.GlideStep(0, 1));
            Assert.AreEqual(1, BoardView.GlideStep(0, 2));
            Assert.AreEqual(1, BoardView.GlideStep(0, 3));
            Assert.AreEqual(2, BoardView.GlideStep(0, 4));
            Assert.AreEqual(3, BoardView.GlideStep(5, 0));
            Assert.AreEqual(4, BattleBoardSpec.Cursor.StartCell / 8);
            Assert.AreEqual(3, BattleBoardSpec.Cursor.StartCell % 8);
        }

        [Test]
        public void The_clock_keeps_the_last_number_when_time_goes_negative()
        {
            Assert.AreEqual(2, BattleClock.Shown(1500, 9));
            Assert.AreEqual(0, BattleClock.Shown(0, 1));
            Assert.AreEqual(1, BattleClock.Shown(-40, 1), "r < 0: giữ e");
            Assert.IsTrue(BattleClock.RedSeconds(5));
            Assert.IsFalse(BattleClock.RedSeconds(6));
        }

        [Test]
        public void Pressing_auto_in_battle_sends_1276_2_2_stops_auto_and_shows_the_sqad_toast()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            var screen = new BattleScreen();
            try
            {
                screen.Create(null, host.transform);
                screen.Root.gameObject.SetActive(true);
                var look = new Games.Core.Auth.CharacterRecord { name = "test", level = 15, element = 1 };
                var source = new OfflineBattleSource { Seed = 7 };
                BattleStart start = null;
                source.Started += s => start = s;
                source.Challenge(BattlePoses.Target(), look);
                for (int i = 0; i < 1000 && start == null; i++) source.Tick();
                Assume.That(start, Is.Not.Null);
                start.AutoFight = true;
                screen.Begin(start, source);
                Assume.That(screen.Controller != null && screen.Controller.Flow.AutoActive);
                MapAutoFarm.TargetMob = 3;
                HudDown auto = Array.Find(screen.Stage.Root.GetComponentsInChildren<HudDown>(true), b => b.name == BattleViewSpec.Buttons.Auto);
                Assert.IsNotNull(auto, "ô 0 là Tự chơi khi g = 1");
                Assert.IsNull(source.AutoStop);
                auto.OnPointerDown(null);
                Assert.AreEqual((2, 2), source.AutoStop.Value, "c2s/1276 [2][2] (sqa.h 0x19b2d00)");
                Assert.IsFalse(screen.Controller.Flow.AutoActive, "sqa.i = 1");
                Assert.AreEqual(BattleFlowSpec.AutoStop.NoTarget, MapAutoFarm.TargetMob, "sqb.i → sqb.j");
                Assert.AreEqual("Bạn tự đánh tiếp trận này.", BattleViewSpec.Buttons.AutoStopped, "sqad.a1 toast");
                Assert.IsTrue(Array.Exists(host.GetComponentsInChildren<UnityEngine.UI.Text>(true), t => t.text == BattleViewSpec.Buttons.AutoStopped));
            }
            finally
            {
                screen.OnHide();
                UnityEngine.Object.DestroyImmediate(host);
                MapAutoFarm.Stop(0);
            }
        }

        [Test]
        public void Upgrade_skill_carries_the_id_and_amount_1()
        {
            List<OwnedSkill> before = MockSkills.Current;
            try
            {
                var s = new HudState { Skills = MockSkills.Build(1, new[] { 1 }, Tree), SkillPoints = 5 };
                MockSkills.Upgrade(s, 1000, Tree, SkillTreeSpec.Check.UpgradeCount);
                Assert.AreEqual((1000, 1), MockSkills.LastUpgrade.Value, "c2s/1191 [mã][1]");
                Assert.AreEqual(2, s.Skills.Find(x => x.Id == 1000).Level);
            }
            finally
            {
                MockSkills.Current = before;
            }
        }

        [Test]
        public void Without_learned_skills_the_player_still_sends_nine_slots()
        {
            var battle = new OfflineBattle(new Random(1), null, Tree);
            BattleStart start = battle.Open("hero", 10, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 4, Button = true }, 4, null);
            Assert.AreEqual(9, start.Player.Skills.Length);
            Assert.AreEqual(4000, start.Player.Skills[0]);
            for (int i = 1; i < 9; i++) Assert.AreEqual(-1, start.Player.Skills[i]);
        }

        static Outcome Runs(params int[] lengths)
        {
            var o = new Outcome();
            int k = Piece.KindIndex(Piece.YinYang);
            foreach (int n in lengths)
            {
                o.Runs.Add((Piece.YinYang, n));
                o.Cleared[k] += n;
                o.InRuns[k] += n;
            }
            return o;
        }

        [Test]
        public void Mana_is_credited_per_run()
        {
            Assert.AreEqual(8, OfflineBattle.Gains(Runs(3), 8).mana);
            Assert.AreEqual(13, OfflineBattle.Gains(Runs(4), 8).mana, "≈ 5X/3");
            Assert.AreEqual(24, OfflineBattle.Gains(Runs(5), 8).mana, "3X");
            Assert.AreEqual(6, OfflineBattle.Gains(Runs(3), 6).mana);
            Assert.AreEqual(10, OfflineBattle.Gains(Runs(4), 6).mana);
            Assert.AreEqual(18, OfflineBattle.Gains(Runs(5), 6).mana);
            Assert.AreEqual(16, OfflineBattle.Gains(Runs(3, 3), 8).mana);
        }

        static Board Pattern()
        {
            var cells = new short[64];
            short[] kinds = { Piece.Sword, Piece.Heart, Piece.YinYang, Piece.Peach };
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++) cells[r * 8 + c] = kinds[(r + 2 * c) % 4];
            return new Board(cells);
        }

        [Test]
        public void Settle_records_runs_and_skill_destroyed_pieces()
        {
            Board b = Pattern();
            Assert.IsFalse(Rules.HasRun(b));
            for (int c = 0; c < 4; c++) b[c] = Piece.YinYang;
            Outcome o = Rules.Settle(b, new ListRefill(new[] { Piece.Sword, Piece.Heart, Piece.Sword, Piece.Heart }));
            CollectionAssert.AreEqual(new[] { (Piece.YinYang, 4) }, o.Runs);
            Assert.AreEqual(4, o.RunCount(Piece.YinYang));
            Assert.AreEqual(13, OfflineBattle.Gains(o, 8).mana);

            b = Pattern();
            Assert.AreEqual(Piece.YinYang, b[1]);
            Assert.AreEqual(Piece.Heart, b[8 + 0]);
            o = Rules.Settle(b, new ListRefill(new[] { Piece.Heart, Piece.Sword }), new[] { 1, 8 });
            Assert.AreEqual(1, o.SkillCount(Piece.YinYang));
            Assert.AreEqual(1, o.SkillCount(Piece.Heart));
            (int mana, int heal, int power) g = OfflineBattle.Gains(o, 8);
            Assert.AreEqual(8, g.mana, "một viên âm dương bị kỹ năng phá = một chuỗi 3");
            Assert.AreEqual(3 * OfflineBattleSpec.HeartHeal, g.heal, "một tim bị phá = ba tim");
            Assert.AreEqual(0, g.power);
        }

        [Test]
        public void Skill_damage_and_full_power_follow_the_logs()
        {
            Assert.AreEqual(3, OfflineBattleSpec.SkillDamage.BaseSwords);
            Assert.AreEqual(2, OfflineBattleSpec.SkillDamage.FullFactor);
            CollectionAssert.AreEqual(new[] { 1, 1, 0, 1, 0, 0, 1, 0, 0 }, OfflineBattleSpec.MobSkills.Weights);
        }

        [Test]
        public void Block_targets_never_repeat()
        {
            for (int seed = 0; seed < 200; seed++)
                foreach (int skill in new[] { 1000, 1006 })
                {
                    var battle = new OfflineBattle(new Random(seed), null, Tree);
                    battle.Open("hero", 120, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = true }, 1,
                        MockSkills.Build(1, new[] { 20, 20, 20, 20, 20, 20, 20, 20, 20 }, Tree));
                    battle.Start.Player.Mana = 100;
                    MoveResult r = battle.PlayerSkill(skill);
                    Assert.AreEqual(new HashSet<int>(r.Targets).Count, r.Targets.Count, $"seed {seed} skill {skill}");
                }
        }

        [Test]
        public void The_mob_picks_evenly_among_affordable_slots()
        {
            var counts = new Dictionary<int, int>();
            for (int seed = 0; seed < 400; seed++)
            {
                var battle = new OfflineBattle(new Random(seed), null, Tree);
                battle.Open("hero", 120, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = true }, 1, null);
                var pick = typeof(OfflineBattle).GetMethod("PickMobSkill", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Fighter mob = battle.Start.Opponent;
                mob.Mana = 60;
                int id = (int)pick.Invoke(battle, new object[] { mob });
                counts[id % 1000] = counts.TryGetValue(id % 1000, out int n) ? n + 1 : 1;
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 3, 6 }, counts.Keys);
            foreach (int n in counts.Values) Assert.That(n, Is.InRange(60, 140), "đều trong bốn ô đủ nội lực");
        }
    }
}
