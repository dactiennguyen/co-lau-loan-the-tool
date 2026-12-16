using System;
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
