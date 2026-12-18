using System;
using System.Collections.Generic;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Net;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    // docs/app/auto-fight-original.md#đánh-hộ, #tiếp-tục-giữa-trận
    /// <summary>
    /// Mọi cách tắt tự động trong một trận Luyện Ngục (trận tính giờ), đi tới hết trận như màn bản đồ (LeftBattle rồi AfterBattleDone):
    /// đã tắt thì không tự đánh trận sau, không gửi gói bắt đầu. Trận đánh trên màn trận thật, nguồn trận giả.
    /// </summary>
    public class LnAutoStopTests
    {
        const int Map = 41, Zone = 0;
        bool _buff;
        GameObject _host;
        BattleScreen _screen;
        AutoFarmController _farm;
        FakeAutoTransport _io;

        [SetUp]
        public void Begin()
        {
            _buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
        }

        [TearDown]
        public void End()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _screen?.OnHide();
            OfflineBattle.BuffPlayer = _buff;
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
        }

        static AutoSettings Mobs() => new AutoSettings { Mobs = new List<int> { 7 } };

        static AutoStatus St(int kind, bool running) =>
            new AutoStatus { Kind = kind, Running = running, LeftMs = 3_600_000, Level = 1 };

        enum Before { Off, Running, Paused }

        /// <summary>Màn trận Luyện Ngục với tự động bản đồ ở trạng thái <paramref name="before"/>; Running thì trận vào bằng tự động.</summary>
        void Battle(Before before)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _io = new FakeAutoTransport();
            AutoFarmController farm = _farm = new AutoFarmController(_io);
            if (before != Before.Off)
            {
                farm.Begin(Mobs(), Map, Zone);
                farm.OnStatus(St(AutoMessages.Start, true), 0);
                Assume.That(farm.Phase, Is.EqualTo(AutoFarmPhase.Seeking));
                if (before == Before.Paused) farm.Pause();
            }
            _host = new GameObject("Host", typeof(RectTransform));
            _screen = new BattleScreen();
            _screen.Create(null, _host.transform);
            _screen.Root.gameObject.SetActive(true);
            var source = new OfflineBattleSource { Seed = 7 };
            BattleStart start = null;
            source.Started += s => start = s;
            source.Challenge(BattlePoses.Target(), new Games.Core.Common.CharacterRecord { name = "test", level = 15, element = 1 });
            for (int i = 0; i < 1000 && start == null; i++) source.Tick();
            Assume.That(start, Is.Not.Null);
            start.Kind = BattleFlowSpec.TimedKind;
            // Như WorldScreen.Attack.EnterBattle.
            if (farm.EnteredBattle()) start.AutoFight = true;
            Assume.That(start.AutoFight, Is.EqualTo(before == Before.Running));
            _screen.AutoAssist = () => (true, null);
            _screen.AutoJoin = () => (farm.JoinBattle(null, Map, Zone), null);
            _screen.Begin(start, source, farm);
            BattleFlow flow = _screen.Controller.Flow;
            for (int i = 0; i < 2000 && !flow.AcceptsInput; i++) _screen.StepOnce();
            Assume.That(flow.AcceptsInput);
            _io.Payloads.Clear();
        }

        UiDown Button(string key) => Array.Find(_screen.Stage.Root.GetComponentsInChildren<UiDown>(false), b => b.name == key);

        // Trận vào bằng tự động: ô 0 là nút Tự chơi riêng; trận đánh tay rồi bật máy: ô Kỹ năng thành Tự chơi.
        void PressAutoOff() => (Button(BattleViewSpec.Buttons.Auto) ?? Button(BattleViewSpec.Buttons.Main[0])).OnPointerDown(null);

        void PressAssist() => Button(BattleViewSpec.Buttons.Assist).OnPointerDown(null);

        /// <summary>Chạm chữ phải của thanh trong trận ("Dừng sau trận" / "Hủy"), như AutoBar.OnPointerClick.</summary>
        AutoFarmController.BarTap TapBarRight()
        {
            _screen.AutoBar.Refresh();
            (_, string right) = _farm.BarText(_screen.MachineFights, 0);
            return _farm.TapBar(true, !string.IsNullOrEmpty(right), Map, Zone, 0);
        }

        /// <summary>Trận chạy tiếp một lúc: máy không tự bật lại.</summary>
        void PlayOn(bool machine)
        {
            for (int i = 0; i < 600; i++)
            {
                _screen.StepOnce();
                Assert.AreEqual(machine, _screen.Controller.Flow.AutoActive, "tick " + i);
            }
        }

        /// <summary>Hết trận như màn bản đồ: LeftBattle, nhặt, sửa, AfterBattleDone; rồi tick tìm quái của trận sau.</summary>
        void FinishBattle(bool lost = false)
        {
            _farm.LeftBattle(lost, 0);
            _farm.AfterBattleDone(0);
        }

        void AssertStoppedForGood()
        {
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase, "tự động đã tắt");
            Assert.IsFalse(_farm.EnteredBattle(), "trận sau không phải trận tự động");
            Assert.IsFalse(_io.Sent.Exists(p => p.kind == AutoMessages.Start), "không gửi gói bắt đầu");
            // Server báo về sau trận (còn giờ hay hết giờ) không bật lại.
            _farm.OnStatus(St(AutoMessages.Push, true), 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase, "gói server không bật lại");
            Assert.IsNull(_farm.Suspend(0), "mất kết nối rồi vào lại cũng không chạy lại");
        }

        [Test]
        public void Tu_choi_in_an_auto_battle_stops_the_map_auto_for_good()
        {
            Battle(Before.Running);
            PressAutoOff();
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopBattle), (_io.Sent[0].kind, _io.Sent[0].extra));
            PlayOn(false);
            FinishBattle();
            AssertStoppedForGood();
        }

        [Test]
        public void Tu_choi_on_a_lost_battle_stops_too()
        {
            Battle(Before.Running);
            PressAutoOff();
            FinishBattle(lost: true);
            AssertStoppedForGood();
        }

        [Test]
        public void Tu_choi_then_assist_plays_this_battle_only()
        {
            Battle(Before.Running);
            PressAutoOff();
            PressAssist();
            Assert.IsTrue(_screen.Controller.Flow.AutoActive, "máy đánh nốt trận này");
            PlayOn(true);
            PressAutoOff();
            PressAssist();
            FinishBattle();
            AssertStoppedForGood();
            Assert.AreEqual(1, _io.Payloads.Count, "chỉ một gói dừng");
        }

        [Test]
        public void Stop_after_battle_once_stops_after_the_pickup()
        {
            Battle(Before.Running);
            Assert.AreEqual(AutoFarmController.BarTap.StopAfterBattle, TapBarRight());
            Assert.IsTrue(_farm.StopAfterBattle);
            PlayOn(true);
            _farm.LeftBattle(false, 0);
            Assert.IsTrue(_farm.Active, "còn nhặt, sửa");
            _farm.AfterBattleDone(0);
            Assert.AreEqual(AutoFarmSpec.Text.StoppedAfterBattle, _farm.StopReason);
            AssertStoppedForGood();
        }

        [Test]
        public void Stop_after_battle_then_tu_choi_stops_at_once()
        {
            Battle(Before.Running);
            TapBarRight();
            PressAutoOff();
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            PlayOn(false);
            FinishBattle();
            AssertStoppedForGood();
        }

        [Test]
        public void Tu_choi_hides_the_bar_so_it_cannot_be_turned_back_on()
        {
            Battle(Before.Running);
            PressAutoOff();
            _screen.AutoBar.Refresh();
            Assert.IsFalse(_screen.AutoBar.transform.Find("Body").gameObject.activeSelf, "thanh ẩn");
            Assert.AreEqual(AutoFarmController.BarTap.Ignored, _farm.TapBar(true, true, Map, Zone, 0));
            FinishBattle();
            AssertStoppedForGood();
        }

        // Thiết kế: chạm lần hai là "Hủy" lệnh dừng, chữ đổi về "Dừng sau trận"; trận sau đánh tiếp.
        [Test]
        public void Stop_after_battle_tapped_twice_is_cancelled_and_auto_goes_on()
        {
            Battle(Before.Running);
            TapBarRight();
            Assert.AreEqual((AutoFarmSpec.Bar.StoppingAfterBattle, AutoFarmSpec.Bar.CancelStop), _farm.BarText(true, 0));
            TapBarRight();
            Assert.IsFalse(_farm.StopAfterBattle);
            Assert.AreEqual((AutoFarmSpec.Bar.InBattle, AutoFarmSpec.Bar.StopAfterBattle), _farm.BarText(true, 0));
            FinishBattle();
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase, "đã huỷ lệnh dừng: tìm quái tiếp");
        }

        [Test]
        public void Not_stopped_goes_on_to_the_next_battle()
        {
            Battle(Before.Running);
            PlayOn(true);
            FinishBattle();
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
            Assert.IsTrue(_farm.EnteredBattle());
        }

        [Test]
        public void Resumed_mid_battle_then_tu_choi_sends_no_start()
        {
            Battle(Before.Paused);
            _screen.AutoBar.Refresh();
            _screen.AutoBar.ResumeInBattle();
            Assert.IsTrue(_farm.Busy && _screen.Controller.Flow.AutoActive);
            PressAutoOff();
            PlayOn(false);
            FinishBattle();
            AssertStoppedForGood();
        }

        [Test]
        public void Resumed_mid_battle_then_stop_after_battle_sends_no_start()
        {
            Battle(Before.Paused);
            _screen.AutoBar.ResumeInBattle();
            Assert.AreEqual(AutoFarmController.BarTap.StopAfterBattle, TapBarRight());
            FinishBattle();
            AssertStoppedForGood();
        }

        [Test]
        public void Assist_with_map_auto_off_plays_this_battle_only()
        {
            Battle(Before.Off);
            PressAssist();
            PlayOn(true);
            FinishBattle();
            AssertStoppedForGood();
            Assert.AreEqual(0, _io.Payloads.Count);
        }

        [Test]
        public void Assist_with_map_auto_paused_keeps_it_paused()
        {
            Battle(Before.Paused);
            PressAssist();
            PressAutoOff();
            PressAssist();
            FinishBattle();
            Assert.AreEqual(AutoFarmPhase.Paused, _farm.Phase, "vẫn tạm dừng, không tự đi tìm quái");
            Assert.IsFalse(_farm.EnteredBattle());
            Assert.AreEqual(0, _io.Payloads.Count);
        }

        [Test]
        public void Server_stopping_mid_battle_is_not_undone_after_the_battle()
        {
            Battle(Before.Running);
            _farm.OnStatus(St(AutoMessages.Push, false), 0);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            PressAutoOff();
            FinishBattle();
            AssertStoppedForGood();
        }
    }
}
