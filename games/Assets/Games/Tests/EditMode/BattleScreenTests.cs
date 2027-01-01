using System;
using System.Linq;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Net;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class BattleScreenTests
    {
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
        public void Pressing_auto_in_battle_sends_1276_2_2_stops_auto_and_shows_the_sqad_toast()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            var screen = new BattleScreen();
            try
            {
                screen.Create(null, host.transform);
                screen.Root.gameObject.SetActive(true);
                var look = new Games.Core.Common.CharacterRecord { name = "test", level = 15, element = 1 };
                var source = new OfflineBattleSource { Seed = 7 };
                BattleStart start = null;
                source.Started += s => start = s;
                source.Challenge(BattlePoses.Target(), look);
                for (int i = 0; i < 1000 && start == null; i++) source.Tick();
                Assume.That(start, Is.Not.Null);
                start.AutoFight = true;
                var farm = new AutoFarmController(new FakeAutoTransport());
                screen.Begin(start, source, farm);
                Assume.That(screen.Controller != null && screen.Controller.Flow.AutoActive);
                farm.TargetMob = 3;
                UiDown auto = Array.Find(screen.Stage.Root.GetComponentsInChildren<UiDown>(true), b => b.name == BattleViewSpec.Buttons.Auto);
                Assert.IsNotNull(auto, "ô 0 là Tự chơi khi g = 1");
                Assert.IsNull(source.AutoStop);
                auto.OnPointerDown(null);
                Assert.AreEqual((2, 2), source.AutoStop.Value, "c2s/1276 [2][2] (sqa.h 0x19b2d00)");
                Assert.IsFalse(screen.Controller.Flow.AutoActive, "sqa.i = 1");
                Assert.AreEqual(BattleFlowSpec.AutoStop.NoTarget, farm.TargetMob, "sqb.i → sqb.j");
                Assert.AreEqual("Bạn tự đánh tiếp trận này.", BattleViewSpec.Buttons.AutoStopped, "sqad.a1 toast");
                Assert.IsTrue(Array.Exists(host.GetComponentsInChildren<UnityEngine.UI.Text>(true), t => t.text == BattleViewSpec.Buttons.AutoStopped));
            }
            finally
            {
                screen.OnHide();
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        // docs/app/auto-fight-original.md#đánh-hộ
        BattleScreen Manual(out AutoFarmController farm, out FakeAutoTransport io, Func<(bool, string)> assist, bool mob = true, int kind = BattleFlowSpec.TimeoutKind, bool auto = false,
            Games.Core.Trials.TrialCharge trial = null)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _host = new GameObject("Host", typeof(RectTransform));
            var screen = new BattleScreen();
            screen.Create(null, _host.transform);
            screen.Root.gameObject.SetActive(true);
            var source = new OfflineBattleSource { Seed = 7 };
            BattleStart start = null;
            source.Started += s => start = s;
            source.Challenge(BattlePoses.Target(), new Games.Core.Common.CharacterRecord { name = "test", level = 15, element = 1 });
            for (int i = 0; i < 1000 && start == null; i++) source.Tick();
            Assume.That(start, Is.Not.Null);
            if (!mob) start.Opponent.IsMob = false;
            start.Kind = kind;
            start.AutoFight = auto;
            start.Trial = trial;
            io = new FakeAutoTransport();
            AutoFarmController f = farm = new AutoFarmController(io);
            screen.AutoAssist = assist;
            screen.AutoJoin = () => (f.JoinBattle(null, 1, 0), null);
            screen.Begin(start, source, farm);
            return screen;
        }

        static UiDown Button(BattleScreen s, string key) => Array.Find(s.Stage.Root.GetComponentsInChildren<UiDown>(false), b => b.name == key);

        static void Paused(AutoFarmController farm, FakeAutoTransport io)
        {
            farm.Begin(new AutoSettings { Mobs = new System.Collections.Generic.List<int> { 7 } }, 1, 0);
            farm.Phase = AutoFarmPhase.Seeking;
            farm.Pause();
            io.Payloads.Clear();
        }

        // Chủ game 29/12: đang tự đánh mà tay vẫn tráo viên được.
        [Test]
        public void Board_ignores_touches_while_the_machine_plays()
        {
            BattleScreen s = Manual(out AutoFarmController _, out FakeAutoTransport _, () => (true, null));
            try
            {
                BattleFlow flow = s.Controller.Flow;
                for (int i = 0; i < 2000 && !flow.AcceptsInput; i++) s.StepOnce();
                Assume.That(flow.AcceptsInput && !flow.AutoActive);
                BoardView board = s.Stage.Board;
                board.Down(0);
                Assert.AreEqual(0, board.Selected, "đánh tay: chọn được ô");

                Button(s, BattleViewSpec.Buttons.Assist).OnPointerDown(null);
                Assert.IsTrue(flow.AutoActive);
                Assert.AreEqual(-1, board.Selected, "bật Đánh hộ: bỏ ô đang chọn");
                int swiped = 0;
                board.Swiped += _ => swiped++;
                board.Down(0);
                board.Drag(1);
                board.Down(1);
                Assert.AreEqual(-1, board.Selected, "máy đánh: chạm không chọn ô");
                Assert.AreEqual(0, swiped, "máy đánh: vuốt không tráo viên");

                Button(s, BattleViewSpec.Buttons.Main[0]).OnPointerDown(null);
                Assert.IsFalse(flow.AutoActive);
                board.Down(0);
                Assert.AreEqual(0, board.Selected, "bấm Tự chơi: tay đi lại được");
            }
            finally { s.OnHide(); }
        }

        [Test]
        public void Assist_plays_this_battle_only_and_leaves_the_map_auto_alone()
        {
            BattleScreen s = Manual(out AutoFarmController farm, out FakeAutoTransport io, () => (true, null));
            try
            {
                UiDown assist = Button(s, BattleViewSpec.Buttons.Assist), skill = Button(s, BattleViewSpec.Buttons.Main[0]);
                Assert.Greater(((RectTransform)assist.transform).anchoredPosition.y, ((RectTransform)skill.transform).anchoredPosition.y, "trên nút Kỹ năng");
                foreach (bool paused in new[] { false, true })
                {
                    if (paused) Paused(farm, io);
                    AutoFarmPhase before = farm.Phase;
                    assist.OnPointerDown(null);
                    Assert.IsTrue(s.Controller.Flow.AutoActive);
                    Assert.IsNull(Button(s, BattleViewSpec.Buttons.Assist), "máy đang đánh thì ẩn");
                    s.AutoBar.Refresh();
                    Assert.AreEqual(AutoFarmSpec.Bar.Assist, BarText(s), "thanh có vòng loading, cả khi tự động bản đồ tắt hay tạm dừng");
                    Assert.AreEqual(before, farm.Phase, "tự động ngoài bản đồ không đổi");
                    // Ô Kỹ năng lúc máy đánh là nút Tự chơi.
                    skill.OnPointerDown(null);
                    Assert.IsFalse(s.Controller.Flow.AutoActive);
                    s.AutoBar.Refresh();
                    Assert.AreEqual(paused ? AutoFarmSpec.Bar.PausedPrefix + "0:00:00" : null, BarText(s), "về đánh tay: thanh tắt, hay lại là Tạm dừng");
                    Assert.IsNotNull(Button(s, BattleViewSpec.Buttons.Assist), "đổi ý bật lại được");
                    Assert.AreEqual(before, farm.Phase, "Tự chơi chỉ tắt đánh hộ");
                }
                Assert.AreEqual(0, io.Payloads.Count, "không gửi gói Auto nào");
            }
            finally { s.OnHide(); }
        }

        // game-server/docs/rules/trials.md
        [Test]
        public void A_trial_battle_can_be_assisted_and_has_no_bag()
        {
            var charge = new Games.Core.Trials.TrialCharge { Charging = true, Blow = "Chiêu", Left = 4, Total = 4, GuardNeed = 7, CounterNeed = 6, GuardKind = 2, CounterKind = 5 };
            BattleScreen s = Manual(out AutoFarmController farm, out FakeAutoTransport io, () => (true, null), trial: charge);
            try
            {
                Assert.IsNull(Button(s, BattleViewSpec.Buttons.Main[BattleViewSpec.Buttons.Bag]), "không dùng bình");
                Button(s, BattleViewSpec.Buttons.Assist).OnPointerDown(null);
                Assert.IsTrue(s.Controller.Flow.AutoActive);
                s.AutoBar.Refresh();
                Assert.AreEqual(AutoFarmSpec.Bar.Assist, BarText(s));
                Button(s, BattleViewSpec.Buttons.Main[0]).OnPointerDown(null);
                Assert.IsFalse(s.Controller.Flow.AutoActive);
                Assert.AreEqual(0, io.Payloads.Count, "không gửi gói Auto nào");
                Assert.IsFalse(farm.Active);
            }
            finally { s.OnHide(); }
        }

        // game-server/docs/rules/trials.md
        [Test]
        public void The_boss_of_the_tower_speaks_once_per_trick_and_big_moments_get_a_banner()
        {
            Games.Core.Trials.TrialCharge Charge(Games.Core.Trials.TrialEvent e, bool charging = true) => new Games.Core.Trials.TrialCharge
            {
                Charging = charging, Stunned = !charging, Double = !charging, OpenPercent = 100, Event = e, Blow = "Chiêu", Trick = Games.Core.Trials.TrialTrick.Wall,
                Left = 1, Total = 4, GuardNeed = 7, CounterNeed = 4, GuardKind = 2, CounterKind = Games.Core.Trials.TrialGem.Bricks,
            };
            BattleScreen s = Manual(out _, out _, () => (true, null), trial: Charge(Games.Core.Trials.TrialEvent.None));
            try
            {
                string Said() => _host.GetComponentsInChildren<Transform>(true).First(t => t.name == "Chat Bubble") is Transform b && b.gameObject.activeSelf ? b.GetComponentInChildren<Text>().text : "";
                bool Stars() => _host.GetComponentsInChildren<Transform>(true).First(t => t.name == "Boss Stars").gameObject.activeSelf;
                void Next(Games.Core.Trials.TrialCharge c, int steps)
                {
                    s.Controller.Start.Trial = c;
                    s.Controller.Present(0);
                    for (int i = 0; i < steps; i++) s.StepOnce();
                    s.Controller.Present(0);
                }
                Next(Charge(Games.Core.Trials.TrialEvent.None), 1);
                Assert.AreEqual(BattleBossSpec.Charging(Games.Core.Trials.TrialTrick.Wall), Said());
                Assert.AreEqual("", s.Stage.Boss.BannerText);
                Next(Charge(Games.Core.Trials.TrialEvent.Countered, false), 1);
                Assert.AreEqual("Phản đòn!", s.Stage.Boss.BannerText);
                Assert.IsTrue(Stars());
                Assert.AreNotEqual(BattleBossSpec.Broken(0), Said(), "đang choáng thì chưa nói, kẻo che mất sao");
                Next(Charge(Games.Core.Trials.TrialEvent.None), BattleBossSpec.CutShort + 1);
                Assert.AreEqual("", s.Stage.Boss.BannerText, "băng chữ tự tắt");
                Assert.AreEqual(BattleBossSpec.Broken(0), Said(), "tụ lại thì nói; câu mở đầu chỉ nói một lần");
                s.Stage.Boss.Strike(Charge(Games.Core.Trials.TrialEvent.None));
                Assert.AreEqual("Chiêu", s.Stage.Boss.BannerText);
                Next(Charge(Games.Core.Trials.TrialEvent.None, false), 1);
                s.Controller.TakeEnd(true);
                Next(Charge(Games.Core.Trials.TrialEvent.Countered, false), 1);
                Assert.AreEqual(("", false), (s.Stage.Boss.BannerText, Stars()), "trận đã xong thì tắt hết");
            }
            finally { s.OnHide(); }
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void Assist_in_a_timed_battle_follows_the_luyen_nguc_choice()
        {
            bool fast = HudPrefs.AutoFastFarm, mana = HudPrefs.AutoMpPotion;
            try
            {
                foreach (bool on in new[] { true, false })
                {
                    HudPrefs.AutoFastFarm = HudPrefs.AutoMpPotion = on;
                    BattleScreen s = Manual(out _, out _, () => (true, null), kind: BattleFlowSpec.TimedKind);
                    try
                    {
                        Button(s, BattleViewSpec.Buttons.Assist).OnPointerDown(null);
                        AutoPlayConfig used = s.Controller.Flow.AutoConfig;
                        Assert.AreEqual((true, on, on), (s.Controller.Flow.AutoActive, used.FastFarm, used.MpPotion));
                    }
                    finally
                    {
                        s.OnHide();
                        UnityEngine.Object.DestroyImmediate(_host);
                    }
                }
            }
            finally { (HudPrefs.AutoFastFarm, HudPrefs.AutoMpPotion) = (fast, mana); }
        }

        // Trận vào bằng Tự động: Tự chơi tắt tự động ngoài bản đồ, rồi vẫn giao được cho máy đánh hộ nốt trận.
        [Test]
        public void Assist_works_after_stopping_auto_in_an_auto_battle()
        {
            BattleScreen s = Manual(out AutoFarmController farm, out FakeAutoTransport io, () => (true, null), auto: true);
            try
            {
                BattleFlow flow = s.Controller.Flow;
                farm.Begin(new AutoSettings { Mobs = new System.Collections.Generic.List<int> { 7 } }, 1, 0);
                farm.Phase = AutoFarmPhase.Battle;
                io.Payloads.Clear();
                for (int i = 0; i < 2000 && !flow.AcceptsInput; i++) s.StepOnce();
                Assume.That(flow.AutoActive && flow.AcceptsInput);
                Assert.IsNull(Button(s, BattleViewSpec.Buttons.Assist), "máy đang đánh thì ẩn");

                Button(s, BattleViewSpec.Buttons.Auto).OnPointerDown(null);
                Assert.IsFalse(flow.AutoActive);
                Assert.AreEqual(AutoFarmPhase.Off, farm.Phase);
                Assert.AreEqual(1, io.Payloads.Count, "gói dừng");
                Assert.IsFalse(s.MachineFights);

                Button(s, BattleViewSpec.Buttons.Assist).OnPointerDown(null);
                Assert.IsTrue(flow.AutoActive);
                Assert.IsTrue(s.MachineFights, "giữ màn hình sáng");
                Assert.Greater(flow.AutoDelay, 0, "hẹn nước ngay");
                s.AutoBar.Refresh();
                Assert.AreEqual(AutoFarmSpec.Bar.Assist, BarText(s));
                for (int i = 0; i < 400 && !flow.Awaiting && flow.AcceptsInput; i++) s.StepOnce();
                Assert.IsTrue(flow.Awaiting || !flow.AcceptsInput, "máy đã đi một nước");

                Button(s, BattleViewSpec.Buttons.Auto).OnPointerDown(null);
                Assert.IsFalse(flow.AutoActive);
                Assert.AreEqual(AutoFarmPhase.Off, farm.Phase, "tự động ngoài bản đồ vẫn tắt");
                Assert.AreEqual(1, io.Payloads.Count, "không gửi gói dừng lần nữa");
            }
            finally { s.OnHide(); }
        }

        // Chữ trái của thanh; null: thanh ẩn.
        static string BarText(BattleScreen s)
        {
            Transform body = s.AutoBar.transform.Find("Body");
            return body.gameObject.activeSelf ? body.Find("Text").GetComponent<UnityEngine.UI.Text>().text : null;
        }

        // Boss bản đồ là kiểu 0 như quái thường, boss thế giới (Bạch Hổ) là trận tính giờ.
        [TestCase(BattleFlowSpec.TimeoutKind)]
        [TestCase(BattleFlowSpec.TimedKind)]
        public void Assist_plays_boss_battles_too(int kind)
        {
            BattleScreen s = Manual(out _, out _, () => (true, null), kind: kind);
            try
            {
                BattleFlow flow = s.Controller.Flow;
                for (int i = 0; i < 2000 && !flow.AcceptsInput; i++) s.StepOnce();
                Assume.That(flow.AcceptsInput);
                Button(s, BattleViewSpec.Buttons.Assist).OnPointerDown(null);
                Assert.Greater(flow.AutoDelay, 0, "hẹn nước ngay");
                for (int i = 0; i < 400 && !flow.Awaiting && flow.AcceptsInput; i++) s.StepOnce();
                Assert.IsTrue(flow.Awaiting || !flow.AcceptsInput, "máy đã đi một nước");
            }
            finally { s.OnHide(); }
        }

        [Test]
        public void Assist_is_only_in_battles_against_mobs_and_a_refusal_keeps_manual_play()
        {
            BattleScreen s = Manual(out _, out _, () => (true, null), mob: false);
            try { Assert.IsNull(Button(s, BattleViewSpec.Buttons.Assist), "đánh với người"); }
            finally { s.OnHide(); UnityEngine.Object.DestroyImmediate(_host); }
            s = Manual(out _, out _, null);
            try { Assert.IsNull(Button(s, BattleViewSpec.Buttons.Assist), "đang xem"); }
            finally { s.OnHide(); UnityEngine.Object.DestroyImmediate(_host); }
            s = Manual(out _, out _, () => (false, "Hết giờ"));
            try
            {
                Button(s, BattleViewSpec.Buttons.Assist).OnPointerDown(null);
                Assert.IsFalse(s.Controller.Flow.AutoActive);
                Assert.IsTrue(Array.Exists(_host.GetComponentsInChildren<UnityEngine.UI.Text>(true), t => t.text == "Hết giờ"));
            }
            finally { s.OnHide(); }
        }

        // docs/app/auto-fight-original.md#tiếp-tục-giữa-trận
        [Test]
        public void Resume_on_the_bar_in_a_manual_battle_waits_for_the_end_instead_of_asking_the_server()
        {
            BattleScreen s = Manual(out AutoFarmController farm, out FakeAutoTransport io, () => (true, null));
            try
            {
                Paused(farm, io);
                s.AutoBar.Refresh();
                s.AutoBar.ResumeInBattle();
                Assert.IsTrue(s.Controller.Flow.AutoActive);
                Assert.IsTrue(farm.Busy);
                Assert.AreEqual(0, io.Payloads.Count, "gói bắt đầu chờ hết trận");
            }
            finally { s.OnHide(); }
        }

        // docs/app/battle-screen.md#dòng-fps: nhãn FPS sqdo (con thẳng của stage) hiện cả trong trận. sqdo.a() 0x3824c14 (giả lập 05/12):
        // ngang (10, 10) từ đáy như bản đồ; dọc thì HUD bản đồ sqlf.p ẩn khi đánh nên lên mép trên (gốc 53, bản làm lại sát đỉnh).
        [TestCase(false)]
        [TestCase(true)]
        public void Battle_shows_the_fps_line_bottom_left_or_top_left_in_portrait(bool portrait)
        {
            Vector2Int? old = StageSize.ScreenOverride;
            StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
            var host = new GameObject("Host", typeof(RectTransform));
            var screen = new BattleScreen();
            try
            {
                screen.Create(null, host.transform);
                Transform fps = screen.Root.Find("Fps");
                Assert.IsNotNull(fps, "dòng FPS trong màn trận");
                var text = fps.GetComponent<UnityEngine.UI.Text>();
                Assert.AreEqual(FpsPingText.Initial, text.text);
                Assert.IsFalse(text.raycastTarget, "không chặn chạm");
                FpsLabelAssert.At(text, portrait);
                Assert.Greater(fps.GetSiblingIndex(), screen.Root.Find("Battle").GetSiblingIndex(), "vẽ trên lớp trận");
                Assert.Less(fps.GetSiblingIndex(), screen.AutoBar.transform.GetSiblingIndex(), "dưới thanh tự động");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                StageSize.ScreenOverride = old;
            }
        }
    }

    /// <summary>Chỗ của dòng FPS (FpsPingLabel.Place): góc dưới trái, hay góc trên trái sát đỉnh (màn dọc khi HUD bản đồ ẩn; gốc 53, chủ game đổi 16/12).</summary>
    static class FpsLabelAssert
    {
        public static void At(UnityEngine.UI.Text text, bool top)
        {
            var rt = text.rectTransform;
            float k = HudStageSpec.Scale;
            if (top)
            {
                Assert.AreEqual(new Vector2(0, 1), rt.anchorMin, "neo trên trái");
                Assert.AreEqual(new Vector2(0, 1), rt.anchorMax);
                Assert.AreEqual(new Vector2(10, -4) * k, rt.anchoredPosition, "sát đỉnh màn (gốc sqdo.a() 53)");
                Assert.AreEqual(TextAnchor.UpperLeft, text.alignment);
            }
            else
            {
                Assert.AreEqual(Vector2.zero, rt.anchorMin, "neo dưới trái");
                Assert.AreEqual(Vector2.zero, rt.anchorMax);
                Assert.AreEqual(new Vector2(WorldHudSpec.Fps.x, HudStageSpec.Height - WorldHudSpec.Fps.y) * k, rt.anchoredPosition);
                Assert.AreEqual(TextAnchor.LowerLeft, text.alignment);
            }
            Assert.AreEqual(new Vector2(WorldHudSpec.Fps.width, WorldHudSpec.Fps.height) * k, rt.sizeDelta);
        }
    }

    // docs/app/battle-screen.md#dòng-fps: màn dọc, hộp đối đầu ẩn nhóm sqlf.p (SetPlayVisible(false)) thì sqdo.a() đưa FPS lên trên;
    // màn ngang thì không đổi.
    public class WorldHudFpsTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void Fps_goes_to_the_top_only_in_portrait_while_the_play_hud_is_hidden(bool portrait)
        {
            Vector2Int? old = StageSize.ScreenOverride;
            StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                var fps = root.transform.Find("Fps").GetComponent<UnityEngine.UI.Text>();
                FpsLabelAssert.At(fps, false);
                hud.SetPlayVisible(false);
                FpsLabelAssert.At(fps, portrait);
                hud.SetPlayVisible(true);
                FpsLabelAssert.At(fps, false);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvas);
                StageSize.ScreenOverride = old;
            }
        }
    }
}
