using System;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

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
    }
}
